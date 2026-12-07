using System;
using MB13.Aipocalypse.Core.EnemySystem;

namespace MB13.Aipocalypse.Core.Debugging
{
    // Console commands of the Creature Lab (Proto_Enemies; editor and cheat builds): fights, what spawns, the test kit, a reset.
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

        [Command("What spawns: normal, elite or champion")]
        CommandResult Variant(string variant)
        {
            if (!Enum.TryParse(variant, true, out LabVariant parsed))
                return CommandResult.Fail("normal, elite or champion");
            _lab.State.Variant = parsed;
            return CommandResult.Ok($"Spawning {parsed}");
        }

        [Command("A fresh fight (as a pedestal's E): the arena cleared, you on the fight spot, it from the gate: lab.fight boar")]
        CommandResult Fight(string card) => Find(card) is { } found ? _lab.Fight(found) : CommandResult.Fail($"No card '{card}'");

        [Command("The last fight again (revives you)")]
        CommandResult Again() => _lab.Again();

        [Command("Add a card's creatures at the arena gate, hunting you, without clearing the arena: lab.spawn goblin")]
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

        [Command("Despawn the lab's enemies, full health and stamina, back to the armoury")]
        CommandResult Reset() => _lab.Reset();
    }
}
