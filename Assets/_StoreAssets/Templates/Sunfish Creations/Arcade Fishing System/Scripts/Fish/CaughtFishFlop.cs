using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Bends the bones of a caught fish on top of its Animator so it never looks rigid: the body arcs while it is
    /// pulled in, flops in spasms while it is held and twitches weakly while it is stored. Long, eel-like fish
    /// (<see cref="CaughtFishMotion.Writhe"/>) instead curl and writhe slowly from their rest pose, ignoring the swim
    /// animation, with sudden thrashes and jaw snaps. Added at runtime by <see cref="CaughtFish"/> and driven by
    /// <see cref="FishCatchPresenter"/>. Works with the shared fish skeleton; bones that are missing are simply skipped.
    /// </summary>
    public class CaughtFishFlop : MonoBehaviour
    {
        private enum FlopMode
        {
            None,
            Pulled,
            Held,
            Stored
        }

        // Body chain of the shared fish skeleton, from the front to the tail, with how much each bone bends.
        private static readonly string[] BodyBoneNames = { "Head", "Spine_0", "Spine_1", "Spine_2", "Spine_3", "Tail" };
        // Nearly even so the whole body bends, not just the tail.
        private static readonly float[] BodyBoneWeights = { 0.8f, 0.9f, 1f, 1f, 1f, 1.1f };
        private const string JawBoneName = "Jaw";
        private const string LeftFinBoneName = "Fin_Pectoral_L";
        private const string RightFinBoneName = "Fin_Pectoral_R";

        // Pull: a C-shaped arc that peaks mid-flight, trailing the swing, with a fast tail thrash on top.
        private const float PullArcDegrees = 10f;
        private const float PullSwingDegreesPerMeterPerSecond = 4f;
        private const float PullSwingMaxDegrees = 12f;
        private const float PullSwingSmoothing = 8f;
        private const float PullThrashDegrees = 3f;
        private const float PullThrashFrequency = 4.5f;

        // Held: a calm sway between spasm bursts.
        private const float SwayDegrees = 2.5f;
        private const float SwayFrequency = 1.3f;
        private const float HeldMinSpasmInterval = 1.5f;
        private const float HeldMaxSpasmInterval = 3.5f;

        // Spasm: the whole body flops side to side a couple of times, easing in and out, while the fish yaws against
        // the bend on its joint. Bones lag slightly behind each other so it reads as one supple body, not a tail wave.
        private const float MinSpasmDuration = 0.8f;
        private const float MaxSpasmDuration = 1.3f;
        private const float SpasmFlopDegrees = 9f;
        private const float SpasmFlopFrequency = 2.5f;
        private const float SpasmBoneLag = 0.25f;
        private const float SpasmJawOpenDegrees = 18f;
        private const float SpasmFinDegrees = 20f;
        private const float SpasmFinFrequency = 8f;
        private const float SpasmBodyAngularAcceleration = 35f;
        // The first spasm comes sooner, right as the fish lands in the hand.
        private const float FirstSpasmIntervalScale = 0.5f;
        private const float HalfChance = 0.5f;

        // The fish tires: spasms fade to this fraction over this many seconds in the hand.
        private const float TiredStrength = 0.5f;
        private const float TiringSeconds = 8f;

        // Stored: rare, weak twitches.
        private const float StoredMinSpasmInterval = 0.8f;
        private const float StoredMaxSpasmInterval = 2f;
        private const float StoredStrength = 0.35f;

        // Phase shift between neighbouring bones so the pull thrash travels from head to tail.
        private const float PullThrashPhasePerBone = 0.9f;
        private const float TwoPi = Mathf.PI * 2f;

        // Writhe (eel-like bodies): slow, irregular side curls that travel down the body, made of two waves with
        // unrelated speeds so the shape never repeats like a swim cycle. Per-bone degrees grow toward the tail.
        private static readonly float[] WritheBendDegrees = { 5f, 12f, 16f, 18f, 20f, 22f };
        private const float WritheFrequency = 0.45f;
        private const float WrithePhasePerBone = 0.85f;
        private const float WritheSecondWaveRatio = 1.73f;
        private const float WritheSecondWavePhasePerBone = 1.4f;
        private const float WritheSecondWaveOffset = 1.3f;
        private const float WritheSecondWaveShare = 0.35f;
        // A slow up-and-down curl on top, so the tail lifts and coils now and then.
        private static readonly float[] WritheCurlDegrees = { 2f, 4f, 6f, 8f, 10f, 12f };
        private const float WritheCurlFrequency = 0.23f;
        private const float WritheCurlPhasePerBone = 0.4f;
        // Thrashes (reusing the spasm timing): the writhe gets bigger and faster for a moment.
        private const float WritheThrashAmplitudeBoost = 0.7f;
        private const float WritheThrashSpeedBoost = 1.2f;
        // The mouth barely moves: the jaw is held near its rest pose (hiding the swim clips' gape) with a slight
        // breathing motion and a small twitch during thrashes.
        private const float WritheJawBreathDegrees = 1.5f;
        private const float WritheJawBreathFrequency = 0.4f;
        private const float WritheJawThrashDegrees = 3f;
        // Writhe strength when tired in the hand and while stored.
        private const float WritheTiredStrength = 0.6f;
        private const float WritheStoredStrength = 0.45f;

        private struct FlopBone
        {
            public Transform Transform;
            public Vector3 LocalAxis;
            public float Weight;
            public int ChainIndex;
            public Quaternion BaseLocalRotation;
            public Quaternion WrittenLocalRotation;
            // Rest pose from the skin bind poses, used by Writhe so the swim animation does not show through.
            public bool HasRestPose;
            public Quaternion RestLocalRotation;
            public Vector3 RestDorsalAxis;
            public Vector3 RestLateralAxis;
        }

        private FlopBone[] bodyBones;
        private FlopBone jawBone;
        private FlopBone leftFinBone;
        private FlopBone rightFinBone;
        private bool hasJaw;
        private bool hasLeftFin;
        private bool hasRightFin;

        private Rigidbody fishBody;
        private float intensity;
        private CaughtFishMotion motion;
        private float writhePhase;
        private float writheCurlPhase;
        private FlopMode mode;
        private float modeTime;
        private float pullProgress;
        private float smoothedSwingDegrees;
        private float nextSpasmTime;
        private float spasmStartTime;
        private float spasmDuration;
        private float spasmSide;
        private float spasmEnvelope;
        private bool spasmActive;
        private bool spasmMovesBody;

        /// <summary>Finds the fish bones and prepares the flop. Does nothing visible until a Begin method is called.</summary>
        /// <param name="flopIntensity">Strength from 0 (stiff) to 1.</param>
        /// <param name="caughtMotion">Flop for a regular fish, Writhe for a long, eel-like body.</param>
        public void Initialize(float flopIntensity, CaughtFishMotion caughtMotion)
        {
            intensity = Mathf.Clamp01(flopIntensity);
            motion = caughtMotion;
            writhePhase = Random.value * TwoPi;
            writheCurlPhase = Random.value * TwoPi;
            fishBody = GetComponent<Rigidbody>();
            mode = FlopMode.None;

            // The fish's own up is its dorsal side, so bending around it curls the body sideways whatever the bone rolls are.
            Vector3 dorsal = transform.up;
            Vector3 lateral = transform.right;

            var foundBones = new System.Collections.Generic.List<FlopBone>(BodyBoneNames.Length);
            for (int i = 0; i < BodyBoneNames.Length; i++)
            {
                if (TryCreateBone(BodyBoneNames[i], dorsal, BodyBoneWeights[i], out FlopBone bone))
                {
                    bone.ChainIndex = i;
                    foundBones.Add(bone);
                }
            }

            bodyBones = foundBones.ToArray();
            hasJaw = TryCreateBone(JawBoneName, lateral, 1f, out jawBone);
            hasLeftFin = TryCreateBone(LeftFinBoneName, dorsal, 1f, out leftFinBone);
            hasRightFin = TryCreateBone(RightFinBoneName, dorsal, -1f, out rightFinBone);

            if (motion == CaughtFishMotion.Writhe)
            {
                CaptureRestPose(dorsal, lateral);
            }
        }

        // Reads each body bone's rest rotation from the skin bind poses, with the fish's dorsal and lateral axes in that
        // rest frame. Bones without a rest pose keep bending additively on top of the Animator.
        private void CaptureRestPose(Vector3 dorsalWorld, Vector3 lateralWorld)
        {
            SkinnedMeshRenderer skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin == null || skin.sharedMesh == null)
            {
                return;
            }

            Transform[] skinBones = skin.bones;
            Matrix4x4[] bindPoses = skin.sharedMesh.bindposes;
            if (skinBones.Length != bindPoses.Length)
            {
                return;
            }

            Vector3 dorsalInSkin = skin.transform.InverseTransformDirection(dorsalWorld).normalized;
            Vector3 lateralInSkin = skin.transform.InverseTransformDirection(lateralWorld).normalized;
            for (int i = 0; i < bodyBones.Length; i++)
            {
                CaptureRestPose(ref bodyBones[i], skinBones, bindPoses, dorsalInSkin, lateralInSkin);
            }

            if (hasJaw)
            {
                CaptureRestPose(ref jawBone, skinBones, bindPoses, dorsalInSkin, lateralInSkin);
            }
        }

        private static void CaptureRestPose(ref FlopBone bone, Transform[] skinBones, Matrix4x4[] bindPoses, Vector3 dorsalInSkin, Vector3 lateralInSkin)
        {
            if (!TryGetRestRotation(skinBones, bindPoses, bone.Transform, out Quaternion restInSkin)
                || !TryGetRestRotation(skinBones, bindPoses, bone.Transform.parent, out Quaternion parentRestInSkin))
            {
                return;
            }

            bone.HasRestPose = true;
            bone.RestLocalRotation = Quaternion.Inverse(parentRestInSkin) * restInSkin;
            bone.RestDorsalAxis = Quaternion.Inverse(restInSkin) * dorsalInSkin;
            bone.RestLateralAxis = Quaternion.Inverse(restInSkin) * lateralInSkin;
        }

        private static bool TryGetRestRotation(Transform[] skinBones, Matrix4x4[] bindPoses, Transform bone, out Quaternion rotation)
        {
            rotation = Quaternion.identity;
            int index = bone != null ? System.Array.IndexOf(skinBones, bone) : -1;
            if (index < 0)
            {
                return false;
            }

            rotation = bindPoses[index].inverse.rotation;
            return true;
        }

        /// <summary>Starts the arc the body makes while it flies to the hand.</summary>
        public void BeginPull()
        {
            // The rigidbody may have been added by the catch joint after Initialize.
            fishBody = GetComponent<Rigidbody>();
            SetMode(FlopMode.Pulled);
            pullProgress = 0f;
            smoothedSwingDegrees = 0f;
        }

        /// <summary>Sets how far along the pull the fish is, from 0 (leaving the water) to 1 (in the hand).</summary>
        /// <param name="progress">Pull progress from 0 to 1.</param>
        public void SetPullProgress(float progress)
        {
            pullProgress = Mathf.Clamp01(progress);
        }

        /// <summary>Starts the spasms the fish makes while it is held in the hand.</summary>
        public void BeginHeld()
        {
            SetMode(FlopMode.Held);
            ScheduleNextSpasm(HeldMinSpasmInterval * FirstSpasmIntervalScale, HeldMaxSpasmInterval * FirstSpasmIntervalScale);
        }

        /// <summary>Switches to the weak twitches the fish makes while it is being stored.</summary>
        public void BeginStored()
        {
            SetMode(FlopMode.Stored);
            ScheduleNextSpasm(StoredMinSpasmInterval, StoredMaxSpasmInterval);
        }

        private void SetMode(FlopMode newMode)
        {
            mode = newMode;
            modeTime = 0f;
            spasmActive = false;
            spasmEnvelope = 0f;
        }

        private bool TryCreateBone(string boneName, Vector3 worldAxis, float weight, out FlopBone bone)
        {
            bone = default;
            Transform boneTransform = FindDeepChild(transform, boneName);
            if (boneTransform == null)
            {
                return false;
            }

            bone.Transform = boneTransform;
            bone.LocalAxis = (Quaternion.Inverse(boneTransform.rotation) * worldAxis).normalized;
            bone.Weight = weight;
            bone.BaseLocalRotation = boneTransform.localRotation;
            bone.WrittenLocalRotation = boneTransform.localRotation;
            return true;
        }

        private static Transform FindDeepChild(Transform parent, string childName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == childName)
                {
                    return child;
                }

                Transform found = FindDeepChild(child, childName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void LateUpdate()
        {
            if (mode == FlopMode.None || intensity <= 0f || bodyBones == null)
            {
                return;
            }

            modeTime += Time.deltaTime;
            if (motion == CaughtFishMotion.Writhe)
            {
                UpdateWrithe();
                return;
            }

            float bodyBend = 0f;
            float waveDegrees = 0f;
            float waveFrequency = 0f;
            float waveTime = modeTime;
            float wavePhasePerBone = 0f;
            float jawDegrees = 0f;
            float finDegrees = 0f;

            switch (mode)
            {
                case FlopMode.Pulled:
                    EvaluatePull(out bodyBend, out waveDegrees, out waveFrequency);
                    wavePhasePerBone = PullThrashPhasePerBone;
                    break;
                case FlopMode.Held:
                    UpdateSpasm(Mathf.Lerp(1f, TiredStrength, modeTime / TiringSeconds), HeldMinSpasmInterval, HeldMaxSpasmInterval, true);
                    EvaluateSpasm(out bodyBend, out waveDegrees, out waveFrequency, out waveTime, out wavePhasePerBone, out jawDegrees, out finDegrees);
                    break;
                case FlopMode.Stored:
                    UpdateSpasm(StoredStrength, StoredMinSpasmInterval, StoredMaxSpasmInterval, false);
                    EvaluateSpasm(out bodyBend, out waveDegrees, out waveFrequency, out waveTime, out wavePhasePerBone, out jawDegrees, out finDegrees);
                    break;
            }

            for (int i = 0; i < bodyBones.Length; i++)
            {
                float wave = Mathf.Sin(waveTime * waveFrequency * TwoPi - i * wavePhasePerBone) * waveDegrees;
                ApplyBone(ref bodyBones[i], (bodyBend + wave) * bodyBones[i].Weight * intensity);
            }

            if (hasJaw)
            {
                ApplyBone(ref jawBone, jawDegrees * intensity);
            }

            float finFlutter = Mathf.Sin(modeTime * SpasmFinFrequency * TwoPi) * finDegrees * intensity;
            if (hasLeftFin)
            {
                ApplyBone(ref leftFinBone, finFlutter * leftFinBone.Weight);
            }

            if (hasRightFin)
            {
                ApplyBone(ref rightFinBone, finFlutter * rightFinBone.Weight);
            }
        }

        private void EvaluatePull(out float bodyBend, out float waveDegrees, out float waveFrequency)
        {
            // The body trails its sideways motion, like a hanging fish dragged through the air.
            float swingTarget = 0f;
            if (fishBody != null && !fishBody.isKinematic)
            {
                float lateralSpeed = Vector3.Dot(fishBody.linearVelocity, transform.right);
                swingTarget = Mathf.Clamp(-lateralSpeed * PullSwingDegreesPerMeterPerSecond, -PullSwingMaxDegrees, PullSwingMaxDegrees);
            }

            smoothedSwingDegrees = Mathf.Lerp(smoothedSwingDegrees, swingTarget, 1f - Mathf.Exp(-PullSwingSmoothing * Time.deltaTime));
            float arcEnvelope = Mathf.Sin(pullProgress * Mathf.PI);
            bodyBend = PullArcDegrees * arcEnvelope + smoothedSwingDegrees;
            waveDegrees = PullThrashDegrees * arcEnvelope;
            waveFrequency = PullThrashFrequency;
        }

        // Yaws the whole fish against its body bend during a spasm, so it swings on its joint instead of only bending.
        // Applied as a smooth acceleration that follows the flop, never as a sudden kick.
        private void FixedUpdate()
        {
            if (!spasmActive || !spasmMovesBody || intensity <= 0f || fishBody == null || fishBody.isKinematic)
            {
                return;
            }

            float flop = Mathf.Sin(SpasmTime * SpasmFlopFrequency * TwoPi);
            float acceleration = -spasmSide * flop * spasmEnvelope * SpasmBodyAngularAcceleration * intensity;
            fishBody.AddTorque(transform.up * acceleration, ForceMode.Acceleration);
        }

        private float SpasmTime => modeTime - spasmStartTime;

        // Starts, advances and ends spasms, and updates the envelope that scales them.
        private void UpdateSpasm(float strength, float minInterval, float maxInterval, bool movesBody)
        {
            if (!spasmActive && modeTime >= nextSpasmTime)
            {
                spasmActive = true;
                spasmStartTime = modeTime;
                spasmDuration = Random.Range(MinSpasmDuration, MaxSpasmDuration);
                spasmSide = Random.value < HalfChance ? -1f : 1f;
                spasmMovesBody = movesBody;
            }

            spasmEnvelope = 0f;
            if (!spasmActive)
            {
                return;
            }

            float spasmProgress = SpasmTime / spasmDuration;
            if (spasmProgress >= 1f)
            {
                spasmActive = false;
                ScheduleNextSpasm(minInterval, maxInterval);
                return;
            }

            // Eases in and out with no corners, so the spasm never snaps.
            float bell = Mathf.Sin(spasmProgress * Mathf.PI);
            spasmEnvelope = bell * bell * strength;
        }

        private void EvaluateSpasm(out float bodyBend, out float waveDegrees, out float waveFrequency, out float waveTime,
            out float wavePhasePerBone, out float jawDegrees, out float finDegrees)
        {
            // Every bone flops the same way with only a slight lag, so the whole body moves as one.
            bodyBend = Mathf.Sin(modeTime * SwayFrequency * TwoPi) * SwayDegrees;
            waveDegrees = SpasmFlopDegrees * spasmSide * spasmEnvelope;
            waveFrequency = SpasmFlopFrequency;
            waveTime = SpasmTime;
            wavePhasePerBone = SpasmBoneLag;
            jawDegrees = SpasmJawOpenDegrees * spasmEnvelope;
            finDegrees = SpasmFinDegrees * spasmEnvelope;
        }

        // Eel-like bodies: slow, irregular curls from the rest pose, stronger and faster during thrashes. The fish is
        // never spun on its joint; the curling alone keeps it alive in the hand.
        private void UpdateWrithe()
        {
            float strength = 1f;
            float thrash;
            switch (mode)
            {
                case FlopMode.Pulled:
                    thrash = Mathf.Sin(pullProgress * Mathf.PI);
                    break;
                case FlopMode.Held:
                    UpdateSpasm(1f, HeldMinSpasmInterval, HeldMaxSpasmInterval, false);
                    strength = Mathf.Lerp(1f, WritheTiredStrength, modeTime / TiringSeconds);
                    thrash = spasmEnvelope;
                    break;
                default:
                    UpdateSpasm(1f, StoredMinSpasmInterval, StoredMaxSpasmInterval, false);
                    strength = WritheStoredStrength;
                    thrash = spasmEnvelope * WritheStoredStrength;
                    break;
            }

            // Phases accumulate, so speeding up during a thrash never makes the body jump.
            float speed = 1f + WritheThrashSpeedBoost * thrash;
            writhePhase += Time.deltaTime * TwoPi * WritheFrequency * speed;
            writheCurlPhase += Time.deltaTime * TwoPi * WritheCurlFrequency * speed;
            float amplitude = intensity * strength * (1f + WritheThrashAmplitudeBoost * thrash);

            for (int i = 0; i < bodyBones.Length; i++)
            {
                int chain = bodyBones[i].ChainIndex;
                float mainWave = Mathf.Sin(writhePhase - chain * WrithePhasePerBone);
                float secondWave = Mathf.Sin(writhePhase * WritheSecondWaveRatio - chain * WritheSecondWavePhasePerBone + WritheSecondWaveOffset);
                float bend = WritheBendDegrees[chain] * amplitude * Mathf.Lerp(mainWave, secondWave, WritheSecondWaveShare);
                float curl = WritheCurlDegrees[chain] * amplitude * Mathf.Sin(writheCurlPhase - chain * WritheCurlPhasePerBone);
                ApplyWritheBone(ref bodyBones[i], bend, curl);
            }

            if (hasJaw)
            {
                float breath = (Mathf.Sin(modeTime * WritheJawBreathFrequency * TwoPi) * 0.5f + 0.5f) * WritheJawBreathDegrees;
                float jawDegrees = (breath + WritheJawThrashDegrees * thrash) * intensity;
                if (jawBone.HasRestPose)
                {
                    ApplyWritheJaw(ref jawBone, jawDegrees);
                }
                else
                {
                    ApplyBone(ref jawBone, jawDegrees);
                }
            }
        }

        // Opens the jaw from its rest pose around the fish's lateral axis, the same way the Flop opens it.
        private static void ApplyWritheJaw(ref FlopBone bone, float openDegrees)
        {
            Quaternion written = bone.RestLocalRotation * Quaternion.AngleAxis(openDegrees, bone.RestLateralAxis);
            bone.Transform.localRotation = written;
            bone.WrittenLocalRotation = written;
        }

        // Writes the bend from the rest pose when it is known, so the swim animation does not show through.
        private static void ApplyWritheBone(ref FlopBone bone, float bendDegrees, float curlDegrees)
        {
            if (bone.Transform == null)
            {
                return;
            }

            if (!bone.HasRestPose)
            {
                ApplyBone(ref bone, bendDegrees);
                return;
            }

            Quaternion written = bone.RestLocalRotation
                * Quaternion.AngleAxis(bendDegrees, bone.RestDorsalAxis)
                * Quaternion.AngleAxis(curlDegrees, bone.RestLateralAxis);
            bone.Transform.localRotation = written;
            bone.WrittenLocalRotation = written;
        }

        private void ScheduleNextSpasm(float minInterval, float maxInterval)
        {
            nextSpasmTime = modeTime + Random.Range(minInterval, maxInterval);
        }

        // Adds the bend on top of the pose the Animator wrote this frame. When nothing rewrote the bone (no Animator,
        // or it was culled), the previous base is reused so the bend never accumulates.
        private static void ApplyBone(ref FlopBone bone, float degrees)
        {
            if (bone.Transform == null)
            {
                return;
            }

            Quaternion current = bone.Transform.localRotation;
            if (current != bone.WrittenLocalRotation)
            {
                bone.BaseLocalRotation = current;
            }

            Quaternion written = bone.BaseLocalRotation * Quaternion.AngleAxis(degrees, bone.LocalAxis);
            bone.Transform.localRotation = written;
            bone.WrittenLocalRotation = written;
        }
    }
}
