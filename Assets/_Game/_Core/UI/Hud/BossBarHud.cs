using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.LocalizationSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // The boss bar (F10): the nearest living boss (EnemyDefinition.Boss) that has noticed the player and is within its BarRange
    // shows its name and health along the top of the screen, tinted while it roars into a new phase and can't be hurt. Looks
    // for one a few times a second; scenes without enemies show none.
    public sealed class BossBarHud : PlayerHudView
    {
        const float LookInterval = 0.25f;

        [SerializeField] CanvasGroup _group;
        [SerializeField] TMP_Text _title;
        [SerializeField, Tooltip("A Filled image")] Image _fill;
        [SerializeField] Color _fillColor = new(0.86f, 0.22f, 0.2f, 1f);
        [SerializeField, Tooltip("Fill while it can't be hurt (roaring into a phase)")] Color _guardedColor = new(0.85f, 0.8f, 0.75f, 1f);
        [SerializeField, Min(0.1f), Tooltip("Seconds the bar takes to fade in or out")] float _fade = 0.3f;

        EnemyRegistry _enemies;
        EnemyBrain _boss;
        float _nextLook;

        [Inject]
        void Construct(IObjectResolver resolver) => resolver.TryResolve(out _enemies);

        void Awake()
        {
            if (_group != null)
                _group.alpha = 0f;
        }

        void LateUpdate()
        {
            if (_group == null || _fill == null)
                return;
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookInterval;
                EnemyBrain boss = Find();
                if (boss != _boss)
                {
                    _boss = boss;
                    if (boss != null && _title != null)
                        _title.text = boss.Definition.Boss.Title.Text();
                }
            }
            bool shown = _boss != null && !_boss.IsDead && _boss.isActiveAndEnabled;
            _group.alpha = Mathf.MoveTowards(_group.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime / _fade);
            if (!shown)
                return;
            _fill.fillAmount = _boss.Body.Health.Normalized;
            _fill.color = _boss.Mods.Invulnerable ? _guardedColor : _fillColor;
        }

        EnemyBrain Find()
        {
            if (_enemies == null || Player == null)
                return null;
            Vector3 from = Player.Transform.position;
            EnemyBrain best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyBrain e = _enemies[i];
                BossSettings boss = e.Definition != null ? e.Definition.Boss : null;
                if (boss == null || e.IsDead || !e.Senses.Alerted)
                    continue;
                float distance = Vector3.Distance(from, e.transform.position);
                if (distance <= boss.BarRange && distance < bestDistance)
                {
                    best = e;
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
