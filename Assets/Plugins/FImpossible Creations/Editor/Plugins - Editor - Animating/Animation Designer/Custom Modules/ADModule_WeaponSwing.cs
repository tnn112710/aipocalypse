using System.Collections.Generic;
using FIMSpace.FEditor;
using FIMSpace.Generating;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FIMSpace.AnimationTools.ADClipSettings_CustomModules.CustomModuleSet;
using EOrder = FIMSpace.AnimationTools.ADClipSettings_Modificators.ModificatorSet.EOrder;

namespace FIMSpace.AnimationTools.CustomModules
{
    /// <summary> Deterministic blade orientation, evaluated from the current pose or clip progress </summary>
    public class ADModule_WeaponSwing : ADCustomModuleBase
    {
        public override string ModuleTitleName { get { return "Animation Helper/Weapon Swing Rotation"; } }
        public override bool SupportBlending { get { return true; } }

        public enum SwingMode { AnimatedArc, FollowHandAroundPivot }
        public enum ReferenceSpace { Character, World }
        public enum BoneAxis { X, Y, Z, MinusX, MinusY, MinusZ }

        private struct BonePose
        {
            public Transform Bone;
            public Quaternion Rotation;
            public int Depth;
        }

        private readonly List<BonePose> poses = new List<BonePose>();
        private CustomModuleSet selectorSet;
        private string selectorID;

        /// <summary> All editable data belongs to CustomModuleSet, so one module asset can serve several clips </summary>
        private ADVariable V(CustomModuleSet set, string id, object initial)
        {
            return GetVariable(id, set, initial);
        }

        private EOrder Order(CustomModuleSet set)
        {
            return (EOrder)V(set, "Update Order:", (int)EOrder.Last_Override).GetIntValue();
        }

        private SwingMode Mode(CustomModuleSet set)
        {
            return (SwingMode)V(set, "Mode", (int)SwingMode.AnimatedArc).GetIntValue();
        }

        private ADVariable ArcProgress(CustomModuleSet set)
        {
            // Create a separate curve only once per setup, not once per bone on every sampled frame
            ADVariable variable = GetVariable("ArcProgress", set);

            if (variable != null) return variable;
            
            return V(set, "ArcProgress", AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
        }

        private static string BoneID(int index) => "Bone" + index + ".";

        private int BoneCount(CustomModuleSet set) => Mathf.Max(0, V(set, "BoneCount", 1).GetIntValue());

        private static Vector3 Axis(BoneAxis axis)
        {
            switch (axis)
            {
                case BoneAxis.X: return Vector3.right;
                case BoneAxis.Y: return Vector3.up;
                case BoneAxis.MinusX: return Vector3.left;
                case BoneAxis.MinusY: return Vector3.down;
                case BoneAxis.MinusZ: return Vector3.back;
                default: return Vector3.forward;
            }
        }

        private bool TryGripBasis(CustomModuleSet set, string id, out Quaternion basis)
        {
            Vector3 blade = Axis((BoneAxis)V(set, id + "BladeAxis", (int)BoneAxis.Z).GetIntValue());
            Vector3 edge = Axis((BoneAxis)V(set, id + "EdgeAxis", (int)BoneAxis.X).GetIntValue());
            Vector3 normal = Vector3.Cross(blade, edge);
            basis = Quaternion.identity;

            if (normal.sqrMagnitude < 0.5f) return false;

            basis = Quaternion.LookRotation(blade, normal);

            return true;
        }

        private Quaternion SpaceRotation(CustomModuleSet set, Transform root)
        {
            if ((ReferenceSpace)V(set, "Space", 0).GetIntValue() == ReferenceSpace.World) return Quaternion.identity;

            return root.rotation;
        }

        private Quaternion ArcFrame(CustomModuleSet set, Transform root)
        {
            return SpaceRotation(set, root) * Quaternion.Euler(V(set, "ArcOrientation", Vector3.zero).GetVector3Value());
        }

        private Transform ResolveBone(CustomModuleSet set, string id, Transform root)
        {
            string path = V(set, id, "").GetStringValue();

            if (root == null) return null;
            if (string.IsNullOrEmpty(path)) return null;
            if (path == ".") return root;

            return root.Find(path);
        }

        private Vector3 PivotPosition(CustomModuleSet set, Transform root)
        {
            Transform pivot = ResolveBone(set, "Pivot", root);

            if (pivot == null) pivot = root;

            return pivot.TransformPoint(V(set, "PivotOffset", Vector3.zero).GetVector3Value());
        }

        private bool TryTarget(CustomModuleSet set, Transform root, Transform bone, string id, float progress, out Quaternion target, out float stability)
        {
            target = bone.rotation;
            stability = 1f;

            Quaternion gripBasis;

            if (!TryGripBasis(set, id, out gripBasis)) return false;

            Quaternion frame = ArcFrame(set, root);
            float angle = V(set, "StartAngle", 0f).Float;

            if (Mode(set) == SwingMode.FollowHandAroundPivot)
            {
                // An explicitly assigned, missing pivot must not silently use a different center
                if (!string.IsNullOrEmpty(V(set, "Pivot", "").GetStringValue()) && ResolveBone(set, "Pivot", root) == null) return false;

                Vector3 radial = bone.position - PivotPosition(set, root);
                Vector3 local = Quaternion.Inverse(frame) * radial;
                float radius = new Vector2(local.x, local.z).magnitude;

                if (radius < 0.00001f) return false;

                // Fade near the plane's axis, where the projected direction becomes ill-defined
                stability = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.001f, 0.05f, radius / Mathf.Max(radial.magnitude, 0.00001f)));
                angle += Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            }
            else
            {
                AnimationCurve curve = ArcProgress(set).GetCurve();
                float phase;

                if (curve == null)
                {
                    phase = progress;
                }
                else
                {
                    phase = curve.Evaluate(progress);
                }

                // AngleAxis retains the chosen sweep direction, including arcs longer than 180 degrees
                angle += V(set, "SweepAngle", 120f).Float * phase;
            }

