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

// Creature Lab autoplay (Prototype_Functionalities, in Play): a bot plays the player through IPlayerIntentSource against lab
// spawns, aiming like a person (a turn-rate cap and slow hand wobble), and LabTelemetry measures each fight. Run the suite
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
        int fights = telemetry.Reports.Count;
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
                enemies[i].Notice(true);
        }
        var bot = new Bot(mode, aimAt, wobble, SlotOf(player, item), item);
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
                if (Time.time - start > 1.5f && !telemetry.Running && telemetry.Reports.Count > fights)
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
        FightReport? report = telemetry.Reports.Count > fights ? telemetry.Reports[^1]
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
            string next = (e.PendingAttack != null ? e.PendingAttack.Name : "-") + (e.CurrentPhase != null ? $" [{e.CurrentPhase.Name}{(e.Invulnerable ? ", roaring" : "")}]" : "");
            line.Append($" | {e.Definition.name.Replace("Kobold", "")} d={Vector3.Distance(e.transform.position, player.transform.position):0.0} v={e.Mover.Velocity.magnitude:0.0} hp={e.Body.Health.Current:0} {clip} next={next}{(e.HoldsToken ? "*" : "")}");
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

    // Aims at the nearest enemy closing most of the error each frame (capped turn rate) with slow Perlin wobble, fires when on
    // target; semi-automatic guns and the axe are pulsed. Human (+human): see the header.
    sealed class Bot : IPlayerIntentSource
    {
        const float TurnDegPerSecond = 420f;
        const float FireCone = 2.5f;
        const float KiteNear = 6f, KiteFar = 13f;
        // The human aim: seconds before it reacts to a new target, its hand's turn rate and share of the error closed per frame,
        // how far behind a moving target its aim trails, its bursts and the pauses between them (automatic guns), and frames
        // between trigger pulls (semi-automatic); its hand shakes HumanWobble times the fight's wobble and it pulls the trigger
        // within HumanCone degrees (it sprays a little).
        const float HumanReaction = 0.3f, HumanTurn = 260f, HumanGain = 0.18f, HumanLag = 0.15f, HumanWobble = 2.5f, HumanCone = 4f;
        static readonly Vector2 HumanBurst = new(0.45f, 0.9f), HumanPause = new(0.25f, 0.45f);
        const int HumanPulse = 9;

        readonly string _mode;
        readonly bool _ads, _semi, _melee, _head, _watch, _human;
        // Recent aim points of the target (time, point), for the human's trailing aim.
        readonly Queue<(float Time, Vector3 Point)> _seen = new();
        EnemyBrain _target;
        float _reactAt, _burstEnd, _pauseEnd;
        readonly float _wobble;
        readonly int? _slot;
        readonly float _seed = UnityEngine.Random.value * 100f;
        int _frame;
        bool _kiting, _wasFiring;

        public int Jams { get; private set; }

        public Bot(string mode, string aimAt, float wobble, int? slot, string item)
        {
            _ads = mode.Contains("+ads");
            _human = mode.Contains("+human");
            _mode = mode.Replace("+ads", "").Replace("+human", "");
            _head = aimAt == "head";
            _wobble = wobble * (mode.Contains("+human") ? HumanWobble : 1f);
            _slot = slot;
            _melee = item == "FireAxe";
            _watch = item == "Watch";
            _semi = item != "AK47";
        }

        public PlayerIntent Read(float deltaTime)
        {
            _frame++;
            var intent = new PlayerIntent();
            if (_slot.HasValue && _frame < 5)
            {
                intent.SelectSlot = _slot;
                return intent;
            }
            Player player = Player;
            EnemyBrain target = Nearest(player.transform.position);
            if (target == null)
                return intent;
            Transform view = player.View;
            float distance = Vector3.Distance(target.transform.position, player.transform.position);
            if (_mode == "kite")
                _kiting = distance < KiteNear || (_kiting && distance < KiteFar);

            float t = Time.time;
            if (target != _target)
            {
                _target = target;
                _seen.Clear();
                _reactAt = t + (_human ? HumanReaction : 0f);
            }
            Vector3 aim = _human ? Trailing(AimPoint(target), t) : AimPoint(target);
            bool reacting = t < _reactAt;
            if (_kiting)
            {
                Vector3 away = player.transform.position - target.transform.position;
                away.y = 0f;
                aim = view.position + away.normalized * 10f;
            }
            Vector3 want = (aim - view.position).normalized;
            Vector3 forward = view.forward;
            Vector2 wobble = _kiting ? Vector2.zero : new Vector2(Mathf.PerlinNoise(_seed, t * 1.7f) - 0.5f, Mathf.PerlinNoise(_seed + 7f, t * 1.7f) - 0.5f) * (2f * _wobble);
            float yawError = Mathf.DeltaAngle(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg) + wobble.x;
            float pitchError = Mathf.Asin(Mathf.Clamp(want.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg + wobble.y;
            float step = (_human ? HumanTurn : TurnDegPerSecond) * deltaTime;
            float gain = reacting ? 0f : _human ? HumanGain : 0.35f;
            intent.LookDegrees = new Vector2(Mathf.Clamp(yawError * gain, -step, step), Mathf.Clamp(pitchError * gain, -step, step));
            float error = new Vector2(yawError, pitchError).magnitude;

            switch (_mode)
            {
                case "backpedal": intent.Move = Vector2.down; break;
                case "strafe": intent.Move = new Vector2(Mathf.Sign(Mathf.Sin(t * Mathf.PI / 1.4f)), 0f); break;
                case "kite":
                    if (_kiting)
                    {
                        intent.Move = Vector2.up;
                        intent.Sprint = true;
                    }
                    break;
            }
            if (player.HeldItem is HeldGun gun && gun.Gun != null)
            {
                GunInstance instance = gun.Gun.Item;
                if (instance.IsJammed)
                {
                    Jams++;
                    instance.SetJammed(false);
                }
                if (instance.Rounds == 0)
                    intent.Reload = true;
            }
            bool fire = !_kiting && !_watch && !reacting && (_melee ? error < 8f && distance < 2.6f : error < (_human ? HumanCone : FireCone) && distance < 60f);
            if (_human && fire && !_semi && !_melee)
                fire = Burst(t);
            // A person stops strafing to shoot.
            if (_human && fire && _mode == "strafe")
                intent.Move = Vector2.zero;
            if (_semi || _melee)
            {
                bool pulse = _frame % (_human ? HumanPulse : 4) == 0;
                intent.Fire = fire && pulse;
                intent.FirePressed = fire && pulse;
            }
            else
            {
                intent.Fire = fire;
                intent.FirePressed = fire && !_wasFiring;
            }
            _wasFiring = intent.Fire;
            if (_ads && !_kiting && !_melee && distance > 6f)
                intent.Aim = true;
            if (_melee && distance > 2.2f && !_kiting)
                intent.Move = Vector2.up;
            return intent;
        }

        // Where the target was HumanLag ago: a person's aim trails a moving target.
        Vector3 Trailing(Vector3 point, float now)
        {
            _seen.Enqueue((now, point));
            while (_seen.Count > 1 && now - _seen.Peek().Time > HumanLag)
                _seen.Dequeue();
            return _seen.Peek().Point;
        }

        // Automatic fire in bursts: true while a burst runs; between bursts a pause to re-centre.
        bool Burst(float now)
        {
            if (now < _pauseEnd)
                return false;
            if (_burstEnd <= 0f)
                _burstEnd = now + UnityEngine.Random.Range(HumanBurst.x, HumanBurst.y);
            if (now < _burstEnd)
                return true;
            _burstEnd = 0f;
            _pauseEnd = now + UnityEngine.Random.Range(HumanPause.x, HumanPause.y);
            return false;
        }

        Vector3 AimPoint(EnemyBrain e)
        {
            if (_head)
            {
                Animator a = e.Animation != null ? e.Animation.Animator : null;
                Transform head = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Head) : null;
                if (head != null)
                    return head.position;
                return e.transform.position + Vector3.up * e.Body.Height * 0.88f;
            }
            return e.transform.position + Vector3.up * e.Body.Height * 0.6f;
        }
    }
}
