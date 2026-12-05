using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Runs Unity's humanoid conversion on transforms in an isolated preview scene </summary>
    internal sealed class ADHumanoidPoseProbe : IDisposable
    {
        internal sealed class ArmPose
        {
            internal Transform Hand, Forearm, UpperArm;
            internal Quaternion HandRotation, ForearmRotation, RebuiltHand, RebuiltForearm;
            internal Vector3 Axis;
            internal float HandError, ForearmError, WristError, PeakMuscle;
            internal string PeakMuscleName = "";
            internal float[] Muscles;
            internal int[] MuscleIDs;
        }

        internal readonly Transform SourceRoot;
        internal readonly Avatar Avatar;

        private readonly Transform[] sources, copies, parents;

        private readonly string[] names;
        private readonly int[] childCounts;

        private readonly Transform[] hands = new Transform[2], forearms = new Transform[2], upperArms = new Transform[2];
        private readonly Transform[] copyHands = new Transform[2], copyForearms = new Transform[2];
        private readonly int[][] muscleIDs = new int[2][];
        private readonly string[] muscleNames = HumanTrait.MuscleName;

        private HumanPoseHandler handler;
        private HumanPose pose;

        private GameObject probeRoot;
        private Scene scene;

        internal ADHumanoidPoseProbe(Animator animator, Transform sourceRoot)
        {
            SourceRoot = sourceRoot;
            Avatar = animator.avatar;
            sources = sourceRoot.GetComponentsInChildren<Transform>(true);
            copies = new Transform[sources.Length];
            parents = new Transform[sources.Length];
            names = new string[sources.Length];
            childCounts = new int[sources.Length];

            var mapping = new Dictionary<Transform, Transform>();

            try
            {
                scene = EditorSceneManager.NewPreviewScene();

                for (int i = 0; i < sources.Length; i++)
                {
                    Transform source = sources[i];

                    var node = new GameObject(source.name);
                    node.hideFlags = HideFlags.HideAndDontSave;

                    copies[i] = node.transform;
                    parents[i] = source.parent;
                    names[i] = source.name;
                    childCounts[i] = source.childCount;

                    if (i == 0)
                    {
                        probeRoot = node;
                        SceneManager.MoveGameObjectToScene(node, scene);
                    }
                    else
                    {
                        copies[i].SetParent(mapping[source.parent], false);
                    }

                    mapping.Add(source, copies[i]);
                }

                hands[0] = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                hands[1] = animator.GetBoneTransform(HumanBodyBones.RightHand);
                forearms[0] = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                forearms[1] = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                upperArms[0] = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                upperArms[1] = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);

                for (int side = 0; side < 2; side++)
                {
                    if (!TryMapArm(side, mapping))
                        throw new InvalidOperationException("Humanoid hand/forearm/upper arm is missing below the configured export root.");

                    var ids = new List<int>();
                    HumanBodyBones[] bones;

                    if (side == 0) 
                        bones = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand };
                    else 
                        bones = new[] { HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };

                    foreach (HumanBodyBones bone in bones)
                    {
                        for (int axis = 0; axis < 3; axis++)
                        {
                            int id = HumanTrait.MuscleFromBone((int)bone, axis);
                            if (id >= 0) ids.Add(id);
                        }
                    }

                    muscleIDs[side] = ids.ToArray();
                }

                CopySourcePose();
                handler = new HumanPoseHandler(Avatar, probeRoot.transform);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private bool TryMapArm(int side, Dictionary<Transform, Transform> mapping)
        {
            Transform hand = hands[side];
            Transform forearm = forearms[side];
            Transform upperArm = upperArms[side];

            if (hand == null) return false;
            if (forearm == null) return false;
            if (upperArm == null) return false;

            if (!hand.IsChildOf(forearm)) return false;
            if (!forearm.IsChildOf(upperArm)) return false;

            if (!mapping.TryGetValue(hand, out copyHands[side])) return false;
            if (!mapping.TryGetValue(forearm, out copyForearms[side])) return false;

            return mapping.ContainsKey(upperArm);
        }

        internal bool Matches(Animator animator, Transform root)
        {
            if (root != SourceRoot || animator.avatar != Avatar || probeRoot == null) return false;

            for (int i = 0; i < sources.Length; i++)
                if (sources[i] == null || sources[i].parent != parents[i]
                    || sources[i].name != names[i] || sources[i].childCount != childCounts[i]) return false;

            return true;
        }

        private void CopySourcePose()
        {
            // A common identity root avoids mixing GetHumanPose world COM with SetHumanPose local COM
            copies[0].SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            copies[0].localScale = SourceRoot.lossyScale;

            for (int i = 1; i < sources.Length; i++)
            {
                copies[i].localPosition = sources[i].localPosition;
                copies[i].localRotation = sources[i].localRotation;
                copies[i].localScale = sources[i].localScale;
            }
        }

        internal ArmPose[] Measure(float leftTwist = 0f, float rightTwist = 0f)
        {
            CopySourcePose();
            TransferTwist(copyForearms[0], copyHands[0], leftTwist);
            TransferTwist(copyForearms[1], copyHands[1], rightTwist);

            var result = new ArmPose[2];

            for (int side = 0; side < 2; side++)
            {
                result[side] = new ArmPose
                {
                    Hand = hands[side], Forearm = forearms[side], UpperArm = upperArms[side],
                    HandRotation = copyHands[side].rotation, ForearmRotation = copyForearms[side].rotation,
                    Axis = (copyHands[side].position - copyForearms[side].position).normalized,
                    MuscleIDs = muscleIDs[side], Muscles = new float[muscleIDs[side].Length]
                };
            }

            handler.GetHumanPose(ref pose);

            foreach (float muscle in pose.muscles)
                if (float.IsNaN(muscle) || float.IsInfinity(muscle))
                    throw new InvalidOperationException("HumanPose contains a non-finite muscle value.");

            handler.SetHumanPose(ref pose);

            for (int side = 0; side < 2; side++)
            {
                ArmPose arm = result[side];
                arm.RebuiltHand = copyHands[side].rotation;
                arm.RebuiltForearm = copyForearms[side].rotation;
                arm.HandError = Quaternion.Angle(arm.HandRotation, arm.RebuiltHand);
                arm.ForearmError = Quaternion.Angle(arm.ForearmRotation, arm.RebuiltForearm);
                arm.WristError = Quaternion.Angle(Quaternion.Inverse(arm.ForearmRotation) * arm.HandRotation, Quaternion.Inverse(arm.RebuiltForearm) * arm.RebuiltHand);
                
                for (int i = 0; i < arm.Muscles.Length; i++)
                {
                    arm.Muscles[i] = pose.muscles[arm.MuscleIDs[i]];
                    if (Mathf.Abs(arm.Muscles[i]) > arm.PeakMuscle)
                    {
                        arm.PeakMuscle = Mathf.Abs(arm.Muscles[i]);
                        arm.PeakMuscleName = muscleNames[arm.MuscleIDs[i]];
                    }
                }

            }

            return result;
        }

        internal static bool SwivelArm(Transform upperArm, Transform hand, float degrees)
        {
            return TransferTwist(upperArm, hand, degrees);
        }

        internal static bool TransferTwist(Transform forearm, Transform hand, float degrees)
        {
            if (Mathf.Abs(degrees) < 0.0001f) return false;

            Vector3 position = hand.position;
            Vector3 axis = position - forearm.position;

            if (axis.sqrMagnitude < 0.00000001f) return false;

            Quaternion forearmLocal = forearm.localRotation;
            Quaternion handLocal = hand.localRotation;
            Quaternion handWorld = hand.rotation;

            forearm.rotation = Quaternion.AngleAxis(degrees, axis.normalized) * forearm.rotation;
            hand.rotation = handWorld;

            // Reject rigs whose scaling/hierarchy moves the wrist when the parent bone is rolled
            if ((hand.position - position).sqrMagnitude > Mathf.Max(1e-10f, axis.sqrMagnitude * 1e-8f))
            {
                forearm.localRotation = forearmLocal;
                hand.localRotation = handLocal;
                return false;
            }

            return true;
        }

        public void Dispose()
        {
            if (handler != null) { handler.Dispose(); handler = null; }
            if (probeRoot != null) UnityEngine.Object.DestroyImmediate(probeRoot);
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            scene = default(Scene);
        }
    }

}
