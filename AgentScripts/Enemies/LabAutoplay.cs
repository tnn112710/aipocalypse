using System;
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
// beyond 6 m. Items: the kit's AK47, PumpShotgun, FireAxe (walks in and swings), or Watch (aims but never fires: to watch the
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
    public static async Task<string> Fight(string card, int count, string item, string mode, string aimAt, float wobble, float seconds, bool trace = true)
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
            lab.Spawn(settings.Cards.First(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase)));

        var bot = new Bot(mode, aimAt, wobble, SlotOf(player, item), item);
        var samples = new StringBuilder();
        float start = Time.time, next = 0f, end = Time.realtimeSinceStartup + seconds;
        player.IntentSource = bot;
        try
        {
            while (Time.realtimeSinceStartup < end && !player.IsDead)
            {
                await Task.Yield();
                if (Time.time - start > 1.5f && !telemetry.Running && telemetry.Reports.Count > fights)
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
        string outcome = telemetry.Reports.Count > fights ? telemetry.Reports[^1].ToString() : $"unfinished after {seconds:0} s: {telemetry.Current}";
        return $"{card} x{count}, {item}, {mode}, wobble {wobble}: {outcome}; jams {bot.Jams}\n{samples}";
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
    // target; semi-automatic guns and the axe are pulsed.
    sealed class Bot : IPlayerIntentSource
    {
        const float TurnDegPerSecond = 420f;
        const float FireCone = 2.5f;
        const float KiteNear = 6f, KiteFar = 13f;

        readonly string _mode;
        readonly bool _ads, _semi, _melee, _head, _watch;
        readonly float _wobble;
        readonly int? _slot;
        readonly float _seed = UnityEngine.Random.value * 100f;
        int _frame;
        bool _kiting, _wasFiring;

        public int Jams { get; private set; }

        public Bot(string mode, string aimAt, float wobble, int? slot, string item)
        {
            _ads = mode.Contains("+ads");
            _mode = mode.Replace("+ads", "");
            _head = aimAt == "head";
            _wobble = wobble;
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

            Vector3 aim = AimPoint(target);
            if (_kiting)
            {
                Vector3 away = player.transform.position - target.transform.position;
                away.y = 0f;
                aim = view.position + away.normalized * 10f;
            }
            Vector3 want = (aim - view.position).normalized;
            Vector3 forward = view.forward;
            float t = Time.time;
            Vector2 wobble = _kiting ? Vector2.zero : new Vector2(Mathf.PerlinNoise(_seed, t * 1.7f) - 0.5f, Mathf.PerlinNoise(_seed + 7f, t * 1.7f) - 0.5f) * (2f * _wobble);
            float yawError = Mathf.DeltaAngle(Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg) + wobble.x;
            float pitchError = Mathf.Asin(Mathf.Clamp(want.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg + wobble.y;
            float step = TurnDegPerSecond * deltaTime;
            intent.LookDegrees = new Vector2(Mathf.Clamp(yawError * 0.35f, -step, step), Mathf.Clamp(pitchError * 0.35f, -step, step));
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
            bool fire = !_kiting && !_watch && (_melee ? error < 8f && distance < 2.6f : error < FireCone && distance < 60f);
            if (_semi || _melee)
            {
                bool pulse = _frame % 4 == 0;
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
