using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Input;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.UI
{
    // Who is about to spot the player (user, 2026-12-11: item 72): over each unaware enemy filling its spot meter or searching,
    // an eye that fills with the meter (white to amber); the moment one spots the player, a red "!" for AlertTime. No line of
    // sight needed (it warns that they see you); one off screen or behind is pinned to the screen edge, towards it. Pooled
    // icons on their own canvas, like the health bars (EnemyHealthBarsHud), just above them. A ranked kind also shows its rank
    // as pips above the icon (user, 2026-12-12: item 90), so a rank III reads before the first shot.
    public sealed class EnemyAwarenessHud : PlayerHudView
    {
        [SerializeField, Tooltip("Off = no awareness icons (the whole feature)")] bool _show = true;
        [SerializeField, Tooltip("Inactive template: Back (dim eye), Fill (the eye, a vertical Filled image), Alert (the \"!\")")]
        RectTransform _template;
        [SerializeField, Min(1f), Tooltip("Metres from the camera")] float _range = 45f;
        [SerializeField, Min(1)] int _maxIcons = 16;
        [SerializeField, Min(0f), Tooltip("Metres above the top of the body (above its health bar)")] float _headroom = 0.8f;
        [SerializeField, Min(0.1f), Tooltip("Seconds the \"!\" shows after an enemy spots the player")] float _alertTime = 1.5f;
        [SerializeField, Min(0.01f), Tooltip("A meter below this shows nothing (unless it searches)")] float _minSpotting = 0.02f;
        [SerializeField, Min(0.5f), Tooltip("Metres within which an icon is full size; farther it shrinks")] float _fullSizeDistance = 12f;
        [SerializeField, Range(0.1f, 1f)] float _farScale = 0.55f;
        [SerializeField, Min(0f), Tooltip("Pixels from the screen edge an off-screen enemy's icon is pinned at (1080p)")] float _edgeMargin = 70f;
        [SerializeField] Color _calmColor = new(1f, 1f, 1f, 0.9f);
        [SerializeField] Color _spottingColor = new(1f, 0.68f, 0.18f, 1f);
        [SerializeField] Color _alertColor = new(0.95f, 0.2f, 0.18f, 1f);
        [SerializeField, Tooltip("Pips of ranks I, II, III (the template's Pips child), same colours as the health bars' pips")]
        Color[] _rankColors = { new(0.45f, 0.85f, 0.4f, 1f), new(0.4f, 0.65f, 1f, 1f), new(1f, 0.32f, 0.25f, 1f) };

        EnemyRegistry _enemies;
        InputService _input;
        RectTransform[] _icons;
        Image[] _fills;
        GameObject[] _eyes;
        GameObject[] _alerts;
        Image[][] _pips;
        int[] _shownRank;
        Canvas _canvas;

        [Inject]
        void Construct(IObjectResolver resolver, InputService input)
        {
            _input = input;
            resolver.TryResolve(out _enemies);
        }

        void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            _icons = new RectTransform[_maxIcons];
            _fills = new Image[_maxIcons];
            _eyes = new GameObject[_maxIcons];
            _alerts = new GameObject[_maxIcons];
            _pips = new Image[_maxIcons][];
            _shownRank = new int[_maxIcons];
            if (_template == null)
                return;
            _template.gameObject.SetActive(false);
            for (int i = 0; i < _maxIcons; i++)
            {
                _icons[i] = Instantiate(_template, _template.parent, false);
                _icons[i].name = $"Icon{i}";
                _eyes[i] = _icons[i].Find("Back").gameObject;
                _fills[i] = _icons[i].Find("Back/Fill").GetComponent<Image>();
                _alerts[i] = _icons[i].Find("Alert").gameObject;
                _alerts[i].GetComponent<Image>().color = _alertColor;
                Transform pips = _icons[i].Find("Pips");
                _pips[i] = pips != null ? pips.GetComponentsInChildren<Image>(true) : System.Array.Empty<Image>();
                _shownRank[i] = -1;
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
            float pixelScale = _canvas != null ? _canvas.scaleFactor : 1f;
            int used = 0;
            for (int i = 0; i < _enemies.Count && used < _maxIcons; i++)
            {
                EnemyBrain enemy = _enemies[i];
                if (enemy.IsDead)
                    continue;
                bool alert = enemy.Senses.Alerted && now - enemy.Senses.NoticedAt < _alertTime;
                if (!alert && (enemy.Senses.Alerted || (enemy.Senses.Spotting < _minSpotting && !enemy.Senses.Searching)))
                    continue;
                float height = enemy.Body != null ? enemy.Body.Height : 1.8f;
                Vector3 top = enemy.transform.position + Vector3.up * (height + _headroom);
                float distance = Vector3.Distance(top, eye);
                if (distance > _range)
                    continue;
                Vector2 at = Pin(view.WorldToScreenPoint(top), new Vector2(Screen.width, Screen.height), _edgeMargin * pixelScale);
                Show(used, at, EnemyHealthBarsHud.Scale(distance, _fullSizeDistance, _farScale), alert, enemy.Senses.Spotting, enemy.Mods.Rank);
                used++;
            }
            HideFrom(used);
        }

        // Where an icon goes for a point at `screen` (WorldToScreenPoint, z < 0 behind the camera): the point itself when it's
        // on screen in front, else pinned `margin` pixels inside the edge towards it (mirrored when behind).
        public static Vector2 Pin(Vector3 screen, Vector2 size, float margin)
        {
            Vector2 centre = size * 0.5f;
            Vector2 offset = new Vector2(screen.x, screen.y) - centre;
            bool behind = screen.z < 0f;
            if (behind)
                offset = -offset;
            Vector2 half = new(Mathf.Max(1f, centre.x - margin), Mathf.Max(1f, centre.y - margin));
            if (!behind && Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y)
                return centre + offset;
            if (offset.sqrMagnitude < 0.0001f)
                offset = Vector2.down;
            float scale = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(offset.x), 0.0001f), half.y / Mathf.Max(Mathf.Abs(offset.y), 0.0001f));
            return centre + offset * scale;
        }

        void Show(int index, Vector2 at, float scale, bool alert, float spotting, int rank)
        {
            RectTransform icon = _icons[index];
            if (!icon.gameObject.activeSelf)
                icon.gameObject.SetActive(true);
            icon.position = new Vector3(at.x, at.y, 0f);
            icon.localScale = Vector3.one * scale;
            if (_alerts[index].activeSelf != alert)
                _alerts[index].SetActive(alert);
            if (_eyes[index].activeSelf == alert)
                _eyes[index].SetActive(!alert);
            if (_shownRank[index] != rank)
            {
                _shownRank[index] = rank;
                EnemyHealthBarsHud.ShowPips(_pips[index], rank, _rankColors);
            }
            if (alert)
                return;
            float fill = Mathf.Clamp01(spotting);
            Image image = _fills[index];
            if (!Mathf.Approximately(image.fillAmount, fill))
                image.fillAmount = fill;
            image.color = Color.Lerp(_calmColor, _spottingColor, fill);
        }

        void HideFrom(int first)
        {
            if (_icons == null)
                return;
            for (int i = first; i < _icons.Length; i++)
                if (_icons[i] != null && _icons[i].gameObject.activeSelf)
                    _icons[i].gameObject.SetActive(false);
        }
    }
}
