using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Plays a whoosh when the rod swings forward to cast, and another when it is pulled back to retract the bobber or
    /// strike a hooked fish. Put it anywhere under the fisher, next to the <see cref="AudioSource"/> that should play it.
    /// The cast is detected from the <see cref="FishingSession"/> phase and the pull back from the animator's Retract
    /// bobber trigger, so the sounds follow the animations without extra events.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class FishingRodWhoosh : MonoBehaviour, IFishingBobberTriggerReceiver
    {
        private const float DefaultVolume = 0.7f;
        private const float PitchVariation = 0.06f;
        private const float MinVolumeScale = 0.85f;
        // The Retract trigger can fire twice for one swing (normal time and the animator safety net).
        private const float MinTimeBetweenWhooshes = 0.3f;

        [Tooltip("Whooshes played when the rod swings forward to cast. One is picked at random each time.")]
        [SerializeField] private AudioClip[] castClips;

        [Tooltip("Whooshes played when the rod is pulled back, to retract the bobber or strike a hooked fish. One is picked at random each time.")]
        [SerializeField] private AudioClip[] pullBackClips;

        [Tooltip("Loudness of the whooshes.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = DefaultVolume;

        private AudioSource audioSource;
        private FishingSession session;
        private FishingSession.SessionPhase lastPhase;
        private float lastWhooshTime;
        private int lastCastIndex = -1;
        private int lastPullBackIndex = -1;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            session = FishingComponentLookup.Find<FishingSession>(this);
        }

        private void OnEnable()
        {
            lastPhase = session != null ? session.Phase : FishingSession.SessionPhase.Idle;
            lastWhooshTime = float.NegativeInfinity;
            lastCastIndex = -1;
            lastPullBackIndex = -1;
        }

        private void Update()
        {
            if (session == null) return;

            FishingSession.SessionPhase phase = session.Phase;
            if (phase == FishingSession.SessionPhase.Casting && lastPhase != FishingSession.SessionPhase.Casting)
            {
                PlayCastWhoosh();
            }

            lastPhase = phase;
        }

        /// <inheritdoc />
        public void OnBobberTriggered(FishingBobberTriggerType triggerType)
        {
            if (triggerType == FishingBobberTriggerType.Retract && isActiveAndEnabled)
            {
                PlayPullBackWhoosh();
            }
        }

        /// <summary>Plays one cast whoosh right away. Use it to add the sound to your own cast animations or code.</summary>
        public void PlayCastWhoosh()
        {
            Play(castClips, ref lastCastIndex);
        }

        /// <summary>Plays one pull-back whoosh right away. Use it to add the sound to your own pull or strike animations.</summary>
        public void PlayPullBackWhoosh()
        {
            Play(pullBackClips, ref lastPullBackIndex);
        }

        private void Play(AudioClip[] clips, ref int lastIndex)
        {
            if (clips == null || clips.Length == 0 || audioSource == null) return;
            if (Time.time - lastWhooshTime < MinTimeBetweenWhooshes) return;

            int index = RandomClipPicker.PickNonRepeating(clips.Length, lastIndex);
            AudioClip clip = clips[index];
            if (clip == null) return;

            lastIndex = index;
            lastWhooshTime = Time.time;
            audioSource.pitch = 1f + Random.Range(-PitchVariation, PitchVariation);
            audioSource.PlayOneShot(clip, volume * Random.Range(MinVolumeScale, 1f));
        }
    }
}
