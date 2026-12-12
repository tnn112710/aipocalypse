using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

// Creature Lab autoplay (Prototype_Functionalities, in Play): the lab's bot (LabBot, the same one the floor's autoplay button and
// lab.autoplay use) plays the player against lab spawns, and LabTelemetry measures each fight. Run the suite
// before and after a combat change and compare.
//   unity command editor.playmode start
//   unity command script run --file AgentScripts/Enemies/LabAutoplay.cs --entry LabAutoplay.Fight
//       --args '["koboldknight", 3, "AK47", "stand+ads", "chest", 1.0, 40]' --timeout 90000
//   LabAutoplay.Suite (--timeout 600000): the standard fights, one line each. A card of "encounter:warband" plays an
//   EncounterRecipe (lab.encounter) instead.
// Modes: stand, backpedal, strafe, kite (sprints away when close, turns to shoot when far); add "+ads" to aim down sights
// beyond 6 m, "+human" to aim like a person rather than a near-perfect bot (user, 2026-12-12: item 99): a reaction delay on a
// new target, a slower hand that trails a moving one, bursts with pauses to re-centre, and it stops strafing to shoot.
//   LabAutoplay.Sweep (item 98): every ranked kind × rank × gun with the human bot, standing; writes the measured numbers into
//   docs/technicals/ENEMY_STATS.md ("Measured"):
//   --entry LabAutoplay.Sweep --args '["mushroom", "AK47,PumpShotgun", "stand+ads+human", 45]' --timeout 3600000 Items: the kit's AK47, PumpShotgun, FireAxe (walks in and swings), or Watch (aims but never fires: to watch the
// enemies' moves; it stands closer so they notice it).
public static class LabAutoplay
{
    // Metres inside the fight area's open side the bot starts.
    const float StandIn = 1f;

    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;
    static Player Player => Object.FindAnyObjectByType<Player>();

    static readonly object[][] Standard =
    {
        new object[] { "koboldknight", 1, "AK47", "stand+ads", "chest", 1f, 40f },
        new object[] { "koboldknight", 3, "AK47", "stand+ads", "chest", 1f, 60f },
        new object[] { "koboldwarrior", 3, "AK47", "stand", "chest", 2f, 60f },
        new object[] { "koboldthief", 3, "AK47", "strafe", "chest", 2f, 60f },
        new object[] { "koboldthief", 1, "AK47", "backpedal", "chest", 1.5f, 40f },
        new object[] { "koboldknight", 3, "AK47", "backpedal", "chest", 1.5f, 60f },
        new object[] { "koboldwarrior", 2, "AK47", "kite", "chest", 1.5f, 60f },
        new object[] { "koboldknight", 1, "PumpShotgun", "stand", "chest", 1f, 40f },
    };

    public static async Task<string> Suite()
    {
        var report = new StringBuilder();
        foreach (object[] s in Standard)
        {
            string result = await Fight((string)s[0], (int)s[1], (string)s[2], (string)s[3], (string)s[4], (float)s[5], (float)s[6], false);
            report.AppendLine(result.TrimEnd());
        }
        return report.ToString();
    }

    // One fight: resets the lab, gives the kit, spawns `count` of `card` and plays until they're dead, the player is, or
    // `seconds` pass. Returns the telemetry line, plus a sample every second with `trace`.
    public static async Task<string> Fight(string card, int count, string item, string mode, string aimAt, float wobble, float seconds, bool trace = true,
        int rank = 0, float apart = 0f)
        => (await Play(card, count, item, mode, aimAt, wobble, seconds, trace, rank, false, apart)).Line;

