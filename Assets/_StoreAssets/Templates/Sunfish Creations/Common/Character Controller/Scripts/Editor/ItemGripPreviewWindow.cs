using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Controller.Editor
{
    /// <summary>
    /// Shows an item in a character's hand in Edit Mode, optionally with the hand posed by an animation clip. Move or rotate
    /// the preview copy with the normal scene tools, then Save Grip to store how the item is held. The grip belongs to the
    /// item, so it is used by every character and both hands.
    /// </summary>
    public class ItemGripPreviewWindow : EditorWindow
    {
        private const string WindowTitle = "Item Grip Preview";
        private const string PreviewNamePrefix = "[Grip Preview] ";
        private const string UsageMessage =
            "1. Pick the item and a character in the scene (or prefab mode).\n" +
            "2. Start Preview: a copy of the item appears in the hand.\n" +
            "3. Move and rotate the copy with the scene tools.\n" +
            "4. Save Grip: the item is held like this on every character. Save it for both hands, or for this hand only when\n" +
            "    each hand holds the item differently (a hand's own grip wins over the shared one).\n\n" +
            "To change how one character holds every item, move its Hand Socket instead.";
        private const string ShadowedSharedGripMessage = "This hand has its own grip, so a grip saved for both hands is not used by this hand.";
        private const string GripInUseFormat = "Grip used by the {0} hand: {1}";
        private const string NoGripInUse = "none (held at the socket origin)";
        private const string MissingPoseClipFormat = "{0}: no matching clip found on {1}.";
        private const int SaveForBothHandsIndex = 0;
        private const int SaveForThisHandIndex = 1;
        private const string MissingHolderMessage = "The character has no holder for this hand. Use 'Create / Refit Hand Sockets' on its Item Manager.";
        private const string NotSocketMessage = "This holder is not a Hand Socket. Grips are measured against it anyway, but other characters will only match if their holder is a fitted Hand Socket.";
        private const float WindowMinWidth = 320f;
        private const float WindowMinHeight = 340f;

        private static readonly GUIContent ItemLabel = new GUIContent("Item", "Item prefab or scene item whose grip is edited.");
        private static readonly GUIContent CharacterLabel = new GUIContent("Character", "Item Manager of the character that holds the preview.");
        private static readonly GUIContent HandLabel = new GUIContent("Hand", "Hand that holds the preview.");
        private static readonly GUIContent HoldClipLabel = new GUIContent("Hold Pose Clip", "Optional clip sampled on the character so the hand is in its holding pose. Leave empty to use the current pose.");
        private static readonly GUIContent ClipTimeLabel = new GUIContent("Clip Time", "Normalized time of the clip that is sampled.");
        private static readonly GUIContent StartPreviewLabel = new GUIContent("Start Preview", "Places a copy of the item in the hand, using its saved grip.");
        private static readonly GUIContent ResetPreviewLabel = new GUIContent("Reset Preview To Saved Grip", "Discards the unsaved adjustments of the copy.");
        private static readonly GUIContent SelectPreviewLabel = new GUIContent("Select Preview", "Selects the copy so it can be moved with the scene tools.");
        private static readonly GUIContent SaveGripLabel = new GUIContent("Save Grip", "Stores how the preview copy is held into the item's Grip Point (created if missing).");
        private static readonly GUIContent SaveForLabel = new GUIContent("Save For", "Both Hands shares one grip between the hands. This Hand Only saves a grip used only by the selected hand, so the other hand keeps its own.");
        private static readonly GUIContent[] SaveForOptions = { new GUIContent("Both Hands"), new GUIContent("This Hand Only") };
        private static readonly GUIContent EndPreviewLabel = new GUIContent("End Preview", "Removes the copy and restores the character pose.");

        private Item item;
        private ItemManager character;
        private EquipHand hand = EquipHand.Right;
        private AnimationClip holdClip;
        private float clipNormalizedTime;
        private bool saveForThisHandOnly;
        private Item previewItem;
        private List<IGripPoseClipProvider> poseClipProviders = new List<IGripPoseClipProvider>();

        /// <summary>Opens the window.</summary>
        public static void Open()
        {
            Open(null);
        }

        /// <summary>Opens the window with the given item selected.</summary>
        /// <param name="itemToPreview">Item prefab asset or scene item, or null.</param>
        public static void Open(Item itemToPreview)
        {
            var window = GetWindow<ItemGripPreviewWindow>(WindowTitle);
            window.minSize = new Vector2(WindowMinWidth, WindowMinHeight);
            // The preview copy is an item too; opening the window from its inspector keeps the current preview.
            if (itemToPreview != null && itemToPreview != window.item && itemToPreview != window.previewItem)
            {
                window.EndPreview();
                window.item = itemToPreview;
            }

            if (window.character == null)
            {
                window.character = FindFirstObjectByType<ItemManager>();
            }
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            poseClipProviders = FindPoseClipProviders();
        }

        // Every IGripPoseClipProvider in any loaded editor assembly becomes a button, so other systems can add poses.
        private static List<IGripPoseClipProvider> FindPoseClipProviders()
        {
            var providers = new List<IGripPoseClipProvider>();
            foreach (Type providerType in TypeCache.GetTypesDerivedFrom<IGripPoseClipProvider>())
            {
                if (!providerType.IsAbstract && providerType.GetConstructor(Type.EmptyTypes) != null)
                {
                    providers.Add((IGripPoseClipProvider)Activator.CreateInstance(providerType));
                }
            }

            providers.Sort((first, second) => first.Order.CompareTo(second.Order));
            return providers;
        }

        private void DrawPoseClipButtons()
        {
            Animator animator = character != null ? character.FindCharacterAnimator() : null;
            using (new EditorGUI.DisabledScope(animator == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (IGripPoseClipProvider provider in poseClipProviders)
                {
                    if (!GUILayout.Button(new GUIContent(provider.Label, provider.Tooltip)))
                    {
                        continue;
                    }

                    AnimationClip clip = provider.FindClip(animator);
                    if (clip == null)
                    {
                        ShowNotification(new GUIContent(string.Format(MissingPoseClipFormat, provider.Label, animator.name)));
                        continue;
                    }

                    holdClip = clip;
                    clipNormalizedTime = 0f;
                    GUI.changed = true;
                }
            }
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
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
                item = (Item)EditorGUILayout.ObjectField(ItemLabel, item, typeof(Item), true);
                character = (ItemManager)EditorGUILayout.ObjectField(CharacterLabel, character, typeof(ItemManager), true);
                hand = (EquipHand)EditorGUILayout.EnumPopup(HandLabel, hand);
                if (EditorGUI.EndChangeCheck())
                {
                    EndPreview();
                }

                EditorGUI.BeginChangeCheck();
                holdClip = (AnimationClip)EditorGUILayout.ObjectField(HoldClipLabel, holdClip, typeof(AnimationClip), false);
                DrawPoseClipButtons();
                using (new EditorGUI.DisabledScope(holdClip == null))
                {
                    clipNormalizedTime = EditorGUILayout.Slider(ClipTimeLabel, clipNormalizedTime, 0f, 1f);
                }

                if (EditorGUI.EndChangeCheck() && previewItem != null)
                {
                    ResamplePoseKeepingGrip();
                }

                Transform holder = character != null ? GripEditorUtility.GetHolder(character, hand) : null;
                if (character != null && holder == null)
                {
                    EditorGUILayout.HelpBox(MissingHolderMessage, MessageType.Warning);
                }
                else if (holder != null && holder.GetComponent<HandSocket>() == null)
                {
                    EditorGUILayout.HelpBox(NotSocketMessage, MessageType.Warning);
                }

                EditorGUILayout.Space();
                using (new EditorGUI.DisabledScope(item == null || holder == null))
                {
                    if (GUILayout.Button(previewItem == null ? StartPreviewLabel : ResetPreviewLabel))
                    {
                        StartPreview(holder);
                    }
                }

                if (item != null)
                {
                    ItemGripPoint gripInUse = item.GetGripPoint(hand);
                    EditorGUILayout.LabelField(string.Format(GripInUseFormat, hand, gripInUse != null ? $"{gripInUse.name} ({gripInUse.UsedBy})" : NoGripInUse), EditorStyles.miniLabel);
                }

                using (new EditorGUI.DisabledScope(previewItem == null))
                {
                    int saveForIndex = EditorGUILayout.Popup(SaveForLabel, saveForThisHandOnly ? SaveForThisHandIndex : SaveForBothHandsIndex, SaveForOptions);
                    saveForThisHandOnly = saveForIndex == SaveForThisHandIndex;
                    if (!saveForThisHandOnly && item != null && GripEditorUtility.FindGrip(item, ItemGripPoint.ToGripHands(hand)) != null)
                    {
                        EditorGUILayout.HelpBox(ShadowedSharedGripMessage, MessageType.Warning);
                    }

                    if (GUILayout.Button(SelectPreviewLabel))
                    {
                        Selection.activeGameObject = previewItem.gameObject;
                    }

                    if (GUILayout.Button(SaveGripLabel))
                    {
                        SaveGrip(holder);
                    }

                    if (GUILayout.Button(EndPreviewLabel))
                    {
                        EndPreview();
                    }
                }
            }
        }

        private void StartPreview(Transform holder)
        {
            EndPreview();
            SamplePose();
            previewItem = GripEditorUtility.CreateTemporaryCopy(item, character.gameObject.scene, PreviewNamePrefix);
            GripEditorUtility.PlaceAsEquipped(previewItem, holder, hand);
            Selection.activeGameObject = previewItem.gameObject;

            // Saving edits the grip this hand already uses, unless the user picks otherwise.
            ItemGripPoint gripInUse = item.GetGripPoint(hand);
            saveForThisHandOnly = gripInUse != null && gripInUse.UsedBy != GripHands.Both;
        }

        private void SaveGrip(Transform holder)
        {
            GripHands usedBy = saveForThisHandOnly ? ItemGripPoint.ToGripHands(hand) : GripHands.Both;
            GripEditorUtility.ComputeGripFromCopy(previewItem, usedBy, holder, out Vector3 gripPosition, out Quaternion gripRotation);
            GripEditorUtility.WriteGrip(item, usedBy, gripPosition, gripRotation, ItemGripPoint.GetCharacterSize(holder));
            Debug.Log($"[{WindowTitle}] Saved the {usedBy} grip of '{item.name}'.", item);
        }

        // Keeps the copy at the same place relative to the hand while the hand pose changes.
        private void ResamplePoseKeepingGrip()
        {
            Transform holder = GripEditorUtility.GetHolder(character, hand);
            if (holder == null)
            {
                return;
            }

            Vector3 positionInHolder = holder.InverseTransformPoint(previewItem.transform.position);
            Quaternion rotationInHolder = Quaternion.Inverse(holder.rotation) * previewItem.transform.rotation;
            SamplePose();
            previewItem.transform.SetPositionAndRotation(holder.TransformPoint(positionInHolder), holder.rotation * rotationInHolder);
        }

        private void SamplePose()
        {
            Animator animator = character != null ? character.FindCharacterAnimator() : null;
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
            if (previewItem != null)
            {
                DestroyImmediate(previewItem.gameObject);
            }

            previewItem = null;
            StopAnimationMode();
        }

        private static void StopAnimationMode()
        {
            if (AnimationMode.InAnimationMode())
            {
                AnimationMode.StopAnimationMode();
            }
        }
    }
}
