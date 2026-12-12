using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.EquipmentSystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

// Play-mode probes for the Creature Lab (Prototype_Functionalities). Enter Play first (unity command editor playmode start), then:
// unity command script run --file AgentScripts/Enemies/ProbeLab.cs --entry ProbeLab.<Step>
// A kind: ProbeLab.Spawn koboldthief, ProbeLab.Stand x z (into the area), ProbeLab.Sample 20 1 (async: --timeout above the seconds).
public static class ProbeLab
{
    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;
    static Player Player => Object.FindAnyObjectByType<Player>();

    // The kit and three Kobold Knights in the fight area (the player stays at the armoury).
    public static string Start()
    {
        var report = new StringBuilder();
        var lab = Container.Resolve<CreatureLab>();
        report.AppendLine("kit: " + lab.GiveKit().Message);
        lab.State.Count = 3;
        EnemySpawnCard kobold = Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith("KoboldKnight_"));
        report.AppendLine("spawn: " + lab.Spawn(kobold).Message);
        return report.ToString();
    }

    // Each enemy: alerted, its distance to the player, its state.
    public static string Enemies()
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        var report = new StringBuilder($"enemies {enemies.Count}\n");
        Vector3 player = Player.transform.position;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain e = enemies[i];
            report.AppendLine($"{e.name}: alerted={e.Senses.Alerted} engaged={e.Combat.Engaged} dist={Vector3.Distance(e.transform.position, player):0.0} pos={e.transform.position}");
        }
        return report.ToString();
    }

    // A pedestal's E by card name (lab.spawn), `count` at once.
    public static string Spawn(string card, int count = 1)
    {
        var lab = Container.Resolve<CreatureLab>();
        lab.State.Count = count;
        EnemySpawnCard found = Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase));
        return lab.Spawn(found).Message;
    }

    // Puts the player at (x, z) facing +Z (the fight area is ahead), healed.
    public static string Stand(float x, float z, float yaw = 0f)
    {
        Player.Teleport(new Vector3(x, 0.05f, z), yaw);
        Player.Health.Heal(float.MaxValue);
        return $"player at {x}, {z}; area {Container.Resolve<CreatureLab>().Area}";
    }

    // The fight as it goes, every `every` s with the player standing still: each enemy's distance, speed, base clip,
    // health and state, and the player's health.
    public static async Task<string> Sample(float seconds, float every)
    {
        var report = new StringBuilder();
        var enemies = Container.Resolve<EnemyRegistry>();
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
        {
            Player player = Player;
            report.Append($"t={Time.time:F1} player {player.Health.Current:0}:");
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBrain e = enemies[i];
                Animator a = e.Animation != null ? e.Animation.Animator : null;
                string clip = a != null && a.GetCurrentAnimatorClipInfoCount(0) > 0 ? a.GetCurrentAnimatorClipInfo(0)[0].clip.name : "-";
                string hit = a != null && a.layerCount > 1 && a.GetCurrentAnimatorClipInfoCount(1) > 0 ? "+" + a.GetCurrentAnimatorClipInfo(1)[0].clip.name : "";
                report.Append($" [{e.name} d={Vector3.Distance(e.transform.position, player.transform.position):0.0} y={e.transform.position.y:0.0} v={e.Mover.Velocity.magnitude:0.0} {clip}{hit} hp={e.Body.Health.Current:0}{(e.Combat.Engaged ? " engaged" : "")}{(e.Mover.Airborne ? " AIR" : "")}]");
            }
            report.AppendLine();
            await Task.Delay((int)(every * 1000));
        }
        return report.ToString();
    }

    // Kills every enemy with one hit from the player (DamageService), as shots would.
    public static string Kill()
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        var damage = Container.Resolve<DamageService>();
        int killed = 0;
        for (int i = enemies.Count - 1; i >= 0; i--)
            killed += damage.Deal(enemies[i].Body, new DamageInfo(99999f, DamageType.Projectile, enemies[i].transform.position, source: Player.gameObject)).Killed ? 1 : 0;
        return $"killed {killed}";
    }

    // The on-screen log, newest last (fight summaries, lab messages).
    public static string Messages()
    {
        var log = Container.Resolve<ScreenLog>();
        var report = new StringBuilder();
        for (int i = 0; i < log.Count; i++)
            report.AppendLine(log[i].Text);
        return report.ToString();
    }

    // Which of the enemies are elite.
    public static string Elites()
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        int elite = 0;
        for (int i = 0; i < enemies.Count; i++)
            elite += enemies[i].Mods.IsElite ? 1 : 0;
        return $"{elite} elite of {enemies.Count}";
    }

    // Freezes every enemy and stands the player `distance` m in front of the `index`th, facing it (to judge what's over it).
    public static string Face(int index, float distance)
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        Container.Resolve<EnemyManager>().Frozen = true;
        EnemyBrain e = enemies[index];
        Vector3 at = e.transform.position + e.transform.forward * distance;
        Vector3 look = e.transform.position - at;
        Player.Teleport(new Vector3(at.x, 0.05f, at.z), Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
        return $"facing {e.name} (height {e.Body.Height:0.00} m) from {distance} m";
    }

    // Presses and releases a key on the keyboard (K, L: the lab's keys), as the player would.
    public static async Task<string> Press(string key)
    {
        var parsed = (UnityEngine.InputSystem.Key)Enum.Parse(typeof(UnityEngine.InputSystem.Key), key, true);
        var keyboard = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        // Keys reach the game only while the Game view has focus, unless input is routed to it (restored after).
        var settings = UnityEngine.InputSystem.InputSystem.settings;
        var behaviour = settings.editorInputBehaviorInPlayMode;
        settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(parsed));
            await Task.Delay(150);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            await Task.Delay(100);
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode = behaviour;
        }
        return $"pressed {parsed}; player at {Player.transform.position}; enemies {Container.Resolve<EnemyRegistry>().Count}";
    }

    // Puts the `index`th enemy on top of the fight area's ledge (to watch it drop down).
    public static string PutOnLedge(int index)
    {
        Transform ledge = GameObject.Find("Ledge").transform;
        EnemyBrain e = Container.Resolve<EnemyRegistry>()[index];
        Vector3 top = ledge.position + Vector3.up * (ledge.localScale.y * 0.5f);
        e.Mover.Teleport(top);
        return $"{e.name} on the ledge at {top}";
    }

    // Stands the player `distance` m from the pedestal `slot` (its name), coming from `bearing` degrees (0 = its front, the
    // armoury side), looking at it; after a moment reports what E would use.
    public static async Task<string> Aim(string slot, float distance, float bearing)
    {
        Transform pedestal = GameObject.Find(slot).transform;
        Vector3 from = pedestal.position + Quaternion.Euler(0f, bearing, 0f) * Vector3.back * distance;
        Vector3 look = pedestal.position - from;
        Player.Teleport(new Vector3(from.x, 0.05f, from.z), Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
        await Task.Delay(300);
        object focus = ((IPlayer)Player).Part<PlayerInteractor>()?.Focus;
        return $"{slot} from {distance} m at {bearing} deg: focus = {(focus is Component c ? c.name : focus?.ToString() ?? "none")}";
    }

    public static string Freeze(bool on)
    {
        Container.Resolve<EnemyManager>().Frozen = on;
        return Enemies();
    }

    // Wears the Plate Vest (from the backpack into the Body gear slot) and deals a 15-point melee hit to the player.
    public static string Armour()
    {
        Player player = Player;
        Inventory inventory = player.Equipment.Inventory;
        ItemInstance vest = null;
        foreach (ItemContainer container in new[] { inventory.Hotbar, inventory.Backpack })
            for (int i = 0; i < container.Count && vest == null; i++)
                if (container[i]?.Definition.name == "PlateVest")
                    vest = container[i];
        if (vest == null)
            return "no Plate Vest carried (run Start first)";
        ItemContainer from = inventory.Hotbar.IndexOf(vest) >= 0 ? inventory.Hotbar : inventory.Backpack;
        from.Remove(from.IndexOf(vest));
        int slot = Enumerable.Range(0, inventory.Gear.Count).First(i => (inventory.Gear.AcceptsAt(i) & ItemCategory.Body) != 0);
        bool placed = inventory.Gear.TryPlace(slot, vest);
        float before = player.Health.Current;
        Container.Resolve<DamageService>().Deal(player, new DamageInfo(15f, DamageType.Melee, player.transform.position));
        float after = player.Health.Current;
        player.Health.Heal(float.MaxValue);
        return $"vest worn={placed} reduction={ArmourRule.TotalReduction(inventory.Gear):0.00} hit 15 -> lost {before - after:0.00}";
    }

    public static string Overlay(bool on)
    {
        Container.Resolve<EnemyDebugOverlay>().On = on;
        return "overlay " + on;
    }

    // Puts the player between the armoury and the showcase, looking at the pedestals, and lists what each is playing.
    public static string Showcase()
    {
        Player.Teleport(new Vector3(0f, 0.05f, -32f), 0f);
        var report = new StringBuilder();
        foreach (CreatureShowcase showcase in Object.FindObjectsByType<CreatureShowcase>())
        {
            var sign = showcase.GetComponentInChildren<TMPro.TMP_Text>();
            report.AppendLine($"{showcase.name}: {sign.text.Replace('\n', ' ')} prompt={showcase.TryGetPrompt(Player.gameObject, out _)}");
        }
        return report.ToString();
    }
}
