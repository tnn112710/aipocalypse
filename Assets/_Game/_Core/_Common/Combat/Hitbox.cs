using UnityEngine;

namespace MB13.Aipocalypse.Core.Combat
{
    // On a collider of something damageable: hits that land on this collider deal DamageMultiplier × their damage, in its
    // zone (a head, a limb, a weak spot, armour), and count as critical if Critical is on. DamageService.DealHit applies it;
    // an ArmorPlate on the same object takes the hit while it holds.
    [RequireComponent(typeof(Collider))]
    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Damage multiplier for hits on this collider (head: 2, limb: 0.75, armour: 0.2)")] float _damageMultiplier = 2f;
        [SerializeField, Tooltip("Hits here are critical (red damage number, headshot sound and marker)")] bool _critical = true;
        [SerializeField, Tooltip("What part of the body this is: the target's stagger rules and the hit sound read it")] HitZone _zone = HitZone.Head;

        ArmorPlate _plate;
        bool _cached;

        public float DamageMultiplier => _damageMultiplier;
        public bool Critical => _critical;
        public HitZone Zone => _zone;

        // The armour on this collider, if any.
        public ArmorPlate Plate
        {
            get
            {
                if (!_cached)
                {
                    _cached = true;
                    TryGetComponent(out _plate);
                }
                return _plate;
            }
        }

#if UNITY_EDITOR
        // Setup scripts and tests only.
        public void Configure(HitZone zone, float multiplier, bool critical)
        {
            _zone = zone;
            _damageMultiplier = multiplier;
            _critical = critical;
        }
#endif
    }
}
