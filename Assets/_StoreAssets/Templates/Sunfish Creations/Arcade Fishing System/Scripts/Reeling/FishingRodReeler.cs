using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Plays the rod reel animation and sound while the holder's <see cref="FishingReeler"/> is reeling.
    /// Lives on the rod so it travels with it and follows whoever holds it.
    /// </summary>
    public class FishingRodReeler : MonoBehaviour
    {
        private const string LogPrefix = "[FishingRodReeler]";
        private const string DefaultSpeedParameterName = "AnimSpeed";
        private const float DefaultAnimatorSpeedMultiplier = 1f;

        [Tooltip("Animator of the rod model that spins the reel handle.")]
        [SerializeField] private Animator rodAnimator;

        [Tooltip("Name of the float parameter on the rod animator that drives the reel speed.")]
        [SerializeField] private string speedParameterName = DefaultSpeedParameterName;

        [Tooltip("Multiplier applied to the reeler's reel speed to get the animator speed.")]
        [Min(0f)]
        [SerializeField] private float animatorSpeedMultiplier = DefaultAnimatorSpeedMultiplier;

        [Tooltip("Looping sound played while reeling. Optional.")]
        [SerializeField] private AudioSource reelSound;

        private FishingReeler reeler;
        private int speedParameterHash;
        private bool warnedMissingAnimator;

        private void Awake()
        {
            // Cache the hash once; the parameter name is fixed at design time.
            speedParameterHash = Animator.StringToHash(speedParameterName);
        }

        private void OnEnable()
        {
            ResolveReeler();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ApplyReeling(false);
        }

        private void OnTransformParentChanged()
        {
            if (isActiveAndEnabled)
            {
                ResolveReeler();
            }
        }

        private void ResolveReeler()
        {
            FishingReeler found = transform.root.GetComponentInChildren<FishingReeler>(true);
            if (found == reeler)
            {
                return;
            }

            Unsubscribe();
            ApplyReeling(false);
            reeler = found;
            if (reeler != null)
            {
                reeler.ReelingStarted += OnReelingStarted;
                reeler.ReelingStopped += OnReelingStopped;
                if (reeler.IsReeling)
                {
                    OnReelingStarted();
                }
            }
        }

        private void Unsubscribe()
        {
            if (reeler == null)
            {
                return;
            }

            reeler.ReelingStarted -= OnReelingStarted;
            reeler.ReelingStopped -= OnReelingStopped;
            reeler = null;
        }

        private void OnReelingStarted()
        {
            ApplyReeling(true);
        }

        private void OnReelingStopped()
        {
            ApplyReeling(false);
        }

        private void ApplyReeling(bool reeling)
        {
            if (rodAnimator != null)
            {
                float speed = reeling && reeler != null ? reeler.ReelSpeed * animatorSpeedMultiplier : 0f;
                rodAnimator.SetFloat(speedParameterHash, speed);
            }
            else if (!warnedMissingAnimator)
            {
                warnedMissingAnimator = true;
                Debug.LogWarning($"{LogPrefix} No rod animator assigned. The reel handle will not spin.", this);
            }

            if (reelSound == null)
            {
                return;
            }

            if (reeling)
            {
                if (!reelSound.isPlaying)
                {
                    reelSound.Play();
                }
            }
            else if (reelSound.isPlaying)
            {
                reelSound.Stop();
            }
        }
    }
}
