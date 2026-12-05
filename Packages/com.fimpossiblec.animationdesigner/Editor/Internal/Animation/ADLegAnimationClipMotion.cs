using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{

    /// <summary>
    /// Leg Animation Clip Motion Analysis Data Class
    /// </summary>

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    [System.Serializable]
    public class ADLegAnimationClipMotion
    {
        public bool analyzed = false;
        public AnimationClip targetClip;

        [System.NonSerialized] public System.Action AfterAnimationSample;
        [System.NonSerialized] public System.Action<float> SampleAnimation;

        public ADLegAnimationClipMotion( AnimationClip clip )
        {
            analyzed = false;
            targetClip = clip;
        }

        public List<MotionSample> sampledData;

        /// <summary> Lowest local position values for each axis in this Animation Clip </summary>
        public Vector3 LowestFootCoords;
        /// <summary> Highest local position values for each axis in this Animation Clip </summary>
        public Vector3 HighestFootCoords;
        /// <summary> Difference values between highest and lowest local position in this Animation Clip </summary>
        public Vector3 FootCoordsDiffs;

        /// <summary> Position in which foot starts touching ground in this animation clip </summary>
        public Vector3 startStepFootLocal;
        public int startStepFootLocalIndex;
        public float startStepFootProgress;
        /// <summary> Position in which foot ends touching ground in this animation clip </summary>
        public Vector3 endStepFootLocal;
        public int endStepFootLocalIndex;
        public float endStepFootProgress;

        /// <summary> Approximate velocity of animation basing on foot movement when foot is near to the ground </summary>
        public Vector3 approximateFootPushDirection;
        /// <summary> Just 0,0,-1 or 1,0,0 normalized vector value </summary>
        public Vector3 approximateFootPushDirectionDominant;
        /// <summary> Approximate foot left-right position in animator local space during touching ground </summary>
        public float approximateFootLocalXPosDuringPush;
        public float approximateFootLocalZPosDuringPush;

        /// <summary> Coordinates calculated from T-Pose </summary>
        public Vector3 _footForward = Vector3.forward;
        public Vector3 _footToToes = Vector3.forward;
        public Vector3 _footToToesForw = Vector3.forward;
        public Vector3 _footLocalToGround = Vector3.zero;

        public float _latestToesTesh = 1f;
        public float _latestHeelTesh = 1f;
        public float _latestHoldOnGround = 0f;
        public float _latestFloorOffset = 0f;
        public float _latestFlatFeetPriority = 1f;
        public EAnalyzeMode _latestAnalyzeMode = EAnalyzeMode.HeelFeetTight;

        public float _groundToFootHeight = 0f;
        public float ReferenceCharacterHeight;
        public float ReferenceFootLocalX;

        public Quaternion _initFootRot;
        public Quaternion _initFootLocRot;

        public Quaternion _footRotMapping;

        public AnimationCurve GroundingCurve;

        public enum EAnalyzeMode
        {
            HeelFeetTight,
            HeelFeetWide,
            FeetFlatPriority
        }

        /// <summary> When calling analyze character must be set in T-Pose! </summary>
        public List<MotionSample> AnalyzeClip( Transform rootTr, Transform hips, Transform upperLeg, Transform knee, Transform foot, Transform optionalToes, Transform animator, int samples = 20, float heelTreshold = 1f, float toesTreshold = 1f, float holdOnGround = 0f, bool displayEditorProgressBar = false, bool removeRootMotion = false, float floorOffset = 0f, EAnalyzeMode mode = EAnalyzeMode.HeelFeetTight, int cutFirstFrames = 0, int cutLastFrames = 0, float flatFeetPriority = 1f )
        {
            analyzed = false;

            Matrix4x4 rootMx = Matrix4x4.TRS( animator.position, animator.rotation, animator.lossyScale );
            Matrix4x4 rootMxRev = rootMx.inverse;

            #region Analyze Helper Definitions

            float toesGroundedTresh = toesTreshold;
            float heelGroundedTresh = heelTreshold;

            _latestToesTesh = toesTreshold;
            _latestHeelTesh = heelTreshold;
            _latestHoldOnGround = holdOnGround;
            _latestAnalyzeMode = mode;
            _latestFloorOffset = floorOffset;
            _latestFlatFeetPriority = flatFeetPriority;

            if( cutFirstFrames < 0 ) cutFirstFrames = 0;
            if( cutLastFrames < 0 ) cutLastFrames = 0;

            #endregion

            sampledData = new List<MotionSample>();

            StorePoseBackup( rootTr );

            _initFootRot = foot.rotation;
            _initFootLocRot = foot.localRotation;
            _groundToFootHeight = rootTr.InverseTransformPoint( foot.position ).y;

            // Referencing from initial character pose
            //// Referencing from initial animation clip frame
            //targetClip.SampleAnimation(animator.gameObject, 0f);
            int sourceSamples = Mathf.Max(2, samples);
            cutFirstFrames = Mathf.Clamp(cutFirstFrames, 0, sourceSamples - 2);
            cutLastFrames = Mathf.Clamp(cutLastFrames, 0, sourceSamples - cutFirstFrames - 2);
            float stepOffset = (float)cutFirstFrames / sourceSamples * targetClip.length;
            float sampleTimeStep = targetClip.length / sourceSamples;
            samples = sourceSamples - cutFirstFrames - cutLastFrames;
            float step = 1f / (float)samples;

#if UNITY_EDITOR
            nextProgressUpdate = 0d;
#endif
            if (displayEditorProgressBar) ProgressBar("Preparing foot analysis...", 0f);

            #region Getting Root Motion Bone

            Transform rootMotionBone = null;
            SkinnedMeshRenderer[] skin = animator.GetComponentsInChildren<SkinnedMeshRenderer>();
            if( skin != null )
                if( skin.Length > 0 )
                {
                    SkinnedMeshRenderer mostBones = skin.OrderBy( s => s.bones.Length ).First();
                    if( mostBones != null ) rootMotionBone = mostBones.rootBone;
                }

            if( rootMotionBone == null ) rootMotionBone = hips;

            #endregion


            #region Calculating helper directions

            Vector3 localFootToGround, ankleForward, ankleToToes, ankleToToesForward, ankleToToesNorm;

            Vector3 footInRoot = rootTr.InverseTransformPoint(foot.position);
            ReferenceFootLocalX = footInRoot.x;
            ReferenceCharacterHeight = (Vector3.Distance(rootTr.InverseTransformPoint(upperLeg.position), rootTr.InverseTransformPoint(knee.position)) + Vector3.Distance(rootTr.InverseTransformPoint(knee.position), footInRoot)) * 2f;
            Animator referenceAnimator = animator.GetComponent<Animator>();

            if (referenceAnimator != null && referenceAnimator.isHuman)
            {
                Transform head = referenceAnimator.GetBoneTransform(HumanBodyBones.Head);

                if (head != null) ReferenceCharacterHeight = Mathf.Abs(rootTr.InverseTransformPoint(head.position).y);
                if (foot == referenceAnimator.GetBoneTransform(HumanBodyBones.RightFoot)) ReferenceFootLocalX = Mathf.Abs(ReferenceFootLocalX) + 0.0001f;
                else if (foot == referenceAnimator.GetBoneTransform(HumanBodyBones.LeftFoot)) ReferenceFootLocalX = -Mathf.Abs(ReferenceFootLocalX) - 0.0001f;
            }

            footInRoot.y = 0f;
            localFootToGround = foot.InverseTransformPoint(rootTr.TransformPoint(footInRoot));

            ankleForward = foot.InverseTransformPoint( foot.position + rootTr.forward ).normalized;

            if( optionalToes )
                ankleToToes = foot.InverseTransformPoint( optionalToes.position );
            else
            {
                ankleToToes = ankleForward * ( Vector3.Distance( foot.position, knee.position ) + Vector3.Distance( upperLeg.position, knee.position ) ) * 0.325f;
            }

            if( optionalToes )
            {
                Vector3 mapped = optionalToes.position;
                mapped.y = foot.position.y;
                ankleToToesForward = foot.InverseTransformPoint( mapped );
            }
            else
            {
                ankleToToesForward = ankleToToes;
            }

            ankleToToesNorm = ankleToToes.normalized;

            _footForward = ankleForward;
            _footToToes = ankleToToes;
            _footToToesForw = ankleToToesForward;
            _footLocalToGround = localFootToGround;

            _footRotMapping = Quaternion.FromToRotation( foot.InverseTransformDirection( rootTr.right ), Vector3.right );
            _footRotMapping *= Quaternion.FromToRotation( foot.InverseTransformDirection( rootTr.up ), Vector3.up );

            #endregion


            #region Sampling Positions


            Vector3 soleUp = foot.InverseTransformDirection(rootTr.up);
            Vector3 startRootPosition = rootTr.InverseTransformPoint( rootMotionBone.position );
            GroundingCurve = new AnimationCurve();
            Vector3[] contactHeels = mode == EAnalyzeMode.FeetFlatPriority ? new Vector3[samples] : null;
            Vector3[] contactToes = mode == EAnalyzeMode.FeetFlatPriority ? new Vector3[samples] : null;

            for( int i = 0; i < samples; i++ )
            {
                if (displayEditorProgressBar) ProgressBar("Sampling leg animation data", (float)i / samples);

                MotionSample s = new MotionSample();

                // rootMotionBone Root Motion Cancelling -----------------------------------
                float sampleTime = stepOffset + sampleTimeStep * i;

                if (SampleAnimation != null) SampleAnimation(sampleTime);
                else targetClip.SampleAnimation(animator.gameObject, sampleTime);

                // Measure support in a fixed reference frame, before cancelling root motion for the preview
                if (contactHeels != null)
                {
                    Vector3 heel = foot.TransformPoint(localFootToGround);
                    contactHeels[i] = rootMxRev.MultiplyPoint(heel);
                    contactToes[i] = rootMxRev.MultiplyPoint(heel + foot.TransformVector(ankleToToesForward));
                }

                if (AfterAnimationSample != null) AfterAnimationSample();

                if( removeRootMotion )
                {
                    rootMotionBone.localPosition = Vector3.zero;
                    Vector3 hipsLocal = animator.InverseTransformPoint( hips.position );
                    hipsLocal.z = 0f;
                    hips.position = animator.TransformPoint( hipsLocal );
                }

                s.sampledAnkleRoot = rootMxRev.MultiplyPoint( foot.position );
                s.contactRootPosition = rootMxRev.MultiplyPoint(animator.position);
                s.contactRootRotation = Quaternion.Inverse(rootMx.rotation) * animator.rotation;
                s.contactSoleOffset = rootMxRev.MultiplyVector(foot.TransformVector(localFootToGround));
                s.contactToeOffset = rootMxRev.MultiplyVector(foot.TransformVector(ankleToToesForward));
                HasGroundContactFrames = true;
                s.soleUpAlignment = Vector3.Dot(foot.TransformDirection(soleUp).normalized, rootTr.up);

                Vector3 preR = rootMotionBone.position;

                Vector3 refPosition = rootTr.InverseTransformPoint( rootMotionBone.position );
                rootMotionBone.position = rootTr.TransformPoint( refPosition.x, refPosition.y, startRootPosition.z );
                s.sampledRootLocal = rootTr.InverseTransformPoint( rootMotionBone.position );
                s.sampledFootInRMLocal = rootMotionBone.InverseTransformPoint( foot.position );
                s.sampledFootInAnimLocal = animator.InverseTransformPoint( foot.position );

                // Foot Center grounding position -----------------------------------
                Vector3 sampledFoot = foot.position;
                s.sampledAnkleLocal = rootTr.InverseTransformPoint( sampledFoot ); // Foot ankle

                sampledFoot += foot.TransformVector( localFootToGround );
                s.sampledFootLocal = rootTr.InverseTransformPoint( sampledFoot ); // Foot on ground


                // Toes -----------------------------------
                Vector3 sampledToes = GetSamplingToesPoint( foot, toesTreshold );
                // Heel -----------------------------------
                Vector3 sampledHeel = GetSamplingHeelPoint( foot, heelTreshold );

                if( mode != EAnalyzeMode.HeelFeetWide )
                {
                    s.sampledToesLocal = rootTr.InverseTransformPoint( sampledToes );
                    s.sampledHeelLocal = rootTr.InverseTransformPoint( sampledHeel );
                }
                else
                {
                    sampledToes = foot.position;
                    sampledToes += foot.TransformVector( ankleToToes ); // Ankle position offsetted to ground position
                    sampledToes += foot.TransformVector( ankleToToesForward ) * localFootToGround.magnitude * 4f; // Ankle position slightly forwarded
                    s.sampledToesLocal = rootTr.InverseTransformPoint( sampledToes );
                    sampledHeel = foot.position;
                    sampledHeel += foot.TransformVector( localFootToGround ); // Ankle position offsetted to ground position
                    sampledHeel -= foot.TransformVector( ankleForward ) * localFootToGround.magnitude * .8f; // Ankle position slightly forwarded
                    s.sampledHeelLocal = rootTr.InverseTransformPoint( sampledHeel );
                }

                // Knee and upper leg ---------
                s.sampledKneeLocal = rootTr.InverseTransformPoint( knee.position );
                s.sampledUpperLegLocal = rootTr.InverseTransformPoint( upperLeg.position );

                sampledData.Add( s );
            }

            if( displayEditorProgressBar ) ProgressBar( "Restoring character pose", 1f );

            #region Restoring object pose --------------------------------------------

            // Restore the captured reference pose without requiring an Animator Controller
            if (targetClip.isLooping)
            {
                float endTime = stepOffset + sampleTimeStep * samples;

                if (SampleAnimation != null) SampleAnimation(endTime);
                else targetClip.SampleAnimation(animator.gameObject, endTime);

                if (AfterAnimationSample != null) AfterAnimationSample();

                if (removeRootMotion)
                {
                    rootMotionBone.localPosition = Vector3.zero;
                    Vector3 hipsLocal = animator.InverseTransformPoint(hips.position);
                    hipsLocal.z = 0f;
                    hips.position = animator.TransformPoint(hipsLocal);
                }

                contactEndSample = new MotionSample();
                contactEndSample.sampledAnkleRoot = rootMxRev.MultiplyPoint(foot.position);
                contactEndSample.contactRootPosition = rootMxRev.MultiplyPoint(animator.position);
                contactEndSample.contactRootRotation = Quaternion.Inverse(rootMx.rotation) * animator.rotation;
                contactEndSample.contactSoleOffset = rootMxRev.MultiplyVector(foot.TransformVector(localFootToGround));
                contactEndSample.contactToeOffset = rootMxRev.MultiplyVector(foot.TransformVector(ankleToToesForward));
            }

            RestorePoseBackup();

            #endregion

            #endregion

            if( displayEditorProgressBar ) ProgressBar( "Checking collected data", 0f );

            // Lowest / Highest coords ---------------------------------------
            LowestFootCoords = new Vector3( float.MaxValue, float.MaxValue, float.MaxValue );
            HighestFootCoords = new Vector3( float.MinValue, float.MinValue, float.MinValue );
            for( int i = 0; i < samples; ++i )
            {
                if( sampledData[i].sampledFootLocal.x < LowestFootCoords.x ) LowestFootCoords.x = sampledData[i].sampledFootLocal.x;
                if( sampledData[i].sampledFootLocal.y < LowestFootCoords.y ) LowestFootCoords.y = sampledData[i].sampledFootLocal.y;
                if( sampledData[i].sampledFootLocal.z < LowestFootCoords.z ) LowestFootCoords.z = sampledData[i].sampledFootLocal.z;

                if( sampledData[i].sampledFootLocal.x > HighestFootCoords.x ) HighestFootCoords.x = sampledData[i].sampledFootLocal.x;
                if( sampledData[i].sampledFootLocal.y > HighestFootCoords.y ) HighestFootCoords.y = sampledData[i].sampledFootLocal.y;
                if( sampledData[i].sampledFootLocal.z > HighestFootCoords.z ) HighestFootCoords.z = sampledData[i].sampledFootLocal.z;
            }

            FootCoordsDiffs = new Vector3( LowestFootCoords.x - HighestFootCoords.x, LowestFootCoords.y - HighestFootCoords.y, LowestFootCoords.z - HighestFootCoords.z );

            // Analyzing motion with sampled data
            float refScale = Vector3.Distance(rootTr.InverseTransformPoint(knee.position), rootTr.InverseTransformPoint(foot.position)) * 0.1f;
            float heightTreshold = GetHeightTresholdScale( knee, foot, refScale );

            bool? lastGrounded = null;
            float holding = 0f;
            float stepLen = (float)1 / (float)samples;

            approximateFootLocalXPosDuringPush = sampledData[0].sampledFootLocal.x;
            approximateFootLocalZPosDuringPush = sampledData[0].sampledFootLocal.z;
            bool wasAppFootXPushGrnd = false;
            bool wasAppFootZPushGrnd = false;

            // Grounded set to true when foot-toes bottom or heel on ground (with 100% toes grounding was too long)
            // To false when toes and heel over ground position
            for( int i = 0; i < samples; ++i )
            {
                if (displayEditorProgressBar) ProgressBar("Checking foot contacts", (float)i / samples);
                float cycle = (float)i / (float)samples;

                MotionSample s = sampledData[i];

                s.grounded = false;

                if( mode != EAnalyzeMode.HeelFeetWide )
                {
                    // Heel foot position y check
                    if( s.sampledHeelLocal.y < heightTreshold * heelGroundedTresh + floorOffset ) s.grounded = true;

                    // Middle foot position y check
                    //float footMidToes = Mathf.LerpUnclamped(s.sampledFootLocal.y, s.sampledToesLocal.y, 0.6f);
                    if( s.sampledToesLocal.y < heightTreshold * toesGroundedTresh + floorOffset ) s.grounded = true;
                }
                else
                {
                    if( s.sampledHeelLocal.y < heightTreshold * heelGroundedTresh + floorOffset
                        || s.sampledFootLocal.y < heightTreshold * toesGroundedTresh + floorOffset ) s.grounded = true;

                }

                if (mode == EAnalyzeMode.FeetFlatPriority)
                {
                    int radius = Mathf.Max(1, Mathf.RoundToInt(0.08f / sampleTimeStep));
                    int previousIndex = Mathf.Max(0, i - radius);
                    int nextIndex = Mathf.Min(samples - 1, i + radius);
                    Vector3 heelVelocity = GetSupportVelocity(contactHeels, i, previousIndex, nextIndex, sampleTimeStep);
                    Vector3 toeVelocity = GetSupportVelocity(contactToes, i, previousIndex, nextIndex, sampleTimeStep);
                    float alignment = Mathf.Min(s.soleUpAlignment, Mathf.Min(sampledData[previousIndex].soleUpAlignment, sampledData[nextIndex].soleUpAlignment));
                    float height = s.sampledFootLocal.y - floorOffset;
                    float legLength = refScale * 20f;
                    float flatConfidence = EvaluateFlatFootConfidence(alignment, heelVelocity, height, legLength);
                    float supportConfidence = Mathf.Max(EvaluateStationaryFootConfidence(alignment, heelVelocity, height, legLength), EvaluateStationaryFootConfidence(alignment, toeVelocity, height, legLength));
                    s.flatGroundingWeight = Mathf.Max(flatConfidence, supportConfidence) * Mathf.Clamp01(flatFeetPriority);

                    if (s.flatGroundingWeight >= 0.7f) s.grounded = true;
                }

                // Keep short contact intervals alive without carrying the timer into the next step
                if (s.grounded)
                {
                    holding = lastGrounded == true ? holding + stepLen : stepLen;
                }
                else if (lastGrounded == true && holding < holdOnGround)
                {
                    holding += stepLen;
                    s.grounded = true;
                }
                else holding = 0f;

                // Detected grounding
                if( lastGrounded != true && s.grounded == true )
                {
                    startStepFootLocal = s.sampledFootLocal;
                    startStepFootLocalIndex = i;
                    startStepFootProgress = (float)i / (float)( samples );
                }
                else
                    // Detected unground
                    if( lastGrounded == true && s.grounded == false )
                {
                    endStepFootLocal = s.sampledFootLocal;
                    endStepFootLocalIndex = i;
                    endStepFootProgress = (float)i / (float)( samples );
                }

                lastGrounded = s.grounded;

                if( s.grounded )
                {
                    float preCycle = cycle - 2f / (float)samples;
                    if( preCycle < 0f ) preCycle += 1f;
                    Vector3 diff = GetFootLocalPosition( cycle ) - GetFootLocalPosition( preCycle );
                    diff.y = 0f;
                    approximateFootPushDirection += diff;

                    #region Approximate Local Foot X when grounded

                    if( wasAppFootXPushGrnd == false )
                    {
                        wasAppFootXPushGrnd = true;
                        approximateFootLocalXPosDuringPush = s.sampledFootLocal.x;
                    }
                    else
                    {
                        approximateFootLocalXPosDuringPush = Mathf.Lerp( approximateFootLocalXPosDuringPush, s.sampledFootLocal.x, 0.5f );
                    }

                    #endregion

                    #region Approximate Local Foot Z when grounded

                    if( wasAppFootZPushGrnd == false )
                    {
                        wasAppFootZPushGrnd = true;
                        approximateFootLocalZPosDuringPush = s.sampledFootLocal.z;
                    }
                    else
                    {
                        approximateFootLocalZPosDuringPush = Mathf.Lerp( approximateFootLocalZPosDuringPush, s.sampledFootLocal.z, 0.5f );
                    }

                    #endregion


                }

                approximateFootPushDirection.Normalize();
                approximateFootPushDirectionDominant = ADVectorMethods.ChooseDominantAxis( approximateFootPushDirection );

                // Checking for leg swinging
                Vector3 pre = GetFootLocalPosition( cycle - ( step ) );
                Vector3 curr = GetFootLocalPosition( cycle );

                if( curr.z > pre.z ) s.swingForwards = true;


                float refSc = refScale;
                if( refSc < 0.4f ) refSc = 0.4f;
                float val = Mathf.Clamp( s.sampledFootLocal.y / refSc, 0.2f, 1f );
                if( s.grounded ) val = 0f;
                if (i > 0 && holdOnGround <= 0f && mode != EAnalyzeMode.FeetFlatPriority)
                {
                    MotionSample previous = sampledData[i - 1];
                    float previousToe = mode != EAnalyzeMode.HeelFeetWide ? previous.sampledToesLocal.y : previous.sampledFootLocal.y;
                    float currentToe = mode != EAnalyzeMode.HeelFeetWide ? s.sampledToesLocal.y : s.sampledFootLocal.y;
                    float previousMargin = Mathf.Min(previous.sampledHeelLocal.y - heightTreshold * heelGroundedTresh, previousToe - heightTreshold * toesGroundedTresh) - floorOffset;
                    float currentMargin = Mathf.Min(s.sampledHeelLocal.y - heightTreshold * heelGroundedTresh, currentToe - heightTreshold * toesGroundedTresh) - floorOffset;

                    if ((previousMargin < 0f) != (currentMargin < 0f))
                    {
                        float crossing = Mathf.InverseLerp(previousMargin, currentMargin, 0f);
                        float crossingTime = (i - 1 + crossing) / samples;

                        if (crossing > 0.0001f && crossing < 0.9999f) GroundingCurve.AddKey(crossingTime, 0.05f);
                    }
                }

                GroundingCurve.AddKey( cycle, val );

            }



            // Keep clip endpoints and contact boundaries while reducing redundant height samples
            GroundingCurve.AddKey(1f, targetClip.isLooping ? GroundingCurve[0].value : GroundingCurve[GroundingCurve.length - 1].value);
            GroundingCurve = ReduceGroundingCurve(GroundingCurve, 0.05f);

#if UNITY_EDITOR

            for (int k = 0; k < GroundingCurve.length; k++)
            {
                UnityEditor.AnimationUtility.SetKeyLeftTangentMode( GroundingCurve, k, UnityEditor.AnimationUtility.TangentMode.Linear );
                UnityEditor.AnimationUtility.SetKeyRightTangentMode( GroundingCurve, k, UnityEditor.AnimationUtility.TangentMode.Linear );
            }
#endif

            // Prediction when leg is going to step down ---------------------------------------
            for( int i = 0; i < samples; ++i )
            {
                if (displayEditorProgressBar) ProgressBar("Defining additional data", (float)i / samples);

                MotionSample s = sampledData[i];
                if( s.grounded ) continue;

                if( s.sampledFootLocal.z < 0 ) // if foot .z is behind origin then we set prediction state only when foot swings forward
                {
                    if( s.swingForwards )
                    {
                        if( s.sampledFootLocal.z > LowestFootCoords.z / 2f ) s.predictState = true;
                    }
                }
                else // When foot .z is in front of origin
                    s.predictState = true;
            }

            if( displayEditorProgressBar ) ProgressBar( "Finalizing", 1f );

            RestorePoseBackup();

            if( displayEditorProgressBar ) ProgressBar( "", 1.1f );

            analyzed = true;

            return sampledData;
        }

        /// <summary> Reduce linear height error while preserving every transition through the grounding threshold </summary>
        public static AnimationCurve ReduceGroundingCurve(AnimationCurve curve, float heightTolerance = 0.05f)
        {
            if (curve == null) return null;
            if (curve.length < 3) return curve;

            Keyframe[] keys = curve.keys;
            bool[] keep = new bool[keys.Length];
            keep[0] = true;
            keep[keys.Length - 1] = true;

            // Protect both ends of each contact edge, including a single-sample contact or airborne gap
            for (int i = 1; i < keys.Length; i++)
            {
                if ((keys[i - 1].value < 0.05f) != (keys[i].value < 0.05f))
                {
                    keep[i - 1] = true;
                    keep[i] = true;
                }
            }

            Stack<Vector2Int> ranges = new Stack<Vector2Int>();
            int start = 0;

            for (int i = 1; i < keys.Length; i++)
            {
                if (!keep[i]) continue;

                ranges.Push(new Vector2Int(start, i));
                start = i;
            }

            while (ranges.Count > 0)
            {
                Vector2Int range = ranges.Pop();
                float largestError = Mathf.Max(0f, heightTolerance);
                int split = -1;

                for (int i = range.x + 1; i < range.y; i++)
                {
                    float progress = Mathf.InverseLerp(keys[range.x].time, keys[range.y].time, keys[i].time);
                    float height = Mathf.Lerp(keys[range.x].value, keys[range.y].value, progress);
                    float error = Mathf.Abs(keys[i].value - height);

                    if (error <= largestError) continue;

                    largestError = error;
                    split = i;
                }

                if (split < 0) continue;

                keep[split] = true;
                ranges.Push(new Vector2Int(range.x, split));
                ranges.Push(new Vector2Int(split, range.y));
            }

            List<Keyframe> reduced = new List<Keyframe>();

            for (int i = 0; i < keys.Length; i++)
            {
                if (keep[i]) reduced.Add(keys[i]);
            }

            // Assign explicit slopes so interpolation is linear outside the Unity Editor as well
            for (int i = 0; i < reduced.Count; i++)
            {
                Keyframe key = reduced[i];
                key.weightedMode = WeightedMode.None;
                key.inTangent = i == 0 ? 0f : (key.value - reduced[i - 1].value) / (key.time - reduced[i - 1].time);
                key.outTangent = i == reduced.Count - 1 ? 0f : (reduced[i + 1].value - key.value) / (reduced[i + 1].time - key.time);
                reduced[i] = key;
            }

            AnimationCurve result = new AnimationCurve(reduced.ToArray());
            result.preWrapMode = curve.preWrapMode;
            result.postWrapMode = curve.postWrapMode;

            return result;
        }

        /// <summary> Use both sides of a sample so a jump apex does not appear stationary </summary>
        private static Vector3 GetSupportVelocity(Vector3[] positions, int index, int previous, int next, float timeStep)
        {
            Vector3 incoming = (positions[index] - positions[previous]) / Mathf.Max(timeStep, (index - previous) * timeStep);
            Vector3 outgoing = (positions[next] - positions[index]) / Mathf.Max(timeStep, (next - index) * timeStep);
            float incomingHorizontal = incoming.x * incoming.x + incoming.z * incoming.z;
            float outgoingHorizontal = outgoing.x * outgoing.x + outgoing.z * outgoing.z;
            Vector3 velocity = incomingHorizontal > outgoingHorizontal ? incoming : outgoing;
            velocity.y = Mathf.Max(Mathf.Abs(incoming.y), Mathf.Abs(outgoing.y));

            return velocity;
        }

        /// <summary> A nearly stationary heel or toe can support the body while the foot rolls through a step </summary>
        public static float EvaluateStationaryFootConfidence(float soleAlignment, Vector3 velocity, float height, float legLength)
        {
            if (legLength <= 0.0001f) return 0f;

            float alignment = Mathf.InverseLerp(Mathf.Cos(50f * Mathf.Deg2Rad), Mathf.Cos(25f * Mathf.Deg2Rad), soleAlignment);
            float vertical = 1f - Mathf.InverseLerp(0.25f, 0.55f, Mathf.Abs(velocity.y) / legLength);
            float stationary = 1f - Mathf.InverseLerp(0.25f, 0.7f, new Vector2(velocity.x, velocity.z).magnitude / legLength);
            float proximity = 1f - Mathf.InverseLerp(0.1f, 0.3f, Mathf.Max(0f, height) / legLength);

            return Mathf.SmoothStep(0f, 1f, alignment * vertical * stationary * proximity);
        }

        /// <summary> Extra contact confidence for a flat, slowly moving foot near a plausible support height </summary>
        public static float EvaluateFlatFootConfidence(float soleAlignment, Vector3 velocity, float height, float legLength)
        {
            if (legLength <= 0.0001f) return 0f;

            float flat = Mathf.InverseLerp(Mathf.Cos(20f * Mathf.Deg2Rad), Mathf.Cos(5f * Mathf.Deg2Rad), soleAlignment);
            float vertical = 1f - Mathf.InverseLerp(0.04f, 0.35f, Mathf.Abs(velocity.y) / legLength);
            float horizontal = 1f - Mathf.InverseLerp(0.15f, 0.75f, new Vector2(velocity.x, velocity.z).magnitude / legLength);
            float proximity = 1f - Mathf.InverseLerp(0.2f, 0.5f, Mathf.Max(0f, height) / legLength);

            return Mathf.SmoothStep(0f, 1f, flat * vertical * horizontal * proximity);
        }

        /// <summary> Height lost during the preceding airborne phase, normalized by the reference character height </summary>
        public float GetStepHeightStrength(float progress)
        {
            if (sampledData == null || sampledData.Count < 2) return 0f;
            if (ReferenceCharacterHeight <= 0.0001f) return 0f;

            float landingHeight = GetFootLocalPosition(progress).y;
            float peak = landingHeight;
            bool foundAirborne = false;
            bool looping = targetClip != null && targetClip.isLooping;
            float step = 1f / sampledData.Count;

            for (int i = 1; i <= sampledData.Count; i++)
            {
                float sampleProgress = progress - i * step;

                if (!looping && sampleProgress < 0f) break;

                bool grounded = GroundedIn(sampleProgress);

                if (grounded && foundAirborne) break;
                if (grounded) continue;

                foundAirborne = true;
                peak = Mathf.Max(peak, GetFootLocalPosition(sampleProgress).y);
            }

            return Mathf.Clamp01((peak - landingHeight) / ReferenceCharacterHeight);
        }

        public float GetFlatGroundingWeight(float progress)
        {
            RefreshInterpolationIndexes(progress);

            return Mathf.Lerp(sampledData[i_lowerIndex].flatGroundingWeight, sampledData[i_higherIndex].flatGroundingWeight, i_progress);
        }

        public float GetRefScale( Transform knee, Transform foot )
        {
            return Vector3.Distance( foot.position, knee.position ) * 0.1f;
        }

        public float GetTresholdLength( Transform knee, Transform foot, float treshold, float amplification = 1f )
        {
            float refSc = GetHeightTresholdScale( knee, foot ) + LowestFootCoords.y;
            return GetAmplified02Range( 1f - treshold, amplification ) * refSc;
        }

        public float GetHeightTresholdScale( Transform knee, Transform foot, float? refScale = null )
        {
            float refs;
            if( refScale == null ) refs = GetRefScale( knee, foot ); else refs = refScale.Value;
            return refs + LowestFootCoords.y;
        }


        #region Requesting positions

        public Vector3 GetToesFootLocalPosition( float progress, float toesToFoot = 0.5f )
        {
            return Vector3.LerpUnclamped( GetToesLocalPosition( progress ), GetFootLocalPosition( progress ), toesToFoot );
        }

        public Vector3 GetToesLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledToesLocal, sampledData[i_higherIndex].sampledToesLocal, i_progress );
        }

        public bool HasGroundContactFrames;
        [SerializeField] private MotionSample contactEndSample;

        /// <summary> Keep root motion continuous for contacts crossing the loop boundary </summary>
        Matrix4x4 GetContactSamples(float progress, out MotionSample a, out MotionSample b, out float blend)
        {
            bool looping = targetClip != null && targetClip.isLooping && contactEndSample != null;
            int cycle = looping ? Mathf.FloorToInt(progress) : 0;
            float sample = (looping ? progress - cycle : Mathf.Clamp01(progress)) * sampledData.Count;
            int index = Mathf.Clamp(Mathf.FloorToInt(sample), 0, sampledData.Count - 1);
            a = sampledData[index];
            b = index + 1 < sampledData.Count ? sampledData[index + 1] : looping ? contactEndSample : a;
            blend = Mathf.Clamp01(sample - index);
            Matrix4x4 frame = Matrix4x4.identity;

            if (cycle == 0) return frame;

            MotionSample first = sampledData[0];
            Matrix4x4 delta = Matrix4x4.TRS(contactEndSample.contactRootPosition, contactEndSample.contactRootRotation, Vector3.one) * Matrix4x4.TRS(first.contactRootPosition, first.contactRootRotation, Vector3.one).inverse;

            if (cycle < 0) delta = delta.inverse;

            for (int i = 0; i < Mathf.Abs(cycle); i++) frame = frame * delta;

            return frame;
        }

        /// <summary> Transform the captured animation frame into the current animator frame </summary>
        public Matrix4x4 GetGroundContactFrame(float progress)
        {
            Matrix4x4 cycle = GetContactSamples(progress, out MotionSample a, out MotionSample b, out float blend);

            return cycle * Matrix4x4.TRS(Vector3.LerpUnclamped(a.contactRootPosition, b.contactRootPosition, blend), Quaternion.SlerpUnclamped(a.contactRootRotation, b.contactRootRotation, blend), Vector3.one);
        }

        public Vector3 GetGroundContactPosition(float progress, float toesSupport)
        {
            Matrix4x4 cycle = GetContactSamples(progress, out MotionSample a, out MotionSample b, out float blend);
            Vector3 start = a.sampledAnkleRoot + a.contactSoleOffset + a.contactToeOffset * toesSupport;
            Vector3 end = b.sampledAnkleRoot + b.contactSoleOffset + b.contactToeOffset * toesSupport;

            return cycle.MultiplyPoint(Vector3.LerpUnclamped(start, end, blend));
        }

        public Vector3 GetAnkleRootPosition(float progress)
        {
            RefreshInterpolationIndexes(progress);

            return Vector3.LerpUnclamped(sampledData[i_lowerIndex].sampledAnkleRoot, sampledData[i_higherIndex].sampledAnkleRoot, i_progress);
        }

        public Vector3 GetAnkleLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledAnkleLocal, sampledData[i_higherIndex].sampledAnkleLocal, i_progress );
        }

        public MotionSample GetSampleInProgress( float progress, bool higher = true )
        {
            RefreshInterpolationIndexes( progress );

            if( higher )
                return sampledData[i_higherIndex];
            else
                return sampledData[i_lowerIndex];
        }

        public Vector3 GetFootLocalPositionInAnimator( float progress )
        {
            progress = RoundCycle( progress );
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledFootInAnimLocal, sampledData[i_higherIndex].sampledFootInAnimLocal, i_progress );
        }

        public Vector3 GetFootLocalPositionInRootMotion( float progress )
        {
            progress = RoundCycle( progress );
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledFootInRMLocal, sampledData[i_higherIndex].sampledFootInRMLocal, i_progress );
        }

        public Vector3 GetFootLocalPosition( float progress )
        {
            progress = RoundCycle( progress );
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledFootLocal, sampledData[i_higherIndex].sampledFootLocal, i_progress );
        }

        public Vector3 GetHeelLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledHeelLocal, sampledData[i_higherIndex].sampledHeelLocal, i_progress );
        }

        public Vector3 GetUpperLegLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledUpperLegLocal, sampledData[i_higherIndex].sampledUpperLegLocal, i_progress );
        }

        public Vector3 GetRootLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledRootLocal, sampledData[i_higherIndex].sampledRootLocal, i_progress );
        }

        public Vector3 GetKneeLocalPosition( float progress )
        {
            RefreshInterpolationIndexes( progress );
            return Vector3.LerpUnclamped( sampledData[i_lowerIndex].sampledKneeLocal, sampledData[i_higherIndex].sampledKneeLocal, i_progress );
        }

        #endregion


        #region Requesting info

        public bool GroundedIn( float progress )
        {
            //RefreshInterpolationIndexes(progress);

            if( sampledData == null ) return false;
            if( sampledData.Count == 0 ) return false;
            //if (progress > 1f) progress -= 1f;
            //if (progress < 0f) progress += 1f;

            if (GroundingCurve == null) return false;

            progress = targetClip != null && targetClip.isLooping ? Mathf.Repeat(progress, 1f) : Mathf.Clamp01(progress);

            return GroundingCurve.EvaluateWithTimeOffset(progress) < 0.05f;

            //if (i_progress > 0.5f)
            //    return sampledData[i_higherIndex].grounded;
            //else
            //    return sampledData[i_lowerIndex].grounded;
        }

        public bool PredictIn( float progress )
        {
            RefreshInterpolationIndexes( progress );

            if( i_progress > 0.5f )
                return sampledData[i_higherIndex].predictState;
            else
                return sampledData[i_lowerIndex].predictState;
        }

        public bool GetSwingingForward( float progress )
        {
            RefreshInterpolationIndexes( progress );

            if( i_progress > 0.5f )
                return sampledData[i_higherIndex].swingForwards;
            else
                return sampledData[i_lowerIndex].swingForwards;
        }


        public float GetAmplified02Range( float enterValue, float amplifyAfter1UpTo2 = 5f )
        {
            if( enterValue <= 1f ) return enterValue;
            float a = -( 1f - enterValue );
            return enterValue + a * amplifyAfter1UpTo2;
        }




        #region Interpolation Preparations

        private int i_gameFrame = -1;
        public int i_lowerIndex;
        public int i_higherIndex;
        public float i_progress;
        public float i_forProgress;
        /// <summary>
        /// After refreshing use i_lowerIndex and i_higherIndex for interpolation samples
        /// </summary>
        public void RefreshInterpolationIndexes( float progress )
        {
            if( sampledData == null ) return;
            if( sampledData.Count == 0 ) return;

            if( progress == i_forProgress )
                if( i_gameFrame == Time.frameCount ) return; // Limiting calculations if not needed to recompute in game frame

            i_gameFrame = Time.frameCount;
            i_forProgress = progress;

            bool looping = targetClip == null || targetClip.isLooping;
            i_progress = looping ? RoundCycle(i_forProgress) : Mathf.Clamp(i_forProgress, 0f, (sampledData.Count - 1f) / sampledData.Count);
            i_higherIndex = Mathf.CeilToInt( i_progress * sampledData.Count );

            if( i_higherIndex > sampledData.Count - 1 )
            {
                i_lowerIndex = sampledData.Count - 1; i_higherIndex = 0;
                i_progress = Mathf.InverseLerp( i_lowerIndex, sampledData.Count, i_progress * sampledData.Count );
            }
            else
            {
                i_lowerIndex = Mathf.FloorToInt( i_progress * sampledData.Count );
                i_progress = Mathf.InverseLerp( i_lowerIndex, i_higherIndex, i_progress * sampledData.Count );
            }
        }

        #endregion


        #endregion


