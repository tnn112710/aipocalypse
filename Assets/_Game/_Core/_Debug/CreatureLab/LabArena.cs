using System.Collections.Generic;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.SpawnSystem;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.Debugging
{
    // The Creature Lab's arena tools (user, 2026-12-12): a reset that empties the fight area (lab spawns, bodies, the loot they
    // dropped there, ground clouds) and a day / night switch (noon or 22:00, the clock held there, to test spotting in the dark).
    // Binds the lab's floor buttons (LabButton) at start.
    public sealed class LabArena : IStartable
    {
        public const float NightHour = 22f, DayHour = 12f;

        readonly CreatureLab _lab;
        readonly LabAutopilot _autopilot;
        readonly SpawnService _spawns;
        readonly ScreenLog _log;
        readonly IReadOnlyList<LabButton> _buttons;
        readonly EnemyBodyManager _bodies;
        readonly HazardField _hazards;
        readonly WorldClock _clock;
        readonly List<EnemyBody> _scratch = new();

        public LabArena(CreatureLab lab, LabAutopilot autopilot, SpawnService spawns, ScreenLog log, IReadOnlyList<LabButton> buttons,
            IObjectResolver resolver)
        {
            _lab = lab;
            _autopilot = autopilot;
            _spawns = spawns;
            _log = log;
            _buttons = buttons;
            resolver.TryResolve(out _bodies);
            resolver.TryResolve(out _hazards);
            resolver.TryResolve(out _clock);
        }

        void IStartable.Start()
        {
            foreach (LabButton button in _buttons)
                if (button != null)
                    button.Bind(_autopilot, this);
        }

        public bool IsNight => _clock != null && (_clock.Now.Hour >= 19f || _clock.Now.Hour < 5f);

        // Everything the fights left in the fight area gone: lab spawns, bodies, the loot lying there, ground clouds.
        public CommandResult ResetArena()
        {
            if (_autopilot.Running)
                _autopilot.Stop();
            _lab.Clear();
            int bodies = 0;
            if (_bodies != null)
            {
                _scratch.Clear();
                _scratch.AddRange(_bodies.Corpses);
                foreach (EnemyBody body in _scratch)
                    if (body != null && body.isActiveAndEnabled && body.TryGetComponent(out Spawnable spawnable))
                    {
                        _spawns.Despawn(spawnable);
                        bodies++;
                    }
                List<WorldItem> loot = _bodies.LyingLoot;
                Bounds area = _lab.Area;
                for (int i = loot.Count - 1; i >= 0; i--)
                {
                    WorldItem item = loot[i];
                    if (item != null && item.isActiveAndEnabled && !area.Contains(item.transform.position))
                        continue;
                    if (item != null && item.isActiveAndEnabled && item.TryGetComponent(out Spawnable pickup))
                        _spawns.Despawn(pickup);
                    loot.RemoveAt(i);
                }
            }
            int clouds = _hazards != null ? _hazards.Count : 0;
            _hazards?.Clear();
            var result = CommandResult.Ok($"Arena reset: enemies, {bodies} bodies, loot and {clouds} ground clouds cleared");
            _log.Print(result.Message);
            return result;
        }

        // Noon <-> 22:00.
        public CommandResult ToggleNight() => SetNight(!IsNight);

        public CommandResult SetNight(bool night)
        {
            if (_clock == null)
                return CommandResult.Fail("No world clock in this scene");
            _clock.JumpTo(night ? NightHour : DayHour);
            // Held there while testing (the dev tools' time of day does the same).
            _clock.Freeze(this);
            var result = CommandResult.Ok(night ? "Night (22:00, clock held)" : "Day (12:00, clock held)");
            _log.Print(result.Message);
            return result;
        }
    }
}
