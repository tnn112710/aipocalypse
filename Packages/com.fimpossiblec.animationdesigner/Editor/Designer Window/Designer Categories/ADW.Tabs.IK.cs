using FimpossibleC.AnimationDesignerInternal;
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {

        #region GUI Related

        [SerializeField] int _sel_ikLimb = -1;
        public static ADClipSettings_IK IKettingsCopyFrom = null;

        internal void DrawOtherGroundingLegButton(AnimationDesignerSave save, ADArmatureLimb limb, ADClipSettings_IK settings)
        {
            int side = GetGroundingLegSide(save, limb, settings);
            ADArmatureLimb opposite = null;

            if (side != 0)
            {
                foreach (ADArmatureLimb candidate in save.Limbs)
                {
                    if (candidate == limb) continue;
                    if (settings.GetIKSettingsForLimb(candidate, save).IKType != ADClipSettings_IK.IKSet.EIKType.FootIK) continue;
                    if (GetGroundingLegSide(save, candidate, settings) != -side) continue;

                    opposite = candidate;
                    break;
                }
            }

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && opposite != null;
            string label = side < 0 ? " Select Right Leg" : side > 0 ? " Select Left Leg" : " Select Other Leg";
            bool clicked = GUILayout.Button(new GUIContent( label, ADGUIResources.Tex_Symmetry), EditorStyles.miniButton, GUILayout.Width(132f));
            GUI.enabled = previousEnabled;

            if (!clicked) return;

            settings.GetIKSettingsForLimb(opposite, save).LegGrounding = ADClipSettings_IK.IKSet.ELegGroundingView.Analyze;
            _sel_ikLimb = save.Limbs.IndexOf(opposite);
            GUI.FocusControl(null);
            Repaint();
        }

        static int GetGroundingLegSide(AnimationDesignerSave save, ADArmatureLimb limb, ADClipSettings_IK settings)
        {
            if (!save.LatestAnimator) return 0;
            if (limb.Bones.Count == 0) return 0;

            Animator animator = save.LatestAnimator.GetComponent<Animator>();

            if (animator && animator.isHuman)
            {
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                Transform right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);

                foreach (ADBoneID bone in limb.Bones)
                {
                    if (!bone.T) continue;
                    if (bone.T == left) return -1;
                    if (bone.T == right) return 1;
                }
            }

            var analysis = settings.GetIKSettingsForLimb(limb, save).FootDataAnalyze;
            float x = analysis != null && analysis.analyzed ? analysis.ReferenceFootLocalX : 0f;

            if (Mathf.Abs(x) < 0.0001f && limb.FirstBone.T) x = save.LatestAnimator.InverseTransformPoint(limb.FirstBone.T.position).x;
            if (Mathf.Abs(x) < 0.0001f) return 0;

            return x < 0f ? -1 : 1;
        }

        [System.NonSerialized] private string copiedIKLimbSettings;

        /// <summary> Show copy, paste and reset actions for this limb's IK settings </summary>
        private void ShowIKLimbSettingsMenu(ADClipSettings_IK setup, ADArmatureLimb limb)
        {
            AnimationDesignerSave save = S;

            if (!save) return;
            if (limb == null) return;

            ADClipSettings_IK.IKSet target = setup.GetIKSettingsForLimb(limb, save);
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy settings"), false, () =>
            {
                ADClipSettings_IK.IKSet snapshot = target.Copy();
                snapshot.FootDataAnalyze = null;

                copiedIKLimbSettings = JsonUtility.ToJson(snapshot);
            });

            if (string.IsNullOrEmpty(copiedIKLimbSettings)) menu.AddDisabledItem(new GUIContent("Paste settings"));
            else
            {
                menu.AddItem(new GUIContent("Paste settings"), false, () =>
                {
                    ApplyIKLimbSettings(save, setup, limb, target, false);
                });
            }

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reset settings"), false, () =>
            {
                ApplyIKLimbSettings(save, setup, limb, target, true);
            });

            AddLimbOrderMenu(menu, save, limb);
            menu.ShowAsContext();
        }

        /// <summary> Apply an independent settings copy while retaining the destination limb identity </summary>
        private void ApplyIKLimbSettings(AnimationDesignerSave save, ADClipSettings_IK setup, ADArmatureLimb limb, ADClipSettings_IK.IKSet target, bool reset)
        {
            if (!save) return;
            if (S != save) return;
            if (!save.Limbs.Contains(limb)) return;

            int index = setup.LimbIKSetups.IndexOf(target);

            if (index < 0) return;

            ADClipSettings_IK.IKSet replacement = new ADClipSettings_IK.IKSet();

            if (!reset) JsonUtility.FromJsonOverwrite(copiedIKLimbSettings, replacement);

            replacement.ID = target.ID;
            replacement.Index = target.Index;

            if (!reset)
            {
                replacement.FootDataAnalyze = target.FootDataAnalyze;
                replacement.IKType = target.IKType;
                replacement.UseAlternateExecutionIndex = target.UseAlternateExecutionIndex;
                replacement.AlternateExecutionIndex = target.AlternateExecutionIndex;
            }
            else
            {
                replacement.IKType = target.IKType;
            }

            replacement.requestReinitialize = true;
            replacement.RefreshMod(save, _anim_MainSet);

            if (EnableUndo) Undo.RecordObject(save, reset ? "Reset IK Limb Settings" : "Paste IK Limb Settings");

            setup.LimbIKSetups[index] = replacement;

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        void DrawIKTab()
        {
            if (isReady == false) { EditorGUILayout.HelpBox("First prepare Armature", MessageType.Info); return; }

            if (TargetClip == null)
            {
                EditorGUILayout.HelpBox("Animation Clip is required", MessageType.Info);
                return;
            }

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();

            _anim_MainSet.TurnOnIK = EditorGUILayout.Toggle(_anim_MainSet.TurnOnIK, GUILayout.Width(24));

            if (_anim_MainSet.TurnOnIK == false) GUI.enabled = false;

            DrawTargetClipField("IK Configuration For:", true);

            ADClipSettings_IK setup = S.GetSetupForClip(S.IKSetupsForClips, TargetClip, SelectedSetupHash);

            EditorGUILayout.EndHorizontal();


            _LimbsRefresh();

            ADInspectorGUI.DrawUILine(0.3f, 0.5f, 1, 8, 0.975f);
            GUILayout.Space(6);

            if (_anim_MainSet.TurnOnIK == true)
            {

                #region Refresh Coloring

                for (int i = 0; i < S.Limbs.Count; i++)
                {
                    var set = setup.GetIKSettingsForLimb(S.Limbs[i], S);

                    if (set.Enabled == false)
                        S.Limbs[i].GizmosBlend = 0.0f;
                    else
                        S.Limbs[i].GizmosBlend = set.Blend;
                }

                #endregion


                var limbsList = S.GetLimbsExecutionList(setup.LimbIKSetups);
                StartUndoCheckFor(this, ": IK Limbs");
                DrawSelectorGUI(limbsList, ref _sel_ikLimb, 18, position.width - 22, -1, onRightClick: limb => ShowIKLimbSettingsMenu(setup, limb));
                EndUndoCheckFor(this);

                if (_sel_ikLimb > -1)
                    if (Limbs.ContainsIndex(_sel_ikLimb, true))
                    {
                        var selectedLimb = Limbs[_sel_ikLimb];
                        var settings = setup.GetIKSettingsForLimb(selectedLimb, S);

                        GUILayout.Space(3);
                        EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);

                        StartUndoCheck(": IK");

                        DrawNullTweakGUI(selectedLimb, _sel_ikLimb);

                        settings.DrawTopGUI(selectedLimb.GetName, animationProgress);
                        settings.DrawParamsGUI(animationProgress, selectedLimb, _anim_MainSet, S, setup);
                        //settings.DrawIKHipsParameters(selectedLimb, _anim_MainSet, S);

                        EndUndoCheck();

                        EditorGUILayout.EndVertical();

                    }
                    else
                    {
                        GUILayout.Space(8);
                        EditorGUILayout.HelpBox("No Limb Selected for IK Settings", MessageType.Info);
                        GUILayout.Space(3);
                    }


                ADInspectorGUI.DrawUILine(0.5f, 0.4f, 1, 20, 0.975f);
                ADClipSettings_IK.IKSet.DrawIKHipsParameters(animationProgress, _anim_MainSet, S);
                ADInspectorGUI.DrawUILine(0.5f, 0.4f, 1, 4, 0.975f);
                GUILayout.Space(5);

            }
            else
            {
                EditorGUILayout.HelpBox("All IK is turned Off!", MessageType.None);
                GUILayout.Space(5);
            }

            EditorGUILayout.EndVertical();

            IK_DrawTooltipField();

            EditorGUILayout.BeginVertical(); // To Avoid error for ending vertical

        }

        #endregion


        #region Gizmos Related

        /// <summary> Draw editable IK targets without requiring a selected IK limb </summary>
        internal void DrawEnabledIKTargetHandles(AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_IK ik, float progress)
        {
            if (isBaking) return;
            if (!save || !save.LatestAnimator) return;
            if (main == null || !main.TurnOnIK) return;
            if (ik == null) return;
            if (Tools.current != Tool.Move && Tools.current != Tool.Rotate) return;

            Transform root = save.LatestAnimator;

            foreach (var settings in ik.LimbIKSetups)
            {
                if (settings == null || !settings.Enabled) continue;

                ADArmatureLimb limb = save.Limbs.Find(candidate => candidate != null && candidate.GetIndex == settings.Index);

                if (limb == null || limb.Bones.Count == 0) continue;
                if (limb.LastBone == null || !limb.LastBone.T) continue;
                if (limb.GetIKBlending(settings, progress, 1f) <= 0f) continue;

                DrawIKTargetHandle(save, root, limb, settings, progress);
            }
        }

        void DrawIKTargetHandle(AnimationDesignerSave save, Transform root, ADArmatureLimb limb, ADClipSettings_IK.IKSet settings, float progress)
        {
            bool rotate = Tools.current == Tool.Rotate;
            var point = settings.UseMultiStillPoints ? settings._SelectedStillPoint : null;
            float stillWeight = rotate ? settings.IKRotStillMul : settings.IKPosStillMul;
            if (rotate && point != null) stillWeight = settings.IKPosStillMul * point.rotationBlend;

            float offsetWeight = rotate ? settings.IKRotOffMul : settings.IKPosOffMul;
            bool still = stillWeight > 0f && (!settings.UseMultiStillPoints || point != null);

            if (settings.LatelyAdjusted == ADClipSettings_IK.IKSet.EWasAdjusted.Offset && offsetWeight > 0f) still = false;
            if (!still && offsetWeight <= 0f) return;
            if (rotate && settings.IKRotationBlend <= 0f) return;

            Matrix4x4 positionSpace = settings.GetStillPositionSpace(root, out _);
            Quaternion rotationSpace = settings.GetStillRotationSpace(root);
            Vector3 position = limb._LatestIKPos;
            Quaternion rotation = limb._LatestIKRot;
            Quaternion offsetBasis = root.rotation;

            if (still)
            {
                if (!rotate || settings.IKPosStillMul > 0f)
                {
                    Vector3 stillPosition = point != null ? point.pos : settings.IKStillPosition;
                    position = positionSpace.MultiplyPoint3x4(stillPosition);
                }

                rotation = rotationSpace * Quaternion.Euler(point != null ? point.rot : settings.IKStillRotation);
            }
            else if (rotate)
            {
                Quaternion offset = Quaternion.Euler(settings.IKRotationOffset);
                float weight = settings.IKRotOffMul * settings.IKRotOffEvaluate.EvaluateWithTimeOffset(progress);

                if (settings.FixedAxisRotation)
                {
                    rotation = root.rotation * offset;
                }
                else
                {
                    offsetBasis = limb._LatestIKRot * Quaternion.Inverse(Quaternion.SlerpUnclamped(Quaternion.identity, offset, weight));
                    rotation = offsetBasis * offset;
                }
            }

            Matrix4x4 previousMatrix = Handles.matrix;
            Handles.matrix = Matrix4x4.identity;
            EditorGUI.BeginChangeCheck();
            Vector3 editedPosition = position;
            Quaternion editedRotation = rotation;

            if (rotate) editedRotation = ADHandles.RotationHandle(rotation, position, 0.65f, worldScale: true);
            else editedPosition = ADHandles.PositionHandle(position, Tools.pivotRotation == PivotRotation.Local ? root.rotation : Quaternion.identity, 0.65f, worldScale: true);

            bool changed = EditorGUI.EndChangeCheck();
            Handles.matrix = previousMatrix;

            if (!changed) return;

            if (EnableUndo) Undo.RecordObject(save, "Edit IK Target");

            if (rotate)
            {
                Vector3 angles = (Quaternion.Inverse(still ? rotationSpace : offsetBasis) * editedRotation).eulerAngles;

                if (!still) settings.IKRotationOffset = angles;
                else if (point != null) point.rot = angles;
                else settings.IKStillRotation = angles;
            }
            else if (still)
            {
                Vector3 local = positionSpace.inverse.MultiplyPoint3x4(editedPosition);

                if (point != null) point.pos = local;
                else settings.IKStillPosition = local;
            }
            else
            {
                float weight = settings.IKPosOffMul * settings.IKPosOffEvaluate.EvaluateWithTimeOffset(progress);

                if (Mathf.Abs(weight) > 0.0001f) settings.IKPositionOffset += root.InverseTransformVector(editedPosition - position) / weight;
            }

            save._SetDirty();
            ScrubKeyframe(CurrentKeyframeIndex);
            Repaint();
        }

        void _Gizmos_IKCategory()
        {
            if (_sel_ikLimb == -1)
            {
                DrawEnabledIKTargetHandles(S, _anim_MainSet, _anim_ikSet, animationProgress);

                return;
            }

            if (_sel_ikLimb != -1)
            {
                if (Limbs.ContainsIndex(_sel_ikLimb, true) == false) return;

                var limb = Limbs[_sel_ikLimb];
                if (limb == null) return;

                ADClipSettings_IK.IKSet ikSet = null;
                if (_anim_ikSet != null) ikSet = _anim_ikSet.GetIKSettingsForLimb(limb, S);
                bool isGroundingSet = false;

                float visMul = 1f;
                if (ikSet != null)
                {
                    isGroundingSet = ikSet.IsLegGroundingMode;
                    if (isGroundingSet) visMul = 0.4f;
                }

                Handles.color = new Color(0.8f, 0.8f, 0.1f, 0.3f * visMul + timeSin01 * 0.3f);
                limb.DrawGizmos(0.65f * visMul + timeSin01 * 0.2f);

                if (limb.Bones != null) if (limb.Bones[0].T != null)
                    {
                        float len = Vector3.Distance(limb.Bones[0].pos, limb.Bones[limb.Bones.Count - 1].pos);
                        Handles.DrawDottedLine(limb.Bones[0].pos, limb.Bones[limb.Bones.Count - 1].pos, 2f);

                        if (isGroundingSet)
                        {
                            #region IK Leg Grounding Gizmos

                            if (ikSet.LegGrounding == ADClipSettings_IK.IKSet.ELegGroundingView.Analyze)
                            {
                                if (ikSet.WasAnalyzed)
                                {
                                    if (limb.Bones[0].T)
                                    {
                                        ikSet.RefreshGizmosBuffers();


                                        Transform animT = latestAnimator.transform;
                                        Vector3 guidePos = animT.position + animT.up * ikSet.FootDataAnalyze.LowestFootCoords.y;
                                        Handles.color = new Color(1f, 1f, 1f, 0.075f);
                                        Handles.DrawDottedLine(guidePos + animT.forward, guidePos - animT.forward, 2f);
                                        Handles.color = new Color(.7f, .37f, 0.15f, 0.5f);
                                        guidePos.y = animT.position.y;
                                        Handles.DrawDottedLine(guidePos + animT.forward, guidePos - animT.forward, 2f);


                                        Handles.color = new Color(1f, 1f, 1f, 1f);
                                        ikSet.DrawHellFootDetectionMask(_anim_MainSet, limb, ikSet.HeelGroundedTreshold, ikSet.ToesGroundedTreshold, 0.5f + timeSin01 * 0.2f, 0.7f - timeSin01 * 0.2f);

                                        if (ikSet.FootDataAnalyze._latestHeelTesh != ikSet.HeelGroundedTreshold ||
                                            ikSet.FootDataAnalyze._latestToesTesh != ikSet.ToesGroundedTreshold)
                                        {
                                            Handles.color = new Color(1f, 1f, 0.4f, 0.75f);
                                            ikSet.DrawHellFootDetectionMask(_anim_MainSet, limb, ikSet.FootDataAnalyze._latestHeelTesh, ikSet.FootDataAnalyze._latestToesTesh, 0.1f, 0.1f);
                                        }


                                        ikSet.DrawFootGroundingAnalyzeGizmos(animationProgress, limb);

                                        #region Display ghosting of other IK grounding setups

                                        for (int i = 0; i < _anim_ikSet.LimbIKSetups.Count; i++)
                                        {
                                            if (i == _sel_ikLimb) continue;
                                            if (Limbs.ContainsIndex(i, true) == false) continue;
                                            var oLimb = Limbs[i];
                                            var oIk = _anim_ikSet.GetIKSettingsForLimb(oLimb, S);
                                            if (oIk.IsLegGroundingMode == false) continue;
                                            oIk.DrawFootGroundingAnalyzeGizmos(animationProgress, oLimb, 0.375f);
                                        }

                                        #endregion


                                    }
                                    else
                                    {
                                        UnityEngine.Debug.Log("[Animation Designer] No bones in limb!");
                                    }
                                }
                            }
                            else if (ikSet.LegGrounding == ADClipSettings_IK.IKSet.ELegGroundingView.Processing)
                            {


                                ikSet.DrawFootGroundingAnalyzeGizmos(animationProgress, limb, 0.425f);

                                #region Display ghosting of other IK grounding setups

                                for (int i = 0; i < _anim_ikSet.LimbIKSetups.Count; i++)
                                {
                                    if (i == _sel_ikLimb) continue;
                                    if (Limbs.ContainsIndex(i, true) == false) continue;
                                    var oLimb = Limbs[i];
                                    var oIk = _anim_ikSet.GetIKSettingsForLimb(oLimb, S);
                                    if (oIk.IsLegGroundingMode == false) continue;
                                    oIk.DrawFootGroundingAnalyzeGizmos(animationProgress, oLimb, 0.375f);
                                }

                                #endregion

                                if (ikSet.IKHintOffset != Vector3.zero)
                                {
                                    Handles.DrawDottedLine(limb._LatestHintPos, limb.Bones[1].pos, 4f);
                                    Handles.RectangleHandleCap(0, limb._LatestHintPos, Quaternion.identity, len * 0.14f, EventType.Repaint);
                                }

                            }

                            #endregion
                        }
                        else
                        {

                            #region Regular IK Gizmos Controls

                            if (_anim_ikSet != null)
                            {

                                Handles.SphereHandleCap(0, limb._LatestIKPos, Quaternion.identity, len * 0.065f, EventType.Repaint);
                                Handles.CircleHandleCap(0, limb._LatestIKPos, limb._LatestIKRot, len * 0.14f, EventType.Repaint);


                                if (ikSet.IKType != ADClipSettings_IK.IKSet.EIKType.ChainIK)
                                {
                                    Handles.DrawDottedLine(limb._LatestHintPos, limb.Bones[1].pos, 4f);
                                    Handles.RectangleHandleCap(0, limb._LatestHintPos, Quaternion.identity, len * 0.14f, EventType.Repaint);
                                }


                                bool positionForStillPoints = false;
                                if (ikSet.UseMultiStillPoints)
                                {
                                    if (ikSet._SelectedStillPoint != null) positionForStillPoints = true;
                                }

                                if (positionForStillPoints)
                                {
                                    var p = ikSet._SelectedStillPoint;
                                    if (p != null)
                                    {
                                        Matrix4x4 positionSpace = ikSet.GetStillPositionSpace(latestAnimator, out _);
                                        Vector3 prePos = positionSpace.MultiplyPoint3x4(p.pos);

                                        float scale = 0.24f;
                                        if (currentMecanim) if (currentMecanim.isHuman) scale = Mathf.Clamp(currentMecanim.humanScale * 0.14f, 0.175f, 1f);

                                        Vector3 newPos = ADHandles.PositionHandle(prePos, Quaternion.identity, scale);

                                        if (Vector3.Distance(prePos, newPos) > 0.001f) p.pos = positionSpace.inverse.MultiplyPoint3x4(newPos);
                                    }
                                }
                                else
                                {
                                    if (ikSet.LatelyAdjusted == ADClipSettings_IK.IKSet.EWasAdjusted.Offset)
                                    {
                                        if (playPreview == false)
                                            if (ikSet.IKPositionOffset != Vector3.zero)
                                                if (ikSet.IKPosOffMul > 0.001f)
                                                    if (ikSet.LastUsedProcessor != null)
                                                    {
                                                        Vector3 prePos = Vector3.zero;
                                                        prePos = limb.LastBone.pos;

                                                        float scale = 0.24f;

                                                        Handles.color = new Color(0.2f, 1f, 0.4f, 1f);
                                                        Vector3 newPos = ADHandles.PositionHandle(prePos, Quaternion.identity, scale, false, true, false);
                                                        Handles.color = Color.white;

                                                        if ((prePos - newPos).sqrMagnitude > 0.0001f)
                                                        {
                                                            //root.TransformVector(IKPositionOffset) * IKPosOffMul * IKPosOffEvaluate.EvaluateWithTimeOffset(progr)
                                                            ikSet.IKPositionOffset += Ar.LatestAnimator.InverseTransformVector(newPos - prePos);
                                                        }
                                                    }
                                    }
                                    else
                                    {
                                        if (ikSet.IKPosStillMul > 0f)
                                        {
                                            Matrix4x4 positionSpace = ikSet.GetStillPositionSpace(latestAnimator, out _);
                                            Vector3 prePos = positionSpace.MultiplyPoint3x4(ikSet.IKStillPosition);

                                            float scale = 0.24f;
                                            if (currentMecanim) if (currentMecanim.isHuman) scale = Mathf.Clamp(currentMecanim.humanScale * 0.14f, 0.175f, 1f);

                                            Vector3 newPos = ADHandles.PositionHandle(prePos, Quaternion.identity, scale);

                                            if (Vector3.Distance(prePos, newPos) > 0.001f) ikSet.IKStillPosition = positionSpace.inverse.MultiplyPoint3x4(newPos);
                                        }
                                    }

                                }
                            }

                            #endregion

                        }

                    }
            }
        }

        #endregion


        #region Update Loop Related

        void _Update_IKCategory()
        {
            IK_UpdateTooltips();
        }

        #endregion


        #region Tip Field


        float _tip_ik_alpha = 0f;
        string _tip_ik = "";
        float _tip_ik_elapsed = -4f;
        int _tip_ik_index = 0;

        void IK_DrawTooltipField()
        {
            if (_tip_ik_alpha > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, _tip_ik_alpha);
                EditorGUILayout.LabelField(_tip_ik, EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
                GUI.color = preGuiC;
            }
            else
                EditorGUILayout.LabelField(" ", EditorStyles.centeredGreyMiniLabel, GUILayout.Height(30));
        }


        void IK_UpdateTooltips()
        {
            _tip_ik_elapsed += dt;

            if (_tip_ik == "") Tooltip_CheckIKText();

            if (_tip_ik_elapsed > 0f)
            {
                if (_tip_ik_elapsed < 8f)
                {
                    _tip_ik_alpha = Mathf.Lerp(_tip_ik_alpha, 1f, dt * 3f);
                }
                else
                {
                    _tip_ik_alpha = Mathf.Lerp(_tip_ik_alpha, -0.05f, dt * 6f);
                }

                if (_tip_ik_elapsed > 16f)
                {
                    _tip_ik_elapsed = -4f;
                    _tip_ik_alpha = 0f;
                    Tooltip_CheckIKText();
                }
            }
        }

        void Tooltip_CheckIKText()
        {
            if (_tip_ik_index == 0) _tip_ik = "Some IK algorithms require a correct T-pose to work";
            else if (_tip_ik_index == 1) _tip_ik = "Use IK to soften arm swings in walk animations.\nTry a fixed position and set IK Blend to about 40%";
            else if (_tip_ik_index == 2) _tip_ik = "Right-click a category button to toggle Focus Mode";
            else if (_tip_ik_index == 3) _tip_ik = "When adjusting Foot Grounding IK, pause the animation preview\nand scrub the timeline to inspect IK at each frame";

            _tip_ik_index += 1;
            if (_tip_ik_index == 4) _tip_ik_index = 0;
        }

        #endregion

    }

}