#if UNITY_EDITOR
        [System.NonSerialized] private double nextProgressUpdate;
#endif

        void ProgressBar( string text, float prog )
        {
#if UNITY_EDITOR

            if( string.IsNullOrEmpty( text ) || prog > 1f )
            {
                UnityEditor.EditorUtility.ClearProgressBar();
                return;
            }

            double time = UnityEditor.EditorApplication.timeSinceStartup;

            if (time < nextProgressUpdate) return;

            nextProgressUpdate = time + 0.1d;
            UnityEditor.EditorUtility.DisplayProgressBar("Leg Motion Analysis...", text, prog);
#endif
        }

        /// <summary>
        /// Rounding cycle to value 0 to 1
        /// When progress is  1.5 then returns 0.5 ... When progress is -0.2 then returns 0.8
        /// </summary>
        public static float RoundCycle( float cycleProgress )
        {
            return cycleProgress - Mathf.Floor( cycleProgress );
        }


        public ADLegAnimationClipMotion GetCopy()
        {
            return base.MemberwiseClone() as ADLegAnimationClipMotion;
        }


        [System.Serializable]
        public class MotionSample
        {

            #region Sampling positions

            public Vector3 sampledToesLocal;
            public Vector3 sampledAnkleRoot;
            public Vector3 contactRootPosition;
            public Quaternion contactRootRotation = Quaternion.identity;
            public Vector3 contactSoleOffset;
            public Vector3 contactToeOffset;
            public Vector3 sampledFootLocal;
            public Vector3 sampledAnkleLocal;
            public Vector3 sampledHeelLocal;
            public Vector3 sampledKneeLocal;
            public Vector3 sampledUpperLegLocal;
            public Vector3 sampledRootLocal;
            public Vector3 sampledFootInRMLocal;
            public Vector3 sampledFootInAnimLocal;

            #endregion

            /// <summary> Foot touches ground level </summary>
            public bool grounded = false;
            public float soleUpAlignment;
            public float flatGroundingWeight;
            /// <summary> Foot swings forwards but not touching ground </summary>
            public bool predictState = false;
            /// <summary> Swinging forwards instant after pushing back from ground</summary>
            public bool swingForwards = false;
            /// <summary> Swinging forwards with some delay after pushing back from ground</summary>
            //public bool swingForwardsToStep = false;

            public MotionSample GetCopy()
            {
                return base.MemberwiseClone() as MotionSample;
            }
        }

        #region Transforms Pose Restore

        static void StorePoseBackup( Transform rootTransform )
        {
            poseBackup.Clear();

            foreach( Transform t in rootTransform.GetComponentsInChildren<Transform>() )
            {
                TransformsBackup b = new TransformsBackup();
                b.t = t;
                b.localPos = t.localPosition;
                b.localRot = t.localRotation;
                b.localScale = t.localScale;
                poseBackup.Add( b );
            }
        }

        static void RestorePoseBackup()
        {
            for( int i = poseBackup.Count - 1; i >= 0; i-- ) poseBackup[i].Restore();

            poseBackup.Clear();
        }

        public static List<TransformsBackup> poseBackup = new List<TransformsBackup>();
        public struct TransformsBackup
        {
            public Transform t;
            public Vector3 localPos;
            public Quaternion localRot;
            public Vector3 localScale;

            public void Restore()
            {
                if( t == null ) return;
                t.localPosition = localPos;
                t.localRotation = localRot;
                t.localScale = localScale;
            }
        }


        public Vector3 GetSamplingToesPoint( Transform foot, float tresh )
        {
            Vector3 sampledToes = foot.position;
            sampledToes += foot.TransformVector( _footLocalToGround ); // Ankle position offsetted to ground position
            sampledToes += foot.TransformVector( _footToToesForw ) * _footLocalToGround.magnitude * ( 4f - Mathf.LerpUnclamped( 0f, 0.1f, tresh ) ); // Ankle position slightly forwarded
            return sampledToes;
        }

        public Vector3 GetSamplingHeelPoint( Transform foot, float tresh )
        {
            Vector3 sampledHeel = foot.position;
            sampledHeel += foot.TransformVector( _footLocalToGround ); // Ankle position offsetted to ground position
            sampledHeel -= foot.TransformVector( _footForward ) * _footLocalToGround.magnitude * ( .6f - Mathf.Lerp( 0f, 2f, tresh ) ); // Ankle position slightly forwarded
            return sampledHeel;
        }


        #endregion

    }

}
