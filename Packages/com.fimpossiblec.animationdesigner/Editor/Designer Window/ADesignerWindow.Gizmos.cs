using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {
        bool drawGizmos = true;
        bool drawModsGizmos = true;

        bool ShowSkeletonGizmos => Transport.drawGizmos;
        bool ShowModifierGizmos => Transport.drawModsGizmos;

        void RepaintGizmoViews()
        {
            AnimationDesignerWindow owner = Transport;
            owner.Repaint();

            foreach (var secondary in owner.SecondaryWindows)
            {
                if (secondary) secondary.Repaint();
            }

            SceneView.RepaintAll();
        }

        public static bool drawGUIGosting { get { return true;/* Get.drawModsGizmos;*/ } }

        void DrawScreenGUI() { }

        void DrawHandles(Camera c)
        {
            if (!DisplaySave) return;
            if (S.Armature == null) return;
            if (S.Armature.RootBoneReference == null) return;
            if (!S.SkelRootBone) return;
            if (!S.ReferencePelvis) return;
            if (!isReady) return;

            Handles.color = new Color(0.2f, 0.9f, 0.7f, GetCategorySkelAlpha());

            // The skeleton and reference circle are visual only. Section handles also process picking and dragging
            if (Event.current.type == EventType.Repaint)
            {
                if (Category != ECategory.IK) Gizmos_DrawRefCircle();
                if (ShowSkeletonGizmos) Gizmos_DrawSkeleton();
            }

            if (ShowModifierGizmos) Gizmos_SectionsGizmos();

            Repaint();
        }


        void Gizmos_DrawRefCircle()
        {
            Handles.DrawWireDisc(S.SkelRootBone.position, S.T.up, S.ScaleRef);
        }


        [System.NonSerialized] Vector3[] skeletonLines = System.Array.Empty<Vector3>();

        void Gizmos_DrawSkeleton()
        {
            Handles.DrawDottedLine(S.SkelRootBone.position, S.ReferencePelvis.position, 2f);

            var bones = S.Armature.BonesSetup;
            int count = 0;

            for (int i = 1; i < bones.Count; i++)
            {
                Transform bone = bones[i].TempTransform;

                if (!bone) break;

                Transform parent = bone.parent;

                if (!parent) continue;

                // Five line segments per bone, with the same outline as ADHandles.DrawBoneHandle
                if (count == skeletonLines.Length) System.Array.Resize(ref skeletonLines, (bones.Count - 1) * 10);

                Vector3 from = parent.position;
                Vector3 to = bone.position;
                Vector3 direction = to - from;
                float radius = direction.magnitude / 7f;
                Vector3 axis = direction.normalized;
                Quaternion rotation = direction == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(direction, axis);
                Vector3 center = from + axis * (radius * 0.75f);
                Vector3 side = rotation * Vector3.right * radius;

                skeletonLines[count++] = from;
                skeletonLines[count++] = to;
                skeletonLines[count++] = to;
                skeletonLines[count++] = center + side;
                skeletonLines[count++] = from;
                skeletonLines[count++] = center + side;
                skeletonLines[count++] = to;
                skeletonLines[count++] = center - side;
                skeletonLines[count++] = from;
                skeletonLines[count++] = center - side;
            }

            if (count == 0) return;
            if (count != skeletonLines.Length) System.Array.Resize(ref skeletonLines, count);

            Handles.DrawLines(skeletonLines);
        }


        void Gizmos_SectionsGizmos()
        {
            switch (Category)
            {
                case ECategory.Setup: _Gizmos_SetupCategory(); break;
                case ECategory.IK: _Gizmos_IKCategory(); break;
                case ECategory.Modifiers: _Gizmos_ModsCategory(); break;
                case ECategory.Elasticity: _Gizmos_ElasticnessCategory(); break;
                case ECategory.Morphing: _Gizmos_MorphingCategory(); break;
                case ECategory.Custom: _Gizmos_ModulesCategory(); break;
            }
        }

        float GetCategorySkelAlpha()
        {
            switch (Category)
            {
                case ECategory.Setup: return 0.15f;
                case ECategory.IK: return 0.1f;
                case ECategory.Modifiers: return 0.1f;
                case ECategory.Elasticity: return 0.06f;
                case ECategory.Morphing: return 0.1f;
            }

            return 0.15f;
        }

        public static void GUIDrawFloatPercentage(ref float value, GUIContent label, int extraLabelWidth = 3, float ghostMultiplier = float.NaN)
        {
            EditorGUILayout.BeginHorizontal();

            float width = EditorStyles.label.CalcSize(label).x;

            EditorGUILayout.LabelField(label, GUILayout.Width(width + extraLabelWidth));
            value = ADFields.PercentContext(GUILayoutUtility.GetLastRect(), value);

            float sliderVal = GUILayout.HorizontalSlider(value, 0f, 1f/*, GUILayout.Width(140)*/);
            Rect sliderRect = GUILayoutUtility.GetLastRect();

            if (!float.IsNaN(ghostMultiplier)) DrawSliderProgress(sliderVal * ghostMultiplier, 0f, 0f, sliderRect);

            GUILayout.Space(4);

            float pre = Mathf.Round(sliderVal * 100f);
            float nvalue = ADFields.FloatField(Mathf.Round(sliderVal * 100f), GUILayout.Width(30));
            if (nvalue != pre) sliderVal = nvalue / 100f;

            value = sliderVal;

            EditorGUILayout.LabelField("%", GUILayout.Width(14));

            EditorGUILayout.EndHorizontal();
        }

        public static void GUIDrawFloatSeconds(string label, ref float value, float min, float max, string postFix = "sec", string tooltip = "")
        {
            EditorGUILayout.BeginHorizontal();
            if (string.IsNullOrEmpty(tooltip))
                value = ADFields.Slider(label, value, min, max);
            else
                value = ADFields.Slider(new GUIContent(label, tooltip), value, min, max);
            EditorGUILayout.LabelField(postFix, GUILayout.Width(26));
            EditorGUILayout.EndHorizontal();
        }



        public static void DrawBoneHandle(Vector3 from, Vector3 to, Vector3 forward, float fatness = 1f, float AA = 0f)
        {
            Vector3 dir = (to - from);
            float ratio = dir.magnitude / 7f; ratio *= fatness;
            float baseRatio = ratio * 0.75f;
            Quaternion rot = (dir == Vector3.zero ? rot = Quaternion.identity : rot = Quaternion.LookRotation(dir, forward));
            dir.Normalize();
            Handles.DrawLine(from, to);

            Vector3 p = from + dir * baseRatio;

            if (AA > 0f)
            {
                Handles.DrawAAPolyLine(AA, to, p + rot * Vector3.right * ratio);
                Handles.DrawAAPolyLine(AA, from, p + rot * Vector3.right * ratio);
                Handles.DrawAAPolyLine(AA, to, p - rot * Vector3.right * ratio);
                Handles.DrawAAPolyLine(AA, from, p - rot * Vector3.right * ratio);
            }
            else
            {
                Handles.DrawLine(to, p + rot * Vector3.right * ratio);
                Handles.DrawLine(from, p + rot * Vector3.right * ratio);
                Handles.DrawLine(to, p - rot * Vector3.right * ratio);
                Handles.DrawLine(from, p - rot * Vector3.right * ratio);
            }
        }

        public static void DrawBoneHandle(Vector3 from, Vector3 to, float fatness = 1f, bool faceCamera = false, float AA = 0f)
        {
            Vector3 forw = (to - from).normalized;

            if (faceCamera)
            {
                if (SceneView.lastActiveSceneView != null)
                    if (SceneView.lastActiveSceneView.camera)
                        forw = (to - SceneView.lastActiveSceneView.camera.transform.position).normalized;
            }

            DrawBoneHandle(from, to, forw, fatness, AA);
        }

    }

}