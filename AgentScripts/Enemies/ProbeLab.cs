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
using Pathfinding;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

// Play-mode probes for the Creature Lab (Proto_Enemies). Enter Play first (unity command editor playmode start), then:
// unity command script run --file AgentScripts/Enemies/ProbeLab.cs --entry ProbeLab.<Step>
// A creature fight: ProbeLab.Fight boar, then ProbeLab.Sample 20 1 (async: pass --timeout above the seconds).
public static class ProbeLab
{
    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;
    static Player Player => Object.FindAnyObjectByType<Player>();

    // A path from the arena gate to the player, the kit, and three goblins spawned at the gate.
    public static string Start()
    {
        var report = new StringBuilder();
        Transform gate = GameObject.Find("ArenaGate").transform;
        GraphNode from = AstarPath.active.GetNearest(gate.position).node, to = AstarPath.active.GetNearest(Player.transform.position).node;
        report.AppendLine($"path gate->player possible: {from != null && to != null && PathUtilities.IsPathPossible(from, to)}");
        var lab = Container.Resolve<CreatureLab>();
        report.AppendLine("kit: " + lab.GiveKit().Message);
        lab.State.Count = 3;
        EnemySpawnCard goblin = Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith("Goblin_"));
        report.AppendLine("spawn: " + lab.Spawn(goblin).Message);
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
            report.AppendLine($"{e.name}: alerted={e.Alerted} engaged={e.Engaged} dist={Vector3.Distance(e.transform.position, player):0.0} pos={e.transform.position}");
        }
        return report.ToString();
    }

    // A pedestal's fight (CreatureLab.Fight) by card name: lab.fight.
    public static string Fight(string card, int count = 1)
    {
        var lab = Container.Resolve<CreatureLab>();
        lab.State.Count = count;
        EnemySpawnCard found = Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase));
        return lab.Fight(found).Message;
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
                report.Append($" [{e.name} d={Vector3.Distance(e.transform.position, player.transform.position):0.0} v={e.Mover.Velocity.magnitude:0.0} {clip}{hit} hp={e.Body.Health.Current:0}{(e.Engaged ? " engaged" : "")}{(e.Staggered ? " stag" : "")}]");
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
            elite += enemies[i].IsElite ? 1 : 0;
        return $"{elite} elite of {enemies.Count}";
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
