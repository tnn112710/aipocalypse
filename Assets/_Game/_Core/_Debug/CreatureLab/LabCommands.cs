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
        readonly LabTelemetry _telemetry;
        readonly LabAutopilot _autopilot;
        readonly LabArena _arena;

        public LabCommands(CommandRegistry registry, CreatureLab lab, EnemySystemSettings settings, EnemyDebugOverlay overlay, LabTelemetry telemetry,
            LabAutopilot autopilot, LabArena arena) : base(registry)
        {
            _arena = arena;
            _autopilot = autopilot;
            _telemetry = telemetry;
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

        [Command("What spawns: normal, elite or champion (ranked kinds: rank I, II, III)")]
        CommandResult Variant(string variant)
        {
            if (!Enum.TryParse(variant, true, out LabVariant parsed))
                return CommandResult.Fail("normal, elite or champion");
            _lab.State.Variant = parsed;
            return CommandResult.Ok($"Spawning {parsed}");
        }

        [Command("Put a card's creatures in the fight area (as a pedestal's E does): lab.spawn boar")]
        CommandResult Spawn(string card) => Find(card) is { } found ? _lab.Spawn(found) : CommandResult.Fail($"No card '{card}'");

        [Command("Put a ranked kind's creatures of one rank (1-3) in the fight area: lab.spawn mushroomminionfighter 3")]
        CommandResult Spawn(string card, int rank) =>
            Find(card) is { } found ? _lab.Spawn(found, Math.Clamp(rank, 1, EnemyRankSettings.Count)) : CommandResult.Fail($"No card '{card}'");

        [Command("Play a fight made of roles (an EncounterRecipe in EnemySystemSettings.Encounters): lab.encounter warband")]
        CommandResult Encounter(string name)
        {
            EncounterRecipe recipe = _settings.Encounters.Find(e => e != null && e.name.StartsWith(name, StringComparison.OrdinalIgnoreCase));
            if (recipe != null)
                return _lab.SpawnEncounter(recipe);
            return CommandResult.Fail("Encounters: " + string.Join(", ", _settings.Encounters.FindAll(e => e != null).ConvertAll(e => e.name)));
        }

        EnemySpawnCard Find(string card) => _settings.Cards.Find(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase));

        [Command("Labels over the enemies: kind, health, alerted / engaged / staggered / elite")]
        string Debug(bool on = true)
        {
            _overlay.On = on;
            return on ? "Enemy labels on" : "Enemy labels off";
        }

        [Command("The bot plays you against what's in the fight area (the floor button's E): move, fire or E takes over")]
        CommandResult Autoplay() => _autopilot.Start();

        [Command("Autoplay in a mode: stand, backpedal, strafe or kite, + \"+ads\", + \"+human\" (lab.autoplay strafe+human); off stops it")]
        CommandResult Autoplay(string mode) => mode == "off" ? _autopilot.Stop() : _autopilot.Start(mode);

        [Command("Empty the fight area: lab spawns, bodies, the loot lying there, ground clouds (the reset button's E)")]
        CommandResult Arena() => _arena.ResetArena();

        [Command("Night (22:00) or day (12:00) in the lab: lab.night true / false; no argument switches")]
        CommandResult Night() => _arena.ToggleNight();

        [Command("Night (22:00) or day (12:00) in the lab")]
        CommandResult Night(bool on) => _arena.SetNight(on);

        [Command("Guns, ammo, medkits (and armour) into the inventory")]
        CommandResult Kit() => _lab.GiveKit();

        [Command("Remove every enemy the lab put in the fight area (K)")]
        CommandResult Clear() => _lab.Clear();

        [Command("Back to the start, by the armoury and the pedestals (L)")]
        CommandResult Home() => _lab.Home();

        [Command("The last fights measured: time, kills, hit rate, damage dealt and taken")]
        string Fights()
        {
            var report = new System.Text.StringBuilder();
            foreach (FightReport fight in _telemetry.Reports)
                report.AppendLine(fight.ToString());
            return report.Length > 0 ? report.ToString() : "No fight finished yet";
        }

        [Command("Clear the area, full health and stamina, back to the start")]
        CommandResult Reset()
        {
            _telemetry.Abandon();
            return _lab.Reset();
        }
    }
}
