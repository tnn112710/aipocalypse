using System;
using System.Collections.Generic;
using System.IO;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using UtilityProp = FimpossibleC.AnimationDesigner.AnimationDesignerSave.UtilityProp;
using AdditionalUtilityProp = FimpossibleC.AnimationDesigner.AnimationDesignerSave.AdditionalUtilityProp;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        readonly List<Transform> utilityPropCandidates = new List<Transform>();
        readonly HashSet<string> expandedUtilityProps = new HashSet<string>();
        [SerializeField] bool UtilityPropsExpanded;
        static Texture2D utilityPropIcon;

        [NonSerialized] bool utilityCandidatesDirty = true;
        [NonSerialized] bool utilityPreviewDirty = true;
        [NonSerialized] AnimationDesignerSave utilitySave;
        [NonSerialized] Transform utilityRig;
        [NonSerialized] AnimationClip utilityClip;
        [NonSerialized] UtilityProp selectedUtilityProp;
        [NonSerialized] UtilityProp editingUtilityProp;
        [NonSerialized] Quaternion utilityRotationStart;
        [NonSerialized] string utilityPreviewIssue;
        [NonSerialized] AnimationDesignerSave pendingUtilityPropSave;
        [NonSerialized] double utilityPropSaveTime;

        class UtilityPropPreview
        {
            public UtilityProp Prop;
            public GameObject Source;
            public GameObject Instance;
        }

        readonly AdditionalUtilityProp mainPreviewSlot = new AdditionalUtilityProp();
        readonly AdditionalUtilityProp editingPreviewSlot = new AdditionalUtilityProp();
        readonly Dictionary<AdditionalUtilityProp, UtilityPropPreview> utilityPreviews = new Dictionary<AdditionalUtilityProp, UtilityPropPreview>();
        readonly HashSet<AdditionalUtilityProp> unusedPreviewSlots = new HashSet<AdditionalUtilityProp>();

        protected void OnHierarchyChange()
        {
            utilityCandidatesDirty = true;
            if (utilityPreviews.Count > 0) utilityPreviewDirty = true;

            if (Category == ECategory.Setup) Repaint();
        }

        protected void OnProjectChange() => utilityPreviewDirty = true;

        void OnUtilityPropUndoRedo()
        {
            ReleaseUtilityPropPreview();
            Repaint();
        }

        internal void ReleaseUtilityPropPreview()
        {
            FlushUtilityPropEdits();

            foreach (UtilityPropPreview preview in utilityPreviews.Values)
            {
                if (preview.Instance) DestroyImmediate(preview.Instance);
            }

            utilityPreviews.Clear();
            unusedPreviewSlots.Clear();

            selectedUtilityProp = null;
            editingUtilityProp = null;
            utilityPreviewIssue = null;
            utilityPreviewDirty = true;
            utilityCandidatesDirty = true;
        }

        void SyncUtilityPropPreview()
        {
            if (pendingUtilityPropSave && EditorApplication.timeSinceStartup >= utilityPropSaveTime) FlushUtilityPropEdits();

            bool ready = S && S.EditorOwner == this && IsReady && !EditorApplication.isPlayingOrWillChangePlaymode;
            if (IsSecondarySession && (!PlaybackOwner || SecondaryBinding == null)) ready = false;

            Transform rig = ready ? latestAnimator : null;
            bool contextChanged = utilitySave != S || utilityRig != rig || utilityClip != TargetClip;

            if (editingUtilityProp != null && (Category != ECategory.Setup || !UtilityPropsExpanded || !expandedUtilityProps.Contains(editingUtilityProp.Name)))
            {
                editingUtilityProp = null;
                utilityPreviewDirty = true;
                SceneView.RepaintAll();
            }

            if (!contextChanged && !utilityPreviewDirty) return;

            if (utilitySave != S) expandedUtilityProps.Clear();
            if (contextChanged) ReleaseUtilityPropPreview();

            utilitySave = S;
            utilityRig = rig;
            utilityClip = TargetClip;
            utilityPreviewDirty = false;

            if (!rig || !TargetClip) return;

            selectedUtilityProp = S.GetUtilityProp(TargetClip);
            utilityPreviewIssue = null;
            unusedPreviewSlots.UnionWith(utilityPreviews.Keys);

            if (selectedUtilityProp != null) SyncUtilityPropInstance(mainPreviewSlot, selectedUtilityProp, rig);

            bool editingAssigned = selectedUtilityProp == editingUtilityProp;

            foreach (AdditionalUtilityProp slot in S.AdditionalUtilityProps)
            {
                if (slot.Clip != TargetClip) continue;

                UtilityProp prop = S.FindUtilityProp(slot.PropName);

                if (prop != null) SyncUtilityPropInstance(slot, prop, rig);
                if (prop == editingUtilityProp) editingAssigned = true;
            }

            if (editingUtilityProp != null && !editingAssigned) SyncUtilityPropInstance(editingPreviewSlot, editingUtilityProp, rig);

            foreach (AdditionalUtilityProp unused in unusedPreviewSlots)
            {
                GameObject instance = utilityPreviews[unused].Instance;
                if (instance) DestroyImmediate(instance);

                utilityPreviews.Remove(unused);
            }

            unusedPreviewSlots.Clear();
        }

        void SyncUtilityPropInstance(AdditionalUtilityProp slot, UtilityProp prop, Transform rig)
        {
            unusedPreviewSlots.Remove(slot);

            if (!utilityPreviews.TryGetValue(slot, out UtilityPropPreview preview))
            {
                preview = new UtilityPropPreview();
                utilityPreviews.Add(slot, preview);
            }

            Transform parent = prop.FindParent(rig);
            if (preview.Instance && (preview.Prop != prop || preview.Source != prop.Source || !parent || !prop.Source))
                DestroyImmediate(preview.Instance);

            preview.Prop = prop;
            preview.Source = prop.Source;

            if (!parent || !prop.Source)
            {
                string issue = prop.Name + (prop.Source ? " needs an attached bone." : " needs a source asset.");
                utilityPreviewIssue = string.IsNullOrEmpty(utilityPreviewIssue) ? issue : utilityPreviewIssue + "\n" + issue;

                return;
            }

            if (!preview.Instance)
            {
                preview.Instance = prop.CreatePreview(parent);

                return;
            }

            Transform target = preview.Instance.transform;
            if (target.parent != parent) target.SetParent(parent, false);

            prop.ApplyPlacement(target);
        }

        void RefreshUtilityPropCandidates()
        {
            utilityPropCandidates.Clear();
            utilityCandidatesDirty = false;

            var skeleton = new HashSet<Transform>();

            // Intermediate transforms can be part of the rig even when a skin has no weights on them
            foreach (ADBoneReference bone in Ar.BonesSetup)
            {
                Transform joint = bone.TempTransform;

                if (!joint || !joint.IsChildOf(latestAnimator)) continue;

                while (joint && joint != latestAnimator && skeleton.Add(joint)) joint = joint.parent;
            }

            foreach (Transform joint in skeleton)
            {
                string rigAsset = null;

                for (int i = 0; i < joint.childCount; i++)
                {
                    Transform child = joint.GetChild(i);

                    if (skeleton.Contains(child)) continue;
                    if ((child.gameObject.hideFlags & (HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy)) != 0) continue;

                    if (rigAsset == null) rigAsset = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(joint) ?? "";
                    if (!string.IsNullOrEmpty(rigAsset) && PrefabUtility.GetCorrespondingObjectFromSourceAtPath(child.gameObject, rigAsset)) continue;

                    utilityPropCandidates.Add(child);
                }
            }
        }

        void DrawUtilityProps()
        {
            if (Category != ECategory.Setup) return;
            if (!TargetClip || !IsReady) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (Event.current.type == EventType.Layout)
            {
                SyncUtilityPropPreview();

                if (UtilityPropsExpanded && utilityCandidatesDirty) RefreshUtilityPropCandidates();
            }

            if (!utilityPropIcon) utilityPropIcon = Resources.Load<Texture2D>("ADPackage/AD_UtilityProp");

            GUILayout.Space(4);
            EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
            EditorGUILayout.BeginHorizontal();

            bool previousChanged = GUI.changed;
            Rect header = EditorGUILayout.GetControlRect(false, 20f, GUILayout.Width(134f));
            UtilityPropsExpanded = EditorGUI.Foldout(header, UtilityPropsExpanded, new GUIContent(" Utility Props", utilityPropIcon, "Save props with their bone and local transform, then choose which ones appear together when previewing this clip."), true);
            DrawUtilityPropSelector(selectedUtilityProp, null);

            EditorGUILayout.EndHorizontal();

            if (UtilityPropsExpanded)
            {
                GUILayout.Space(5);

                if (!string.IsNullOrEmpty(utilityPreviewIssue)) EditorGUILayout.HelpBox(utilityPreviewIssue, MessageType.Warning);

                AdditionalUtilityProp remove = null;
                int number = 0;

                foreach (AdditionalUtilityProp slot in S.AdditionalUtilityProps)
                {
                    if (slot.Clip != TargetClip) continue;

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label("Additional Prop " + (++number), GUILayout.Width(134f));
                    DrawUtilityPropSelector(S.FindUtilityProp(slot.PropName), slot);
                    if (GUILayout.Button(ADGUIResources.GUIC_Remove, ADGUIResources.ButtonStyle, ADInspectorGUI._button_w20h18)) remove = slot;
                    EditorGUILayout.EndHorizontal();
                }

                if (remove != null) RemoveAdditionalUtilityProp(remove);
                if (number > 0) GUILayout.Space(4);

                int previousIndent = EditorGUI.indentLevel;
                EditorGUI.indentLevel = previousIndent + 1;
                foreach (UtilityProp prop in S.UtilityProps) DrawUtilityPropEntry(prop);
                EditorGUI.indentLevel = previousIndent;

                if (S.UtilityProps.Count == 0 && utilityPropCandidates.Count == 0) EditorGUILayout.LabelField("Attach an object to a bone to save it here.", EditorStyles.wordWrappedMiniLabel);

                if (S.UtilityProps.Count > 0) ADInspectorGUI.DrawUILineCommon();

                if (GUILayout.Button("+ More props for this clip")) AddAdditionalUtilityProp();

                if (utilityPropCandidates.Count > 0) GUILayout.Space(4);

                for (int i = 0; i < utilityPropCandidates.Count; i++)
                {
                    Transform candidate = utilityPropCandidates[i];

                    if (!candidate) continue;

                    if (GUILayout.Button(new GUIContent(" Save '" + candidate.name + "' as Utility Prop", utilityPropIcon, "Replace this scene attachment with a preview for the current clip. Undo restores the original object.")))
                        SaveUtilityProp(candidate);
                }
            }

            GUI.changed = previousChanged;
            EditorGUILayout.EndVertical();
        }

        void DrawUtilityPropSelector(UtilityProp selected, AdditionalUtilityProp slot)
        {
            if (!GUILayout.Button(selected == null ? "None" : selected.Name, EditorStyles.popup)) return;

            GenericMenu menu = new GenericMenu();
            AnimationDesignerSave save = S;
            AnimationClip clip = TargetClip;

            menu.AddItem(new GUIContent("None"), selected == null, () => SelectUtilityProp(save, clip, null, slot));

            foreach (UtilityProp prop in save.UtilityProps)
                menu.AddItem(new GUIContent(prop.Name.Replace('/', '∕')), prop == selected, () => SelectUtilityProp(save, clip, prop, slot));

            menu.ShowAsContext();
        }

        void DrawUtilityPropEntry(UtilityProp prop)
        {
            bool expanded = expandedUtilityProps.Contains(prop.Name);
            Rect row = EditorGUILayout.GetControlRect();
            Event evt = Event.current;

            if (evt.type == EventType.ContextClick && row.Contains(evt.mousePosition))
            {
                AnimationDesignerSave save = S;
                GenericMenu menu = new GenericMenu();
                menu.AddItem(new GUIContent("Rename"), false, () => ADCollectionUtils.RequestRename(this, null, prop.Name, name => RenameUtilityProp(save, prop, name)));
                menu.AddItem(new GUIContent("Duplicate"), false, () => DuplicateUtilityProp(save, prop));
                menu.AddItem(new GUIContent("Remove"), false, () => RemoveUtilityProp(save, prop));

                evt.Use();
                menu.ShowAsContext();
            }

            bool open = EditorGUI.Foldout(row, expanded, prop.Name, true);

            if (open != expanded)
            {
                if (open) expandedUtilityProps.Add(prop.Name);
                else expandedUtilityProps.Remove(prop.Name);
            }

            if (!open) return;

            EditorGUILayout.BeginVertical();

            Transform parent = prop.FindParent(latestAnimator);
            int previousIndent = EditorGUI.indentLevel;
            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUI.indentLevel = previousIndent + 1;
            EditorGUIUtility.labelWidth = 134f;

            EditorGUI.BeginChangeCheck();
            GameObject source = (GameObject)EditorGUILayout.ObjectField("Asset", prop.Source, typeof(GameObject), false);

            EditorGUILayout.BeginHorizontal();
            Transform chosen = (Transform)EditorGUILayout.ObjectField("Attached Bone", parent, typeof(Transform), true);
            string selectorID = "UtilityPropBone:" + ADFUVH.GetObjectId(S) + ":" + prop.Name;

            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Choose a bone from the Animation Designer armature"), EditorStyles.label, ADInspectorGUI._button_w20h18))
            {
                _SelectorHelperId = selectorID;
                ShowBonesSelector("Choose Utility Prop Bone", S.GetAllArmatureBonesList, GetMenuDropdownRect(), true, S);
            }

            EditorGUILayout.EndHorizontal();

            Vector3 position = ADFields.Vector3Field("Local Position", prop.LocalPosition);
            Vector3 euler = prop.LocalRotation.eulerAngles;
            Vector3 angles = ADFields.Vector3Field(new GUIContent("Local Rotation", "Euler angles in degrees"), euler);
            Vector3 scale = ADFields.Vector3Field("Local Scale", prop.LocalScale);
            bool changed = EditorGUI.EndChangeCheck();

            Rect editCoordsRect = EditorGUI.IndentedRect(EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight + 2f));
            EditorGUIUtility.labelWidth = previousLabelWidth;
            EditorGUI.indentLevel = previousIndent;

            if (_SelectorHelperId == selectorID && ADSearchable.IsSetted)
            {
                chosen = ADSearchable.Get<Transform>();
                _SelectorHelperId = "";
                changed = true;
            }

            if (changed) EditUtilityProp(prop, source, chosen, position, euler.Equals(angles) ? prop.LocalRotation : Quaternion.Euler(angles), scale);

            bool editing = editingUtilityProp == prop;
            bool previousEnabled = GUI.enabled;
            Vector2 previousIconSize = EditorGUIUtility.GetIconSize();
            var editCoords = new GUIContent(" Edit Coords", ADGUIResources.FindIcon("ADPackage/AD_Axes"), "Adjust the prop in the Scene view with Move (W), Rotate (E) or Scale (R). Click again to finish.");

            GUI.enabled = previousEnabled && (editing || (prop.Source && chosen));
            EditorGUIUtility.SetIconSize(new Vector2(16f, 16f));
            bool editClicked = GUI.Toggle(editCoordsRect, editing, editCoords, GUI.skin.button) != editing;
            EditorGUIUtility.SetIconSize(previousIconSize);
            GUI.enabled = previousEnabled;

            EditorGUILayout.EndVertical();

            if (editClicked)
            {
                editingUtilityProp = editing ? null : prop;
                if (!editing && Tools.current != Tool.Rotate && Tools.current != Tool.Scale && Tools.current != Tool.Transform) Tools.current = Tool.Move;

                RefreshUtilityPropPreview();
            }

            GUILayout.Space(3);
        }

        void RenameUtilityProp(AnimationDesignerSave save, UtilityProp prop, string name)
        {
            if (!save || save != S) return;
            if (!save.UtilityProps.Contains(prop)) return;
            if (string.IsNullOrWhiteSpace(name)) return;

            name = name.Trim();
            if (name == prop.Name) return;

            if (name == "None" || save.FindUtilityProp(name) != null)
            {
                ShowNotification(new GUIContent("Choose a different utility prop name."));

                return;
            }

            Undo.RegisterCompleteObjectUndo(save, "Rename Utility Prop");

            foreach (AdditionalUtilityProp slot in save.AdditionalUtilityProps)
            {
                if (slot.PropName == prop.Name) slot.PropName = name;
            }

            if (expandedUtilityProps.Remove(prop.Name)) expandedUtilityProps.Add(name);
            prop.Name = name;

            foreach (UtilityPropPreview preview in utilityPreviews.Values)
            {
                if (preview.Prop == prop && preview.Instance) preview.Instance.name = name;
            }

            save.SaveUtilityPropChanges();
            RefreshUtilityPropPreview();
        }

        void DuplicateUtilityProp(AnimationDesignerSave save, UtilityProp prop)
        {
            if (!save || save != S) return;

            int index = save.UtilityProps.IndexOf(prop);
            if (index < 0) return;

            string name = save.GetUniqueUtilityPropName(prop.Name + " Copy");
            UtilityProp copy = prop.CopyPlacement(name);

            Undo.RegisterCompleteObjectUndo(save, "Duplicate Utility Prop");
            save.UtilityProps.Insert(index + 1, copy);
            save.SaveUtilityPropChanges();

            expandedUtilityProps.Add(copy.Name);
            Repaint();
        }

        void RemoveUtilityProp(AnimationDesignerSave save, UtilityProp prop)
        {
            if (!save || save != S) return;
            if (!save.UtilityProps.Contains(prop)) return;

            Undo.RegisterCompleteObjectUndo(save, "Remove Utility Prop");
            save.UtilityProps.Remove(prop);
            save.AdditionalUtilityProps.RemoveAll(slot => slot.PropName == prop.Name);

            expandedUtilityProps.Remove(prop.Name);
            if (editingUtilityProp == prop) editingUtilityProp = null;

            save.SaveUtilityPropChanges();
            RefreshUtilityPropPreview();
        }

        void DrawUtilityPropSceneHandles()
        {
            UtilityProp prop = editingUtilityProp;

            if (prop == null || !prop.Source) return;
            if (Category != ECategory.Setup || !UtilityPropsExpanded) return;
            if (utilitySave != S || utilityClip != TargetClip || utilityRig != latestAnimator) return;
            if (!expandedUtilityProps.Contains(prop.Name)) return;

            Transform parent = prop.FindParent(utilityRig);
            if (!parent) return;

            Vector3 origin = parent.TransformPoint(prop.LocalPosition);
            Quaternion orientation = parent.rotation * prop.LocalRotation;
            Quaternion axes = Tools.pivotRotation == PivotRotation.Local ? orientation : Quaternion.identity;
            Vector3 position = prop.LocalPosition;
            Quaternion rotation = prop.LocalRotation;
            Vector3 scale = prop.LocalScale;

            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.identity;
            EditorGUI.BeginChangeCheck();

            switch (Tools.current)
            {
                case Tool.Move:
                    position = parent.InverseTransformPoint(Handles.PositionHandle(origin, axes));
                    break;

                case Tool.Rotate:
                    if (GUIUtility.hotControl == 0) utilityRotationStart = orientation;

                    Quaternion basis = Tools.pivotRotation == PivotRotation.Global ? utilityRotationStart : Quaternion.identity;
                    Quaternion turned = Handles.RotationHandle(orientation * Quaternion.Inverse(basis), origin);
                    rotation = Quaternion.Inverse(parent.rotation) * turned * basis;
                    break;

                case Tool.Scale:
                    scale = Handles.ScaleHandle(scale, origin, orientation, HandleUtility.GetHandleSize(origin));
                    break;

                case Tool.Transform:
                    Vector3 moved = origin;
                    Quaternion rotated = orientation;
                    Handles.TransformHandle(ref moved, ref rotated, ref scale);
                    if (moved != origin) position = parent.InverseTransformPoint(moved);
                    if (rotated != orientation) rotation = Quaternion.Inverse(parent.rotation) * rotated;
                    break;
            }

            bool changed = EditorGUI.EndChangeCheck();
            Handles.matrix = previousMatrix;

            if (changed) EditUtilityProp(prop, prop.Source, parent, position, rotation, scale);
        }

        void EditUtilityProp(UtilityProp prop, GameObject source, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (parent && !parent.IsChildOf(latestAnimator)) return;

            Transform previousParent = prop.FindParent(latestAnimator);
            if (prop.Source == source && previousParent == parent && prop.LocalPosition.Equals(position) && prop.LocalRotation.Equals(rotation) && prop.LocalScale.Equals(scale)) return;

            if (parent && parent != previousParent)
            {
                foreach (UtilityPropPreview preview in utilityPreviews.Values)
                {
                    if (preview.Instance && parent.IsChildOf(preview.Instance.transform)) return;
                }
            }

            Undo.RecordObject(S, "Edit Utility Prop");

            if (prop.Source != source)
            {
                prop.Source = source;
                prop.SourcePath = source ? AssetDatabase.GetAssetPath(source) : "";
            }

            if (previousParent != parent) prop.RememberParent(parent, S);

            prop.LocalPosition = position;
            prop.LocalRotation = rotation;
            prop.LocalScale = scale;

            // Update the preview during numeric drags and write the ADSave once the edits settle
            if (pendingUtilityPropSave != S) FlushUtilityPropEdits();
            EditorUtility.SetDirty(S);
            pendingUtilityPropSave = S;
            utilityPropSaveTime = EditorApplication.timeSinceStartup + 0.5d;

            RefreshUtilityPropPreview();
        }

        void FlushUtilityPropEdits()
        {
            if (!pendingUtilityPropSave) return;

            pendingUtilityPropSave.SaveUtilityPropChanges();
            pendingUtilityPropSave = null;
        }

        void AddAdditionalUtilityProp()
        {
            Undo.RegisterCompleteObjectUndo(S, "Add Clip Utility Prop");
            S.AdditionalUtilityProps.Add(new AdditionalUtilityProp { Clip = TargetClip });

            S.SaveUtilityPropChanges();
            Repaint();
        }

        void RemoveAdditionalUtilityProp(AdditionalUtilityProp slot)
        {
            Undo.RegisterCompleteObjectUndo(S, "Remove Clip Utility Prop");
            S.AdditionalUtilityProps.Remove(slot);

            S.SaveUtilityPropChanges();
            RefreshUtilityPropPreview();
        }

        void SelectUtilityProp(AnimationDesignerSave save, AnimationClip clip, UtilityProp prop, AdditionalUtilityProp slot)
        {
            if (!save || save != S || clip != TargetClip) return;
            if (prop != null && !save.UtilityProps.Contains(prop)) return;

            if (slot == null)
            {
                if (save.GetUtilityProp(clip) == prop) return;

                Undo.RegisterCompleteObjectUndo(save, "Select Utility Prop");
                save.AssignUtilityProp(clip, prop);
            }
            else
            {
                if (slot.Clip != clip || !save.AdditionalUtilityProps.Contains(slot)) return;
                if (slot.PropName == prop?.Name) return;

                Undo.RegisterCompleteObjectUndo(save, "Select Additional Utility Prop");
                slot.PropName = prop?.Name;
                save.SaveUtilityPropChanges();
            }

            RefreshUtilityPropPreview();
        }

        void RefreshUtilityPropPreview()
        {
            utilityPreviewDirty = true;
            SyncUtilityPropPreview();
            Repaint();
            SceneView.RepaintAll();
        }

        void SaveUtilityProp(Transform candidate)
        {
            if (!candidate) return;
            if (!IsReady || !TargetClip) return;

            RefreshUtilityPropCandidates();

            if (!utilityPropCandidates.Contains(candidate)) return;

            Transform parent = candidate.parent;

            var prop = new UtilityProp
            {
                Name = S.GetUniqueUtilityPropName(candidate.name),
                LocalPosition = candidate.localPosition,
                LocalRotation = candidate.localRotation,
                LocalScale = candidate.localScale
            };

            prop.RememberParent(parent, S);

            prop.Source = GetUtilityPropSource(candidate.gameObject);

            if (!prop.Source) return;

            prop.SourcePath = AssetDatabase.GetAssetPath(prop.Source);

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Save Utility Prop");
            Undo.RegisterCompleteObjectUndo(S, "Save Utility Prop");

            S.UtilityProps.Add(prop);
            S.AssignUtilityProp(TargetClip, prop);

            ADUtilityPropAttachmentUndo.DestroyAttachment(candidate);
            Undo.CollapseUndoOperations(group);

            utilityCandidatesDirty = true;
            RefreshUtilityPropPreview();
        }

        GameObject GetUtilityPropSource(GameObject attached)
        {
            bool prefabRoot = PrefabUtility.IsAnyPrefabInstanceRoot(attached);

            if (prefabRoot && !HasUtilityPropContentOverrides(attached))
            {
                string sourcePath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(attached);
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);

                if (source) return source;
            }

            // Keep scene-built props and prefab overrides in a reusable asset alongside the save
            string savePath = AssetDatabase.GetAssetPath(S);
            string directory = savePath.StartsWith("Assets/", StringComparison.Ordinal) ? Path.GetDirectoryName(savePath) : AssetDatabase.GetAssetPath(BaseDirectory);
            if (string.IsNullOrEmpty(directory)) directory = "Assets";

            string fileName = string.Join("_", attached.name.Split(Path.GetInvalidFileNameChars()));
            directory = directory.Replace('\\', '/');
            if (directory != "Assets" && !directory.StartsWith("Assets/", StringComparison.Ordinal)) directory = "Assets";

            string path = AssetDatabase.GenerateUniqueAssetPath(directory + "/" + fileName + ".prefab");
            GameObject snapshot = attached;

            try
            {
                if (PrefabUtility.IsPartOfPrefabInstance(attached) && !PrefabUtility.IsOutermostPrefabInstanceRoot(attached)) snapshot = Instantiate(attached);

                GameObject source = PrefabUtility.SaveAsPrefabAsset(snapshot, path);

                if (!source) ShowNotification(new GUIContent("Could not save the utility prop prefab."));

                return source;
            }
            finally
            {
                if (snapshot != attached) DestroyImmediate(snapshot);
            }
        }

        /// <summary> Root placement is stored in the ADSave, while component and hierarchy overrides need their own prefab </summary>
        static bool HasUtilityPropContentOverrides(GameObject attached)
        {
            if (!PrefabUtility.HasPrefabInstanceAnyOverrides(attached, false)) return false;

            foreach (var change in PrefabUtility.GetObjectOverrides(attached, false))
            {
                if (change.instanceObject != attached.transform) return true;
            }

            if (PrefabUtility.GetAddedComponents(attached).Count > 0) return true;
            if (PrefabUtility.GetRemovedComponents(attached).Count > 0) return true;
            if (PrefabUtility.GetAddedGameObjects(attached).Count > 0) return true;
#if UNITY_2022_2_OR_NEWER
            if (PrefabUtility.GetRemovedGameObjects(attached).Count > 0) return true;
#endif

            return false;
        }
    }

}
