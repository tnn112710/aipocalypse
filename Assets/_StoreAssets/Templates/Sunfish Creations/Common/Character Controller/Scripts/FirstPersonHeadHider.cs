using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunfishCreations.Controller
{
    /// <summary>
    /// Hides the character's head in first person, so the model never blocks the camera, while the character's shadow
    /// keeps its head. No layers and no bone scaling are involved: every skinned renderer that uses the head bones gets a
    /// headless copy of its mesh, which it draws while the head is hidden, and a shadow-only twin that keeps drawing the
    /// full mesh into the shadow maps. Skeleton, attachments and animation are never touched.
    /// The meshes are read at runtime, so the model needs Read/Write enabled in its import settings.
    /// </summary>
    [DefaultExecutionOrder(LateExecutionOrder)]
    public class FirstPersonHeadHider : MonoBehaviour
    {
        // Runs after the Animator and any script that drives blend shapes, so the shadow twin copies the final weights.
        private const int LateExecutionOrder = 10000;
        private const string ShadowRendererSuffix = " (Head Shadow)";
        private const string HeadlessMeshSuffix = " (Headless)";
        // A vertex belongs to the head when at least this much of its skinning weight comes from the head bones.
        private const float HeadVertexWeightThreshold = 0.5f;
        private const int VerticesPerTriangle = 3;
        private const int BoundsCornerCount = 8;
        private const string UnreadableMeshFormat = "{0}: the mesh '{1}' has Read/Write disabled, so its head cannot be hidden in first person. Select the model asset, enable Read/Write in the Model tab of its import settings and click Apply, or use the Enable Read/Write button on this component.";

        [Tooltip("Animator of the character model, used to find the head bone. Found on the character when empty.")]
        [SerializeField] private Animator characterAnimator;

        /// <summary>A renderer skinned to the head, its headless mesh and the shadow-only twin that keeps the head's shadow.</summary>
        private struct HeadRenderer
        {
            public SkinnedMeshRenderer visibleRenderer;
            public SkinnedMeshRenderer shadowRenderer;
            public Mesh originalMesh;
            public Mesh headlessMesh;
            public ShadowCastingMode originalShadowMode;
        }

        /// <summary>A rigid renderer attached to the head (a hat, glasses) and the shadow mode it is restored to.</summary>
        private struct AttachedRenderer
        {
            public Renderer renderer;
            public ShadowCastingMode originalShadowMode;
        }

        private readonly List<HeadRenderer> headRenderers = new List<HeadRenderer>();
        private readonly List<AttachedRenderer> attachedRenderers = new List<AttachedRenderer>();
        private Transform headBone;
        private Bounds headLocalBounds;
        private bool hasHeadBounds;
        private bool isHidden;

        /// <summary>True while the head is hidden.</summary>
        public bool IsHidden => isHidden;

        /// <summary>
        /// True when a point, padded by a margin, touches the head or anything attached to it, so a camera there would
        /// see the inside of the head.
        /// </summary>
        /// <param name="worldPoint">Point to test, usually the camera position.</param>
        /// <param name="margin">Extra distance around the head, usually a little more than the camera's near clip plane.</param>
        /// <returns>True when the point is inside the padded head bounds.</returns>
        public bool IsInsideHead(Vector3 worldPoint, float margin)
        {
            if (!hasHeadBounds || headBone == null)
            {
                return false;
            }

            // The bounds live in head-bone space, so they follow the animated head; the margin is converted to that space.
            Vector3 localPoint = headBone.InverseTransformPoint(worldPoint);
            float boneScale = Mathf.Max(Mathf.Abs(headBone.lossyScale.x), Mathf.Epsilon);
            Bounds padded = headLocalBounds;
            padded.Expand(2f * margin / boneScale);
            return padded.Contains(localPoint);
        }

        /// <summary>Hides or shows the character's head. Its shadow stays visible either way.</summary>
        /// <param name="hidden">True to hide the head, false to restore it.</param>
        public void SetHidden(bool hidden)
        {
            if (headBone == null || isHidden == hidden)
            {
                return;
            }

            isHidden = hidden;
            foreach (HeadRenderer headRenderer in headRenderers)
            {
                ApplyHidden(headRenderer, hidden);
            }

            foreach (AttachedRenderer attached in attachedRenderers)
            {
                ApplyHidden(attached, hidden);
            }

            if (hidden)
            {
                SyncBlendShapes();
            }
        }

        /// <summary>
        /// Finds the head bone of a humanoid character. Works on scene objects and on model or prefab assets that are not
        /// instantiated.
        /// </summary>
        /// <param name="animator">Humanoid Animator of the character.</param>
        /// <returns>The head bone, or null when the Animator is not humanoid or has no head.</returns>
        public static Transform FindHeadBone(Animator animator)
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                return null;
            }

            if (animator.isHuman && animator.isInitialized)
            {
                Transform liveHead = animator.GetBoneTransform(HumanBodyBones.Head);
                if (liveHead != null)
                {
                    return liveHead;
                }
            }

            // Assets have no initialized Animator, so the head is looked up by the name the Avatar maps it to.
            string headHumanName = HumanTrait.BoneName[(int)HumanBodyBones.Head];
            foreach (HumanBone humanBone in animator.avatar.humanDescription.human)
            {
                if (humanBone.humanName == headHumanName)
                {
                    return FindChildByName(animator.transform, humanBone.boneName);
                }
            }

            return null;
        }

        /// <summary>Lists the skinned renderers of a character that use the head bone or one of its children.</summary>
        /// <param name="animator">Humanoid Animator of the character.</param>
        /// <returns>The renderers whose head this component would hide. Empty when there is no head bone.</returns>
        public static List<SkinnedMeshRenderer> FindHeadRenderers(Animator animator)
        {
            var result = new List<SkinnedMeshRenderer>();
            Transform head = FindHeadBone(animator);
            if (head == null)
            {
                return result;
            }

            foreach (SkinnedMeshRenderer skinnedRenderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinnedRenderer.sharedMesh != null && UsesHeadBones(skinnedRenderer, head))
                {
                    result.Add(skinnedRenderer);
                }
            }

            return result;
        }

        /// <summary>Lists the head meshes of a character that have Read/Write disabled, so their head cannot be hidden.</summary>
        /// <param name="animator">Humanoid Animator of the character.</param>
        /// <returns>The meshes that need Read/Write enabled. Empty when every head mesh is ready.</returns>
        public static List<Mesh> FindUnreadableHeadMeshes(Animator animator)
        {
            var result = new List<Mesh>();
            foreach (SkinnedMeshRenderer skinnedRenderer in FindHeadRenderers(animator))
            {
                if (!skinnedRenderer.sharedMesh.isReadable && !result.Contains(skinnedRenderer.sharedMesh))
                {
                    result.Add(skinnedRenderer.sharedMesh);
                }
            }

            return result;
        }

        private void Awake()
        {
            if (characterAnimator == null)
            {
                characterAnimator = transform.root.GetComponentInChildren<Animator>(true);
            }

            headBone = FindHeadBone(characterAnimator);
            if (headBone == null)
            {
                Debug.LogError($"{nameof(FirstPersonHeadHider)} on {name} requires a humanoid Animator with a head bone on the character.", this);
                enabled = false;
                return;
            }

            BuildHeadRenderers();
            CollectAttachedRenderers();
        }

        private void LateUpdate()
        {
            if (isHidden)
            {
                SyncBlendShapes();
            }
        }

        private void OnDisable()
        {
            // Play Mode can restart without a domain reload, so never leave the head hidden.
            SetHidden(false);
        }

        private void OnDestroy()
        {
            foreach (HeadRenderer headRenderer in headRenderers)
            {
                if (headRenderer.shadowRenderer != null)
                {
                    Destroy(headRenderer.shadowRenderer.gameObject);
                }

                if (headRenderer.headlessMesh != null)
                {
                    Destroy(headRenderer.headlessMesh);
                }
            }

            headRenderers.Clear();
        }

        /// <summary>Creates the headless mesh and the shadow-only twin of every renderer that uses a head bone.</summary>
        private void BuildHeadRenderers()
        {
            foreach (SkinnedMeshRenderer visibleRenderer in FindHeadRenderers(characterAnimator))
            {
                Mesh originalMesh = visibleRenderer.sharedMesh;
                if (!originalMesh.isReadable)
                {
                    Debug.LogWarning(string.Format(UnreadableMeshFormat, nameof(FirstPersonHeadHider), originalMesh.name), this);
                    continue;
                }

                bool[] isHeadBone = FindHeadBoneIndices(visibleRenderer);
                bool[] isHeadVertex = FindHeadVertices(originalMesh, isHeadBone);
                EncapsulateHeadVertices(visibleRenderer, isHeadBone, isHeadVertex);

                headRenderers.Add(new HeadRenderer
                {
                    visibleRenderer = visibleRenderer,
                    shadowRenderer = CreateShadowTwin(visibleRenderer),
                    originalMesh = originalMesh,
                    headlessMesh = CreateHeadlessMesh(originalMesh, isHeadVertex),
                    originalShadowMode = visibleRenderer.shadowCastingMode
                });
            }
        }

        /// <summary>Finds the rigid renderers parented to the head (hats, glasses) and adds them to the head bounds.</summary>
        private void CollectAttachedRenderers()
        {
            foreach (Renderer attachedRenderer in headBone.GetComponentsInChildren<Renderer>(true))
            {
                if (!(attachedRenderer is MeshRenderer) && !(attachedRenderer is SkinnedMeshRenderer))
                {
                    continue;
                }

                if (attachedRenderer is SkinnedMeshRenderer skinned && headRenderers.Exists(head => head.visibleRenderer == skinned || head.shadowRenderer == skinned))
                {
                    continue;
                }

                attachedRenderers.Add(new AttachedRenderer { renderer = attachedRenderer, originalShadowMode = attachedRenderer.shadowCastingMode });

                // Inactive renderers report empty bounds at the world origin, which would swallow the whole scene.
                if (!attachedRenderer.enabled || !attachedRenderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Bounds worldBounds = attachedRenderer.bounds;
                Vector3 min = worldBounds.min;
                Vector3 max = worldBounds.max;
                for (int corner = 0; corner < BoundsCornerCount; corner++)
                {
                    var worldCorner = new Vector3((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y, (corner & 4) == 0 ? min.z : max.z);
                    EncapsulateHeadPoint(headBone.InverseTransformPoint(worldCorner));
                }
            }
        }

        /// <summary>Adds the renderer's head vertices, in their bind pose, to the head bounds in head-bone space.</summary>
        private void EncapsulateHeadVertices(SkinnedMeshRenderer skinnedRenderer, bool[] isHeadBone, bool[] isHeadVertex)
        {
            Transform[] bones = skinnedRenderer.bones;
            Matrix4x4[] bindPoses = skinnedRenderer.sharedMesh.bindposes;

            // Prefer the head bone itself; a mesh skinned only to head children (jaw, eyes) uses the first of those.
            int referenceBone = System.Array.IndexOf(bones, headBone);
            if (referenceBone < 0)
            {
                referenceBone = System.Array.IndexOf(isHeadBone, true);
            }

            if (referenceBone < 0 || referenceBone >= bindPoses.Length)
            {
                return;
            }

            Matrix4x4 meshToHead = headBone.worldToLocalMatrix * bones[referenceBone].localToWorldMatrix * bindPoses[referenceBone];
            Vector3[] vertices = skinnedRenderer.sharedMesh.vertices;
            for (int vertex = 0; vertex < vertices.Length && vertex < isHeadVertex.Length; vertex++)
            {
                if (isHeadVertex[vertex])
                {
                    EncapsulateHeadPoint(meshToHead.MultiplyPoint3x4(vertices[vertex]));
                }
            }
        }

        private void EncapsulateHeadPoint(Vector3 headLocalPoint)
        {
            if (hasHeadBounds)
            {
                headLocalBounds.Encapsulate(headLocalPoint);
            }
            else
            {
                headLocalBounds = new Bounds(headLocalPoint, Vector3.zero);
                hasHeadBounds = true;
            }
        }

        /// <summary>Marks which entries of the renderer's bone array are the head bone or one of its children.</summary>
        private bool[] FindHeadBoneIndices(SkinnedMeshRenderer skinnedRenderer)
        {
            Transform[] bones = skinnedRenderer.bones;
            var isHeadBone = new bool[bones.Length];
            for (int boneIndex = 0; boneIndex < bones.Length; boneIndex++)
            {
                isHeadBone[boneIndex] = bones[boneIndex] != null && bones[boneIndex].IsChildOf(headBone);
            }

            return isHeadBone;
        }

        /// <summary>
        /// Copies the mesh (vertices, bind poses and blend shapes included) and drops every triangle that touches a head
        /// vertex, so the cut sits just below the head and nothing stretches into the first-person view.
        /// </summary>
        private static Mesh CreateHeadlessMesh(Mesh originalMesh, bool[] isHeadVertex)
        {
            Mesh headlessMesh = Instantiate(originalMesh);
            headlessMesh.name = originalMesh.name + HeadlessMeshSuffix;

            var keptTriangles = new List<int>();
            for (int subMesh = 0; subMesh < originalMesh.subMeshCount; subMesh++)
            {
                if (originalMesh.GetTopology(subMesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                int[] triangles = originalMesh.GetTriangles(subMesh);
                keptTriangles.Clear();
                for (int index = 0; index + VerticesPerTriangle - 1 < triangles.Length; index += VerticesPerTriangle)
                {
                    int first = triangles[index];
                    int second = triangles[index + 1];
                    int third = triangles[index + 2];
                    if (isHeadVertex[first] || isHeadVertex[second] || isHeadVertex[third])
                    {
                        continue;
                    }

                    keptTriangles.Add(first);
                    keptTriangles.Add(second);
                    keptTriangles.Add(third);
                }

                headlessMesh.SetTriangles(keptTriangles, subMesh, false);
            }

            // Bounds stay those of the full mesh so the body is culled exactly as before.
            headlessMesh.bounds = originalMesh.bounds;
            return headlessMesh;
        }

        /// <summary>Marks the vertices whose skinning weight comes mostly from the head bones.</summary>
        private static bool[] FindHeadVertices(Mesh mesh, bool[] isHeadBone)
        {
            var isHeadVertex = new bool[mesh.vertexCount];
            NativeArray<byte> bonesPerVertex = mesh.GetBonesPerVertex();
            NativeArray<BoneWeight1> weights = mesh.GetAllBoneWeights();

            int weightIndex = 0;
            for (int vertex = 0; vertex < bonesPerVertex.Length && vertex < isHeadVertex.Length; vertex++)
            {
                float headWeight = 0f;
                int influenceCount = bonesPerVertex[vertex];
                for (int influence = 0; influence < influenceCount; influence++)
                {
                    BoneWeight1 weight = weights[weightIndex++];
                    if (weight.boneIndex >= 0 && weight.boneIndex < isHeadBone.Length && isHeadBone[weight.boneIndex])
                    {
                        headWeight += weight.weight;
                    }
                }

                isHeadVertex[vertex] = headWeight >= HeadVertexWeightThreshold;
            }

            return isHeadVertex;
        }

        /// <summary>Creates a disabled, shadow-only copy of the renderer that shares its mesh, bones and materials.</summary>
        private static SkinnedMeshRenderer CreateShadowTwin(SkinnedMeshRenderer visibleRenderer)
        {
            var shadowObject = new GameObject(visibleRenderer.name + ShadowRendererSuffix);
            shadowObject.layer = visibleRenderer.gameObject.layer;
            Transform shadowTransform = shadowObject.transform;
            shadowTransform.SetParent(visibleRenderer.transform.parent, false);
            shadowTransform.localPosition = visibleRenderer.transform.localPosition;
            shadowTransform.localRotation = visibleRenderer.transform.localRotation;
            shadowTransform.localScale = visibleRenderer.transform.localScale;

            var shadowRenderer = shadowObject.AddComponent<SkinnedMeshRenderer>();
            shadowRenderer.sharedMesh = visibleRenderer.sharedMesh;
            shadowRenderer.sharedMaterials = visibleRenderer.sharedMaterials;
            shadowRenderer.bones = visibleRenderer.bones;
            shadowRenderer.rootBone = visibleRenderer.rootBone;
            shadowRenderer.localBounds = visibleRenderer.localBounds;
            shadowRenderer.updateWhenOffscreen = visibleRenderer.updateWhenOffscreen;
            shadowRenderer.quality = visibleRenderer.quality;
            shadowRenderer.renderingLayerMask = visibleRenderer.renderingLayerMask;
            shadowRenderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            shadowRenderer.receiveShadows = false;
            shadowRenderer.skinnedMotionVectors = false;
            shadowRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            shadowRenderer.lightProbeUsage = LightProbeUsage.Off;
            shadowRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shadowRenderer.enabled = false;
            return shadowRenderer;
        }

        /// <summary>Swaps a renderer between its full mesh and its headless mesh, moving its shadow to the twin while headless.</summary>
        private static void ApplyHidden(HeadRenderer headRenderer, bool hidden)
        {
            if (headRenderer.visibleRenderer == null)
            {
                return;
            }

            headRenderer.visibleRenderer.sharedMesh = hidden ? headRenderer.headlessMesh : headRenderer.originalMesh;
            headRenderer.visibleRenderer.shadowCastingMode = hidden ? ShadowCastingMode.Off : headRenderer.originalShadowMode;

            if (headRenderer.shadowRenderer != null)
            {
                headRenderer.shadowRenderer.enabled = hidden && headRenderer.originalShadowMode != ShadowCastingMode.Off;
            }
        }

        /// <summary>Turns a head attachment into a shadow caster only while the head is hidden.</summary>
        private static void ApplyHidden(AttachedRenderer attached, bool hidden)
        {
            if (attached.renderer == null)
            {
                return;
            }

            bool castsShadow = attached.originalShadowMode != ShadowCastingMode.Off;
            attached.renderer.shadowCastingMode = hidden && castsShadow ? ShadowCastingMode.ShadowsOnly : attached.originalShadowMode;
            attached.renderer.forceRenderingOff = hidden && !castsShadow;
        }

        /// <summary>Copies the blend shape weights to the shadow twins, so facial and body shapes show in the shadow.</summary>
        private void SyncBlendShapes()
        {
            foreach (HeadRenderer headRenderer in headRenderers)
            {
                if (headRenderer.visibleRenderer == null || headRenderer.shadowRenderer == null)
                {
                    continue;
                }

                int blendShapeCount = headRenderer.originalMesh.blendShapeCount;
                for (int blendShape = 0; blendShape < blendShapeCount; blendShape++)
                {
                    headRenderer.shadowRenderer.SetBlendShapeWeight(blendShape, headRenderer.visibleRenderer.GetBlendShapeWeight(blendShape));
                }
            }
        }

        /// <summary>True when any of the renderer's bones is the head bone or one of its children.</summary>
        private static bool UsesHeadBones(SkinnedMeshRenderer skinnedRenderer, Transform head)
        {
            foreach (Transform bone in skinnedRenderer.bones)
            {
                if (bone != null && bone.IsChildOf(head))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Depth-first search for a descendant (or the root itself) with the given name.</summary>
        private static Transform FindChildByName(Transform root, string childName)
        {
            if (root.name == childName)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindChildByName(child, childName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
