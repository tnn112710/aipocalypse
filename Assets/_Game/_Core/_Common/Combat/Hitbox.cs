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
        [SerializeField, Tooltip("A weak spot that opens only while its owner has one of these tags (Exposed during a breath attack, " +
            "Tired after a rage); closed, hits here count as ClosedMultiplier, not critical. None = always as above")]
        CreatureTag _openWhile;
        [SerializeField, Min(0f), Tooltip("Hits while it's closed (armour over the weak spot)")] float _closedMultiplier = 0.5f;

        ArmorPlate _plate;
        BreakablePart _part;
        ITagged _owner;
        bool _cached;
        // Set while a broken part exposes what it covered (BreakablePart's Exposed*): replaces the serialized zone.
        bool _exposed;
        HitZone _exposedZone;
        float _exposedMultiplier;
        bool _exposedCritical;

        public float DamageMultiplier => _exposed ? _exposedMultiplier : IsOpen ? _damageMultiplier : _closedMultiplier;
        public bool Critical => _exposed ? _exposedCritical : _critical && IsOpen;
        public HitZone Zone => _exposed ? _exposedZone : IsOpen ? _zone : HitZone.Armor;
        public CreatureTag OpenWhile => _openWhile;

        // A weak spot with OpenWhile is open while its owner has one of those tags; others always are.
        public bool IsOpen
        {
            get
            {
                if (_openWhile == CreatureTag.None)
                    return true;
                Cache();
                return _owner != null && CreatureTags.HasAny(_owner.Tags, _openWhile);
            }
        }

        // Until Cover(): hits here count as `zone` × `multiplier` (a cracked cap no longer shields what's under it).
        public void Expose(HitZone zone, float multiplier, bool critical)
        {
            _exposed = true;
            _exposedZone = zone;
            _exposedMultiplier = multiplier;
            _exposedCritical = critical;
        }

        public void Cover() => _exposed = false;

        // The armour on this collider, if any.
        public ArmorPlate Plate
        {
            get
            {
                Cache();
                return _plate;
            }
        }

        // The breakable part on this collider, if any.
        public BreakablePart Part
        {
            get
            {
                Cache();
                return _part;
            }
        }

        void Cache()
        {
            if (_cached)
                return;
            _cached = true;
            TryGetComponent(out _plate);
            TryGetComponent(out _part);
            _owner = GetComponentInParent<ITagged>();
        }

#if UNITY_EDITOR
        // Setup scripts and tests only.
        public void Configure(HitZone zone, float multiplier, bool critical, CreatureTag openWhile = CreatureTag.None, float closedMultiplier = 0.5f)
        {
            _zone = zone;
            _damageMultiplier = multiplier;
            _critical = critical;
            _openWhile = openWhile;
            _closedMultiplier = closedMultiplier;
        }
#endif
    }
}