            Quaternion gripOffset = Quaternion.Euler(V(set, id + "GripOffset", Vector3.zero).GetVector3Value());

            target = frame * Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.Inverse(gripBasis) * gripOffset;

            return true;
        }

        private void UpdateSwing(CustomModuleSet set, AnimationDesignerSave save, float progress)
        {
            if (save == null) return;
            if (save.LatestAnimator == null) return;

            float blend = Mathf.Clamp01(GetEvaluatedBlend(set, progress));

            if (blend <= 0f) return;

            Transform root = save.LatestAnimator;

            poses.Clear();

            for (int i = 0; i < BoneCount(set); i++)
            {
                string id = BoneID(i);
                Transform bone = ResolveBone(set, id + "Path", root);

                if (bone == null) continue;
                if (bone == root) continue;

                bool duplicate = false;

                for (int p = 0; p < poses.Count; p++)
                {
                    if (poses[p].Bone != bone) continue;

                    duplicate = true;

                    break;
                }

                if (duplicate) continue;

                Quaternion target;
                float stability;

                if (!TryTarget(set, root, bone, id, progress, out target, out stability)) continue;

                float weight = blend * Mathf.Clamp01(V(set, id + "Blend", 1f).Float) * stability;

                if (weight <= 0f) continue;

                int depth = 0;

                for (Transform parent = bone.parent; parent != null; parent = parent.parent) depth++;

                poses.Add(new BonePose
                {
                    Bone = bone,
                    Depth = depth,
                    Rotation = Quaternion.Slerp(bone.rotation, target, weight)
                });
            }

            // Read all targets before writing, apply parents first so list order cannot change a child's target
            poses.Sort((a, b) => a.Depth.CompareTo(b.Depth));

            for (int i = 0; i < poses.Count; i++) poses[i].Bone.rotation = poses[i].Rotation;
        }

        public override void OnBeforeIKUpdate(float progress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnBeforeIKUpdate(progress, deltaTime, s, main, modules, set);

            if (Order(set) == EOrder.BeforeEverything) UpdateSwing(set, s, progress);
        }

        public override void OnInheritElasticnessUpdate(float progress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInheritElasticnessUpdate(progress, deltaTime, s, main, modules, set);

            if (Order(set) == EOrder.InheritElasticity) UpdateSwing(set, s, progress);
        }

        public override void OnInfluenceIKUpdate(float progress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnInfluenceIKUpdate(progress, deltaTime, s, main, modules, set);

            if (Order(set) == EOrder.AffectIK) UpdateSwing(set, s, progress);
        }

        public override void OnLastUpdate(float progress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnLastUpdate(progress, deltaTime, s, main, modules, set);

            if (Order(set) == EOrder.Last_Override) UpdateSwing(set, s, progress);
        }

        private void DrawValue(CustomModuleSet set, string id, object initial, string label, string tooltip)
        {
            ADVariable variable = V(set, id, initial);

            variable.DisplayName = label;
            variable.Tooltip = tooltip;

            variable.DrawGUI();
        }

