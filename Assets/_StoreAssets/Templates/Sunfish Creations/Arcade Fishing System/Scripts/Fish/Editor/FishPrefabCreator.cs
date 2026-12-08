using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Turns a fish model rigged to the shared fish skeleton into a ready-to-use fish: a prefab that swims, bites and
    /// can be caught, plus a Fish Data that points to it. Run it from the Project window or the Hierarchy: right-click the
    /// model > Sunfish Creations > Create Fish Prefab.
    /// </summary>
    public static class FishPrefabCreator
    {
        /// <summary>Folder the new fish prefabs and Fish Data are saved in, outside the package so updates never overwrite them.</summary>
        public const string SaveFolder = "Assets/Arcade Fishing Fish";

        /// <summary>Bones every fish model needs. The animations, the catch flop and the fins drive them by name.</summary>
        public static readonly string[] RequiredBoneNames =
        {
            "Root", "Head", "Spine_0", "Spine_1", "Spine_2", "Spine_3", "Tail",
            "Fin_Pectoral_L", "Fin_Pectoral_R", "Fin_Ventral"
        };

        /// <summary>Mouth bones. Optional: without them the fish keeps its mouth closed.</summary>
        public static readonly string[] OptionalBoneNames = { "Jaw", "UpperLip" };

        private const string AssetsMenuPath = "Assets/Sunfish Creations/Create Fish Prefab";
        private const string GameObjectMenuPath = "GameObject/Sunfish Creations/Create Fish Prefab";
        // Right under Create Player in the Hierarchy menu.
        private const int GameObjectMenuPriority = -99;
        private const string LogPrefix = "[Create Fish Prefab]";
        private const string ArmatureRootPath = "Armature/Root";
        private const string HeadBoneName = "Head";
        private const string TailBoneName = "Tail";
        private const string ModelNamePrefix = "Fish_";
        private const string PrefabExtension = ".prefab";
        private const string DataExtension = ".asset";
        private const string DataNameSuffix = " Data";

        // Package assets, found by GUID so they are found wherever the package folder is moved.
        private const string FishControllerGuid = "10111899d505741488d8bce34efd7c6b";
        private const string ShadowMaterialGuid = "34dcc3b18c0e5414bbf3f6ed65721ec8";

        // Serialized field names of the components set up here.
        private const string FishDataProperty = "fishData";
        private const string ModelRootProperty = "modelRoot";
        private const string MouthDistanceProperty = "mouthDistance";
        private const string ShadowMaterialProperty = "shadowMaterial";
        private const string RevealedMaterialProperty = "revealedMaterial";
        private const string WanderAnimatorProperty = "animator";

        private const string DialogTitle = "Create Fish Prefab";
        private const string Ok = "OK";
        private const string Cancel = "Cancel";
        private const string ReplaceTitle = "Replace Fish?";
        private const string ReplaceFormat = "'{0}' already exists. Rebuild it from the model? Its Fish Data and the scenes using it keep their references.";
        private const string ReplaceConfirm = "Rebuild";
        private const string NoMeshMessage = "The model has no Skinned Mesh Renderer. Export the fish mesh skinned to its armature.";
        private const string MissingBonesFormat = "The model is missing these bones of the fish skeleton:\n\n{0}\n\nRig it to the shared fish skeleton with the exact bone names, then try again.";
        private const string NoArmatureMessage = "The bones must sit under an object named 'Armature' at the top of the model (Armature > Root > ...). Keep the armature object's name when you export.";
        private const string MissingPackageAssetMessage = "A fish asset of the package is missing (Fish.controller or the Fish Shadow material). Reimport Arcade Fishing System.";
        private const string CreatedFormat = "{0} Created '{1}' and '{2}'. Drag the Fish Data into a Fish Spawner's Fish Types to add the fish to your water.";
        private const string RebuiltFormat = "{0} Rebuilt '{1}'.";

        // How far in front of the pivot the mouth sits, measured on the mesh: the fish stops this far from the bobber.
        private const float MinMouthDistance = 0.05f;
        private const float Half = 0.5f;
        private const float RadiusToDiameter = 2f;

        /// <summary>Creates a fish prefab and its Fish Data from each fish model selected in the Project window.</summary>
        [MenuItem(AssetsMenuPath)]
        public static void CreateFromSelection()
        {
            foreach (GameObject model in GetSelectedModels())
            {
                Create(model);
            }
        }

        [MenuItem(AssetsMenuPath, true)]
        private static bool CanCreateFromSelection()
        {
            return GetSelectedModels().Any();
        }

        // From the Hierarchy: uses the model asset the selected scene object was dragged in from.
        [MenuItem(GameObjectMenuPath, false, GameObjectMenuPriority)]
        private static void CreateFromHierarchy(MenuCommand command)
        {
            GameObject model = GetSourceModel(command.context as GameObject ?? Selection.activeGameObject);
            if (model != null)
            {
                Create(model);
            }
        }

        [MenuItem(GameObjectMenuPath, true)]
        private static bool CanCreateFromHierarchy()
        {
            return GetSourceModel(Selection.activeGameObject) != null;
        }

        /// <summary>Creates (or rebuilds) the fish prefab of a model and, the first time, its Fish Data.</summary>
        /// <param name="model">Model asset rigged to the shared fish skeleton.</param>
        /// <returns>The prefab, or null if the model is not a valid fish.</returns>
        public static GameObject Create(GameObject model)
        {
            string modelPath = AssetDatabase.GetAssetPath(model);
            PrepareImporter(modelPath);
            model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

            if (!Validate(model, out string error))
            {
                EditorUtility.DisplayDialog(DialogTitle, error, Ok);
                return null;
            }

            var controller = LoadByGuid<AnimatorController>(FishControllerGuid);
            var shadowMaterial = LoadByGuid<Material>(ShadowMaterialGuid);
            if (controller == null || shadowMaterial == null)
            {
                EditorUtility.DisplayDialog(DialogTitle, MissingPackageAssetMessage, Ok);
                return null;
            }

            string fishName = GetFishName(model);
            EnsureFolder(SaveFolder);
            string prefabPath = $"{SaveFolder}/{fishName}{PrefabExtension}";
            bool prefabExists = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            if (prefabExists && !EditorUtility.DisplayDialog(ReplaceTitle, string.Format(ReplaceFormat, prefabPath), ReplaceConfirm, Cancel))
            {
                return null;
            }

            GameObject root = BuildFish(model, fishName, controller, shadowMaterial);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            FishData data = FindOrCreateData(prefab, fishName);
            LinkData(prefab, data);

            Selection.activeObject = data;
            EditorGUIUtility.PingObject(data);
            Debug.Log(prefabExists
                ? string.Format(RebuiltFormat, LogPrefix, prefabPath)
                : string.Format(CreatedFormat, LogPrefix, prefabPath, AssetDatabase.GetAssetPath(data)), prefab);
            return prefab;
        }

        /// <summary>Checks that a model can become a fish: skinned mesh, armature object and every required bone (the mouth bones are optional).</summary>
        /// <param name="model">Model asset to check.</param>
        /// <param name="error">What is wrong, or null.</param>
        /// <returns>True if the model can become a fish.</returns>
        public static bool Validate(GameObject model, out string error)
        {
            if (model.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
            {
                error = NoMeshMessage;
                return false;
            }

            var boneNames = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(bone => bone.name));
            string[] missing = RequiredBoneNames.Where(boneName => !boneNames.Contains(boneName)).ToArray();
            if (missing.Length > 0)
            {
                error = string.Format(MissingBonesFormat, string.Join(", ", missing));
                return false;
            }

            if (model.transform.Find(ArmatureRootPath) == null)
            {
                error = NoArmatureMessage;
                return false;
            }

            error = null;
            return true;
        }

        private static GameObject GetSourceModel(GameObject sceneObject)
        {
            if (sceneObject == null || EditorUtility.IsPersistent(sceneObject))
            {
                return null;
            }

            GameObject instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(sceneObject);
            GameObject source = instanceRoot != null ? PrefabUtility.GetCorrespondingObjectFromOriginalSource(instanceRoot) : null;
            return source != null && IsModelAsset(source) ? source : null;
        }

        private static bool IsModelAsset(Object asset)
        {
            return AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(asset)) is ModelImporter;
        }

        private static IEnumerable<GameObject> GetSelectedModels()
        {
            return Selection.objects.OfType<GameObject>()
                .Where(IsModelAsset);
        }

        // The fish clips are Generic and bind bones by path, so the model must import as Generic without an avatar.
        private static void PrepareImporter(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer.animationType == ModelImporterAnimationType.Generic
                && importer.avatarSetup == ModelImporterAvatarSetup.NoAvatar)
            {
                return;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.SaveAndReimport();
        }

        private static GameObject BuildFish(GameObject model, string fishName, AnimatorController controller, Material shadowMaterial)
        {
            var root = new GameObject(fishName);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            Transform modelTransform = modelInstance.transform;
            modelTransform.SetParent(root.transform, false);
            modelTransform.localPosition = Vector3.zero;
            modelTransform.localRotation = Quaternion.identity;
            FaceForward(modelTransform);

            Animator animator = modelInstance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = modelInstance.AddComponent<Animator>();
            }

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            Bounds bounds = GetLocalBounds(root.transform);
            AddCollider(root, bounds);

            var swimmingFish = root.AddComponent<SwimmingFish>();
            var wanderAI = root.GetComponent<FishWanderAI>();
            Renderer modelRenderer = modelInstance.GetComponentInChildren<SkinnedMeshRenderer>(true);

            var fishSettings = new SerializedObject(swimmingFish);
            fishSettings.FindProperty(ModelRootProperty).objectReferenceValue = modelTransform;
            fishSettings.FindProperty(MouthDistanceProperty).floatValue = Mathf.Max(bounds.max.z, MinMouthDistance);
            fishSettings.FindProperty(ShadowMaterialProperty).objectReferenceValue = shadowMaterial;
            fishSettings.FindProperty(RevealedMaterialProperty).objectReferenceValue = modelRenderer.sharedMaterial;
            fishSettings.ApplyModifiedPropertiesWithoutUndo();

            var wanderSettings = new SerializedObject(wanderAI);
            wanderSettings.FindProperty(WanderAnimatorProperty).objectReferenceValue = animator;
            wanderSettings.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // Turns the model around its vertical axis so the head points forward (+Z), the way fish swim.
        private static void FaceForward(Transform modelTransform)
        {
            Transform[] bones = modelTransform.GetComponentsInChildren<Transform>(true);
            Transform head = bones.First(bone => bone.name == HeadBoneName);
            Transform tail = bones.First(bone => bone.name == TailBoneName);
            Vector3 tailToHead = Vector3.ProjectOnPlane(head.position - tail.position, Vector3.up);
            if (tailToHead.sqrMagnitude > 0f)
            {
                modelTransform.rotation = Quaternion.FromToRotation(tailToHead, Vector3.forward) * modelTransform.rotation;
            }
        }

        // Bounds of every renderer, in the space of the fish root.
        private static Bounds GetLocalBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            var bounds = new Bounds(renderers[0].bounds.center, Vector3.zero);
            foreach (Renderer fishRenderer in renderers)
            {
                bounds.Encapsulate(fishRenderer.bounds);
            }

            return new Bounds(root.InverseTransformPoint(bounds.center), bounds.size);
        }

        // A capsule along the body, as wide as the thinner side of the fish.
        private static void AddCollider(GameObject root, Bounds bounds)
        {
            var capsule = root.AddComponent<CapsuleCollider>();
            float radius = Mathf.Min(bounds.size.x, bounds.size.y) * Half;
            capsule.direction = (int)CapsuleAxis.Z;
            capsule.center = bounds.center;
            capsule.radius = radius;
            capsule.height = Mathf.Max(bounds.size.z, radius * RadiusToDiameter);
        }

        private static FishData FindOrCreateData(GameObject prefab, string fishName)
        {
            FishData existing = AssetDatabase.FindAssets($"t:{nameof(FishData)}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<FishData>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(data => data != null && data.fishPrefab == prefab);
            if (existing != null)
            {
                return existing;
            }

            var created = ScriptableObject.CreateInstance<FishData>();
            created.fishName = fishName;
            created.fishPrefab = prefab;
            string dataPath = AssetDatabase.GenerateUniqueAssetPath($"{SaveFolder}/{fishName}{DataNameSuffix}{DataExtension}");
            AssetDatabase.CreateAsset(created, dataPath);
            return created;
        }

        private static void LinkData(GameObject prefab, FishData data)
        {
            var fishSettings = new SerializedObject(prefab.GetComponent<SwimmingFish>());
            fishSettings.FindProperty(FishDataProperty).objectReferenceValue = data;
            fishSettings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SavePrefabAsset(prefab);
            AssetDatabase.SaveAssets();
        }

        private static string GetFishName(GameObject model)
        {
            string modelName = model.name;
            return modelName.StartsWith(ModelNamePrefix) && modelName.Length > ModelNamePrefix.Length
                ? modelName.Substring(ModelNamePrefix.Length)
                : modelName;
        }

        private static T LoadByGuid<T>(string guid) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }

        // Axis values of CapsuleCollider.direction.
        private enum CapsuleAxis
        {
            X = 0,
            Y = 1,
            Z = 2
        }
    }
}
