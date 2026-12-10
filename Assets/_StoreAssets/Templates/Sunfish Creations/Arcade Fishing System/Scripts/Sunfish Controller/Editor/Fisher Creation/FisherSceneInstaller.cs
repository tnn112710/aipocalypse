using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// Places a generated fisher in the open scene. When the scene already has a fisher, the new one takes its place:
    /// same pose, the scene objects it used (prompt UI, tutorial, cameras, rod tip) and the scene objects that used it
    /// (the third person camera target, ...). The old fisher is left as it is, standing beside the new one.
    /// </summary>
    public static class FisherSceneInstaller
    {
        private const string UndoName = "Add Fisher To Scene";
        private const string ReplacedFormat = "'{0}' is still in the scene. Delete it if you no longer need it.";

        // Gap between the two capsules, so the fishers do not start inside each other and get pushed apart.
        private const float SideBySideGap = 0.5f;

        // A capsule's bottom sits half its height below its center.
        private const float HalfHeightFactor = 0.5f;
        private const string UnresolvedFormat = "Some scene references to the old fisher could not be moved:\n{0}";
        private const string SkippedFormat = "Some scene objects the old fisher used were not carried over:\n{0}";
        private const string NoFisherMessage = "The scene had no fisher to take over. Assign its Prompt UI and Tutorial UI (Spawned Rod on Fishing Components) and make the scene's third person camera follow it.";
        private const string NoCameraMessage = "The scene has no Main Camera. Add one with a Cinemachine Brain and a third person Cinemachine Camera that follows the fisher.";

        /// <summary>
        /// Adds the fisher prefab to the active scene. If the scene has a fisher, the new one stands beside it and takes
        /// over its scene links; the old fisher stays active.
        /// </summary>
        /// <param name="fisherPrefab">Generated fisher prefab.</param>
        /// <param name="sourceSceneModel">The scene object the fisher was built from, used for placement and then deleted. Null when built from an asset.</param>
        /// <param name="notes">Receives what was replaced and what is left to set up.</param>
        /// <param name="option">Controller the fisher was built for. Its <see cref="FisherControllerOption.OnInstalledInScene"/> runs inside the install's undo group. Null skips the hook.</param>
        /// <returns>The new scene instance.</returns>
        public static GameObject AddToActiveScene(GameObject fisherPrefab, GameObject sourceSceneModel, List<string> notes, FisherControllerOption option = null)
        {
            Scene scene = GetTargetScene(sourceSceneModel);
            return Install(scene, null, () => (GameObject)PrefabUtility.InstantiatePrefab(fisherPrefab, scene), sourceSceneModel, notes, option);
        }

        /// <summary>
        /// Installs a fisher that was already built in the scene (see <see cref="FisherBuilder.CreateSceneFisher"/>),
        /// with the same placement and scene-link handover as <see cref="AddToActiveScene"/>.
        /// </summary>
        /// <param name="sceneFisher">Fisher GameObject already in the target scene.</param>
        /// <param name="sourceSceneModel">The scene object the fisher was built from, used for placement and then deleted. Null when built from an asset.</param>
        /// <param name="notes">Receives what was replaced and what is left to set up.</param>
        /// <param name="option">Controller the fisher was built for. Its <see cref="FisherControllerOption.OnInstalledInScene"/> runs inside the install's undo group. Null skips the hook.</param>
        /// <returns>The installed fisher.</returns>
        public static GameObject InstallSceneFisher(GameObject sceneFisher, GameObject sourceSceneModel, List<string> notes, FisherControllerOption option = null)
        {
            return Install(sceneFisher.scene, sceneFisher, () => sceneFisher, sourceSceneModel, notes, option);
        }

        /// <summary>Scene a fisher built from the given model should go in.</summary>
        /// <param name="sourceSceneModel">The scene object the fisher is built from, or null when built from an asset.</param>
        /// <returns>The model's scene, or the active scene.</returns>
        public static Scene GetTargetScene(GameObject sourceSceneModel)
        {
            return sourceSceneModel != null ? sourceSceneModel.scene : SceneManager.GetActiveScene();
        }

        // newFisher is set when the fisher already exists in the scene, so it is not mistaken for the fisher it replaces.
        private static GameObject Install(Scene scene, GameObject newFisher, System.Func<GameObject> createFisher, GameObject sourceSceneModel,
            List<string> notes, FisherControllerOption option)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            int undoGroup = Undo.GetCurrentGroup();

            Transform oldFisher = FindSceneFisher(scene, newFisher);
            var incoming = oldFisher != null ? FisherEditorUtility.CollectReferencesInto(scene, oldFisher) : new List<FisherEditorUtility.IncomingReference>();
            var outgoing = oldFisher != null ? FisherEditorUtility.CollectReferencesOutOf(oldFisher) : new List<FisherEditorUtility.OutgoingReference>();

            GameObject fisher = createFisher();
            Undo.RegisterCreatedObjectUndo(fisher, UndoName);

            if (sourceSceneModel != null)
            {
                // Built from a character in the scene: the fisher stands exactly where that character stood.
                PlaceAtSourceModel(fisher.transform, sourceSceneModel.transform);
            }
            else if (oldFisher != null)
            {
                fisher.transform.SetPositionAndRotation(GetPositionBeside(oldFisher, fisher.transform), oldFisher.rotation);
            }
            else
            {
                PlaceAtSceneView(fisher.transform);
            }

            if (oldFisher != null)
            {
                ReplaceOldFisher(oldFisher, fisher.transform, incoming, outgoing, notes);
            }
            else
            {
                notes.Add(NoFisherMessage);
            }

            // The fisher holds its own copy of the model, so the scene original is removed (undoable with the install).
            if (sourceSceneModel != null)
            {
                Undo.DestroyObjectImmediate(sourceSceneModel);
            }

            // Inside the undo group, so whatever the controller does to the scene is undone together with the install.
            option?.OnInstalledInScene(fisher, oldFisher, notes);

            if (Camera.main == null)
            {
                notes.Add(NoCameraMessage);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = fisher;
            return fisher;
        }

        // The active fisher is preferred, so a scene holding a disabled earlier replacement updates the one in use.
        private static Transform FindSceneFisher(Scene scene, GameObject excluded)
        {
            return scene.GetRootGameObjects()
                .Where(root => root != excluded)
                .SelectMany(root => root.GetComponentsInChildren<FishingCharacterBridge>(true))
                .Select(bridge => bridge.transform.root)
                .Distinct()
                .OrderByDescending(root => root.gameObject.activeInHierarchy)
                .FirstOrDefault();
        }

        private static void ReplaceOldFisher(Transform oldFisher, Transform newFisher, List<FisherEditorUtility.IncomingReference> incoming,
            List<FisherEditorUtility.OutgoingReference> outgoing, List<string> notes)
        {
            var skipped = new StringBuilder();
            FisherEditorUtility.ApplyOutgoingReferences(outgoing, newFisher, null, true, skipped);
            var unresolved = new StringBuilder();
            FisherEditorUtility.RemapIncomingReferences(incoming, newFisher, true, unresolved);

            newFisher.SetSiblingIndex(oldFisher.GetSiblingIndex() + 1);
            notes.Add(string.Format(ReplacedFormat, oldFisher.name));

            if (unresolved.Length > 0)
            {
                notes.Add(string.Format(UnresolvedFormat, unresolved));
            }

            if (skipped.Length > 0)
            {
                notes.Add(string.Format(SkippedFormat, skipped));
            }
        }

        // To the old fisher's right, far enough for both capsules to stand apart.
        private static Vector3 GetPositionBeside(Transform oldFisher, Transform newFisher)
        {
            float distance = GetCapsuleRadius(oldFisher) + GetCapsuleRadius(newFisher) + SideBySideGap;
            return oldFisher.position + oldFisher.right * distance;
        }

        private static float GetCapsuleRadius(Transform fisher)
        {
            if (!TryGetBodyCapsule(fisher, out float radius, out _, out _))
            {
                return 0f;
            }

            Vector3 scale = fisher.lossyScale;
            return radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        }

        // The collider that stands for the fisher's body: a CapsuleCollider (Sunfish controller) or, when there is
        // none, a CharacterController (for example Unity's Starter Assets). Null when the fisher has neither (for example
        // Game Creator 2, which adds its controller at runtime). TryGetComponent never returns the Editor's placeholder
        // for a missing component, which a type pattern would still match.
        private static Collider GetBodyCollider(Transform fisher)
        {
            if (fisher.TryGetComponent(out CapsuleCollider capsule))
            {
                return capsule;
            }

            return fisher.TryGetComponent(out CharacterController characterController) ? characterController : null;
        }

        // Local radius, height and center of the fisher's body collider. Both supported colliders are upright capsules.
        private static bool TryGetBodyCapsule(Transform fisher, out float radius, out float height, out Vector3 center)
        {
            switch (GetBodyCollider(fisher))
            {
                case CapsuleCollider capsule:
                    radius = capsule.radius;
                    height = capsule.height;
                    center = capsule.center;
                    return true;
                case CharacterController characterController:
                    radius = characterController.radius;
                    height = characterController.height;
                    center = characterController.center;
                    return true;
                default:
                    radius = 0f;
                    height = 0f;
                    center = Vector3.zero;
                    return false;
            }
        }

        // The character inside the fisher is lined up with the scene character it was built from, so it keeps the same
        // world position and facing. Only the yaw is kept, so the fisher stays upright.
        private static void PlaceAtSourceModel(Transform fisher, Transform source)
        {
            Transform characterModel = FindCharacterModel(fisher);
            float characterYaw = characterModel != null ? characterModel.localEulerAngles.y : 0f;
            fisher.rotation = Quaternion.Euler(0f, source.eulerAngles.y - characterYaw, 0f);
            Vector3 rootToCharacter = characterModel != null ? characterModel.position - fisher.position : Vector3.zero;
            fisher.position = source.position - rootToCharacter;
        }

        // The direct child of the fisher root that holds its humanoid Animator.
        private static Transform FindCharacterModel(Transform fisher)
        {
            Animator animator = FisherModelValidator.FindHumanoidAnimator(fisher.gameObject);
            if (animator == null || animator.transform == fisher)
            {
                return null;
            }

            Transform current = animator.transform;
            while (current.parent != null && current.parent != fisher)
            {
                current = current.parent;
            }

            return current;
        }

        // The fisher root sits above its feet, so it is raised to stand on the view center.
        private static void PlaceAtSceneView(Transform fisher)
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            if (sceneView != null)
            {
                fisher.position = sceneView.pivot + Vector3.up * GetRootHeightAboveFeet(fisher);
            }
        }

        private static float GetRootHeightAboveFeet(Transform fisher)
        {
            if (!TryGetBodyCapsule(fisher, out _, out float height, out Vector3 center))
            {
                return 0f;
            }

            float bottom = center.y - height * HalfHeightFactor;
            return -bottom * fisher.lossyScale.y;
        }
    }
}
