using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Combat;
using UnityEngine;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // A gun-butt shove (K4): a tap of the melee key with a gun in hand pushes the nearest thing in front back and staggers a
    // light enemy; held, the key draws the melee weapon as before. On a staggered enemy (IFinishable) it's the finisher: a heavy
    // blow that kills a weakened enemy and pays back health (PlayerKillPayout). Costs stamina, has a cooldown.
    public sealed class PlayerShove
    {
        readonly Transform _eye;
        readonly GameObject _self;
        readonly PlayerCombatTuning _tuning;
        readonly DamageService _damage;
        readonly AudioService _audio;
        readonly Stamina _stamina;
        readonly PlayerHeadBob _headBob;
        readonly Collider[] _hits = new Collider[16];
        float _readyAt;
        float _keyDownAt = -1f;

        public PlayerShove(Transform eye, GameObject self, PlayerCombatTuning tuning, DamageService damage, AudioService audio, Stamina stamina,
            PlayerHeadBob headBob)
        {
            _eye = eye;
            _self = self;
            _tuning = tuning;
            _damage = damage;
            _audio = audio;
            _stamina = stamina;
            _headBob = headBob;
        }

        // Turns a melee-key press with a gun in hand into a shove (on release before HoldToDraw) or the draw (held that long).
        public PlayerIntent Filter(PlayerIntent intent, int meleeSlot, bool holdingGun, bool keyHeld, float now)
        {
            if (intent.Shove)
            {
                intent.Shove = false;
                Shove(now);
                return intent;
            }
            if (!holdingGun || meleeSlot < 0)
            {
                _keyDownAt = -1f;
                return intent;
            }
            if (intent.SelectSlot == meleeSlot)
            {
                _keyDownAt = now;
                intent.SelectSlot = null;
            }
            else if (_keyDownAt >= 0f)
            {
                if (keyHeld && now - _keyDownAt >= _tuning.HoldToDraw)
                {
                    intent.SelectSlot = meleeSlot;
                    _keyDownAt = -1f;
                }
                else if (!keyHeld)
                {
                    _keyDownAt = -1f;
                    Shove(now);
                }
            }
            return intent;
        }

        void Shove(float now)
        {
            if (now < _readyAt || !_stamina.CanExert)
                return;
            _readyAt = now + _tuning.Cooldown;
            _stamina.Spend(_tuning.StaminaCost);
            _headBob.Punch(_tuning.ViewPunch);
            _audio.Play(_tuning.SwingSound);

            Vector3 origin = _eye.position, forward = _eye.forward;
            Vector3 flat = new Vector3(forward.x, 0f, forward.z).normalized;
            int count = Physics.OverlapSphereNonAlloc(origin + forward * (_tuning.Range * 0.5f), _tuning.Range * 0.6f, _hits, _tuning.Layers,
                QueryTriggerInteraction.Ignore);
            IDamageable best = null;
            Vector3 bestPoint = default;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                IDamageable target = hit.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || hit.transform.IsChildOf(_self.transform))
                    continue;
                Vector3 point = hit.ClosestPoint(origin);
                Vector3 to = point - origin;
                if (to.magnitude > _tuning.Range || Vector3.Angle(forward, to) > _tuning.Arc * 0.5f || to.magnitude >= bestDistance)
                    continue;
                best = target;
                bestPoint = point;
                bestDistance = to.magnitude;
            }
            if (best == null)
                return;
            bool finish = best is IFinishable finishable && finishable.CanBeFinished;
            var info = finish
                ? new DamageInfo(_tuning.FinisherDamage, DamageType.Finisher, bestPoint, flat * _tuning.FinisherPush, _self, critical: true)
                : new DamageInfo(_tuning.Damage, DamageType.Shove, bestPoint, flat * _tuning.Push, _self, stagger: _tuning.Stagger);
            _damage.Deal(best, info);
            _audio.PlayAt(_tuning.HitSound, bestPoint);
        }
    }
}
