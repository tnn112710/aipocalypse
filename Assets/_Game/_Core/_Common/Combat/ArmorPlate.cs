using System;
using UnityEngine;

namespace MB13.Aipocalypse.Core.Combat
{
    // Armour with its own health on a Hitbox collider (zone Armor): a shield, a plate. While it holds it takes each hit's full
    // damage and only the hitbox's share reaches the body; broken, it hides its visual and its collider stops catching hits, so
    // shots reach what was behind it. Its owner (EnemyBody) restores it each life and reacts to Broken.
    [RequireComponent(typeof(Hitbox))]
    public sealed class ArmorPlate : MonoBehaviour
    {
        [SerializeField, Min(1f), Tooltip("Damage it takes before it breaks")] float _maxHealth = 150f;
        [SerializeField, Tooltip("Hidden when it breaks (the shield mesh); empty = nothing hides")] GameObject _visual;

        Collider _collider;
        float _health;
        bool _restored;

        public event Action<ArmorPlate> Broken;

        public float MaxHealth => _maxHealth;
        public float Health => _restored ? _health : _maxHealth;
        public bool Intact => Health > 0f;

        // Whole again, shown and catching hits (each life).
        public void Restore()
        {
            _restored = true;
            _health = _maxHealth;
            if (_collider == null)
                TryGetComponent(out _collider);
            if (_collider != null)
                _collider.enabled = true;
            if (_visual != null)
                _visual.SetActive(true);
        }

        // Takes `amount`; true when this hit broke it.
        public bool Absorb(float amount)
        {
            if (!_restored)
                Restore();
            if (_health <= 0f || amount <= 0f)
                return false;
            _health -= amount;
            if (_health > 0f)
                return false;
            _health = 0f;
            if (_collider != null)
                _collider.enabled = false;
            if (_visual != null)
                _visual.SetActive(false);
            Broken?.Invoke(this);
            return true;
        }

#if UNITY_EDITOR
        // Setup scripts and tests only.
        public void Configure(float maxHealth, GameObject visual)
        {
            _maxHealth = maxHealth;
            _visual = visual;
        }
#endif
    }
}
