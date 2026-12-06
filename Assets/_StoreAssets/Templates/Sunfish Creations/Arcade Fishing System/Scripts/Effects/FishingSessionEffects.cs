using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Water feedback of a fishing session that is not tied to the bobber: the splash rings and splash sound when the
    /// caught fish is pulled out of the water. Put it next to the <see cref="FishCatchPresenter"/>. Needs a
    /// <see cref="SunfishWaterRipples"/> in the scene for the rings.
    /// </summary>
    public class FishingSessionEffects : MonoBehaviour
    {
        [Tooltip("Presenter whose catch is watched. Resolved from this GameObject, then the character root, if empty.")]
        [SerializeField] private FishCatchPresenter catchPresenter;

        [Tooltip("Sound played when the caught fish is pulled out of the water. Optional.")]
        [SerializeField] private AudioSource fishExitSplashAudio;

        [Tooltip("Main ripple ring spawned when the pulled fish leaves the water.")]
        [SerializeField] private WaterRippleSettings fishExitRipple = new WaterRippleSettings(1.4f, 0.9f, 2.5f, 0.45f);

        [Tooltip("Slower second ring spawned with the main one, so the splash leaves a trailing ring behind it.")]
        [SerializeField] private WaterRippleSettings fishExitTrailingRipple = new WaterRippleSettings(0.7f, 0.45f, 3f, 0.25f);

        private void Awake()
        {
            if (catchPresenter == null)
            {
                catchPresenter = FishingComponentLookup.Find<FishCatchPresenter>(this);
            }
        }

        private void OnEnable()
        {
            if (catchPresenter != null)
            {
                catchPresenter.FishLeftWater += OnFishLeftWater;
            }
        }

        private void OnDisable()
        {
            if (catchPresenter != null)
            {
                catchPresenter.FishLeftWater -= OnFishLeftWater;
            }
        }

        private void OnFishLeftWater(Vector3 surfacePoint)
        {
            SunfishWaterRipples.Emit(surfacePoint, fishExitRipple);
            SunfishWaterRipples.Emit(surfacePoint, fishExitTrailingRipple);
            if (fishExitSplashAudio != null)
            {
                fishExitSplashAudio.Play();
            }
        }
    }
}