    // One fight as Fight, at `rank` (0 = rolled); `heal` keeps the player at full health (the fight runs to the end and the
    // damage they deal is all counted); `apart` > 0 starts the player that many metres from the first enemy, facing it (the
    // lab's start is ~45 m off). Returns the line and the report (null when unfinished).
    static async Task<(string Line, FightReport? Report)> Play(string card, int count, string item, string mode, string aimAt, float wobble,
        float seconds, bool trace, int rank, bool heal, float apart)
    {
        IObjectResolver container = Container;
        var lab = container.Resolve<CreatureLab>();
        var telemetry = container.Resolve<LabTelemetry>();
        lab.Reset();
        telemetry.Abandon();
        lab.GiveKit();
        Player player = Player;
        float standZ = lab.Area.min.z + StandIn;
        player.Teleport(new Vector3(0f, 0.05f, item == "Watch" ? standZ + 14f : standZ), 0f);
        lab.State.Count = count;
        var settings = container.Resolve<EnemySystemSettings>();
        int fights = telemetry.Ended;
        // "encounter:warband" plays an EncounterRecipe instead of one card.
        if (card.StartsWith("encounter:", StringComparison.OrdinalIgnoreCase))
            lab.SpawnEncounter(settings.Encounters.First(e => e != null && e.name.StartsWith(card.Substring(10), StringComparison.OrdinalIgnoreCase)));
        else
            lab.Spawn(settings.Cards.First(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase)), rank);

