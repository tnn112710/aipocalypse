using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.Combat
{
    // A part of a body that breaks after enough damage on its Hitbox collider (a horn, a leg, a crystal on a golem's back):
    // unlike an ArmorPlate the body still takes every hit; the part keeps its own count, and when it runs out it breaks
    // (hides its visual, raises Broken) and its owner applies Effect (EnemyBody → EnemyBrain.BreakPart). Restored each life.
    [RequireComponent(typeof(Hitbox))]
    public sealed class BreakablePart : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("Damage on this part (after its hitbox's multiplier) that breaks it")] float _maxHealth = 200f;
        [SerializeField, Tooltip("Hidden when it breaks (the horn mesh); empty = nothing hides")] GameObject _visual;
        [SerializeField, Tooltip("What breaking it does to its owner")] PartBreak _effect = new();
        [SerializeField, Tooltip("Thrown off where the visual was when it breaks (a Mushroom Minion's cap: a PooledEffect with a " +
            "Rigidbody, launched by its owner); empty = it just vanishes")]
        Effects.PooledEffect _flyOff;
        [SerializeField, Tooltip("Its collider stops catching hits once broken (the cap is gone: shots pass where it was)")]
        bool _colliderOffWhenBroken;
        [SerializeField, Min(0f), Tooltip("Once broken, hits on its hitbox deal this multiplier instead, as a weak spot (a cracked " +
            "armoured cap: the flesh under it); 0 = the hitbox keeps its own")]
        float _exposedMultiplier;

        float _health;
        bool _restored;

        public event Action<BreakablePart> Broken;

        public PartBreak Effect => _effect;
        public Effects.PooledEffect FlyOff => _flyOff;
        public GameObject Visual => _visual;
        // Where the visual was (its renderer's centre), for the fly-off; the part's own position without one.
        public Vector3 VisualCentre => _visual != null && _visual.TryGetComponent(out Renderer renderer) ? renderer.bounds.center : transform.position;
        public float MaxHealth => _maxHealth;
        public float ExposedMultiplier => _exposedMultiplier;
        public bool IsBroken => _restored && _health <= 0f;
        // Where its visual was when it broke.
        public Vector3 BrokenAt { get; private set; }

        public void Restore()
        {
            _restored = true;
            _health = _maxHealth;
            if (_visual != null)
                _visual.SetActive(true);
            if (_colliderOffWhenBroken && TryGetComponent(out Collider collider))
                collider.enabled = true;
            if (_exposedMultiplier > 0f && TryGetComponent(out Hitbox hitbox))
                hitbox.Cover();
        }

        // Counts `amount` of damage on the part; true when this hit broke it.
        public bool Take(float amount)
        {
            if (!_restored)
                Restore();
            if (_health <= 0f || amount <= 0f)
                return false;
            _health -= amount;
            if (_health > 0f)
                return false;
            _health = 0f;
            Vector3 centre = VisualCentre;
            BrokenAt = centre;
            if (_visual != null)
                _visual.SetActive(false);
            if (_colliderOffWhenBroken && TryGetComponent(out Collider collider))
                collider.enabled = false;
            if (_exposedMultiplier > 0f && TryGetComponent(out Hitbox hitbox))
                hitbox.Expose(HitZone.WeakSpot, _exposedMultiplier, true);
            Broken?.Invoke(this);
            return true;
        }

#if UNITY_EDITOR
        // Setup scripts and tests only.
        public void Configure(float maxHealth, GameObject visual, PartBreak effect, Effects.PooledEffect flyOff = null, bool colliderOff = false,
            float exposedMultiplier = 0f)
        {
            _exposedMultiplier = exposedMultiplier;
            _maxHealth = maxHealth;
            _visual = visual;
            _effect = effect;
            _flyOff = flyOff;
            _colliderOffWhenBroken = colliderOff;
        }
#endif
    }

    // What a broken part does to its owner: a long reel, a lasting limp, attacks it can no longer make.
    [Serializable]
    public sealed class PartBreak
    {
        [Min(0f), Tooltip("Seconds it reels when the part breaks (a stagger; 0 = none)")] public float Stagger = 2f;
        [Range(0.1f, 1f), Tooltip("Its move speed × this for the rest of its life (a broken leg limps); 1 = no change")]
        public float SpeedMultiplier = 1f;
        [Tooltip("Attacks (EnemyAttack.Name) it can't make any more: the horn charge without the horn")]
        public string[] DisablesAttacks = Array.Empty<string>();
        [Tooltip("Tag it gets for good (ArmBroken): its attacks BlockedBy it stop, weak spots OpenWhile it open")]
        public CreatureTag Grants;
    }
}
