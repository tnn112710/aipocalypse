using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;
using ArmPose = FimpossibleC.AnimationDesigner.ADHumanoidPoseProbe.ArmPose;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Detects humanoid arm conversion risks and optionally redistributes arm twist. </summary>
    public class ADModule_HumanoidWristGuard : ADCustomModuleBase
    {
        public override string ModuleTitleName { get { return "Humanoid/Wrist Retarget Guard"; } }
        public override bool SupportBlending { get { return true; } }
        public enum GuardMode { DiagnoseOnly, RealignForearmTwist, RedistributeArmTwist }
        public enum HandSelection { Both, Left, Right }

        internal sealed class Report
        {
            internal ArmPose[] Before, After;
            internal readonly float[] AppliedTwist = new float[2];
            internal readonly float[] AppliedSwivel = new float[2];
            internal readonly bool[] CorrectionRejected = new bool[2];
            internal readonly bool[] MuscleJump = new bool[2];

            internal float Progress, PeakError, PeakErrorTime, PeakMuscle, PeakMuscleTime, PeakJump, PeakJumpTime;

            internal int Samples;
            internal AnimationClip Clip;
            internal Avatar Avatar;
            internal Transform Root;

            internal string Error;
        }

        private readonly Dictionary<CustomModuleSet, Report> reports = new Dictionary<CustomModuleSet, Report>();
        private ADHumanoidPoseProbe probe;

        private double lastUse;
        private string probeError;

        private Transform failedRoot;
        private Avatar failedAvatar;

        [System.NonSerialized] private bool ShowDiagnostics;

        private struct ArmBackup
        {
            private Transform upperArm, forearm, hand;
            private Quaternion upperLocal, forearmLocal, handLocal;

            internal ArmBackup(ArmPose arm)
            {
                forearm = arm.Forearm;
                hand = arm.Hand;
                upperArm = arm.UpperArm;
                upperLocal = upperArm.localRotation;
                forearmLocal = forearm.localRotation;
                handLocal = hand.localRotation;
            }

            internal void Restore()
            {
                if (upperArm != null) upperArm.localRotation = upperLocal;
                if (forearm != null) forearm.localRotation = forearmLocal;
                if (hand != null) hand.localRotation = handLocal;
            }
        }

        private ADVariable V(CustomModuleSet set, string id, object initial) { return GetVariable(id, set, initial); }

        private bool Selected(CustomModuleSet set, int side)
        {
            HandSelection selection = (HandSelection)V(set, "Hands", 0).GetIntValue();

            if (selection == HandSelection.Both) return true;

            if (selection == HandSelection.Left) return side == 0;

            return side == 1;
        }

        private void OnEnable()
        {
            EditorApplication.update += ReleaseIdleProbe;
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseProbe;
            EditorApplication.quitting += ReleaseProbe;
        }

        private void OnDisable()
        {
            EditorApplication.update -= ReleaseIdleProbe;
            AssemblyReloadEvents.beforeAssemblyReload -= ReleaseProbe;
            EditorApplication.quitting -= ReleaseProbe;
            ReleaseProbe();
            reports.Clear();
        }

        private void ReleaseIdleProbe()
        {
            if (EditorApplication.timeSinceStartup - lastUse > 10d) ReleaseProbe();
        }

        private void ReleaseProbe()
        {
            if (probe != null) { probe.Dispose(); probe = null; }
        }

        public override void OnResetState(CustomModuleSet set)
        {
            base.OnResetState(set);
            probeError = null;
            reports.Remove(set);
        }

        public override void OnSetupChange(CustomModuleSet set)
        {
            base.OnSetupChange(set);
            reports.Remove(set);
            probeError = null;
        }

        private bool EnsureProbe(AnimationDesignerSave save)
        {
            if (save == null || save.LatestAnimator == null) return false;

            Animator animator = save.LatestAnimator.GetComponent<Animator>();

            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("Select a valid Humanoid Animator. Generic rigs cannot be checked with HumanPoseHandler.");

            Transform root = save.LatestAnimator;

            // Match the root used by ADArmatureBakeHelper during humanoid export.
            if (save.Armature != null && save.Armature.UseRootBoneForAvatar)
            {
                if (save.Armature.RootBoneReference == null || save.Armature.RootBoneReference.TempTransform == null)
                    throw new InvalidOperationException("The humanoid export root bone is missing.");

                root = save.Armature.RootBoneReference.TempTransform;
            }

            if (probeError != null && failedRoot == root && failedAvatar == animator.avatar)  throw new InvalidOperationException(probeError);

            lastUse = EditorApplication.timeSinceStartup;

            if (probe != null && probe.Matches(animator, root)) return true;

            ReleaseProbe();

            try 
            { 
                probe = new ADHumanoidPoseProbe(animator, root);
            }
            catch (Exception exception)
            {
                failedRoot = root;
                failedAvatar = animator.avatar;
                probeError = exception.Message;

                throw;
            }

            return true;
        }

        internal Report GetReport(CustomModuleSet set)
        {
            Report report;
            reports.TryGetValue(set, out report);
            return report;
        }

        internal static float SuggestedTwist(ArmPose arm, float maxTwist)
        {
            Quaternion delta = arm.RebuiltForearm * Quaternion.Inverse(arm.ForearmRotation);

            if (delta.w < 0f) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);

            float alongAxis = Vector3.Dot(new Vector3(delta.x, delta.y, delta.z), arm.Axis);

            if (alongAxis * alongAxis + delta.w * delta.w < 0.00000001f) return 0f;

            float angle = 2f * Mathf.Atan2(alongAxis, delta.w) * Mathf.Rad2Deg;

            return Mathf.Clamp(angle, -maxTwist, maxTwist);
        }

        private static bool Improves(ArmPose before, ArmPose after)
        {
            return after.ForearmError + after.WristError < before.ForearmError + before.WristError - 0.1f
                && after.HandError <= before.HandError + 0.25f
                && after.PeakMuscle <= before.PeakMuscle + 0.02f;
        }

        public override void OnLastUpdate(float progress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            base.OnLastUpdate(progress, deltaTime, save, main, modules, set);

            Report report = GetReport(set);
            AnimationClip clip = null;

            if (main != null) clip = main.settingsForClip;

            if (report == null || report.Clip != clip || save == null || report.Root != save.LatestAnimator)
            {
                report = new Report { Clip = clip };

                if (save != null) report.Root = save.LatestAnimator;

                reports[set] = report;
            }

            ArmBackup leftBackup = default(ArmBackup), rightBackup = default(ArmBackup);

            try
            {
                if (!EnsureProbe(save)) { report.Error = "No character selected."; return; }

                if (report.Avatar != probe.Avatar)
                {
                    report = new Report { Clip = clip, Root = save.LatestAnimator, Avatar = probe.Avatar };
                    reports[set] = report;
                }

                ArmPose[] before = probe.Measure();
                ArmPose[] after = before;

                float left = 0f, right = 0f;
                float leftSwivel = 0f, rightSwivel = 0f;
                report.CorrectionRejected[0] = false;
                report.CorrectionRejected[1] = false;

                float limit = Mathf.Max(0.1f, V(set, "MuscleWarning", 1f).Float);
                float blend = Mathf.Clamp01(GetEvaluatedBlend(set, progress));

                GuardMode mode = (GuardMode)V(set, "Mode", 0).GetIntValue();

                if (mode == GuardMode.RealignForearmTwist && blend > 0f)
                {
                    float maxTwist = Mathf.Clamp(V(set, "MaxTwist", 90f).Float, 0f, 180f);

                    for (int side = 0; side < 2; side++)
                    {
                        if (!Selected(set, side)) continue;

                        // Fade out BEFORE a muscle limit or branch boundary. Do not chase an unsafe flip.
                        float safety = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(limit * 0.8f, limit, before[side].PeakMuscle));

                        float twist = SuggestedTwist(before[side], maxTwist) * blend * safety;

                        if (side == 0) left = twist; else right = twist;
                    }
                    if (Mathf.Abs(left) > 0.001f || Mathf.Abs(right) > 0.001f)
                    {
                        ArmPose[] candidate = probe.Measure(left, right);

                        if (!Improves(before[0], candidate[0])) left = 0f;
                        if (!Improves(before[1], candidate[1])) right = 0f;

                        leftBackup = new ArmBackup(before[0]);
                        rightBackup = new ArmBackup(before[1]);

                        if (!ADHumanoidPoseProbe.TransferTwist(before[0].Forearm, before[0].Hand, left)) left = 0f;
                        if (!ADHumanoidPoseProbe.TransferTwist(before[1].Forearm, before[1].Hand, right)) right = 0f;
                        after = probe.Measure();

                        bool restored = false;

                        if (left != 0f && !Improves(before[0], after[0])) { leftBackup.Restore(); left = 0f; restored = true; }
                        if (right != 0f && !Improves(before[1], after[1])) { rightBackup.Restore(); right = 0f; restored = true; }
                        if (restored) after = probe.Measure();
                    }
                }
                else if (mode == GuardMode.RedistributeArmTwist && blend > 0f)
                {
                    // Authored signed angles avoid changing correction direction at a +/-180 muscle branch.
                    // The result depends only on this pose and progress, including when scrubbing or baking.
                    if (Selected(set, 0)) leftSwivel = Mathf.Clamp(V(set, "LeftArmSwivel", -45f).Float, -180f, 180f) * blend;
                    if (Selected(set, 1)) rightSwivel = Mathf.Clamp(V(set, "RightArmSwivel", 45f).Float, -180f, 180f) * blend;

                    leftBackup = new ArmBackup(before[0]);
                    rightBackup = new ArmBackup(before[1]);

                    if (Mathf.Abs(leftSwivel) >= 0.0001f && !ADHumanoidPoseProbe.SwivelArm(before[0].UpperArm, before[0].Hand, leftSwivel))
                    {
                        leftSwivel = 0f;
                        report.CorrectionRejected[0] = true;
                    }

                    if (Mathf.Abs(rightSwivel) >= 0.0001f && !ADHumanoidPoseProbe.SwivelArm(before[1].UpperArm, before[1].Hand, rightSwivel))
                    {
                        rightSwivel = 0f;
                        report.CorrectionRejected[1] = true;
                    }

                    // Align the forearm to the new Humanoid split, preserving the same world-space hand target.
                    // Unlike forearm-only mode, do not fade out at the very muscle branch we are repairing.
                    ArmPose[] redistributed = probe.Measure();

                    float maxTwist = Mathf.Clamp(V(set, "MaxTwist", 90f).Float, 0f, 180f);

                    for (int side = 0; side < 2; side++)
                    {
                        if (!Selected(set, side) || report.CorrectionRejected[side]) continue;

                        float twist = SuggestedTwist(redistributed[side], maxTwist) * blend;

                        if (Mathf.Abs(twist) < 0.0001f) continue;

                        if (!ADHumanoidPoseProbe.TransferTwist(before[side].Forearm, before[side].Hand, twist))
                        {
                            report.CorrectionRejected[side] = true;
                            continue;
                        }

                        if (side == 0) left = twist; else right = twist;
                    }

                    after = probe.Measure();
                }

                Observe(report, before, after, progress, main, set);
                report.AppliedTwist[0] = left;
                report.AppliedTwist[1] = right;
                report.AppliedSwivel[0] = leftSwivel;
                report.AppliedSwivel[1] = rightSwivel;
                report.Error = null;
            }
            catch (Exception exception)
            {
                leftBackup.Restore();
                rightBackup.Restore();
                report.Error = exception.Message;
                ReleaseProbe();
            }
        }

        private void Observe(Report report, ArmPose[] before, ArmPose[] after, float progress, ADClipSettings_Main main, CustomModuleSet set)
        {
            float maxStep = 0f;

            if (main != null && main.settingsForClip != null)
                maxStep = 2.1f / Mathf.Max(1f, main.settingsForClip.length * main.settingsForClip.frameRate);

            float step = progress - report.Progress;
            bool newSample = report.After == null || Mathf.Abs(step) > 0.000001f;
            bool adjacent = report.After != null && step > 0.000001f && step <= maxStep;

            for (int side = 0; side < 2; side++)
            {
                if (newSample) report.MuscleJump[side] = false;
                if (!Selected(set, side)) continue;

                ArmPose arm = after[side];

                if (adjacent)
                {
                    ArmPose last = report.After[side];

                    float motion = Quaternion.Angle(last.HandRotation, arm.HandRotation) + Quaternion.Angle(last.ForearmRotation, arm.ForearmRotation);
                    float jump = 0f;

                    for (int m = 0; m < arm.Muscles.Length; m++)
                        jump = Mathf.Max(jump, Mathf.Abs(arm.Muscles[m] - last.Muscles[m]));

                    if (motion < 20f && jump > V(set, "MuscleJump", 0.65f).Float)
                    {
                        report.MuscleJump[side] = true;
                        if (jump > report.PeakJump) { report.PeakJump = jump; report.PeakJumpTime = progress; }
                    }
                }

                float error = Mathf.Max(arm.HandError, Mathf.Max(arm.ForearmError, arm.WristError));

                if (error > report.PeakError) { report.PeakError = error; report.PeakErrorTime = progress; }
                if (arm.PeakMuscle > report.PeakMuscle) { report.PeakMuscle = arm.PeakMuscle; report.PeakMuscleTime = progress; }
            }

            if (newSample) report.Samples++;

            report.Progress = progress;
            report.Before = before;
            report.After = after;
        }

        public override void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main main, AnimationDesignerSave save, ADClipSettings_CustomModules modules, CustomModuleSet set)
        {
            if (save == null) return;

            #region Undo Support
            if (OwnerWindow && OwnerWindow.CanStartUndoCheck()) Undo.RecordObject(save, "Edit humanoid wrist guard");
            #endregion

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.HelpBox("Checks the current pose through Unity's Humanoid conversion on an isolated skeleton. Run AFTER Weapon Swing and other rotation modules.", MessageType.Info);
            
            V(set, "Hands", 0).SetValue((int)(HandSelection)EditorGUILayout.EnumPopup("Hands To Check:", (HandSelection)V(set, "Hands", 0).GetIntValue()));
            V(set, "Mode", 0).SetValue((int)(GuardMode)EditorGUILayout.EnumPopup("Mode:", (GuardMode)V(set, "Mode", 0).GetIntValue()));
            
            V(set, "ErrorWarning", 5f).Float = ADFields.Slider("Rotation Warning (deg):", V(set, "ErrorWarning", 5f).Float, 0.5f, 45f);
            V(set, "MuscleWarning", 1f).Float = ADFields.Slider("Muscle Warning (abs):", V(set, "MuscleWarning", 1f).Float, 0.5f, 2f);
            V(set, "MuscleJump", 0.65f).Float = ADFields.Slider("Muscle Step Warning:", V(set, "MuscleJump", 0.65f).Float, 0.1f, 2f);
            
            if ((GuardMode)V(set, "Mode", 0).GetIntValue() == GuardMode.RealignForearmTwist)
            {
                V(set, "MaxTwist", 90f).Float = ADFields.Slider("Max Forearm Roll:", V(set, "MaxTwist", 90f).Float, 0f, 180f);
                
                EditorGUILayout.HelpBox("Module Blend / curve controls the correction. Rolls the mapped forearm toward its reconstructed Humanoid orientation while keeping the hand's world rotation and position. Fades out near the muscle warning limit. It cannot repair excessive bending or unwrap discontinuous muscle curves.", MessageType.Info);
            }
            else if ((GuardMode)V(set, "Mode", 0).GetIntValue() == GuardMode.RedistributeArmTwist)
            {
                if (Selected(set, 0)) V(set, "LeftArmSwivel", -45f).Float = ADFields.Slider("Left Arm Swivel (deg):", V(set, "LeftArmSwivel", -45f).Float, -180f, 180f);
                if (Selected(set, 1)) V(set, "RightArmSwivel", 45f).Float = ADFields.Slider("Right Arm Swivel (deg):", V(set, "RightArmSwivel", 45f).Float, -180f, 180f);
                
                V(set, "MaxTwist", 90f).Float = ADFields.Slider("Max Forearm Roll:", V(set, "MaxTwist", 90f).Float, 0f, 180f);
                
                EditorGUILayout.HelpBox("Swivels the elbow around the shoulder-to-hand line, then aligns forearm twist to the new Humanoid pose. Keeps the hand's world position and rotation; the elbow moves. Module Blend / curve controls both corrections. Adjust the signed swivel angle and blend over the affected attack segment. A fixed direction avoids an automatic direction flip at a muscle branch. Check the whole transition: too little correction, a different branch or an almost straight arm can leave jumps unresolved.", MessageType.Info);
            }

            V(set, "ShowGuide", true).SetValue(EditorGUILayout.Toggle("Show Conversion Axes:", V(set, "ShowGuide", true).GetBoolValue()));
            
            EditorGUILayout.LabelField("Execution:", "Last Override (in module list order)");

            GUILayout.Space(6);

            bool previousChanged = GUI.changed;

            ShowDiagnostics = EditorGUILayout.Foldout(ShowDiagnostics, "Diagnostics", true);

            GUI.changed = previousChanged;

            if (ShowDiagnostics && modules != null && modules.CustomModules.IndexOf(set) < modules.CustomModules.Count - 1)
            {
                EditorGUILayout.HelpBox("Later modules can change the pose after this measurement.", MessageType.Warning);

                if (GUILayout.Button("Move Guard To End Of Module List"))
                {
                    modules.CustomModules.Remove(set);
                    modules.CustomModules.Add(set);
                    GUI.changed = true;
                }
            }
            if (EditorGUI.EndChangeCheck())
            {
                reports.Remove(set);
                EditorUtility.SetDirty(save);
                SceneView.RepaintAll();
            }

            if (!ShowDiagnostics) return;

            Report report = GetReport(set);

            if (report == null) EditorGUILayout.HelpBox("Play or seek the animation to evaluate a pose. Statistics cover observed samples only; play the whole attack to inspect its transitions.", MessageType.None);
            else if (report.Error != null) EditorGUILayout.HelpBox(report.Error, MessageType.Warning);
            else if (report.After != null)
            {
                for (int side = 0; side < 2; side++)
                {
                    if (!Selected(set, side)) continue;

                    ArmPose arm = report.After[side];

                    string title = "Left Hand:";
                    if (side == 1) title = "Right Hand:";

                    EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Hand / Forearm Error:", arm.HandError.ToString("F1") + " / " + arm.ForearmError.ToString("F1") + " deg");
                    EditorGUILayout.LabelField("Wrist Relative Error:", report.Before[side].WristError.ToString("F1") + " -> " + arm.WristError.ToString("F1") + " deg");
                    EditorGUILayout.LabelField("Largest Arm Muscle:", arm.PeakMuscleName + ": " + arm.PeakMuscle.ToString("F3"));
                    
                    if ((GuardMode)V(set, "Mode", 0).GetIntValue() == GuardMode.RedistributeArmTwist)
                    {
                        EditorGUILayout.LabelField("Peak Muscle Before / After:", report.Before[side].PeakMuscle.ToString("F3") + " -> " + arm.PeakMuscle.ToString("F3"));
                        EditorGUILayout.LabelField("Applied Arm Swivel:", report.AppliedSwivel[side].ToString("F1") + " deg");

                        if (report.CorrectionRejected[side]) EditorGUILayout.HelpBox("Part of the correction was skipped because the arm axis is degenerate or this hierarchy/scaling would move the hand.", MessageType.Warning);
                    }
                    
                    EditorGUILayout.LabelField("Applied Forearm Roll:", report.AppliedTwist[side].ToString("F1") + " deg");
                    
                    if (report.MuscleJump[side]) EditorGUILayout.HelpBox("Abrupt muscle change despite small bone motion. Humanoid curve interpolation can spin the arm between these samples.", MessageType.Warning);
                    
                    if (Mathf.Max(arm.HandError, Mathf.Max(arm.ForearmError, arm.WristError)) > V(set, "ErrorWarning", 5f).Float)
                        EditorGUILayout.HelpBox("Humanoid reconstructs a different arm/wrist pose. A small hand error can still hide redistributed forearm twist.", MessageType.Warning);
                    
                    if (arm.PeakMuscle > V(set, "MuscleWarning", 1f).Float)
                    {
                        string warning = "An arm muscle exceeds the warning range. Reduce the source rotation or adjust the arm swivel and blend curve.";
                        if ((GuardMode)V(set, "Mode", 0).GetIntValue() == GuardMode.RealignForearmTwist) warning += " Forearm realignment is suppressed here.";
                        EditorGUILayout.HelpBox(warning, MessageType.Warning);
                    }
                }

                EditorGUILayout.LabelField("Observed Samples:", report.Samples.ToString());
                EditorGUILayout.LabelField("Worst Rotation / Time:", report.PeakError.ToString("F1") + " deg / " + report.PeakErrorTime.ToString("F3"));
                EditorGUILayout.LabelField("Largest Muscle / Time:", report.PeakMuscle.ToString("F3") + " / " + report.PeakMuscleTime.ToString("F3"));
                EditorGUILayout.LabelField("Largest Suspicious Step / Time:", report.PeakJump.ToString("F3") + " / " + report.PeakJumpTime.ToString("F3"));
                EditorGUILayout.HelpBox("Times above are normalized clip progress (0..1). This checks the current Avatar and sampled poses; export key reduction, interpolation between other samples and retargeting to another Avatar still need playback verification.", MessageType.None);
            }

            if (GUILayout.Button("Clear Observations / Retry Probe"))
            {
                reports.Remove(set);
                probeError = null;
                ReleaseProbe();
            }
        }

        public override void SceneView_DrawSceneHandles(CustomModuleSet set, float alphaAnimation = 1f, float progress = 0f)
        {
            Report report = GetReport(set);

            if (report == null || report.After == null || report.Error != null || !V(set, "ShowGuide", true).GetBoolValue()) return;

            if (probe == null || probe.SourceRoot == null) return;

            Color color = Handles.color;

            for (int side = 0; side < 2; side++)
            {
                if (!Selected(set, side)) continue;

                ArmPose arm = report.After[side];
                if (arm.Hand == null || arm.Forearm == null) continue;

                float size = Vector3.Distance(arm.Hand.position, arm.Forearm.position) * 0.35f;

                Handles.color = Color.green;
                DrawAxes(arm.Forearm.position, probe.SourceRoot.rotation * arm.ForearmRotation, size);
                DrawAxes(arm.Hand.position, probe.SourceRoot.rotation * arm.HandRotation, size);
                Handles.color = new Color(1f, 0.4f, 0.1f, 0.9f);
                DrawAxes(arm.Forearm.position, probe.SourceRoot.rotation * arm.RebuiltForearm, size);
                DrawAxes(arm.Hand.position, probe.SourceRoot.rotation * arm.RebuiltHand, size);
            }

            Handles.color = color;
        }

        private static void DrawAxes(Vector3 position, Quaternion rotation, float size)
        {
            Handles.DrawLine(position, position + rotation * Vector3.right * size);
            Handles.DrawLine(position, position + rotation * Vector3.up * size * 0.8f);
            Handles.DrawLine(position, position + rotation * Vector3.forward * size * 0.6f);
        }
    }

}
