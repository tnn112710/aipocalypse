using SunfishCreations.Common.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Shows a caught fish hanging from a character's hand in Edit Mode, optionally with the hand posed by an animation
    /// clip. Move or scale the preview fish and Save Hang Point to change where this fish is grabbed, or move the
    /// character's Fish Holder to change where the hand holds every fish.
    /// </summary>
    public class FishHoldPreviewWindow : EditorWindow
    {
        private const string WindowTitle = "Fish Hold Preview";
        private const string PreviewNamePrefix = "[Fish Hold Preview] ";
        private const string HoldingFishClipName = "Holding_Fish_Idle_Loop";
        private const string CreateHolderUndoName = "Create Fish Holder";
        private const string RefitHolderUndoName = "Fit Fish Holder";
        private const string SaveHangPointUndoName = "Save Fish Hold";
        private const string SaveForCharacterUndoName = "Save Fish Holder For Character";
        private const string SavedForCharacterMessage = "Saved on this character's Fish Holder.";
        private const string SavedAsOverrideMessage = "Saved as a prefab override on this scene instance. Apply the Fish Holder override to the prefab to use it everywhere.";
        private const string UsageMessage =
            "1. Pick the fish data and a character in the scene (or prefab mode).\n" +
            "2. Start Preview: a copy of the fish appears in the hand, as it is held in game.\n" +
            "3. Move, rotate and scale the fish until it looks right, then pick what to save:\n" +
            "    • For This Fish: changes this fish on every character. Tune each fish on one main character.\n" +
            "    • For This Character: moves this character's Fish Holder instead, so every fish follows. Use it when a\n" +
            "      fish tuned on the main character sits wrong on another one.";
        private const string MissingHolderMessage = "The character has no Fish Holder yet. One is created at runtime, but create it here to adjust it.";
        private const string PrefabInstanceHolderMessage = "The Fish Holder is part of a prefab instance. Apply the overrides to the prefab to use it everywhere.";
        private const string MissingHandMessage = "No left hand found: the character needs a humanoid Animator or a Fishing Character Bridge.";
        private const string MissingPrefabMessage = "The fish data has no Fish Prefab.";
        private const string FreeHangingMessage = "Hold Stiffness is 0: this fish hangs and swings freely from its Hang Point, so only the grab point and scale are saved, not the rotation. Raise Hold Stiffness on the Fish Data to keep the rotation.";
        private const string FreeHangingSavedMessage = "Saved. Hold Stiffness is 0, so the fish hangs at rest.";
        private const string MissingClipFormat = "{0}: no matching clip found on {1}.";
        private const float WindowMinWidth = 320f;
        private const float WindowMinHeight = 380f;
        private const float HangPointHandleSize = 0.08f;
        private const float HangLineDashSize = 4f;
        private static readonly Color HangPointColor = new Color(1f, 0.6f, 0.1f);

        private static readonly GUIContent FishLabel = new GUIContent("Fish Data", "Fish whose hold (Hang Point, rotation and size) is edited.");
        private static readonly GUIContent CharacterLabel = new GUIContent("Character", "Character in the scene (or prefab mode) that holds the preview fish.");
        private static readonly GUIContent HoldClipLabel = new GUIContent("Hold Pose Clip", "Optional clip sampled on the character so the hand is in its holding pose. Leave empty to use the current pose.");
        private static readonly GUIContent ClipTimeLabel = new GUIContent("Clip Time", "Normalized time of the clip that is sampled.");
        private static readonly GUIContent HoldingPoseLabel = new GUIContent("Use Holding Fish Pose", "Fills the Hold Pose Clip with the character's '" + HoldingFishClipName + "' animation.");
        private static readonly GUIContent IdlePoseLabel = new GUIContent("Use Idle", "Fills the Hold Pose Clip with the animation of the character's default state.");
        private static readonly GUIContent CreateHolderLabel = new GUIContent("Create Fish Holder", "Creates a Fish Holder under the left hand, fitted to the pinch point of the humanoid hand.");
        private static readonly GUIContent RefitHolderLabel = new GUIContent("Refit Fish Holder", "Moves the Fish Holder back to the pinch point of the humanoid hand.");
        private static readonly GUIContent SelectHolderLabel = new GUIContent("Select Fish Holder", "Selects the Fish Holder so it can be moved with the scene tools. Changes every fish this character holds.");
        private static readonly GUIContent StartPreviewLabel = new GUIContent("Start Preview", "Places a copy of the fish in the hand, using its saved Hang Point, rotation and scale.");
        private static readonly GUIContent ResetPreviewLabel = new GUIContent("Reset Preview To Saved", "Discards the unsaved adjustments of the preview fish.");
        private static readonly GUIContent SelectPreviewLabel = new GUIContent("Select Preview Fish", "Selects the preview fish so it can be moved and scaled with the scene tools.");
        private static readonly GUIContent SaveHangPointLabel = new GUIContent("Save For This Fish", "Stores how the preview fish is held in the fish data, used by every character: the point touching the Fish Holder becomes its Hang Point, and its rotation and scale relative to the hand become the held rotation and scale.");
        private static readonly GUIContent SaveForCharacterLabel = new GUIContent("Save For This Character", "Moves and turns this character's Fish Holder so the fish, held as saved in its fish data, sits where the preview fish is now. Every fish this character holds follows. The fish's size stays as saved in the fish data.");
        private static readonly GUIContent EndPreviewLabel = new GUIContent("End Preview", "Removes the preview fish and restores the character pose.");

        private FishData fishData;
        private GameObject character;
        private AnimationClip holdClip;
        private float clipNormalizedTime;
        private GameObject previewFish;
        private Vector3 lastHolderPosition;
        private Quaternion lastHolderRotation = Quaternion.identity;

        /// <summary>Opens the window.</summary>
        public static void Open()
        {
            Open(null);
        }

        /// <summary>Opens the window with the given fish selected.</summary>
        /// <param name="fishToPreview">Fish data to preview, or null.</param>
        public static void Open(FishData fishToPreview)
        {
            var window = GetWindow<FishHoldPreviewWindow>(WindowTitle);
            window.minSize = new Vector2(WindowMinWidth, WindowMinHeight);
            if (fishToPreview != null && fishToPreview != window.fishData)
            {
                window.fishData = fishToPreview;
                window.RefreshPreview();
            }

            if (window.character == null)
            {
                FishingCharacterBridge bridge = FindFirstObjectByType<FishingCharacterBridge>();
                window.character = bridge != null ? bridge.CharacterRoot.gameObject : null;
            }
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            SceneView.duringSceneGui -= OnSceneGUI;
            EndPreview();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                EndPreview();
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(UsageMessage, MessageType.Info);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                EditorGUI.BeginChangeCheck();
                fishData = (FishData)EditorGUILayout.ObjectField(FishLabel, fishData, typeof(FishData), false);
                character = (GameObject)EditorGUILayout.ObjectField(CharacterLabel, character, typeof(GameObject), true);
                if (EditorGUI.EndChangeCheck())
                {
                    RefreshPreview();
                }

                Animator animator = FindCharacterAnimator(character);
                DrawPoseClipFields(animator);
                EditorGUILayout.Space();

                FishHolder holder = character != null ? character.GetComponentInChildren<FishHolder>(true) : null;
                if (character != null)
                {
                    DrawHolderFields(holder, animator);
                }

                if (fishData != null && fishData.fishPrefab == null)
                {
                    EditorGUILayout.HelpBox(MissingPrefabMessage, MessageType.Warning);
                }
                else if (fishData != null && !fishData.KeepsHeldRotation)
                {
                    EditorGUILayout.HelpBox(FreeHangingMessage, MessageType.Info);
                }

                EditorGUILayout.Space();
                using (new EditorGUI.DisabledScope(fishData == null || fishData.fishPrefab == null || holder == null))
                {
                    if (GUILayout.Button(previewFish == null ? StartPreviewLabel : ResetPreviewLabel))
                    {
                        StartPreview(holder);
                    }
                }

                using (new EditorGUI.DisabledScope(previewFish == null || holder == null))
                {
                    if (GUILayout.Button(SelectPreviewLabel))
                    {
                        Selection.activeGameObject = previewFish;
                    }

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button(SaveHangPointLabel))
                        {
                            SaveHangPoint(holder);
                        }

                        if (GUILayout.Button(SaveForCharacterLabel))
                        {
                            SaveForCharacter(holder);
                        }
                    }

                    if (GUILayout.Button(EndPreviewLabel))
                    {
                        EndPreview();
                    }
                }
            }
        }

        private void DrawPoseClipFields(Animator animator)
        {
            EditorGUI.BeginChangeCheck();
            holdClip = (AnimationClip)EditorGUILayout.ObjectField(HoldClipLabel, holdClip, typeof(AnimationClip), false);
            using (new EditorGUI.DisabledScope(animator == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(HoldingPoseLabel))
                {
                    ApplyPoseClip(GripPoseClipUtility.FindClipByName(animator, HoldingFishClipName), HoldingPoseLabel, animator);
                }

                if (GUILayout.Button(IdlePoseLabel))
                {
                    ApplyPoseClip(GripPoseClipUtility.FindDefaultStateClip(animator), IdlePoseLabel, animator);
                }
            }

            using (new EditorGUI.DisabledScope(holdClip == null))
            {
                clipNormalizedTime = EditorGUILayout.Slider(ClipTimeLabel, clipNormalizedTime, 0f, 1f);
            }

            if (EditorGUI.EndChangeCheck() && previewFish != null)
            {
                // The preview fish follows the holder, see OnSceneGUI.
                SamplePose(animator);
            }
        }

        private void ApplyPoseClip(AnimationClip clip, GUIContent source, Animator animator)
        {
            if (clip == null)
            {
                ShowNotification(new GUIContent(string.Format(MissingClipFormat, source.text, animator.name)));
                return;
            }

            holdClip = clip;
            clipNormalizedTime = 0f;
            GUI.changed = true;
        }

        private void DrawHolderFields(FishHolder holder, Animator animator)
        {
            Transform leftHand = FindLeftHand(character, animator);
            if (leftHand == null)
            {
                EditorGUILayout.HelpBox(MissingHandMessage, MessageType.Warning);
                return;
            }

            if (holder == null)
            {
                EditorGUILayout.HelpBox(MissingHolderMessage, MessageType.Warning);
                if (GUILayout.Button(CreateHolderLabel))
                {
                    FishHolder created = FishHolder.CreateOnHand(leftHand, animator);
                    Undo.RegisterCreatedObjectUndo(created.gameObject, CreateHolderUndoName);
                    Selection.activeGameObject = created.gameObject;
                }

                return;
            }

            if (PrefabUtility.IsPartOfPrefabInstance(holder) && PrefabUtility.IsAddedGameObjectOverride(holder.gameObject))
            {
                EditorGUILayout.HelpBox(PrefabInstanceHolderMessage, MessageType.Info);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(SelectHolderLabel))
                {
                    Selection.activeGameObject = holder.gameObject;
                }

                using (new EditorGUI.DisabledScope(animator == null || !animator.isHuman))
                {
                    if (GUILayout.Button(RefitHolderLabel))
                    {
                        Undo.RecordObject(holder.transform, RefitHolderUndoName);
                        holder.FitToHumanoid(animator);
                    }
                }
            }
        }

        // After the fish or the character changes, a running preview swaps to the new selection instead of ending.
        private void RefreshPreview()
        {
            if (previewFish == null)
            {
                return;
            }

            FishHolder holder = character != null ? character.GetComponentInChildren<FishHolder>(true) : null;
            if (fishData == null || fishData.fishPrefab == null || holder == null)
            {
                EndPreview();
                return;
            }

            StartPreview(holder);
        }

        private void StartPreview(FishHolder holder)
        {
            EndPreview();
            SamplePose(FindCharacterAnimator(character));
            previewFish = CreateTemporaryCopy(fishData.fishPrefab, character.scene);
            PlaceAsSaved(holder.transform);
            Selection.activeGameObject = previewFish;
        }

        // Places the preview fish the way it is held in game: its Hang Point on the holder, turned to its held rotation,
        // or hanging at rest when the fish does not keep a held rotation.
        private void PlaceAsSaved(Transform holder)
        {
            Transform fishTransform = previewFish.transform;
            fishTransform.localScale = fishData.HeldScale;
            fishTransform.rotation = fishData.KeepsHeldRotation
                ? holder.rotation * Quaternion.Euler(fishData.heldRotationEuler)
                : GetRestRotation();
            fishTransform.position = holder.position - fishTransform.TransformVector(fishData.hangAnchorLocalPosition);
            RememberHolderPose(holder);
        }

        // The rotation the fish settles at when it hangs freely: its center straight below the Hang Point.
        private Quaternion GetRestRotation()
        {
            Transform fishTransform = previewFish.transform;
            fishTransform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Vector3 centerLocal = fishTransform.InverseTransformPoint(GetRendererCenter(previewFish));

            Vector3 characterForward = Vector3.ProjectOnPlane(character.transform.forward, Vector3.up);
            Quaternion facing = characterForward.sqrMagnitude > 0f ? Quaternion.LookRotation(characterForward) : Quaternion.identity;
            Vector3 hangToCenter = facing * Vector3.Scale(centerLocal - fishData.hangAnchorLocalPosition, fishTransform.localScale);
            return hangToCenter.sqrMagnitude > 0f
                ? Quaternion.FromToRotation(hangToCenter, Vector3.down) * facing
                : facing;
        }

        private void SaveHangPoint(FishHolder holder)
        {
            Transform fishTransform = previewFish.transform;
            Undo.RecordObject(fishData, SaveHangPointUndoName);
            fishData.hangAnchorLocalPosition = fishTransform.InverseTransformPoint(holder.transform.position);
            fishData.heldScale = fishTransform.localScale;
            fishData.heldRotationEuler = (Quaternion.Inverse(holder.transform.rotation) * fishTransform.rotation).eulerAngles;
            EditorUtility.SetDirty(fishData);
            RememberHolderPose(holder.transform);
            if (!fishData.KeepsHeldRotation)
            {
                // Without a held rotation the fish always hangs at rest in game, so show that instead of the edited pose.
                PlaceAsSaved(holder.transform);
                ShowNotification(new GUIContent(FreeHangingSavedMessage));
            }

            Debug.Log($"[{WindowTitle}] Saved how '{fishData.name}' is held.", fishData);
        }

        // Moves the Fish Holder so the fish's saved hold lands exactly where the preview fish is now. The fish data is
        // untouched, so this changes how this character holds every fish.
        private void SaveForCharacter(FishHolder holder)
        {
            Transform fishTransform = previewFish.transform;
            Transform holderTransform = holder.transform;
            Undo.RecordObject(holderTransform, SaveForCharacterUndoName);
            Quaternion holderRotation = fishData.KeepsHeldRotation
                ? fishTransform.rotation * Quaternion.Inverse(Quaternion.Euler(fishData.heldRotationEuler))
                : holderTransform.rotation;
            holderTransform.SetPositionAndRotation(fishTransform.TransformPoint(fishData.hangAnchorLocalPosition), holderRotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(holderTransform);
            // The fish keeps its size from the fish data, and free-hanging fish settle at rest.
            PlaceAsSaved(holderTransform);

            bool isPrefabOverride = PrefabUtility.IsPartOfPrefabInstance(holder) && !PrefabUtility.IsAddedGameObjectOverride(holder.gameObject);
            ShowNotification(new GUIContent(isPrefabOverride ? SavedAsOverrideMessage : SavedForCharacterMessage));
            Debug.Log($"[{WindowTitle}] Moved the Fish Holder of '{character.name}'." + (isPrefabOverride ? " " + SavedAsOverrideMessage : string.Empty), holder);
        }

        private void RememberHolderPose(Transform holder)
        {
            lastHolderPosition = holder.position;
            lastHolderRotation = holder.rotation;
        }

        // The preview fish follows the Fish Holder when the holder is moved or the hand pose changes.
        private void OnSceneGUI(SceneView sceneView)
        {
            if (previewFish == null || character == null)
            {
                return;
            }

            FishHolder holder = character.GetComponentInChildren<FishHolder>(true);
            if (holder == null)
            {
                return;
            }

            Transform holderTransform = holder.transform;
            Vector3 holderPosition = holderTransform.position;
            if (holderPosition != lastHolderPosition || holderTransform.rotation != lastHolderRotation)
            {
                Transform fishTransform = previewFish.transform;
                if (fishData.KeepsHeldRotation)
                {
                    // Held fish turn with the hand.
                    Quaternion holderTurn = holderTransform.rotation * Quaternion.Inverse(lastHolderRotation);
                    fishTransform.SetPositionAndRotation(
                        holderPosition + holderTurn * (fishTransform.position - lastHolderPosition),
                        holderTurn * fishTransform.rotation);
                }
                else
                {
                    // Free-hanging fish stay upright under the hand.
                    fishTransform.position += holderPosition - lastHolderPosition;
                }

                RememberHolderPose(holderTransform);
            }

            Handles.color = HangPointColor;
            Vector3 savedHangPoint = previewFish.transform.TransformPoint(fishData.hangAnchorLocalPosition);
            Handles.DrawDottedLine(savedHangPoint, holderPosition, HangLineDashSize);
            Handles.SphereHandleCap(0, savedHangPoint, Quaternion.identity, HandleUtility.GetHandleSize(savedHangPoint) * HangPointHandleSize, EventType.Repaint);
        }

        private void SamplePose(Animator animator)
        {
            if (holdClip == null || animator == null)
            {
                StopAnimationMode();
                return;
            }

            if (!AnimationMode.InAnimationMode())
            {
                AnimationMode.StartAnimationMode();
            }

            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(animator.gameObject, holdClip, clipNormalizedTime * holdClip.length);
            AnimationMode.EndSampling();
            SceneView.RepaintAll();
        }

        private void EndPreview()
        {
            if (previewFish != null)
            {
                DestroyImmediate(previewFish);
            }

            previewFish = null;
            StopAnimationMode();
        }

        private static void StopAnimationMode()
        {
            if (AnimationMode.InAnimationMode())
            {
                AnimationMode.StopAnimationMode();
            }
        }

        private static GameObject CreateTemporaryCopy(GameObject prefab, Scene scene)
        {
            GameObject copy = EditorUtility.IsPersistent(prefab)
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)
                : Instantiate(prefab);
            if (copy.scene != scene)
            {
                SceneManager.MoveGameObjectToScene(copy, scene);
            }

            copy.name = PreviewNamePrefix + prefab.name;
            foreach (Transform child in copy.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.hideFlags = HideFlags.DontSave;
            }

            return copy;
        }

        private static Vector3 GetRendererCenter(GameObject fish)
        {
            Renderer[] renderers = fish.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return fish.transform.position;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds.center;
        }

        // The character's own humanoid animator; rods and fish can carry animators of their own.
        private static Animator FindCharacterAnimator(GameObject characterObject)
        {
            if (characterObject == null)
            {
                return null;
            }

            Animator firstAnimator = null;
            foreach (Animator animator in characterObject.GetComponentsInChildren<Animator>(true))
            {
                if (animator.isHuman)
                {
                    return animator;
                }

                if (firstAnimator == null)
                {
                    firstAnimator = animator;
                }
            }

            return firstAnimator;
        }

        private static Transform FindLeftHand(GameObject characterObject, Animator animator)
        {
            Transform leftHand = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            if (leftHand != null)
            {
                return leftHand;
            }

            FishingCharacterBridge bridge = FishingCharacterBridge.Find(characterObject.transform);
            return bridge != null ? bridge.LeftHand : null;
        }
    }
}
