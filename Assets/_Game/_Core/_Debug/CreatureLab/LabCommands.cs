using System;
using MB13.Aipocalypse.Core.EnemySystem;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Console commands of the Creature Lab (Prototype_Functionalities; editor and cheat builds): what spawns in the fight area, the test kit, a reset.
    [CommandGroup("lab")]
    public sealed class LabCommands : ConsoleCommands
    {
        readonly CreatureLab _lab;
        readonly EnemySystemSettings _settings;
        readonly EnemyDebugOverlay _overlay;

        public LabCommands(CommandRegistry registry, CreatureLab lab, EnemySystemSettings settings, EnemyDebugOverlay overlay) : base(registry)
        {
            _lab = lab;
            _overlay = overlay;
            _settings = settings;
        }

        [Command("How many arrive per spawn (1–20)")]
        int Count
        {
            get => _lab.State.Count;
            set => _lab.State.Count = value;
        }

        [Command("Which variant spawns")]
        string Variant() => _lab.State.Variant.ToString().ToLowerInvariant();

        [Command("What spawns: normal, elite or champion")]
        CommandResult Variant(string variant)
        {
            if (!Enum.TryParse(variant, true, out LabVariant parsed))
                return CommandResult.Fail("normal, elite or champion");
            _lab.State.Variant = parsed;
            return CommandResult.Ok($"Spawning {parsed}");
        }

        [Command("Put a card's creatures in the fight area (as a pedestal's E does): lab.spawn boar")]
        CommandResult Spawn(string card) => Find(card) is { } found ? _lab.Spawn(found) : CommandResult.Fail($"No card '{card}'");

        EnemySpawnCard Find(string card) => _settings.Cards.Find(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase));

        [Command("Labels over the enemies: kind, health, alerted / engaged / staggered / elite")]
        string Debug(bool on = true)
        {
            _overlay.On = on;
            return on ? "Enemy labels on" : "Enemy labels off";
        }

        [Command("Guns, ammo, medkits (and armour) into the inventory")]
        CommandResult Kit() => _lab.GiveKit();

        [Command("Remove every enemy the lab put in the fight area (K)")]
        CommandResult Clear() => _lab.Clear();

        [Command("Back to the start, by the armoury and the pedestals (L)")]
        CommandResult Home() => _lab.Home();

        [Command("Clear the area, full health and stamina, back to the start")]
        CommandResult Reset() => _lab.Reset();
    }
}
