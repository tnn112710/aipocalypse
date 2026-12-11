using System;
using System.Threading;
using MB13.Aipocalypse.Core.Events;
using MB13.Aipocalypse.Core.LocalizationSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // Presents PlayerRespawnFlow: the eyes close, the death menu shows "Recovering to Base..." with a filling bar while the respawn
    // is prepared (at least the style's MinLoadingTime), "Click to continue" once it's ready, and fades away when the player is back.
    public sealed class DeathScreenHud : PlayerHudView
    {
        [SerializeField] DeathScreenView _view;

        IDisposable _subscriptions;
        InputService _input;
        bool _open;

        [Inject]
        void Construct(IAsyncSubscriber<PlayerRespawnFading> fading, IAsyncSubscriber<PlayerRespawning> respawning,
            ISubscriber<RespawnStageChanged> stageChanged, InputService input)
        {
            _input = input;
            _subscriptions = DisposableBag.Create(
                fading.Subscribe(OnFadingAsync),
                respawning.Subscribe(OnRespawningAsync),
                stageChanged.Subscribe(OnStageChanged));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _subscriptions?.Dispose();
        }

        protected override void Unbind(IPlayer player) => Close(fade: false);

        async UniTask OnFadingAsync(PlayerRespawnFading _, CancellationToken cancellation)
        {
            if (Player == null)
                return;
            _open = true;
            Tween eyes = _view.CloseEyes();
            // Space cuts the eyes closing short (a press from a later frame: the one that skipped the fall doesn't count twice).
            int from = Time.frameCount;
            await UniTask.WaitWhile(() => eyes.IsActive() && eyes.IsPlaying() && !Skipped(from), cancellationToken: cancellation);
            if (eyes.IsActive())
                eyes.Complete(true);
            if (!_open || this == null)
                return;
            _view.SetStatus(_view.Style.LoadingText.Text(), pulse: false);
            _view.ShowMenu();
            _view.FillBar(_view.Style.BarBeforeReady, _view.Style.MinLoadingTime, Ease.InOutSine);
        }

        // At least MinLoadingTime, unless Space skips it.
        async UniTask OnRespawningAsync(PlayerRespawning _, CancellationToken cancellation)
        {
            if (!_open)
                return;
            float until = Time.time + _view.Style.MinLoadingTime;
            int from = Time.frameCount;
            await UniTask.WaitUntil(() => Time.time >= until || Skipped(from), cancellationToken: cancellation);
        }

        // A skip pressed after `frame`.
        bool Skipped(int frame) => Time.frameCount > frame && _input != null && _input.SkipPressed;

        void OnStageChanged(RespawnStageChanged change)
        {
            if (change.Stage == RespawnStage.Ready && _open)
            {
                _view.FillBar(1f, _view.Style.BarFinishTime, Ease.OutSine);
                _view.SetStatus(_view.Style.ContinueText.Text(), pulse: true);
            }
            else if (change.Stage == RespawnStage.None)
                Close(fade: true);
        }

        void Close(bool fade)
        {
            if (!_open)
                return;
            _open = false;
            if (fade)
                _view.HideMenu();
            else
                _view.HideAll();
        }
    }
}
