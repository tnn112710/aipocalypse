using System;
using MB13.Aipocalypse.Core.AudioSystem;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.PlayerSystem;
using Ami.BroAudio;
using DamageNumbersPro;
using DG.Tweening;
using MessagePipe;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // Hits the active player lands (DamageDealt from the player): a hit marker round the crosshair, bigger and red on a
    // kill, a hit or kill sound, and a pooled damage number at the hit point (the critical prefab for headshots). Shotgun pellets in
    // one frame mark once.
    public sealed class HitFeedbackHud : PlayerHudView
    {
        [Header("Marker")]
        [SerializeField, Tooltip("The X round the crosshair; scaled and faded")] RectTransform _marker;
        [SerializeField] CanvasGroup _markerGroup;
        [SerializeField, Tooltip("Tinted hit / kill")] Graphic[] _markerParts = Array.Empty<Graphic>();
        [SerializeField, InlineEditor, Tooltip("Colors, timing and pop of the marker and kill numbers")] HitFeedbackStyle _style;

        [Header("Sound")]
        [SerializeField] SoundID _hitSound;
        [SerializeField] SoundID _killSound;
        [SerializeField, Tooltip("A headshot (critical hitbox), killing or not: a crunch played over the hit or kill sound; empty = none")]
        SoundID _headshotSound;

        [Header("Damage numbers")]
        [SerializeField, Tooltip("Damage Numbers Pro prefab with pooling on; empty = no numbers")] DamageNumber _damageNumber;
        [SerializeField, Tooltip("Number for critical hits (headshots): its own color and spam group, so it never combines with " +
            "normal numbers; empty = the normal one")] DamageNumber _criticalNumber;

        AudioService _audio;
        IDisposable _subscription;
        Tween _tween;
        Vector3 _markerScale;
        int _markedFrame = -1;
        bool _markedKill;

        [Inject]
        void Construct(AudioService audio, ISubscriber<DamageDealt> dealt)
        {
            _audio = audio;
            _subscription = dealt.Subscribe(OnDamageDealt);
        }

        void Awake()
        {
            _markerScale = _marker.localScale;
            _markerGroup.alpha = 0f;
        }

        protected override void Start()
        {
            if (_damageNumber != null)
                _damageNumber.PrewarmPool();
            base.Start();
        }

        protected override void Unbind(IPlayer player) => HideMarker();

        protected override void OnDestroy()
        {
            _subscription?.Dispose();
            _tween?.Kill();
            base.OnDestroy();
        }

        void OnDamageDealt(DamageDealt hit)
        {
            IPlayer player = Player;
            if (player == null || hit.Info.Source != player.Transform.gameObject || ReferenceEquals(hit.Target, player))
                return;

            bool kill = hit.Result.Killed;
            // Colors live on the prefabs: tinting a pooled number would stick to it, and combined numbers keep the absorber's.
            DamageNumber prefab = hit.Info.Critical && _criticalNumber != null ? _criticalNumber : _damageNumber;
            if (prefab != null)
                prefab.Spawn(hit.Info.Point + Vector3.up * _style.NumberLift, hit.Result.Applied);

            // One marker and sound per frame; a kill among them wins.
            if (_markedFrame == Time.frameCount && (_markedKill || !kill))
                return;
            _markedFrame = Time.frameCount;
            _markedKill = kill;
            _audio.Play(kill ? _killSound : _hitSound);
            if (hit.Info.Critical && _headshotSound.IsValid())
                _audio.Play(_headshotSound);
            ShowMarker(kill);
        }

        void ShowMarker(bool kill)
        {
            _tween?.Kill();
            HitFeedbackStyle style = _style;
            Color color = kill ? style.KillColor : style.HitColor;
            foreach (Graphic part in _markerParts)
                part.color = color;
            float duration = kill ? style.KillDuration : style.HitDuration;
            _markerGroup.alpha = 1f;
            _marker.localScale = _markerScale * (kill ? style.KillPop : style.HitPop);
            // Real time, so a kill's hit stop doesn't freeze the marker.
            _tween = DOTween.Sequence()
                .Append(_marker.DOScale(_markerScale, duration * style.PopShare).SetEase(Ease.OutCubic))
                .Join(_markerGroup.DOFade(0f, duration).SetEase(Ease.InQuad))
                .SetUpdate(true);
        }

        void HideMarker()
        {
            _tween?.Kill();
            _tween = null;
            if (_markerGroup != null)
                _markerGroup.alpha = 0f;
        }
    }
}
