using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Bakes the rotation and scale of every mesh node in the package's Models folder into the mesh data,
    /// so meshes import with an identity transform (Z forward, Y up, X right).
    /// </summary>
    /// <remarks>
    /// Blender exports give mesh nodes a -90° X axis-conversion rotation. Bones are left untouched, so shared
    /// animation clips and Humanoid avatars keep working, and the rendered result is identical.
    /// </remarks>
    public class ModelOrientationImporter : AssetPostprocessor
    {
        // Found by GUID so the folder can be moved with the rest of the package.
        private const string ModelsFolderGuid = "93c905a39350e7341920e30997125b61";

        // Bump to reimport every affected model after changing this importer.
        private const uint ImporterVersion = 1;

        /// <summary>Returns the importer version so Unity reimports models when the baking logic changes.</summary>
        public override uint GetVersion() => ImporterVersion;

        private void OnPostprocessModel(GameObject modelRoot)
        {
            string modelsFolder = AssetDatabase.GUIDToAssetPath(ModelsFolderGuid);
            if (string.IsNullOrEmpty(modelsFolder) || !assetPath.StartsWith(modelsFolder))
            {
                return;
            }

            Dictionary<Mesh, int> meshUseCount = CountMeshUses(modelRoot);

            foreach (Transform node in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (node.localRotation == Quaternion.identity || node.childCount > 0)
                {
                    continue;
                }

                var skinnedRenderer = node.GetComponent<SkinnedMeshRenderer>();
                var meshFilter = node.GetComponent<MeshFilter>();
                Mesh mesh = skinnedRenderer != null ? skinnedRenderer.sharedMesh : meshFilter != null ? meshFilter.sharedMesh : null;

                // A shared mesh cannot be re-oriented for one node without breaking the others.
                if (mesh == null || meshUseCount[mesh] > 1)
                {
                    continue;
                }

                Matrix4x4 bakedTransform = Matrix4x4.TRS(Vector3.zero, node.localRotation, node.localScale);

                // Mirrored nodes would need flipped triangle winding; leave them as they are.
                if (bakedTransform.determinant <= 0f)
                {
                    continue;
                }

                BakeTransformIntoMesh(mesh, bakedTransform);

                if (skinnedRenderer != null && (skinnedRenderer.rootBone == null || skinnedRenderer.rootBone == node))
                {
                    skinnedRenderer.localBounds = mesh.bounds;
                }

                node.localRotation = Quaternion.identity;
                node.localScale = Vector3.one;
            }
        }

        private static Dictionary<Mesh, int> CountMeshUses(GameObject modelRoot)
        {
            var useCount = new Dictionary<Mesh, int>();

            void Count(Mesh mesh)
            {
                if (mesh == null)
                {
                    return;
                }

                useCount.TryGetValue(mesh, out int count);
                useCount[mesh] = count + 1;
            }

            foreach (var skinnedRenderer in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Count(skinnedRenderer.sharedMesh);
            }

            foreach (var meshFilter in modelRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Count(meshFilter.sharedMesh);
            }

            return useCount;
        }

        /// <summary>
        /// Transforms the mesh's vertices, normals, tangents, blend shapes and bind poses by <paramref name="bakedTransform"/>,
        /// so that rendering it under an identity node matches rendering the original under that transform.
        /// </summary>
        private static void BakeTransformIntoMesh(Mesh mesh, Matrix4x4 bakedTransform)
        {
            Matrix4x4 normalTransform = bakedTransform.inverse.transpose;

            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector4[] tangents = mesh.tangents;
            bool hasNormals = normals.Length == vertices.Length;
            bool hasTangents = tangents.Length == vertices.Length;

            Vector3[] originalNormals = hasNormals ? (Vector3[])normals.Clone() : null;
            Vector4[] originalTangents = hasTangents ? (Vector4[])tangents.Clone() : null;

            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = bakedTransform.MultiplyPoint3x4(vertices[i]);

                if (hasNormals)
                {
                    normals[i] = normalTransform.MultiplyVector(normals[i]).normalized;
                }

                if (hasTangents)
                {
                    Vector3 tangent = bakedTransform.MultiplyVector(tangents[i]).normalized;
                    tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, tangents[i].w);
                }
            }

            BakeTransformIntoBlendShapes(mesh, bakedTransform, normalTransform, originalNormals, normals, originalTangents, tangents);

            mesh.vertices = vertices;
            if (hasNormals)
            {
                mesh.normals = normals;
            }

            if (hasTangents)
            {
                mesh.tangents = tangents;
            }

            Matrix4x4[] bindPoses = mesh.bindposes;
            if (bindPoses.Length > 0)
            {
                Matrix4x4 inverseBakedTransform = bakedTransform.inverse;
                for (int i = 0; i < bindPoses.Length; i++)
                {
                    bindPoses[i] *= inverseBakedTransform;
                }

                mesh.bindposes = bindPoses;
            }

            mesh.RecalculateBounds();
        }

        private static void BakeTransformIntoBlendShapes(
            Mesh mesh,
            Matrix4x4 bakedTransform,
            Matrix4x4 normalTransform,
            Vector3[] originalNormals,
            Vector3[] bakedNormals,
            Vector4[] originalTangents,
            Vector4[] bakedTangents)
        {
            int shapeCount = mesh.blendShapeCount;
            if (shapeCount == 0)
            {
                return;
            }

            int vertexCount = mesh.vertexCount;
            var shapes = new List<(string name, float weight, Vector3[] vertices, Vector3[] normals, Vector3[] tangents)>();

            for (int shape = 0; shape < shapeCount; shape++)
            {
                string shapeName = mesh.GetBlendShapeName(shape);
                int frameCount = mesh.GetBlendShapeFrameCount(shape);

                for (int frame = 0; frame < frameCount; frame++)
                {
                    var deltaVertices = new Vector3[vertexCount];
                    var deltaNormals = new Vector3[vertexCount];
                    var deltaTangents = new Vector3[vertexCount];
                    mesh.GetBlendShapeFrameVertices(shape, frame, deltaVertices, deltaNormals, deltaTangents);

                    for (int i = 0; i < vertexCount; i++)
                    {
                        deltaVertices[i] = bakedTransform.MultiplyVector(deltaVertices[i]);

                        // Normal and tangent deltas are re-derived from the baked directions so they stay unit length.
                        if (originalNormals != null && deltaNormals[i] != Vector3.zero)
                        {
                            deltaNormals[i] = normalTransform.MultiplyVector(originalNormals[i] + deltaNormals[i]).normalized - bakedNormals[i];
                        }

                        if (originalTangents != null && deltaTangents[i] != Vector3.zero)
                        {
                            Vector3 tangent = (Vector3)originalTangents[i] + deltaTangents[i];
                            deltaTangents[i] = bakedTransform.MultiplyVector(tangent).normalized - (Vector3)bakedTangents[i];
                        }
                    }

                    shapes.Add((shapeName, mesh.GetBlendShapeFrameWeight(shape, frame), deltaVertices, deltaNormals, deltaTangents));
                }
            }

            mesh.ClearBlendShapes();
            foreach (var shape in shapes)
            {
                mesh.AddBlendShapeFrame(shape.name, shape.weight, shape.vertices, shape.normals, shape.tangents);
            }
        }
    }
}
