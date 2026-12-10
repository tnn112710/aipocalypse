using System;
using System.Collections.Generic;
using FimpossibleC.AnimationDesignerInternal;
using UnityEditor;
using UnityEngine;
using IKSet = FimpossibleC.AnimationDesigner.ADClipSettings_IK.IKSet;
using StillPoint = FimpossibleC.AnimationDesigner.ADClipSettings_IK.IKSet.StillPoint;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        [NonSerialized] IKSet copiedPositionSettings;
        [NonSerialized] IKSet copiedRotationSettings;

        internal void DrawIKModifyHeader(ref bool open, bool rotation, ADClipSettings_IK setup, IKSet target, ADArmatureLimb limb)
        {
            GUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
            string title = rotation ? "IK Rotation Modify" : "IK Position Modify";
            Texture icon = rotation ? ADGUIResources.Tex_Rotation : ADGUIResources.Tex_Movement;
            var header = new GUIContent("   " + ADGUIResources.GetFoldSimbol(open, 10, "►") + "    " + title, icon);
            Rect rect = GUILayoutUtility.GetRect(header, ADGUIResources.FoldStyle, GUILayout.Height(22));
            Event evt = Event.current;

            if (GUI.enabled && rect.Contains(evt.mousePosition) && (evt.type == EventType.ContextClick || (evt.type == EventType.MouseDown && evt.button == 1)))
            {
                GenericMenu menu = BuildIKModifyMenu(rotation, setup, target, limb);
                evt.Use();
                menu.ShowAsContext();
            }

            if (GUI.Button(rect, header, ADGUIResources.FoldStyle)) open = !open;
        }

        GenericMenu BuildIKModifyMenu(bool rotation, ADClipSettings_IK setup, IKSet target, ADArmatureLimb limb)
        {
            AnimationDesignerSave save = S;
            string channel = rotation ? "Rotation" : "Position";
            string settings = "IK " + channel + " Settings";
            string still = "Set IK Still " + channel;
            IKSet clipboard = rotation ? copiedRotationSettings : copiedPositionSettings;

            bool Current()
            {
                if (!save || S != save) return false;

                int index = AnimationDesignerSave.FindSetupIndexForClip(save.IKSetupsForClips, TargetClip, SelectedSetupHash);
                if (index < 0 || !ReferenceEquals(save.IKSetupsForClips[index], setup)) return false;

                return setup.LimbIKSetups.Contains(target) && save.Limbs.Contains(limb);
            }
            
            var menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy " + settings), false, () =>
            {
                if (!Current()) return;

                save.EnsureCurveTimeOffsets();
                var snapshot = new IKSet();
                CopyIKSection(save, target, snapshot, rotation);

                if (rotation) copiedRotationSettings = snapshot;
                else copiedPositionSettings = snapshot;
            });

            void Apply(IKSet source, string action)
            {
                if (!Current()) return;

                Undo.RegisterCompleteObjectUndo(save, action);
                save.EnsureCurveTimeOffsets();
                save.ForgetCurveTimeOffset(rotation ? target.IKRotOffEvaluate : target.IKPosOffEvaluate);
                save.ForgetCurveTimeOffset(rotation ? target.IKRotStillEvaluate : target.IKPosStillEvaluate);

                if (!rotation) save.ForgetCurveTimeOffset(target.AlignToEvaluate);

                CopyIKSection(save, source, target, rotation);
                if (!rotation) target.AlignTo.InitializeReference(save);

                save.RefreshCurveTimeOffsets();
                RefreshIKSection(save);
            }

            if (clipboard == null) 
                menu.AddDisabledItem(new GUIContent("Paste " + settings));
            else 
                menu.AddItem(new GUIContent("Paste " + settings), false, () => Apply(clipboard, "Paste " + settings));

            menu.AddItem(new GUIContent("Reset " + settings), false, () => Apply(new IKSet(), "Reset " + settings));

            menu.AddSeparator("");

            void Capture(bool world)
            {
                if (!Current() || !save.LatestAnimator) return;
                if (limb.Bones.Count == 0 || limb.LastBone == null || !limb.LastBone.T) return;

                Undo.RegisterCompleteObjectUndo(save, still);
                SetIKStillTarget(target, save.LatestAnimator, limb.LastBone.T, rotation, world, animationProgress);
                RefreshIKSection(save);
            }

            if (limb.Bones.Count > 0 && limb.LastBone != null && limb.LastBone.T && save.LatestAnimator)
            {
                menu.AddItem(new GUIContent(still), false, () => Capture(false));
                menu.AddItem(new GUIContent(still + " + World Space"), false, () => Capture(true));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent(still));
                menu.AddDisabledItem(new GUIContent(still + " + World Space"));
            }

            return menu;
        }

        static void CopyIKSection(AnimationDesignerSave save, IKSet source, IKSet target, bool rotation)
        {
            if (rotation)
            {
                target.IKRotationOffset = source.IKRotationOffset;
                target.FixedAxisRotation = source.FixedAxisRotation;
                target.IKRotOffMul = source.IKRotOffMul;
                target.IKRotOffEvaluate = CopyCurve(source.IKRotOffEvaluate);
                target.IKStillRotation = source.IKStillRotation;
                target.IKStillWorldRot = source.IKStillWorldRot;
                target.IKRotStillMul = source.IKRotStillMul;
                target.IKRotStillEvaluate = CopyCurve(source.IKRotStillEvaluate);
                target.IKRotationBlend = source.IKRotationBlend;

                return;
            }

            target.IKPositionOffset = source.IKPositionOffset;
            target.IKPosOffMul = source.IKPosOffMul;
            target.IKPosOffEvaluate = CopyCurve(source.IKPosOffEvaluate);
            target.IKHintOffset = source.IKHintOffset;
            target.IKStillPosition = source.IKStillPosition;
            target.IKStillWorldPos = source.IKStillWorldPos;
            target.IKPosStillEvaluate = CopyCurve(source.IKPosStillEvaluate);
            target.IKPosYOriginal = source.IKPosYOriginal;

            target.AlignTo = source.AlignTo != null ? source.AlignTo.Copy() : new ADTransformMemory();
            target.AlignTo.DisplayName = "Align To:";
            target.AlignToBlend = source.AlignToBlend;
            target.AlignToEvaluate = CopyCurve(source.AlignToEvaluate);
            target.AlignRotationToBlend = source.AlignRotationToBlend;
            target.AlignOffset = source.AlignOffset;
            target.OffsetWithPelvisBlend = source.OffsetWithPelvisBlend;

            target.UseMultiStillPoints = source.UseMultiStillPoints;
            target.CopyStillPositionBlendsFrom(source);
            target._SelectedStillPoint = null;
            target._DraggingStillPoint = null;
            target.MultiStillPoints = new List<StillPoint>();

            if (source.MultiStillPoints == null) return;

            foreach (StillPoint point in source.MultiStillPoints)
            {
                if (point != null) target.MultiStillPoints.Add(save.CloneSettingsWithCurveOffsets(point));
            }
        }

        static void SetIKStillTarget(IKSet target, Transform root, Transform bone, bool rotation, bool world, float progress)
        {
            target.LatelyAdjusted = IKSet.EWasAdjusted.Still;

            if (rotation)
            {
                bool rotationSpaceChanged = target.IKStillWorldRot != world;

                Quaternion previous = target.GetStillRotationSpace(root);

                target.IKStillWorldRot = world;

                Quaternion inverse = Quaternion.Inverse(target.GetStillRotationSpace(root));

                if (rotationSpaceChanged && target.MultiStillPoints != null)
                {
                    foreach (StillPoint point in target.MultiStillPoints)
                        point.rot = (inverse * previous * Quaternion.Euler(point.rot)).eulerAngles;
                }

                target.IKStillRotation = (inverse * bone.rotation).eulerAngles;
                target.IKRotStillMul = 1f;

                return;
            }

            bool spaceChanged = target.IKStillWorldPos != world;
            Matrix4x4 previousSpace = target.GetStillPositionSpace(root, out _);

            target.IKStillWorldPos = world;

            Matrix4x4 inverseSpace = target.GetStillPositionSpace(root, out _).inverse;

            if (spaceChanged && target.MultiStillPoints != null)
            {
                Matrix4x4 convert = inverseSpace * previousSpace;

                foreach (StillPoint point in target.MultiStillPoints) point.pos = convert.MultiplyPoint3x4(point.pos);
            }

            target.IKStillPosition = inverseSpace.MultiplyPoint3x4(bone.position);
            target.IKPosStillMul = 1f;

            if (!target.UseMultiStillPoints) return;

            if (target.MultiStillPoints == null) target.MultiStillPoints = new List<StillPoint>();

            StillPoint selected = target._SelectedStillPoint;

            if (selected == null || !target.MultiStillPoints.Contains(selected))
                selected = target.MultiStillPoints.Find(point => Mathf.Approximately(point.time, progress));

            if (selected == null)
            {
                Quaternion localRotation = Quaternion.Inverse(target.GetStillRotationSpace(root)) * bone.rotation;
                selected = new StillPoint(progress, target.IKStillPosition, localRotation) { rotationBlend = 0f };
                target.MultiStillPoints.Add(selected);
                target.RefreshMultiPointsTiming();
            }

            selected.pos = target.IKStillPosition;
            selected.positionBlend = 1f;
            target._SelectedStillPoint = selected;
        }

        void RefreshIKSection(AnimationDesignerSave save)
        {
            save._SetDirty();
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }
    }

}
