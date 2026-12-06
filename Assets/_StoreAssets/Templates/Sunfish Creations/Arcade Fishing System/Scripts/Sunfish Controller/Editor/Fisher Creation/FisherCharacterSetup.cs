using System.Collections.Generic;
using System.Linq;
using SunfishCreations.Controller;
using SunfishCreations.Controller.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Build steps shared by every character controller the Create Player wizard can build a fisher for: fitting body
    /// helpers to the character's size, creating the hand sockets and the fish holder, linking Animator fields, assigning
    /// the starting rod and preparing the model's head meshes. Use them from a custom controller option to build a
    /// fisher the same way the built-in options do.
    /// </summary>
    public static class FisherCharacterSetup
    {
        /// <summary>
        /// Height ratios closer to 1 than this count as the template's size, so a model of the same size gets no
        /// pointless size overrides.
        /// </summary>
        public const float SameSizeTolerance = 0.01f;

        /// <summary>
        /// Largest body capsule radius for a given capsule height. Keeps the capsule upright: its diameter is never more
        /// than a third of the character's height.
        /// </summary>
        public const float MaxCapsuleRadiusToHeightRatio = 1f / 6f;

        private const string RodPrefabProperty = "rodPrefab";
        private const string StartingItemProperty = "startingItem";
        private const string ItemHolderProperty = "itemHolder";
        private const string LeftItemHolderProperty = "itemHolderLeft";
        // SerializedProperty.type of an Animator reference field.
        private const string AnimatorPropertyType = "PPtr<$Animator>";

        private const string RodWithoutItemFormat = "Rod '{0}' has no Item component, so the fisher's starting item was left unchanged.";
        private const string ReadWriteEnabledFormat = "Read/Write was enabled on '{0}' so the head can be hidden in first person.";

        /// <summary>
        /// Enables Read/Write on the model's head meshes, which the first-person head hider reads at runtime. Call it on
        /// the source model before anything is built, so the reimport cannot invalidate the fisher being edited.
        /// </summary>
        /// <param name="model">Humanoid model asset or scene object.</param>
        /// <param name="warnings">Receives one note per model file that was reimported.</param>
        public static void EnableHeadMeshReadWrite(GameObject model, List<string> warnings)
        {
            foreach (string modelPath in HeadMeshImportUtility.EnableReadWrite(FisherModelValidator.FindHumanoidAnimator(model)))
            {
                warnings.Add(string.Format(ReadWriteEnabledFormat, modelPath));
            }
        }

        /// <summary>
        /// Moves a body-placed helper so it keeps its place relative to a body scaled around the feet.
        /// Does nothing if no object with that name exists under <paramref name="root"/>.
        /// </summary>
        /// <param name="root">Fisher root the helper is searched under.</param>
        /// <param name="objectName">Name of the helper GameObject, searched at any depth.</param>
        /// <param name="soleHeight">World height of the feet the helper is scaled around.</param>
        /// <param name="heightRatio">New body height divided by the reference body height.</param>
        /// <param name="scaleSize">Whether the helper's local scale is multiplied by the ratio as well.</param>
        public static void ScaleAroundFeet(Transform root, string objectName, float soleHeight, float heightRatio, bool scaleSize)
        {
            Transform target = FisherEditorUtility.FindDeepChild(root, objectName);
            if (target == null)
            {
                return;
            }

            Vector3 feet = new Vector3(root.position.x, soleHeight, root.position.z);
            target.position = feet + (target.position - feet) * heightRatio;
            if (scaleSize)
            {
                target.localScale *= heightRatio;
            }
        }

        /// <summary>
        /// Creates the right and left hand sockets and the fish holder on the new model's hands, and points the fisher's
        /// Item Manager holders at the sockets. Sockets and a fish holder the model already has (for example a character
        /// prefab set up earlier) are kept.
        /// </summary>
        /// <param name="root">Fisher root that holds the Item Manager.</param>
        /// <param name="newModel">The character model added to the fisher.</param>
        /// <param name="animator">Humanoid Animator whose hand bones receive the sockets.</param>
        public static void CreateHandAttachments(GameObject root, GameObject newModel, Animator animator)
        {
            HandSocket rightSocket = FindOrCreateSocket(newModel, animator, EquipHand.Right);
            HandSocket leftSocket = FindOrCreateSocket(newModel, animator, EquipHand.Left);

            ItemManager itemManager = root.GetComponentInChildren<ItemManager>(true);
            if (itemManager != null)
            {
                var itemManagerData = new SerializedObject(itemManager);
                if (rightSocket != null)
                {
                    itemManagerData.FindProperty(ItemHolderProperty).objectReferenceValue = rightSocket.transform;
                }

                if (leftSocket != null)
                {
                    itemManagerData.FindProperty(LeftItemHolderProperty).objectReferenceValue = leftSocket.transform;
                }

                itemManagerData.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (newModel.GetComponentInChildren<FishHolder>(true) == null && leftHand != null)
            {
                FishHolder.CreateOnHand(leftHand, animator);
            }
        }

        private static HandSocket FindOrCreateSocket(GameObject newModel, Animator animator, EquipHand hand)
        {
            HandSocket existing = newModel.GetComponentsInChildren<HandSocket>(true).FirstOrDefault(socket => socket.Hand == hand);
            return existing != null ? existing : HandSocket.CreateOnHumanoid(animator, hand);
        }

        /// <summary>
        /// Points every Animator field under the fisher that is empty or references a replaced character at the new
        /// Animator. Components on the new model and on the replaced characters are skipped.
        /// </summary>
        /// <param name="root">Fisher root whose components are scanned.</param>
        /// <param name="newModel">The character model added to the fisher.</param>
        /// <param name="animator">The Animator the fields are pointed at.</param>
        /// <param name="replacedAnimators">Animators of the characters being replaced.</param>
        public static void WireAnimatorReferences(GameObject root, Transform newModel, Animator animator, List<Animator> replacedAnimators)
        {
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform || component.transform.IsChildOf(newModel)
                    || replacedAnimators.Any(replaced => component.transform.IsChildOf(replaced.transform)))
                {
                    continue;
                }

                var serializedObject = new SerializedObject(component);
                SerializedProperty property = serializedObject.GetIterator();
                bool changed = false;
                while (property.Next(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference
                        && property.type == AnimatorPropertyType
                        && (property.objectReferenceValue == null
                            || replacedAnimators.Contains(property.objectReferenceValue as Animator)))
                    {
                        property.objectReferenceValue = animator;
                        changed = true;
                    }
                }

                if (changed)
                {
                    serializedObject.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>
        /// Gives the fisher its starting rod. Spawned Rod mode spawns the rod when fishing starts; Equipped Rod mode needs
        /// it in hand, so the rod's Item becomes the Item Manager's starting item. The start mode is read now, so the note
        /// tells the user what to change if they switch later.
        /// </summary>
        /// <param name="root">Fisher root that holds the Spawned Rod Fishing Controller and the Item Manager.</param>
        /// <param name="rod">Rod to assign. Null keeps the template's rod.</param>
        /// <param name="warnings">Receives notes about the starting item.</param>
        public static void AssignRod(GameObject root, FishingRod rod, List<string> warnings)
        {
            SpawnedRodFishingController controller = root.GetComponentInChildren<SpawnedRodFishingController>(true);
            if (controller != null && rod != null && controller.RodPrefab != rod)
            {
                var controllerData = new SerializedObject(controller);
                controllerData.FindProperty(RodPrefabProperty).objectReferenceValue = rod;
                controllerData.ApplyModifiedPropertiesWithoutUndo();
            }

            FishingRod rodInHand = rod != null ? rod : controller != null ? controller.RodPrefab : null;
            ItemManager itemManager = root.GetComponentInChildren<ItemManager>(true);
            if (ArcadeFishingGlobalSettings.CurrentStartMode != FishingStartMode.EquippedRod || itemManager == null || rodInHand == null)
            {
                return;
            }

            Item rodItem = rodInHand.GetComponent<Item>();
            if (rodItem == null)
            {
                // Keep the template's starting item rather than silently clearing it.
                warnings.Add(string.Format(RodWithoutItemFormat, rodInHand.name));
                return;
            }

            var itemManagerData = new SerializedObject(itemManager);
            itemManagerData.FindProperty(StartingItemProperty).objectReferenceValue = rodItem;
            itemManagerData.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    /// <summary>Lowest and highest point of a character's visible body, in world space.</summary>
    public readonly struct FisherBodyMeasurement
    {
        private const string MeshlessModelMessage = "The model has no visible mesh, so its height was measured from its bones.";

        /// <summary>World height of the lowest point of the body (the soles).</summary>
        public readonly float SoleHeight;

        /// <summary>Distance from the soles to the top of the body, in world units.</summary>
        public readonly float Height;

        private FisherBodyMeasurement(float soleHeight, float topHeight)
        {
            SoleHeight = soleHeight;
            Height = Mathf.Max(0f, topHeight - soleHeight);
        }

        /// <summary>Measures the meshes in their current pose, or the bones when there is no mesh.</summary>
        /// <param name="animator">Humanoid Animator of the character to measure.</param>
        /// <param name="warnings">Receives a note when the bones had to be used. May be null.</param>
        /// <returns>The measured sole height and body height.</returns>
        public static FisherBodyMeasurement Measure(Animator animator, List<string> warnings)
        {
            return Measure(animator, new[] { animator.transform }, warnings);
        }

        /// <summary>
        /// Measures only the meshes under the given body parts, in their current pose, or the Animator's bones when
        /// they hold no mesh. Use it when the Animator's GameObject also holds objects that are not part of the body,
        /// such as helpers or props on a fisher root.
        /// </summary>
        /// <param name="animator">Humanoid Animator of the character, used for the bone fallback.</param>
        /// <param name="bodyParts">Objects whose renderers, at any depth, make up the visible body.</param>
        /// <param name="warnings">Receives a note when the bones had to be used. May be null.</param>
        /// <returns>The measured sole height and body height.</returns>
        public static FisherBodyMeasurement Measure(Animator animator, IReadOnlyList<Transform> bodyParts, List<string> warnings)
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            var bakedMesh = new Mesh();
            try
            {
                foreach (Transform part in bodyParts)
                {
                    if (part == null)
                    {
                        continue;
                    }

                    foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
                    {
                        Vector3[] vertices = GetWorldVertices(renderer, bakedMesh);
                        foreach (Vector3 vertex in vertices)
                        {
                            min = Mathf.Min(min, vertex.y);
                            max = Mathf.Max(max, vertex.y);
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(bakedMesh);
            }

            if (min <= max)
            {
                return new FisherBodyMeasurement(min, max);
            }

            warnings?.Add(MeshlessModelMessage);
            Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            return new FisherBodyMeasurement(Mathf.Min(leftFoot.position.y, rightFoot.position.y), head.position.y);
        }

        private static Vector3[] GetWorldVertices(Renderer renderer, Mesh bakedMesh)
        {
            Matrix4x4 toWorld;
            Mesh mesh;
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
            {
                // Baked without dividing out the renderer's scale, so the vertices already carry the skinned size
                // and only the renderer's position and rotation are left to apply.
                skinned.BakeMesh(bakedMesh, false);
                mesh = bakedMesh;
                toWorld = Matrix4x4.TRS(skinned.transform.position, skinned.transform.rotation, Vector3.one);
            }
            else if (renderer is MeshRenderer && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
            {
                mesh = filter.sharedMesh;
                toWorld = renderer.transform.localToWorldMatrix;
            }
            else
            {
                return System.Array.Empty<Vector3>();
            }

            if (!mesh.isReadable && mesh != bakedMesh)
            {
                Bounds bounds = renderer.bounds;
                return new[] { bounds.min, bounds.max };
            }

            Vector3[] vertices = mesh.vertices;
            for (int index = 0; index < vertices.Length; index++)
            {
                vertices[index] = toWorld.MultiplyPoint3x4(vertices[index]);
            }

            return vertices;
        }
    }
}
