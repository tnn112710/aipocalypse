// Play-mode probes for the enemy framework (2026-12-12): spawn kinds in the Creature Lab's fight area and read what the new
// parts do (tags, packs and roles, flight, rage, detail levels, reactions, spots). Enter Play in Prototype_Functionalities
// first (unity command editor.playmode start), then e.g.:
//   script run --file AgentScripts/Enemies/ProbeFramework.cs --entry ProbeFramework.Spawn --args '["Placeholder_Packling", 4]'
//   script run --file AgentScripts/Enemies/ProbeFramework.cs --entry ProbeFramework.Watch --args '[6, 1]'
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

public static class ProbeFramework
{
    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;
    static Player Player => Object.FindAnyObjectByType<Player>();
    static EnemyRegistry Enemies => Container.Resolve<EnemyRegistry>();

    public static string Spawn(string card, int count = 1)
    {
        var lab = Container.Resolve<CreatureLab>();
        lab.State.Count = count;
        EnemySpawnCard found = Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith(card, StringComparison.OrdinalIgnoreCase));
        return lab.Spawn(found).Message;
    }

    public static string Clear()
    {
        Container.Resolve<CreatureLab>().Clear();
        return "cleared";
    }

    // The player at (x, z) in the fight area's frame (its centre + offset), facing `yaw`, healed.
    public static string Stand(float x, float z, float yaw = 0f)
    {
        Vector3 centre = Container.Resolve<CreatureLab>().Area.center;
        if (Player.IsDead)
            Player.Revive();
        Player.Teleport(new Vector3(centre.x + x, centre.y + 0.05f, centre.z + z), yaw);
        Player.Health.Heal(float.MaxValue);
        return $"player at {Player.transform.position}";
    }

    public static string Godmode(bool on)
    {
        if (Player.IsDead)
            Player.Revive();
        Player.Health.Heal(float.MaxValue);
        Player.Invulnerable = on;
        return "god " + on;
    }

    public static string Report()
    {
        var report = new StringBuilder($"enemies {Enemies.Count}, player hp {Player.Health.Current:0}\n");
        Vector3 player = Player.transform.position;
        for (int i = 0; i < Enemies.Count; i++)
            report.AppendLine(Line(i, Enemies[i], player));
        return report.ToString();
    }

    static string Line(int i, EnemyBrain e, Vector3 player)
    {
        Health health = e.Body != null ? e.Body.Health : null;
        string pack = e.Pack != null ? $" pack{e.Pack.Members.Count}({e.Role}{(e.Pack.Leader == e ? "*" : "")})" : "";
        string flight = e.Flight != null ? $" {e.Flight.Mode} alt {e.Flight.Air.Altitude:0.0}" : "";
        string rage = e.Definition.Rage != null ? $" rage {e.Mods.Rage:0.00}" : "";
        string attack = e.Combat.PendingAttack != null ? " >" + e.Combat.PendingAttack.Name : "";
        float distance = Vector3.Distance(e.transform.position, player);
        return $"{i} {e.Definition.name} hp {(health != null ? health.Current : 0):0}/{(health != null ? health.Max : 0):0} d{e.Detail} dist {distance:0.0} y {e.transform.position.y - player.y:0.0}" +
               $"{pack}{flight}{rage}{attack} [{e.Tags}] legs {e.Legs.GetType().Name}";
    }

    // Every `every` s for `seconds`: each enemy's line.
    public static async Task<string> Watch(float seconds, float every)
    {
        var report = new StringBuilder();
        for (float t = 0f; t <= seconds; t += every)
        {
            report.AppendLine($"-- t {t:0.0}");
            Vector3 player = Player.transform.position;
            for (int i = 0; i < Enemies.Count; i++)
                report.AppendLine(Line(i, Enemies[i], player));
            await Task.Delay(TimeSpan.FromSeconds(every));
        }
        return report.ToString();
    }

    // `amount` of damage on enemy `index`: on its part named `part` (a ray from the player's eye to it, through DamageService
    // like a bullet), or on its body.
    public static string Hit(int index, float amount, string part = "")
    {
        EnemyBrain e = Enemies[index];
        var damage = Container.Resolve<DamageService>();
        Transform target = string.IsNullOrEmpty(part) ? null : e.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Part_" + part);
        Vector3 aim = target != null ? target.position : e.transform.position + Vector3.up * 1f;
        Vector3 from = aim + (Player.transform.position - aim).normalized * 1.5f + Vector3.up * 0.2f;
        if (target != null && target.TryGetComponent(out Collider collider) && collider.Raycast(new Ray(from, aim - from), out RaycastHit hit, 10f))
        {
            Hitbox box = target.GetComponent<Hitbox>();
            float before = e.Body.Health.Current;
            string open = $"x{box.DamageMultiplier:0.0} open {box.IsOpen} crit {box.Critical}";
            damage.DealHit(hit, new DamageInfo(amount, DamageType.Gunshot, hit.point, (aim - from).normalized * 50f, Player.gameObject));
            return $"hit {part}: took {before - e.Body.Health.Current:0} ({open}); part broken " +
                   $"{(target.TryGetComponent(out BreakablePart p) && p.IsBroken)}; tags [{e.Tags}]";
        }
        DamageResult body = damage.Deal(e.Body, new DamageInfo(amount, DamageType.Gunshot, aim, Vector3.zero, Player.gameObject));
        return $"hit body: applied {body.Applied:0}; hp {e.Body.Health.Current:0}; tags [{e.Tags}]";
    }

    public static string Kill(int index)
    {
        EnemyBrain e = Enemies[index];
        Container.Resolve<DamageService>().Deal(e.Body, new DamageInfo(e.Body.Health.Current + 1f, DamageType.Gunshot, e.transform.position, Vector3.zero, Player.gameObject));
        return $"killed {e.Definition.name}";
    }

    public static string Rage(int index, float meter)
    {
        EnemyBrain e = Enemies[index];
        typeof(EnemyModifiers).GetProperty("Rage").SetValue(e.Mods, meter);
        return $"{e.Definition.name} rage {e.Mods.Rage}";
    }

    public static string Overlay(bool on)
    {
        Container.Resolve<EnemyDebugOverlay>().On = on;
        return "overlay " + on;
    }

    public static string Detail()
    {
        var settings = Container.Resolve<EnemySystemSettings>();
        return $"detail levels {settings.DetailLevels}: mid {settings.MidDetailDistance} far {settings.FarDetailDistance}; " +
               string.Join(", ", Enumerable.Range(0, Enemies.Count).Select(i => $"{Enemies[i].Definition.name} d{Enemies[i].Detail}"));
    }
}
