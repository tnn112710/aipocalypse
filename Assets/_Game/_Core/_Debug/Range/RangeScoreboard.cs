using System;
using System.Text;
using MB13.Aipocalypse.Core.Events;
using MessagePipe;
using TMPro;
using UnityEngine;
using VContainer;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The firing range's board (a dev tool, not localized): RangeStats of the shots fired inside Zone and the hits on target
    // dummies, written to a world-space text when they change. range.reset clears it (console, pause menu's Dev tools).
    [CommandGroup("range")]
    public sealed class RangeScoreboard : MonoBehaviour
    {
        [SerializeField] TMP_Text _text;
        [SerializeField, Tooltip("World box shots must be fired from to count (the firing line and the lane)")] Bounds _zone = new(Vector3.zero, new Vector3(40f, 10f, 30f));

        readonly RangeStats _stats = new();
        readonly StringBuilder _sb = new();
        IDisposable _subscriptions;
        CommandRegistry _commands;
        bool _dirty = true;

        public RangeStats Stats => _stats;

        [Inject]
        void Construct(ISubscriber<ShotFired> shots, ISubscriber<DamageDealt> hits, IObjectResolver resolver)
        {
            _subscriptions = DisposableBag.Create(shots.Subscribe(OnShot), hits.Subscribe(OnHit));
            if (resolver.TryResolve(out _commands))
                _commands.Add(this);
        }

        void OnDestroy()
        {
            _subscriptions?.Dispose();
            _commands?.Remove(this);
        }

        void OnShot(ShotFired shot)
        {
            if (!_zone.Contains(shot.Position))
                return;
            _stats.RecordShot(Time.time);
            _dirty = true;
        }

        void OnHit(DamageDealt hit)
        {
            if (hit.Target is not TargetDummy)
                return;
            // The hit's full damage (head multiplier in), not what the dummy's health had left to lose.
            _stats.RecordHit(Time.time, hit.Info.Amount, hit.Info.Critical);
            _dirty = true;
        }

        [Command("Clear the firing range board")]
        string Reset()
        {
            _stats.Reset();
            _dirty = true;
            return "Range board cleared";
        }

        void LateUpdate()
        {
            if (!_dirty || _text == null)
                return;
            _dirty = false;
            _sb.Clear();
            _sb.Append("<b>FIRING RANGE</b>\n")
                .Append("Shots ").Append(_stats.Shots).Append("   Hits ").Append(_stats.Hits)
                .Append(" (").Append(_stats.HitsPerShot.ToString("0.00")).Append(" a shot)\n")
                .Append("Head hits ").Append(_stats.HeadHits).Append("   Damage ").Append(_stats.Damage.ToString("0")).Append('\n')
                .Append("DPS ").Append(_stats.Dps.ToString("0")).Append("   Best ").Append(_stats.BestDps.ToString("0")).Append('\n')
                .Append("<size=55%>DPS: this string of fire, misses and reloads in</size>");
            _text.SetText(_sb);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.6f);
            Gizmos.DrawWireCube(_zone.center, _zone.size);
        }
    }
}
