using UnityEngine;
using UnityEngine.Audio;

namespace SunfishCreations.Common
{
    /// <summary>
    /// Plays a looping background ambience (birds, wind, forest) with a short crossfade at every repeat, so the loop point
    /// is never heard, even with compressed clips that carry a little silence at their start or end.
    /// Drop it on any GameObject in the scene and assign a clip. It creates its own audio sources at runtime.
    /// </summary>
    public class AmbienceLoop : MonoBehaviour
    {
        private const float DefaultVolume = 0.5f;
        private const float CrossfadeDuration = 1.5f;
        private const float StartFadeInDuration = 2f;
        // The crossfade never takes more than this share of the clip, so very short clips still loop.
        private const float MaxCrossfadeShareOfClip = 0.25f;
        private const int SourceCount = 2;

        [Tooltip("Ambience sound to loop for as long as this object is enabled.")]
        [SerializeField] private AudioClip clip;

        [Tooltip("Loudness of the ambience.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = DefaultVolume;

        [Tooltip("Optional Audio Mixer group to route the ambience through. Leave empty to play it directly.")]
        [SerializeField] private AudioMixerGroup output;

        private readonly AudioSource[] sources = new AudioSource[SourceCount];
        private int activeSourceIndex;
        private double activeStartDspTime;
        private double nextStartDspTime;
        private bool isNextLoopScheduled;
        private float crossfade;
        private float fadeInStartTime;

        /// <summary>Changes the ambience loudness at runtime.</summary>
        /// <param name="newVolume">Loudness between 0 and 1.</param>
        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
        }

        private void OnEnable()
        {
            CreateSourcesIfNeeded();
            if (clip == null) return;

            crossfade = Mathf.Min(CrossfadeDuration, clip.length * MaxCrossfadeShareOfClip);
            fadeInStartTime = Time.unscaledTime;
            activeSourceIndex = 0;
            activeStartDspTime = AudioSettings.dspTime;
            isNextLoopScheduled = false;
            sources[activeSourceIndex].Play();
        }

        private void OnDisable()
        {
            foreach (AudioSource source in sources)
            {
                if (source != null) source.Stop();
            }
        }

        private void Update()
        {
            if (clip == null || sources[activeSourceIndex] == null) return;

            double now = AudioSettings.dspTime;
            if (isNextLoopScheduled && now >= nextStartDspTime)
            {
                activeSourceIndex = (activeSourceIndex + 1) % SourceCount;
                activeStartDspTime = nextStartDspTime;
                isNextLoopScheduled = false;
            }

            int previousSourceIndex = (activeSourceIndex + SourceCount - 1) % SourceCount;
            float fadeProgress = Mathf.Clamp01((float)((now - activeStartDspTime) / crossfade));

            // The other source is reused for the next repeat only once its tail has fully faded out.
            if (!isNextLoopScheduled && fadeProgress >= 1f) ScheduleNextLoop();

            // Equal-power crossfade: the new repeat fades in while the previous one fades out.
            float startFade = Mathf.Clamp01((Time.unscaledTime - fadeInStartTime) / StartFadeInDuration);
            sources[activeSourceIndex].volume = volume * startFade * Mathf.Sin(fadeProgress * Mathf.PI * 0.5f);
            if (!isNextLoopScheduled)
            {
                sources[previousSourceIndex].volume = volume * startFade * Mathf.Cos(fadeProgress * Mathf.PI * 0.5f);
            }
        }

        private void ScheduleNextLoop()
        {
            nextStartDspTime = activeStartDspTime + clip.length - crossfade;
            AudioSource nextSource = sources[(activeSourceIndex + 1) % SourceCount];
            nextSource.Stop();
            nextSource.volume = 0f;
            nextSource.PlayScheduled(nextStartDspTime);
            isNextLoopScheduled = true;
        }

        private void CreateSourcesIfNeeded()
        {
            for (int i = 0; i < SourceCount; i++)
            {
                if (sources[i] == null) sources[i] = CreateSource();
                sources[i].clip = clip;
                sources[i].volume = 0f;
                sources[i].Stop();
            }
        }

        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.hideFlags = HideFlags.HideInInspector | HideFlags.DontSave;
            source.outputAudioMixerGroup = output;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
