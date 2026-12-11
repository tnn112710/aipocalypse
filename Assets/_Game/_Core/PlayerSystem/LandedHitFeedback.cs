using System;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Events;
using MessagePipe;
using MoreMountains.Feedbacks;
using Unity.Profiling;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.PlayerSystem
{
    // On the Player prefab: a short hit stop and camera kick when this player's hit staggers an enemy or kills it with a
    // headshot, at most one per MinInterval so crowd fights don't stutter; every other kill gets a light kick and a tiny stop
    // (at most one a frame). Never on every bullet.
    public sealed class LandedHitFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("A hit that staggered its target")] MMF_Player _stagger;
        [SerializeField, Tooltip("A kill on a critical hitbox (headshot)")] MMF_Player _headshotKill;
        [SerializeField, Tooltip("Any other kill: a light camera kick and a tiny hit stop (KillFeelSetup)")] MMF_Player _kill;
        [SerializeField, Tooltip("A melee swing landing on something that takes damage")] MMF_Player _meleeHit;
        [SerializeField, Min(0f), Tooltip("Real seconds after one plays before the next may: spraying a crowd kills or staggers " +
            "something every second or so, and back-to-back hit stops read as stutter")]
        float _minInterval = 3f;

        GameObject _self;
        Player _player;
        int _kickFrame = -1;
        float _nextAt;
        int _lightFrame = -1;
        IDisposable _subscription;

        [Inject]
        void Construct(ISubscriber<DamageDealt> dealt)
        {
            var player = GetComponentInParent<IPlayer>();
            _self = player != null ? player.Transform.gameObject : null;
            _player = GetComponentInParent<Player>();
            _subscription = dealt.Subscribe(OnDealt, e => _self != null && e.Info.Source == _self);
        }

        static readonly ProfilerMarker HitMarker = new("Aipocalypse.LandedHitFeedback.OnHit");

        void OnDealt(DamageDealt hit)
        {
            using var _ = HitMarker.Auto();
            // Every landed shot nudges the view (one a frame: a shotgun blast is one kick).
            if (hit.Info.Type == DamageType.Gunshot && _player != null && _kickFrame != Time.frameCount && hit.Result.Applied > 0f)
            {
                _kickFrame = Time.frameCount;
                _player.KickView();
            }
            MMF_Player feedback = hit.Result.Killed ? (hit.Info.Critical ? _headshotKill : null) : hit.Result.Staggered ? _stagger : null;
            if (feedback != null && Time.unscaledTime >= _nextAt)
            {
                _nextAt = Time.unscaledTime + _minInterval;
                _lightFrame = Time.frameCount;
                feedback.PlayFeedbacks(transform.position);
                return;
            }

            // The light ones aren't rationed, only kept to one a frame (a shotgun blast, a cleave).
            MMF_Player light = hit.Info.Type is DamageType.Melee or DamageType.Shove or DamageType.Finisher ? _meleeHit : hit.Result.Killed ? _kill : null;
            if (light == null || _lightFrame == Time.frameCount)
                return;
            _lightFrame = Time.frameCount;
            light.PlayFeedbacks(transform.position);
        }

        void OnDestroy() => _subscription?.Dispose();
    }
}
