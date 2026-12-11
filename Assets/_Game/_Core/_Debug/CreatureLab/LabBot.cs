using System.Collections.Generic;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using UnityEngine;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Creature Lab's autoplay bot (LabAutopilot, AgentScripts/Enemies/LabAutoplay.cs): plays the player through
    // IPlayerIntentSource against the nearest enemy, closing most of the aim error each frame (capped turn rate, slow Perlin
    // wobble) and firing when on target; semi-automatic guns and melee weapons are pulsed. Modes: stand, backpedal, strafe, kite
    // (sprints away when close, turns to shoot when far); "+ads" aims down sights beyond 6 m; "+human" aims like a person
    // (user, 2026-12-12): a reaction delay on a new target, a slower, shakier hand whose aim trails a moving target, bursts with
    // pauses to re-centre, a looser trigger, and it stops strafing to shoot. `watch` aims but never fires.
    public sealed class LabBot : IPlayerIntentSource
    {
        const float TurnDegPerSecond = 420f;
        const float FireCone = 2.5f;
        const float KiteNear = 6f, KiteFar = 13f;
        const float HumanReaction = 0.3f, HumanTurn = 260f, HumanGain = 0.18f, HumanLag = 0.15f, HumanWobble = 2.5f, HumanCone = 4f;
        static readonly Vector2 HumanBurst = new(0.45f, 0.9f), HumanPause = new(0.25f, 0.45f);
        const int HumanPulse = 9;

        readonly Player _player;
        readonly EnemyRegistry _enemies;
        readonly string _mode;
        readonly bool _ads, _semi, _melee, _head, _watch, _human;
        readonly float _wobble;
        readonly int? _slot;
        readonly float _seed = Random.value * 100f;
        readonly Queue<(float Time, Vector3 Point)> _seen = new();
        EnemyBrain _target;
        float _reactAt, _burstEnd, _pauseEnd;
        int _frame;
        bool _kiting, _wasFiring;

        public int Jams { get; private set; }

        // `slot`: the hotbar slot it selects first (null = what's in hand); `semi`: pulse the trigger; `melee`: walk in and swing.
        public LabBot(Player player, EnemyRegistry enemies, string mode, string aimAt, float wobble, int? slot, bool semi, bool melee, bool watch)
        {
            _player = player;
            _enemies = enemies;
            _ads = mode.Contains("+ads");
            _human = mode.Contains("+human");
            _mode = mode.Replace("+ads", "").Replace("+human", "");
            _head = aimAt == "head";
            _wobble = wobble * (_human ? HumanWobble : 1f);
            _slot = slot;
            _semi = semi;
            _melee = melee;
            _watch = watch;
        }

        public EnemyBrain Nearest()
        {
            Vector3 from = _player.transform.position;
            EnemyBrain best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain e = _enemies[i];
                float d = Vector3.Distance(e.transform.position, from);
                if (!e.IsDead && d < bestDistance)
                {
                    bestDistance = d;
                    best = e;
                }
            }
            return best;
        }

        public PlayerIntent Read(float deltaTime)
        {
            _frame++;
            var intent = new PlayerIntent();
            if (_slot.HasValue && _frame < 5)
            {
                intent.SelectSlot = _slot;
                return intent;
            }
            EnemyBrain target = Nearest();
            if (target == null)
                return intent;
            Transform view = _player.View;
            float distance = Vector3.Distance(target.transform.position, _player.transform.position);
            if (_mode == "kite")
                _kiting = distance < KiteNear || (_kiting && distance < KiteFar);

            float t = Time.time;
            if (target != _target)
            {
                _target = target;
                _seen.Clear();
                _reactAt = t + (_human ? HumanReaction : 0f);
            }
            Vector3 aim = _human ? Trailing(AimPoint(target), t) : AimPoint(target);
            bool reacting = t < _reactAt;
            if (_kiting)
            {
                Vector3 away = _player.transform.position - target.transform.position;
                away.y = 0f;
                aim = view.position + away.normalized * 10f;
            }
            Vector3 want = (aim - view.position).normalized;
            Vector3 forward = view.forward;
            Vector2 wobble = _kiting ? Vector2.zero : new Vector2(Mathf.PerlinNoise(_seed, t * 1.7f) - 0.5f, Mathf.PerlinNoise(_seed + 7f, t * 1.7f) - 0.5f) * (2f * _wobble);
            float yawError = Mathf.DeltaAngle(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg) + wobble.x;
            float pitchError = Mathf.Asin(Mathf.Clamp(want.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg + wobble.y;
            float step = (_human ? HumanTurn : TurnDegPerSecond) * deltaTime;
            float gain = reacting ? 0f : _human ? HumanGain : 0.35f;
            intent.LookDegrees = new Vector2(Mathf.Clamp(yawError * gain, -step, step), Mathf.Clamp(pitchError * gain, -step, step));
            float error = new Vector2(yawError, pitchError).magnitude;

            switch (_mode)
            {
                case "backpedal": intent.Move = Vector2.down; break;
                case "strafe": intent.Move = new Vector2(Mathf.Sign(Mathf.Sin(t * Mathf.PI / 1.4f)), 0f); break;
                case "kite":
                    if (_kiting)
                    {
                        intent.Move = Vector2.up;
                        intent.Sprint = true;
                    }
                    break;
            }
            if (_player.HeldItem is HeldGun gun && gun.Gun != null)
            {
                GunInstance instance = gun.Gun.Item;
                if (instance.IsJammed)
                {
                    Jams++;
                    instance.SetJammed(false);
                }
                if (instance.Rounds == 0)
                    intent.Reload = true;
            }
            bool fire = !_kiting && !_watch && !reacting && (_melee ? error < 8f && distance < 2.6f : error < (_human ? HumanCone : FireCone) && distance < 60f);
            if (_human && fire && !_semi && !_melee)
                fire = Burst(t);
            if (_human && fire && _mode == "strafe")
                intent.Move = Vector2.zero;
            if (_semi || _melee)
            {
                bool pulse = _frame % (_human ? HumanPulse : 4) == 0;
                intent.Fire = fire && pulse;
                intent.FirePressed = fire && pulse;
            }
            else
            {
                intent.Fire = fire;
                intent.FirePressed = fire && !_wasFiring;
            }
            _wasFiring = intent.Fire;
            if (_ads && !_kiting && !_melee && distance > 6f)
                intent.Aim = true;
            if (_melee && distance > 2.2f && !_kiting)
                intent.Move = Vector2.up;
            return intent;
        }

        // Where the target was HumanLag ago: a person's aim trails a moving target.
        Vector3 Trailing(Vector3 point, float now)
        {
            _seen.Enqueue((now, point));
            while (_seen.Count > 1 && now - _seen.Peek().Time > HumanLag)
                _seen.Dequeue();
            return _seen.Peek().Point;
        }

        // Automatic fire in bursts: true while a burst runs; between bursts a pause to re-centre.
        bool Burst(float now)
        {
            if (now < _pauseEnd)
                return false;
            if (_burstEnd <= 0f)
                _burstEnd = now + Random.Range(HumanBurst.x, HumanBurst.y);
            if (now < _burstEnd)
                return true;
            _burstEnd = 0f;
            _pauseEnd = now + Random.Range(HumanPause.x, HumanPause.y);
            return false;
        }

        Vector3 AimPoint(EnemyBrain e)
        {
            if (_head)
            {
                Animator a = e.Animation != null ? e.Animation.Animator : null;
                Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
                if (head != null)
                    return head.position;
                return e.transform.position + Vector3.up * e.Body.Height * 0.88f;
            }
            return e.transform.position + Vector3.up * e.Body.Height * 0.6f;
        }
    }
}
