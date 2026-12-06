using SunfishCreations.Common;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Water feedback of a <see cref="FishingBobber"/>: spawns ripple rings when it lands, on every nibble and when a fish bites.
    /// Put it on the bobber prefab. Needs a <see cref="SunfishWaterRipples"/> in the scene.
    /// </summary>
    [RequireComponent(typeof(FishingBobber))]
    public class FishingBobberEffects : MonoBehaviour
    {
        [Tooltip("Ripple ring spawned on the water when the bobber lands.")]
        [SerializeField] private WaterRippleSettings landingRipple = new WaterRippleSettings(1f, 0.6f, 2.5f, 0.35f);

        [Tooltip("Ripple ring spawned on the water on every nibble.")]
        [SerializeField] private WaterRippleSettings nibbleRipple = new WaterRippleSettings(0.45f, 0.4f, 1.5f, 0.15f);

        [Tooltip("Ripple ring spawned on the water when the fish bites.")]
        [SerializeField] private WaterRippleSettings biteRipple = new WaterRippleSettings(1.2f, 0.8f, 2f, 0.4f);

        private FishingBobber bobber;

        private void Awake()
        {
            bobber = GetComponent<FishingBobber>();
        }

        private void OnEnable()
        {
            bobber.Landed += OnLanded;
            bobber.Nibbled += OnNibbled;
            bobber.Bit += OnBit;
        }

        private void OnDisable()
        {
            bobber.Landed -= OnLanded;
            bobber.Nibbled -= OnNibbled;
            bobber.Bit -= OnBit;
        }

        private void OnLanded()
        {
            SunfishWaterRipples.EmitAtSurface(transform.position, landingRipple);
        }

        private void OnNibbled()
        {
            SunfishWaterRipples.EmitAtSurface(transform.position, nibbleRipple);
        }

        private void OnBit()
        {
            SunfishWaterRipples.EmitAtSurface(transform.position, biteRipple);
        }
    }
}
