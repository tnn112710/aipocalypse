using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        [System.NonSerialized] AnimationClip EstimateSourceClip;
        [System.NonSerialized] int EstimateSourceVersion = -1;
        [System.NonSerialized] int EstimateSourceChannels;
        [System.NonSerialized] float EstimateOptimization = -1f;
        [System.NonSerialized] float EstimatePrecisionBoost = -1f;
        readonly GUIContent EstimateLabel = new GUIContent("", "Rough text .anim filesize estimate based on the Work with Clip source duration, framerate and channel count. Imported humanoid clips without editable curves use an estimated muscle/root channel count. Optimization and Hips and Legs Precision Boost use an approximate key-density model calibrated on short humanoid exports, not actual curve reduction. Excludes procedural changes, other export settings and build compression.");

        void DrawExportSizeEstimate()
        {
            if (!TargetClip) return;
            if (!S) return;

            float optimization = S.Export_OptimizeCurves;
            float precisionBoost = S.Export_HipsAndLegsPrecisionBoost;

            int sourceVersion = EditorUtility.GetDirtyCount(TargetClip);
            bool sourceChanged = EstimateSourceClip != TargetClip || EstimateSourceVersion != sourceVersion;

            if (sourceChanged)
            {
                EstimateSourceChannels = AnimationUtility.GetCurveBindings(TargetClip).Length;
                EstimateSourceVersion = sourceVersion;
            }

            if (sourceChanged || EstimateOptimization != optimization || EstimatePrecisionBoost != precisionBoost)
            {
                EstimateSourceClip = TargetClip;
                EstimateOptimization = optimization;
                EstimatePrecisionBoost = precisionBoost;

                int channels = EstimateSourceChannels;

                if (channels == 0 && TargetClip.humanMotion) channels = HumanTrait.MuscleCount + 7;

                if (channels == 0)
                {
                    EstimateLabel.text = "Size unavailable: no source curves";
                }
                else
                {
                    long bytes = EstimateSourceFileSize(TargetClip.length, TargetClip.frameRate, channels, optimization, precisionBoost);
                    EstimateLabel.text = "~" + EditorUtility.FormatBytes(bytes);
                }
            }

            GUILayout.Space(4);

            EditorGUILayout.BeginVertical();
            GUILayout.Space(5);
            GUILayout.Label(EstimateLabel, EditorStyles.miniLabel, GUILayout.Width(62));
            EditorGUILayout.EndVertical();
        }

        /// <summary> Constant-time heuristic based on source frames, without sampling or reducing any animation curves </summary>
        internal static long EstimateSourceFileSize(float length, float framerate, int channels, float optimization, float precisionBoost = 0.1f)
        {
            if (channels <= 0) return 0L;

            if (float.IsNaN(length) || float.IsInfinity(length)) return 0L;
            if (float.IsNaN(framerate) || float.IsInfinity(framerate)) return 0L;

            if (float.IsNaN(optimization) || float.IsInfinity(optimization)) optimization = 0f;
            if (float.IsNaN(precisionBoost)) precisionBoost = 0f;

            double frames = System.Math.Ceiling(System.Math.Max(0d, length) * System.Math.Max(1d, framerate)) + 1d;

            double reduction = System.Math.Max(0d, optimization) * 2400d;

            double density = 0.08d + 0.92d / (1d + reduction);
            double protectedDensity = 0.08d + 0.92d / (1d + reduction * (1d - Mathf.Clamp01(precisionBoost)));

            double endpoints = System.Math.Min(2d, frames);

            // Approximate the protected share separately: full precision retains every frame only on these channels
            double keysPerChannel = System.Math.Max(endpoints, frames * density) * 0.64d;
            keysPerChannel += System.Math.Max(endpoints, frames * protectedDensity) * 0.36d;

            // Rounded fit from short humanoid exports; source frames alone cannot predict motion-specific compression
            double bytes = 4096d + channels * (450d + keysPerChannel * 290d);

            return (long)System.Math.Min(bytes, long.MaxValue / 2d);
        }
    }
}
