using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // A health bar over every living enemy within range in front of the camera, just above the top of its body (EnemyBody.
    // Height, so each kind's size gets its own height), smaller far away, in the elite colour for elites. Scenes without
    // enemies (no EnemyRegistry) show none. Pooled bars on their own canvas; a fill changes only when the health does.
    public sealed class EnemyHealthBarsHud : PlayerHudView
    {
        [SerializeField, Tooltip("Off = no enemy health bars (the whole feature)")] bool _show = true;
        [SerializeField, Tooltip("Inactive template (Back image, Fill child: a Filled image), cloned once per bar")] RectTransform _template;
        [SerializeField, Min(1f), Tooltip("Metres from the camera")] float _range = 40f;
        [SerializeField, Min(1)] int _maxBars = 30;
        [SerializeField, Min(0f), Tooltip("Metres above the top of the body")] float _headroom = 0.35f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Bar size at the edge of the range, against close by")] float _farScale = 0.55f;
        [SerializeField] Color _fillColor = new(0.86f, 0.22f, 0.2f, 1f);
        [SerializeField, Tooltip("Fill of an elite (the elite eyes' violet)")] Color _eliteColor = new(0.7f, 0.42f, 1f, 1f);

        EnemyRegistry _enemies;
        InputService _input;
        RectTransform[] _bars;
        Image[] _fills;
        float[] _shownFill;
        bool[] _shownElite;

        [Inject]
        void Construct(IObjectResolver resolver, InputService input)
        {
            _input = input;
            resolver.TryResolve(out _enemies);
        }

        void Awake()
        {
            _bars = new RectTransform[_maxBars];
            _fills = new Image[_maxBars];
            _shownFill = new float[_maxBars];
            _shownElite = new bool[_maxBars];
            if (_template == null)
                return;
            _template.gameObject.SetActive(false);
            for (int i = 0; i < _maxBars; i++)
            {
                _bars[i] = Instantiate(_template, _template.parent, false);
                _bars[i].name = $"Bar{i}";
                _fills[i] = _bars[i].Find("Fill").GetComponent<Image>();
                _shownFill[i] = -1f;
                _fills[i].color = _fillColor;
            }
        }

        protected override void Unbind(IPlayer player) => HideFrom(0);

        void LateUpdate()
        {
            IPlayer player = Player;
            Camera view = ViewCamera.Current;
            if (!_show || _enemies == null || _template == null || view == null || player == null || player.IsDead || (_input != null && _input.IsUIRequested))
            {
                HideFrom(0);
                return;
            }
            Vector3 eye = view.transform.position;
            int used = 0;
            for (int i = 0; i < _enemies.Count && used < _maxBars; i++)
            {
                EnemyBrain enemy = _enemies[i];
                EnemyBody body = enemy.Body;
                if (body == null || body.Health == null || enemy.IsDead)
                    continue;
                Vector3 top = enemy.transform.position + Vector3.up * (body.Height + _headroom);
                float distance = Vector3.Distance(top, eye);
                if (distance > _range)
                    continue;
                Vector3 screen = view.WorldToScreenPoint(top);
                if (screen.z <= 0f)
                    continue;
                Show(used, screen, distance, body.Health, enemy.IsElite);
                used++;
            }
            HideFrom(used);
        }

        void Show(int index, Vector3 screen, float distance, Health health, bool elite)
        {
            RectTransform bar = _bars[index];
            if (!bar.gameObject.activeSelf)
                bar.gameObject.SetActive(true);
            bar.position = new Vector3(screen.x, screen.y, 0f);
            bar.localScale = Vector3.one * Mathf.Lerp(1f, _farScale, distance / _range);
            float fill = health.Max > 0f ? Mathf.Clamp01(health.Current / health.Max) : 0f;
            if (!Mathf.Approximately(_shownFill[index], fill))
            {
                _shownFill[index] = fill;
                _fills[index].fillAmount = fill;
            }
            if (_shownElite[index] != elite)
            {
                _shownElite[index] = elite;
                _fills[index].color = elite ? _eliteColor : _fillColor;
            }
        }

        void HideFrom(int first)
        {
            if (_bars == null)
                return;
            for (int i = first; i < _bars.Length; i++)
                if (_bars[i] != null && _bars[i].gameObject.activeSelf)
                    _bars[i].gameObject.SetActive(false);
        }
    }
}
