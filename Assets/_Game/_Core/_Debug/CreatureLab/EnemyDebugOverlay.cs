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
    // Creature Lab overlay (lab.debug; 131): a label over every enemy within Range on screen with its kind, health, rank, tags,
    // pack role, detail level, flight, rage and planned attack, and world lines to its pack leader and to where it thinks the
    // player is. Pooled labels; a label's text is rebuilt only when what it shows changes.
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
                    DrawWorld(enemy);
                    used++;
                }
            }
            for (int i = used; i < PoolSize; i++)
                if (_labels[i].gameObject.activeSelf)
                    _labels[i].gameObject.SetActive(false);
        }

        // Rebuilds label `index`'s text only when the enemy, its health or its state changed: kind and health, rank, tags, pack
        // role, detail level (130), flight, rage and the attack it means to make (131).
        void Show(int index, EnemyBrain enemy)
        {
            Health health = enemy.Body != null ? enemy.Body.Health : null;
            int current = health != null ? Mathf.CeilToInt(health.Current) : 0;
            CreatureTag tags = enemy.Tags;
            EnemyAttack pending = enemy.Combat.PendingAttack;
            int rage = Mathf.RoundToInt(enemy.Mods.Rage * 10f);
            int key = HashCode.Combine(RuntimeHelpers.GetHashCode(enemy), current, (uint)tags, enemy.Mods.Rank, enemy.Detail, (int)enemy.Role,
                pending != null ? RuntimeHelpers.GetHashCode(pending) : 0, rage);
            if (_shown[index] == key)
                return;
            _shown[index] = key;
            string rank = enemy.Mods.Rank > 0 ? " " + EnemyRankSettings.Numeral(enemy.Mods.Rank) : enemy.Mods.IsElite ? " ELITE" : "";
            string role = enemy.Role != PackRole.None ? "  " + enemy.Role : "";
            string flight = enemy.Flight != null ? "  " + enemy.Flight.Mode : "";
            string rageText = enemy.Definition.Rage != null ? $"  rage {rage * 10}%" : "";
            string attack = pending != null ? "  > " + pending.Name : "";
            string state = tags == CreatureTag.None ? "calm" : tags.ToString().Replace(", ", " ");
            _labels[index].text = $"{enemy.Definition.name}{rank}  HP {current}/{(health != null ? Mathf.CeilToInt(health.Max) : 0)}  D{enemy.Detail}{role}{flight}{rageText}" +
                $"\n<size=75%>{state}{attack}</size>";
        }

        // World lines (Drawing): each pack member to its leader, an aware or searching enemy to where it thinks the player is.
        void DrawWorld(EnemyBrain enemy)
        {
            Vector3 self = enemy.transform.position + Vector3.up * 0.2f;
            if (enemy.Pack != null && enemy.Pack.Leader != null && enemy.Pack.Leader != enemy)
                Pathfinding.Drawing.Draw.ingame.Line(self, enemy.Pack.Leader.transform.position + Vector3.up * 0.2f, new Color(0.4f, 0.8f, 1f, 0.6f));
            if (enemy.Senses.Alerted || enemy.Senses.Searching)
            {
                Vector3 known = enemy.Senses.LastKnown;
                Pathfinding.Drawing.Draw.ingame.Line(self, known, enemy.Senses.Alerted ? new Color(1f, 0.3f, 0.2f, 0.7f) : new Color(1f, 0.8f, 0.2f, 0.7f));
                Pathfinding.Drawing.Draw.ingame.WireSphere(known, 0.4f, Color.yellow);
            }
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
                label.rectTransform.sizeDelta = new Vector2(520f, 70f);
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