        if (apart > 0f)
        {
            await Task.Yield();
            if (Nearest(player.transform.position) is { } first)
            {
                Vector3 toward = player.transform.position - first.transform.position;
                toward.y = 0f;
                Vector3 at = first.transform.position + toward.normalized * apart;
                player.Teleport(at, Quaternion.LookRotation(-toward).eulerAngles.y);
            }
            // Already hunting: the fight is measured from the charge, not from an unaware enemy standing still.
            var enemies = container.Resolve<EnemyRegistry>();
            for (int i = 0; i < enemies.Count; i++)
                enemies[i].Senses.Notice(true);
        }
        var bot = new LabBot(player, container.Resolve<EnemyRegistry>(), mode, aimAt, wobble, SlotOf(player, item), item != "AK47", item == "FireAxe",
            item == "Watch");
        var samples = new StringBuilder();
        float start = Time.time, next = 0f, end = Time.realtimeSinceStartup + seconds;
        player.IntentSource = bot;
        try
        {
            while (Time.realtimeSinceStartup < end && !player.IsDead)
            {
                await Task.Yield();
                if (heal)
                    player.Health.Restore();
                if (Time.time - start > 1.5f && !telemetry.Running && telemetry.Ended > fights)
                    break;
                // Every enemy down (the telemetry can stay open after some kinds' deaths): done.
                if (Time.time - start > 1.5f && telemetry.Running && telemetry.Current.Kills >= count && Nearest(player.transform.position) == null)
                    break;
                if (trace && Time.time - start >= next)
                {
                    next += 1f;
                    samples.AppendLine(Sample(player, Time.time - start));
                }
            }
        }
        finally
        {
            player.IntentSource = null;
        }
        if (telemetry.Running)
            await Task.Delay(200);
        FightReport? report = telemetry.Ended > fights ? telemetry.Reports[^1]
            : telemetry.Running && telemetry.Current.Kills >= count ? telemetry.Current : null;
        string outcome = report?.ToString() ?? $"unfinished after {seconds:0} s: {telemetry.Current}";
        string ranked = rank > 0 ? $" rank {EnemyRankSettings.Numeral(rank)}" : "";
        return ($"{card}{ranked} x{count}, {item}, {mode}, wobble {wobble}: {outcome}; jams {bot.Jams}\n{samples}", report);
    }

    const string StatsDoc = "docs/technicals/ENEMY_STATS.md";
    // Metres between the player and the enemy when a sweep fight starts.
    const float SweepApart = 18f;
    const string MeasuredStart = "<!-- measured:start -->", MeasuredEnd = "<!-- measured:end -->";

    // Every ranked kind whose card starts with one of `kinds` (comma list), at each rank, with each of `guns`: one enemy, the
    // player kept at full health, `mode` (default the human bot standing, aiming down sights). Writes the table between the
    // measured markers of ENEMY_STATS.md and returns it.
    public static async Task<string> Sweep(string kinds = "mushroom", string guns = "AK47,PumpShotgun", string mode = "stand+ads+human", float seconds = 45f)
    {
        var settings = Container.Resolve<EnemySystemSettings>();
        string[] prefixes = kinds.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        string[] items = guns.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        var rows = new List<string>();
        var log = new StringBuilder();
        foreach (EnemySpawnCard card in settings.Cards)
        {
            if (card == null || !prefixes.Any(p => card.name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                continue;
            EnemyDefinition definition = card.PickVariant(0f) is { } variant && variant.TryGetComponent(out EnemyBrain brain) ? brain.Definition : null;
            if (definition == null || definition.Ranks == null)
                continue;
            for (int rank = 1; rank <= EnemyRankSettings.Count; rank++)
                foreach (string gun in items)
                {
                    (string line, FightReport? report) = await Play(card.name, 1, gun, mode, "chest", 1f, seconds, false, rank, true, SweepApart);
                    log.AppendLine(line.TrimEnd());
                    rows.Add(Row(definition.name, rank, gun, report, seconds));
                }
        }
        string table = $"Measured {DateTime.Now:yyyy-MM-dd} by `LabAutoplay.Sweep` ({mode}, one enemy starting {SweepApart:0} m away and " +
            "already hunting, the player kept at full health so the fight runs to the end). Kill time is from the first shot; their damage per second is what they dealt over the whole " +
            "fight (100 HP lasts 100 / that). Hits / shots counts each shotgun pellet that hit.\n\n| Kind | Rank | Gun | Kill time | Hits / shots | Hits taken | Damage taken | Their damage/s |\n" +
            "|---|---|---|---|---|---|---|---|\n" + string.Join("\n", rows);
        WriteMeasured(table);
        return table + "\n\n" + log;
    }

    static string Row(string kind, int rank, string gun, FightReport? report, float seconds)
    {
        string numeral = EnemyRankSettings.Numeral(rank);
        if (report is not { } r)
            return $"| {kind} | {numeral} | {gun} | not killed in {seconds:0} s | | | | |";
        float dps = r.Duration > 0f ? r.DamageTaken / r.Duration : 0f;
        return $"| {kind} | {numeral} | {gun} | {r.Duration:0.0} s | {r.Hits} / {r.Shots} | {r.HitsTaken} | {r.DamageTaken:0} | {dps:0.0} |";
    }

    static void WriteMeasured(string table)
    {
        string text = File.ReadAllText(StatsDoc);
        int start = text.IndexOf(MeasuredStart, StringComparison.Ordinal);
        int end = text.IndexOf(MeasuredEnd, StringComparison.Ordinal);
        if (start < 0 || end < start)
            throw new Exception($"{StatsDoc}: no {MeasuredStart} ... {MeasuredEnd} markers");
        start += MeasuredStart.Length;
        File.WriteAllText(StatsDoc, text.Substring(0, start) + "\n" + table + "\n" + text.Substring(end));
    }

    static string Sample(Player player, float t)
    {
        var line = new StringBuilder($"  t={t:0.0} hp={player.Health.Current:0} spread={(player.HeldItem != null ? player.HeldItem.Spread : 0f):0.0}");
        var enemies = Container.Resolve<EnemyRegistry>();
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain e = enemies[i];
            Animator a = e.Animation != null ? e.Animation.Animator : null;
            string clip = a != null && a.GetCurrentAnimatorClipInfoCount(0) > 0 ? a.GetCurrentAnimatorClipInfo(0)[0].clip.name : "-";
            string next = (e.Combat.PendingAttack != null ? e.Combat.PendingAttack.Name : "-") + (e.Mods.CurrentPhase != null ? $" [{e.Mods.CurrentPhase.Name}{(e.Mods.Invulnerable ? ", roaring" : "")}]" : "");
            line.Append($" | {e.Definition.name.Replace("Kobold", "")} d={Vector3.Distance(e.transform.position, player.transform.position):0.0} v={e.Mover.Velocity.magnitude:0.0} hp={e.Body.Health.Current:0} {clip} next={next}{(e.Combat.HoldsToken ? "*" : "")}");
        }
        return line.ToString();
    }

    static int? SlotOf(Player player, string item)
    {
        var hotbar = player.Equipment.Inventory.Hotbar;
        for (int i = 0; i < hotbar.Count; i++)
            if (hotbar[i] != null && hotbar[i].Definition.name == item)
                return i;
        return null;
    }

    static EnemyBrain Nearest(Vector3 from)
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        EnemyBrain best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain e = enemies[i];
            float d = Vector3.Distance(e.transform.position, from);
            if (!e.IsDead && d < bestDistance)
            {
                bestDistance = d;
                best = e;
            }
        }
        return best;
    }
}
