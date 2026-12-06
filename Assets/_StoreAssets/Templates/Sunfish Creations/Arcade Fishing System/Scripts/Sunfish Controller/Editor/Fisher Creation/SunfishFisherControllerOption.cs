using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// The built-in option: the Sunfish character controller moves the fisher. Builds a variant of Player Fisher, replaces
    /// its default character with the model and fits the capsule and the body helpers to the model's size.
    /// </summary>
    internal sealed class SunfishFisherControllerOption : FisherControllerOption
    {
        /// <summary>GUID of the Player Fisher prefab every Sunfish fisher is a variant of.</summary>
        internal const string TemplatePrefabGuid = "ab899441fc62ac54e96fa85371b43e21";

        /// <summary>GUID of the default fishing rod given to Sunfish fishers.</summary>
        internal const string DefaultRodPrefabGuid = "9ce6a0092dcd59c4cbadb0a8a8761c7a";

        /// <summary>GUID of the Animator Controller Sunfish fishers play.</summary>
        internal const string FisherAnimatorControllerGuid = "c2361b095f15a1248ac53fad62f1653e";

        private const string OptionDisplayName = "Sunfish Creations";
        private const string OptionDescription = "The Sunfish character controller moves the fisher, with its own camera and mobile controls. Builds a variant of Player Fisher.";
        private const int OptionSortOrder = 0;

        private const string CharacterModelName = "Character Model";
        private const string FishingComponentsName = "Fishing Components";
        private const string WaterRippleEmitterName = "Water Ripple Emitter";
        private const string InteractionAreaName = "Interaction Area";

        // Root motion drives the locomotion clips; culling keeps off-screen fishers cheap without freezing them.
        private const bool FisherAppliesRootMotion = true;
        private const AnimatorCullingMode FisherCullingMode = AnimatorCullingMode.CullUpdateTransforms;
        private const AnimatorUpdateMode FisherUpdateMode = AnimatorUpdateMode.Normal;

        private const string TemplateWithoutCapsuleMessage = "The Player Fisher template has no Capsule Collider. Reimport Arcade Fishing System.";
        private const string MissingControllerMessage = "The fisher Animator Controller is missing, so the character has none. Reimport Arcade Fishing System.";

        /// <inheritdoc />
        public override string DisplayName => OptionDisplayName;

        /// <inheritdoc />
        public override string Description => OptionDescription;

        /// <inheritdoc />
        public override int SortOrder => OptionSortOrder;

        /// <inheritdoc />
        public override string MissingTemplateMessage => FisherBuilder.MissingTemplateMessage;

        /// <inheritdoc />
        public override bool SupportsMuscleOptimization => true;

        /// <inheritdoc />
        public override bool NeedsHeadMeshReadWrite => true;

        /// <inheritdoc />
        public override GameObject LoadTemplate()
        {
            return LoadAssetByGuid<GameObject>(TemplatePrefabGuid);
        }

        /// <inheritdoc />
        public override FishingRod LoadDefaultRod()
        {
            GameObject rod = LoadAssetByGuid<GameObject>(DefaultRodPrefabGuid);
            return rod != null ? rod.GetComponent<FishingRod>() : null;
        }

        /// <inheritdoc />
        public override string CheckTemplate(GameObject template)
        {
            return template.GetComponent<CapsuleCollider>() == null ? TemplateWithoutCapsuleMessage : null;
        }

        /// <summary>
        /// Replaces the template's default character with the model. The template capsule was fitted to the reference
        /// body, so its bottom is the feet level and its height is the body height the fishing helpers were placed for.
        /// </summary>
        /// <param name="root">Root of the Player Fisher instance to build into.</param>
        /// <param name="model">Humanoid model asset or scene object.</param>
        /// <param name="rod">Rod the fisher spawns when fishing starts. Null keeps the template's rod.</param>
        /// <param name="result">Receives the height ratio and warnings.</param>
        public override void BuildCharacter(GameObject root, GameObject model, FishingRod rod, FisherBuildResult result)
        {
            CapsuleCollider capsule = root.GetComponent<CapsuleCollider>();
            float referenceSoleHeight = GetCapsuleBottomHeight(root.transform, capsule);
            float referenceHeight = capsule.height * Mathf.Abs(root.transform.lossyScale.y);

            // Found before the new model is added, so only the body inherited from the template is replaced.
            List<Animator> templateCharacters = FindTemplateCharacters(root);
            GameObject newModel = AddModel(root.transform, model);
            Animator animator = FisherModelValidator.FindHumanoidAnimator(newModel);
            SetUpAnimator(animator, result.Warnings);

            FisherBodyMeasurement body = FisherBodyMeasurement.Measure(animator, result.Warnings);
            newModel.transform.position += Vector3.up * (referenceSoleHeight - body.SoleHeight);
            body = FisherBodyMeasurement.Measure(animator, null);
            float heightRatio = referenceHeight > Mathf.Epsilon ? body.Height / referenceHeight : 1f;
            result.HeightRatio = heightRatio;

            result.WasRescaled = Mathf.Abs(heightRatio - 1f) > FisherCharacterSetup.SameSizeTolerance;
            if (result.WasRescaled)
            {
                FitBodyToHeight(root.transform, referenceSoleHeight, heightRatio);
            }

            FitCapsuleToBody(root.transform, body, heightRatio);
            FisherCharacterSetup.CreateHandAttachments(root, newModel, animator);
            FisherCharacterSetup.WireAnimatorReferences(root, newModel.transform, animator, templateCharacters);
            RemoveTemplateCharacters(templateCharacters);
            FisherCharacterSetup.AssignRod(root, rod, result.Warnings);
        }

        // The template inherits the default character from the base Player prefab. Its hand sockets and fish holder
        // sit on its bones, so they go with it and are recreated on the new model.
        private static List<Animator> FindTemplateCharacters(GameObject root)
        {
            return root.GetComponentsInChildren<Animator>(true)
                .Where(animator => animator.avatar != null && animator.avatar.isHuman)
                .ToList();
        }

        // Deleting inherited objects is stored as a removal on the variant, so the base Player prefab is untouched.
        private static void RemoveTemplateCharacters(List<Animator> templateCharacters)
        {
            foreach (Animator character in templateCharacters)
            {
                if (character != null)
                {
                    Object.DestroyImmediate(character.gameObject);
                }
            }
        }

        private static float GetCapsuleBottomHeight(Transform root, CapsuleCollider capsule)
        {
            Vector3 localBottom = capsule.center + Vector3.down * (capsule.height * 0.5f);
            return root.TransformPoint(localBottom).y;
        }

        // Model assets stay linked as nested prefabs, so reimporting the model updates the fisher. Scene objects are
        // copied as they are, with any changes made to them in the scene.
        private static GameObject AddModel(Transform root, GameObject model)
        {
            GameObject newModel = EditorUtility.IsPersistent(model)
                ? (GameObject)PrefabUtility.InstantiatePrefab(model, root)
                : Object.Instantiate(model, root, false);
            newModel.SetActive(true);
            newModel.name = CharacterModelName;
            newModel.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return newModel;
        }

        private static void SetUpAnimator(Animator animator, List<string> warnings)
        {
            var controller = LoadAssetByGuid<RuntimeAnimatorController>(FisherAnimatorControllerGuid);
            if (controller == null)
            {
                warnings.Add(MissingControllerMessage);
            }
            else
            {
                animator.runtimeAnimatorController = controller;
            }

            animator.applyRootMotion = FisherAppliesRootMotion;
            animator.cullingMode = FisherCullingMode;
            animator.updateMode = FisherUpdateMode;
            animator.enabled = true;
        }

        // The body-placed helpers are scaled around the feet, so they keep their place relative to the body.
        private static void FitBodyToHeight(Transform root, float soleHeight, float heightRatio)
        {
            FisherCharacterSetup.ScaleAroundFeet(root, FishingComponentsName, soleHeight, heightRatio, false);
            FisherCharacterSetup.ScaleAroundFeet(root, WaterRippleEmitterName, soleHeight, heightRatio, false);
            FisherCharacterSetup.ScaleAroundFeet(root, InteractionAreaName, soleHeight, heightRatio, true);
        }

        // The capsule runs from the soles to the top of the head. Its radius follows the template's, scaled with the
        // body, but never grows past what the height allows. The bottom stays at the soles because the motor treats it
        // as the feet level.
        private static void FitCapsuleToBody(Transform root, FisherBodyMeasurement body, float heightRatio)
        {
            CapsuleCollider capsule = root.GetComponent<CapsuleCollider>();
            if (capsule == null || body.Height <= Mathf.Epsilon)
            {
                return;
            }

            float scaleY = Mathf.Max(Mathf.Abs(root.lossyScale.y), Mathf.Epsilon);
            float localBottom = root.InverseTransformPoint(new Vector3(root.position.x, body.SoleHeight, root.position.z)).y;
            float localHeight = body.Height / scaleY;
            Vector3 center = capsule.center;

            capsule.height = localHeight;
            capsule.radius = Mathf.Min(capsule.radius * heightRatio, localHeight * FisherCharacterSetup.MaxCapsuleRadiusToHeightRatio);
            capsule.center = new Vector3(center.x * heightRatio, localBottom + localHeight * 0.5f, center.z * heightRatio);
        }
    }
}