        private Transform DrawBone(CustomModuleSet set, AnimationDesignerSave save, string id, string label)
        {
            Transform root = save.LatestAnimator;
            Transform previous = ResolveBone(set, id, root);
            Transform selected = previous;

            if (selectorSet == set && selectorID == id && Searchable.IsSetted)
            {
                selected = Searchable.Get<Transform>();
                selectorID = null;
            }

            EditorGUILayout.BeginHorizontal();
            selected = (Transform)EditorGUILayout.ObjectField(label, selected, typeof(Transform), true);

            if (GUILayout.Button(new GUIContent(FGUI_Resources.Tex_DownFold, "Choose a character bone"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(18)))
            {
                selectorSet = set;
                selectorID = id;

                AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", save.GetAllArmatureBonesList, AnimationDesignerWindow.GetMenuDropdownRect(), true);
            }

            EditorGUILayout.EndHorizontal();

            if (selected != previous)
            {
                if (selected == null || (root != null && selected.IsChildOf(root)))
                {
                    V(set, id, "").SetValue(selected == null ? "" : selected == root ? "." : AnimationUtility.CalculateTransformPath(selected, root));

                    GUI.changed = true;
                }
                else
                {
                    EditorGUILayout.HelpBox("Choose a bone belonging to the current character.", MessageType.Warning);
                }
            }

            string path = V(set, id, "").GetStringValue();

            if (selected == null && !string.IsNullOrEmpty(path))
            {
                EditorGUILayout.HelpBox("Bone not found: " + path, MessageType.Warning);

                if (GUILayout.Button("Clear Missing Bone"))
                {
                    V(set, id, "").SetValue("");

                    GUI.changed = true;
                }
            }

            return ResolveBone(set, id, root);
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (save == null) return;
            if (save.LatestAnimator == null) return;

            Undo.RecordObject(save, "Edit weapon swing rotation");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.HelpBox("Orient the blade in a cutting plane. Animated Arc gives a smooth rotation path; a zero Sweep Angle holds the rotation. Follow Hand aims outward from the pivot. Only selected bone rotations are written. Use the module Blend curve to limit correction to the attack.", MessageType.Info);

            GUILayout.Space(5);

            float previousLabelWidth = EditorGUIUtility.labelWidth;

            EditorGUIUtility.labelWidth = 110;
            EditorGUILayout.BeginHorizontal();
            V(set, "Mode", 0).SetValue((int)(SwingMode)EditorGUILayout.EnumPopup("Rotation Mode", Mode(set)));
            GUILayout.Space(5);
            EditorGUIUtility.labelWidth = 120;
            V(set, "Space", 0).SetValue((int)(ReferenceSpace)EditorGUILayout.EnumPopup("Reference Space", (ReferenceSpace)V(set, "Space", 0).GetIntValue()));
            EditorGUILayout.EndHorizontal();
            EditorGUIUtility.labelWidth = previousLabelWidth;

            GUILayout.Space(8);

            EditorGUILayout.BeginHorizontal();
            DrawValue(set, "ArcOrientation", Vector3.zero, "Arc Orientation", "Cutting plane in the chosen reference space: local Y is its normal, local Z is the initial blade direction.");

            if (Mode(set) == SwingMode.FollowHandAroundPivot)
            {
                GUILayout.Space(5);
                DrawBone(set, save, "Pivot", "Swing Pivot (optional)");
                DrawValue(set, "PivotOffset", Vector3.zero, "Pivot Local Offset", "Offset in pivot local space. With no pivot assigned, use the character root. A shoulder or chest bone is a useful starting point.");
            }

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(8);

            EditorGUILayout.BeginHorizontal();

            DrawValue(set, "StartAngle", 0f, Mode(set) == SwingMode.AnimatedArc ? "Start Angle" : "Radial Angle Offset", "Degrees around the cutting plane normal.");
            if (Mode(set) == SwingMode.AnimatedArc)
            {
                GUILayout.Space(5);
                DrawValue(set, "SweepAngle", 120f, "Sweep Angle", "Signed arc in degrees. Set to zero to hold the rotation. Negative values reverse the swing.");
            }

            EditorGUILayout.EndHorizontal();

            if (Mode(set) == SwingMode.AnimatedArc)
            {
                ADVariable curve = ArcProgress(set);

                curve.SetRangeHelperValue(new Vector4(0f, 0f, 1f, 1f));
                curve.DisplayName = "Arc Progress";
                curve.Tooltip = "X: normalized clip time. Y: fraction of Sweep Angle. Shape this separately from the module's influence curve.";

                curve.DrawGUI();
            }

            GUILayout.Space(12);

            int remove = -1;
            var selectedBones = new HashSet<Transform>();

            for (int i = 0; i < BoneCount(set); i++)
            {
                string id = BoneID(i);

                EditorGUILayout.BeginVertical(FGUI_Resources.BGInBoxStyle);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Bone " + (i + 1), EditorStyles.boldLabel, GUILayout.MaxWidth(70));

                previousLabelWidth = EditorGUIUtility.labelWidth;

                EditorGUIUtility.labelWidth = 80;
                Transform bone = DrawBone(set, save, id + "Path", "Hand / Bone");
                EditorGUIUtility.labelWidth = previousLabelWidth;

                FGUI_Inspector.RedGUIBackground();
                if (GUILayout.Button(FGUI_Resources.GUIC_Remove, FGUI_Resources.ButtonStyle, FGUI_Inspector._button_w20h18)) remove = i;
                FGUI_Inspector.RestoreGUIBackground();

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                if (bone != null && !selectedBones.Add(bone)) EditorGUILayout.HelpBox("Duplicate bone: only its first active entry is applied.", MessageType.Warning);
                if (bone == save.LatestAnimator) EditorGUILayout.HelpBox("Select a hand or another child bone. The character root is ignored.", MessageType.Warning);

                GUILayout.Space(5);

                EditorGUILayout.BeginHorizontal();
                V(set, id + "BladeAxis", (int)BoneAxis.Z).SetValue((int)(BoneAxis)EditorGUILayout.EnumPopup(new GUIContent("Blade Axis", "Hand local axis pointing from the grip toward the sword tip, before Grip Offset."), (BoneAxis)V(set, id + "BladeAxis", (int)BoneAxis.Z).GetIntValue()));
                GUILayout.Space(8);
                V(set, id + "EdgeAxis", (int)BoneAxis.X).SetValue((int)(BoneAxis)EditorGUILayout.EnumPopup(new GUIContent("Cutting Edge Axis", "Hand local axis toward the cutting edge. Positive sweep moves toward this direction. Must differ from Blade Axis."), (BoneAxis)V(set, id + "EdgeAxis", (int)BoneAxis.X).GetIntValue()));
                EditorGUILayout.EndHorizontal();

                Quaternion basis;
                bool valid = TryGripBasis(set, id, out basis);

                if (!valid) EditorGUILayout.HelpBox("Blade and cutting edge axes must be perpendicular. This entry is skipped.", MessageType.Warning);

                GUILayout.Space(5);

                V(set, id + "Blend", 1f).Float = EditorGUILayout.Slider("Bone Blend", V(set, id + "Blend", 1f).Float, 0f, 1f);

                GUILayout.Space(5);

                DrawValue(set, id + "GripOffset", Vector3.zero, "Grip Offset", "Additional local rotation for a weapon that is not aligned with the hand axes. Zero preserves exact axis alignment with the cutting plane.");

                bool enabled = GUI.enabled;

                GUI.enabled = enabled && bone != null && bone != save.LatestAnimator && valid;

                GUILayout.Space(8);

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button(new GUIContent("Match Grip To Current Pose", "For calibration, first set module Blend to zero and seek to a useful attack frame. Stores the local offset matching the displayed wrist rotation at this time.")))
                {
                    Quaternion target;
                    float stability;

                    if (TryTarget(set, save.LatestAnimator, bone, id, progress, out target, out stability))
                    {
                        Quaternion offset = Quaternion.Euler(V(set, id + "GripOffset", Vector3.zero).GetVector3Value());

                        V(set, id + "GripOffset", Vector3.zero).SetValue((offset * Quaternion.Inverse(target) * bone.rotation).eulerAngles);

                        GUI.changed = true;
                    }
                }

                GUILayout.Space(8);

                if (Mode(set) == SwingMode.AnimatedArc && GUILayout.Button(new GUIContent("Use Current Pose As Arc Start", "Sets the shared arc orientation from this bone, including its grip offset, and resets Start Angle. Set module Blend to zero before capturing a source pose.")))
                {
                    Quaternion offset = Quaternion.Euler(V(set, id + "GripOffset", Vector3.zero).GetVector3Value());
                    Quaternion frame = Quaternion.Inverse(SpaceRotation(set, save.LatestAnimator)) * bone.rotation * Quaternion.Inverse(offset) * basis;

                    V(set, "ArcOrientation", Vector3.zero).SetValue(frame.eulerAngles);
                    V(set, "StartAngle", 0f).Float = 0f;

                    GUI.changed = true;
                }

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                GUI.enabled = enabled;
                EditorGUILayout.EndVertical();

                GUILayout.Space(3);
            }

            if (remove >= 0)
            {
                int count = BoneCount(set);

                set.ModuleVariables.RemoveAll(v => v.ID.StartsWith(BoneID(remove), System.StringComparison.Ordinal));

                for (int i = remove + 1; i < count; i++)
                {
                    string prefix = BoneID(i);

                    foreach (ADVariable variable in set.ModuleVariables)
                        if (variable.ID.StartsWith(prefix, System.StringComparison.Ordinal)) variable.ID = BoneID(i - 1) + variable.ID.Substring(prefix.Length);
                }

                V(set, "BoneCount", 1).SetValue(count - 1);
                selectorID = null;

                GUI.changed = true;
            }

            GUILayout.Space(10);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(50);
            if (GUILayout.Button(new GUIContent(" + Add Bone", FGUI_Resources.Tex_Bone)))
            {
                V(set, "BoneCount", 1).SetValue(BoneCount(set) + 1);

                GUI.changed = true;
            }

            GUILayout.Space(50);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            DrawValue(set, "ShowGuide", true, "Show Scene Guide", "Cyan: orientation arc. Yellow: target blade and edge. Green: current blade. Guide length is for display only.");

            V(set, "GuideLength", 0.8f).Float = Mathf.Max(0.01f, EditorGUILayout.FloatField("Guide Blade Length", V(set, "GuideLength", 0.8f).Float));

            GUILayout.Space(5);

            V(set, "Update Order:", (int)EOrder.Last_Override).SetValue((int)(EOrder)EditorGUILayout.EnumPopup("Execution Order", Order(set)));

            if (Order(set) == EOrder.AffectIK) EditorGUILayout.HelpBox("Affect IK runs only when IK is enabled and may be overwritten by the IK solver. Last Override is recommended for final wrist orientation.", MessageType.Info);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(save);

                SceneView.RepaintAll();
            }
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            if (S == null) return;
            if (S.LatestAnimator == null) return;
            if (!V(set, "ShowGuide", true).GetBoolValue()) return;

