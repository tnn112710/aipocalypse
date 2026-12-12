using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // A health bar over every living enemy the player has hurt lately, within range in front of the camera and in sight (user,
    // 2026-12-09: no bar before the first hit, none through walls; 2026-12-11: less clutter, so it fades a while after the last
    // hit and shrinks with distance), just above the top of its body (EnemyBody.Height), in the elite colour for elites; a ranked
    // enemy's rank as I-III pips in its rank's colour (user, 2026-12-12: readable without the body colour). Scenes without enemies
    // (no EnemyRegistry) show none. Pooled bars on their own canvas; a fill changes only when the health does.
    public sealed class EnemyHealthBarsHud : PlayerHudView
    {
        [SerializeField, Tooltip("Off = no enemy health bars (the whole feature)")] bool _show = true;
        [SerializeField, Tooltip("Inactive template (Back image, Fill child: a Filled image), cloned once per bar")] RectTransform _template;
        [SerializeField, Min(1f), Tooltip("Metres from the camera")] float _range = 25f;
        [SerializeField, Tooltip("Off: a hurt enemy's bar stays while it lives (in range and sight)")] bool _hideWhenCalm = true;
        [SerializeField, Min(0.5f), Tooltip("Seconds a bar stays after the enemy's last hit; it fades over the last FadeTime")] float _showFor = 6f;
        [SerializeField, Min(0.05f)] float _fadeTime = 1f;
        [SerializeField, Min(0.5f), Tooltip("Metres within which a bar is full size; farther it shrinks like the enemy does (1 / distance)")]
        float _fullSizeDistance = 6f;
        [SerializeField, Min(1)] int _maxBars = 30;
        [SerializeField, Min(0f), Tooltip("Metres above the top of the body")] float _headroom = 0.35f;
        [SerializeField, Range(0.1f, 1f), Tooltip("Smallest bar size, against close by")] float _farScale = 0.3f;
        [SerializeField, Tooltip("What hides a bar: the camera must see the enemy's head or middle past these (enemies and " +
            "triggers never block)")]
        LayerMask _occluders = Physics.DefaultRaycastLayers;
        [SerializeField] Color _fillColor = new(0.86f, 0.22f, 0.2f, 1f);
        [SerializeField, Tooltip("Fill of an elite (the elite eyes' violet)")] Color _eliteColor = new(0.7f, 0.42f, 1f, 1f);
        [SerializeField, Tooltip("Pips of ranks I, II, III (the template's Pips child: one Image per rank, shown up to the rank)")]
        Color[] _rankColors = { new(0.45f, 0.85f, 0.4f, 1f), new(0.4f, 0.65f, 1f, 1f), new(1f, 0.32f, 0.25f, 1f) };

        EnemyRegistry _enemies;
        InputService _input;
        RectTransform[] _bars;
        Image[] _fills;
        CanvasGroup[] _groups;
        float[] _shownFill;
        bool[] _shownElite;
        Image[][] _pips;
        int[] _shownRank;
        int _blockers;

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
            _groups = new CanvasGroup[_maxBars];
            _shownFill = new float[_maxBars];
            _shownElite = new bool[_maxBars];
            _pips = new Image[_maxBars][];
            _shownRank = new int[_maxBars];
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            _blockers = enemyLayer >= 0 ? _occluders & ~(1 << enemyLayer) : _occluders;
            if (_template == null)
                return;
            _template.gameObject.SetActive(false);
            for (int i = 0; i < _maxBars; i++)
            {
                _bars[i] = Instantiate(_template, _template.parent, false);
                _bars[i].name = $"Bar{i}";
                _fills[i] = _bars[i].Find("Fill").GetComponent<Image>();
                _groups[i] = _bars[i].gameObject.AddComponent<CanvasGroup>();
                _shownFill[i] = -1f;
                _fills[i].color = _fillColor;
                Transform pips = _bars[i].Find("Pips");
                _pips[i] = pips != null ? pips.GetComponentsInChildren<Image>(true) : System.Array.Empty<Image>();
                foreach (Image pip in _pips[i])
                    pip.gameObject.SetActive(false);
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
            float now = Time.time;
            int used = 0;
            for (int i = 0; i < _enemies.Count && used < _maxBars; i++)
            {
                EnemyBrain enemy = _enemies[i];
                EnemyBody body = enemy.Body;
                // Unhurt enemies have no bar: it shows from the first hit.
                if (body == null || body.Health == null || enemy.IsDead || body.Health.Current >= body.Health.Max)
                    continue;
                float alpha = _hideWhenCalm ? Alpha(now - body.LastHurtAt, _showFor, _fadeTime) : 1f;
                if (alpha <= 0f)
                    continue;
                Vector3 top = enemy.transform.position + Vector3.up * (body.Height + _headroom);
                float distance = Vector3.Distance(top, eye);
                if (distance > _range)
                    continue;
                Vector3 screen = view.WorldToScreenPoint(top);
                if (screen.z <= 0f || !InSight(eye, enemy.transform.position, body.Height))
                    continue;
                Show(used, screen, distance, body.Health, enemy.Mods.IsElite, enemy.Mods.Rank, alpha);
                used++;
            }
            HideFrom(used);
        }

        // A bar's opacity `sinceHurt` seconds after the enemy's last hit: full, then fading over the last `fadeTime` of `showFor`.
        public static float Alpha(float sinceHurt, float showFor, float fadeTime) =>
            sinceHurt > showFor ? 0f : Mathf.Clamp01((showFor - sinceHurt) / Mathf.Max(fadeTime, 0.01f));

        // A bar's size at `distance`: full within `fullSize` metres, then shrinking like the enemy does, never below `smallest`.
        public static float Scale(float distance, float fullSize, float smallest) => Mathf.Clamp(fullSize / Mathf.Max(distance, 0.01f), smallest, 1f);

        // The camera sees its head or its middle (a low wall can hide the legs and still show the bar).
        bool InSight(Vector3 eye, Vector3 feet, float height) =>
            !Physics.Linecast(eye, feet + Vector3.up * (height * 0.9f), _blockers, QueryTriggerInteraction.Ignore)
            || !Physics.Linecast(eye, feet + Vector3.up * (height * 0.5f), _blockers, QueryTriggerInteraction.Ignore);

        void Show(int index, Vector3 screen, float distance, Health health, bool elite, int rank, float alpha)
        {
            RectTransform bar = _bars[index];
            if (!bar.gameObject.activeSelf)
                bar.gameObject.SetActive(true);
            bar.position = new Vector3(screen.x, screen.y, 0f);
            bar.localScale = Vector3.one * Scale(distance, _fullSizeDistance, _farScale);
            if (!Mathf.Approximately(_groups[index].alpha, alpha))
                _groups[index].alpha = alpha;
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
            if (_shownRank[index] != rank)
            {
                _shownRank[index] = rank;
                ShowPips(_pips[index], rank, _rankColors);
            }
        }

        // Pips up to `rank` (0 = none), all in that rank's colour.
        public static void ShowPips(Image[] pips, int rank, Color[] colors)
        {
            Color color = rank >= 1 && rank <= colors.Length ? colors[rank - 1] : Color.white;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < rank);
                pips[i].color = color;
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
