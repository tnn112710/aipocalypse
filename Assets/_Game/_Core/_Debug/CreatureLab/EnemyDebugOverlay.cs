using System;
using System.Runtime.CompilerServices;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Creature Lab overlay (lab.debug): a label over every enemy within Range on screen with its kind, health and state
    // (alerted, engaged, staggered, elite). Pooled labels; a label's text is rebuilt only when what it shows changes.
    public sealed class EnemyDebugOverlay : ITickable, IDisposable
    {
        const int PoolSize = 30;
        const float Range = 40f;
        const float LabelHeight = 2.4f;

        readonly EnemyRegistry _enemies;
        readonly TMP_FontAsset _font;
        TextMeshProUGUI[] _labels;
        int[] _shown;
        Canvas _canvas;
        Camera _camera;
        bool _on;

        public EnemyDebugOverlay(EnemyRegistry enemies, TMP_FontAsset font)
        {
            _enemies = enemies;
            _font = font;
        }

        public bool On
        {
            get => _on;
            set
            {
                _on = value;
                if (_on && _canvas == null)
                    Build();
                if (_canvas != null)
                    _canvas.enabled = _on;
            }
        }

        public void Tick()
        {
            if (!_on)
                return;
            if (_camera == null)
                _camera = Camera.main;
            int used = 0;
            if (_camera != null)
            {
                Vector3 eye = _camera.transform.position;
                for (int i = 0; i < _enemies.Count && used < PoolSize; i++)
                {
                    EnemyBrain enemy = _enemies[i];
                    Vector3 top = enemy.transform.position + Vector3.up * (LabelHeight * enemy.transform.lossyScale.y);
                    if ((top - eye).sqrMagnitude > Range * Range)
                        continue;
                    Vector3 screen = _camera.WorldToScreenPoint(top);
                    if (screen.z <= 0f)
                        continue;
                    TextMeshProUGUI label = _labels[used];
                    label.rectTransform.position = screen;
                    label.gameObject.SetActive(true);
                    Show(used, enemy);
                    used++;
                }
            }
            for (int i = used; i < PoolSize; i++)
                if (_labels[i].gameObject.activeSelf)
                    _labels[i].gameObject.SetActive(false);
        }

        // Rebuilds label `index`'s text only when the enemy, its health or its state changed.
        void Show(int index, EnemyBrain enemy)
        {
            Health health = enemy.Body != null ? enemy.Body.Health : null;
            int current = health != null ? Mathf.CeilToInt(health.Current) : 0;
            int flags = (enemy.Alerted ? 1 : 0) | (enemy.Engaged ? 2 : 0) | (enemy.Staggered ? 4 : 0) | (enemy.IsElite ? 8 : 0) | (enemy.Rank << 4);
            int key = (RuntimeHelpers.GetHashCode(enemy) * 31 + current) * 64 + flags;
            if (_shown[index] == key)
                return;
            _shown[index] = key;
            string state = (enemy.Rank > 0 ? " rank " + EnemyRankSettings.Numeral(enemy.Rank) : "") + (enemy.IsElite ? " ELITE" : "") + (enemy.Alerted ? " alerted" : "") + (enemy.Engaged ? " engaged" : "")
                + (enemy.Staggered ? " staggered" : "");
            _labels[index].text = $"{enemy.Definition.name}  HP {current}/{(health != null ? Mathf.CeilToInt(health.Max) : 0)}\n<size=80%>{state}</size>";
        }

        public void Dispose()
        {
            if (_canvas != null)
                Object.Destroy(_canvas.gameObject);
        }

        void Build()
        {
            var root = new GameObject("EnemyDebugOverlay");
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            _labels = new TextMeshProUGUI[PoolSize];
            _shown = new int[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                label.rectTransform.SetParent(root.transform, false);
                label.rectTransform.sizeDelta = new Vector2(320f, 60f);
                label.rectTransform.pivot = new Vector2(0.5f, 0f);
                if (_font != null)
                    label.font = _font;
                label.fontSize = 18f;
                label.alignment = TextAlignmentOptions.Bottom;
                label.color = new Color(1f, 0.95f, 0.6f);
                label.raycastTarget = false;
                label.gameObject.SetActive(false);
                _labels[i] = label;
            }
        }
    }
}