            Transform root = S.LatestAnimator;
            Color color = Handles.color;
            float length = Mathf.Max(0.01f, V(set, "GuideLength", 0.8f).Float);
            Quaternion frame = ArcFrame(set, root);

            for (int i = 0; i < BoneCount(set); i++)
            {
                string id = BoneID(i);
                Transform bone = ResolveBone(set, id + "Path", root);

                if (bone == null) continue;
                if (bone == root) continue;

                Quaternion target, basis;
                float stability;

                if (!TryGripBasis(set, id, out basis)) continue;
                if (!TryTarget(set, root, bone, id, progress, out target, out stability)) continue;

                Quaternion offset = Quaternion.Euler(V(set, id + "GripOffset", Vector3.zero).GetVector3Value());

                // The guide represents the calibrated weapon axes, including a non-axis-aligned grip
                Vector3 blade = Quaternion.Inverse(offset) * (basis * Vector3.forward);
                Vector3 edge = Quaternion.Inverse(offset) * (basis * Vector3.right);
                Vector3 position = bone.position;

                Handles.color = new Color(0.2f, 0.85f, 1f, 0.7f);

                if (Mode(set) == SwingMode.AnimatedArc)
                {
                    Handles.DrawWireArc(position, frame * Vector3.up, frame * (Quaternion.AngleAxis(V(set, "StartAngle", 0f).Float, Vector3.up) * Vector3.forward), V(set, "SweepAngle", 120f).Float, length);
                }
                else
                {
                    Vector3 pivot = PivotPosition(set, root);
                    Vector3 normal = frame * Vector3.up;

                    // Center the guide circle at the hand's height relative to the cutting plane
                    Vector3 center = pivot + normal * Vector3.Dot(position - pivot, normal);

                    Handles.DrawWireDisc(center, normal, Vector3.Distance(center, position));
                    Handles.DrawDottedLine(pivot, position, 4f);
                }

                Handles.color = new Color(1f, 0.8f, 0.15f, 0.9f);
                Handles.DrawLine(position, position + target * blade * length);
                Handles.DrawLine(position + target * blade * length * 0.6f, position + target * blade * length * 0.6f + target * edge * length * 0.25f);
                Handles.color = new Color(0.3f, 1f, 0.35f, 0.8f);
                Handles.DrawLine(position, position + bone.rotation * blade * length);
            }

            Handles.color = color;
        }
    }
}
