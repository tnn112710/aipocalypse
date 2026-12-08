using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// Play-mode probes for the Kobolds' fight (Prototype_Functionalities; spawn first with ProbeLab.Spawn):
//   Swing(seconds)          every frame: base state, AttackRate, eye material, the player's health (the warning, then the blow)
//   Stagger(index)          one heavy hit (DamageService) and the state it plays
//   Kill(index, force)      a killing hit with `force` push; then Body(index) a moment later: limp, kinematic, where it lies
//   Search(seconds, every)  searching / alerted / distance to the last known spot over time
// unity command script run --file AgentScripts/Characters/Kobolds/ProbeKoboldCombat.cs --entry ProbeKoboldCombat.<Step>
public static class ProbeKoboldCombat
{
    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;
    static Player Player => Object.FindAnyObjectByType<Player>();
    static EnemyBrain Enemy(int index) => Container.Resolve<EnemyRegistry>()[index];

    static string State(EnemyBrain e)
    {
        Animator a = e.Animation.Animator;
        if (!a.enabled)
            return "animator off";
        string clip = a.GetCurrentAnimatorClipInfoCount(0) > 0 ? a.GetCurrentAnimatorClipInfo(0)[0].clip.name : "-";
        return $"{clip} rate {a.GetFloat("AttackRate"):0.00}";
    }

    static string Eyes(EnemyBrain e)
    {
        var eyes = e.GetComponent<EnemyEyes>();
        return eyes != null && eyes.Eyes.Count > 0 && eyes.Eyes[0] != null ? eyes.Eyes[0].sharedMaterial.name : "-";
    }

    public static async Task<string> Swing(float seconds)
    {
        var report = new StringBuilder();
        var enemies = Container.Resolve<EnemyRegistry>();
        float start = Time.time, end = Time.realtimeSinceStartup + seconds;
        string last = null;
        int frame = -1;
        while (Time.realtimeSinceStartup < end)
        {
            await Task.Yield();
            if (frame == Time.frameCount)
                continue;
            frame = Time.frameCount;
            var line = new StringBuilder($"hp {Player.Health.Current:0}");
            for (int i = 0; i < enemies.Count; i++)
                line.Append($" | {enemies[i].name}: {State(enemies[i])} eyes {Eyes(enemies[i])}");
            string text = line.ToString();
            if (text != last)
                report.AppendLine($"{Time.time - start:0.00}s {text}");
            last = text;
        }
        return report.ToString();
    }

    public static async Task<string> Stagger(int index)
    {
        EnemyBrain e = Enemy(index);
        DamageResult result = Container.Resolve<DamageService>().Deal(e.Body,
            new DamageInfo(1f, DamageType.Projectile, e.transform.position + Vector3.up, e.transform.forward * -80f, source: Player.gameObject));
        var report = new StringBuilder($"staggered {result.Staggered}\n");
        for (int i = 0; i < 6; i++)
        {
            await Task.Delay(150);
            report.AppendLine($"{i * 0.15f + 0.15f:0.00}s {State(e)} speed {e.Mover.OwnSpeed:0.0}");
        }
        return report.ToString();
    }

    public static string Kill(int index, float force)
    {
        EnemyBrain e = Enemy(index);
        Vector3 from = Player.transform.position;
        Vector3 away = (e.transform.position - from).normalized;
        DamageResult result = Container.Resolve<DamageService>().Deal(e.Body,
            new DamageInfo(99999f, DamageType.Projectile, e.transform.position + Vector3.up * 1.3f, away * force, source: Player.gameObject));
        return $"{e.name} killed {result.Killed}";
    }

    // Dead bodies (any, by name): limp, physics on, where the hips lie against the root, the loot search spot.
    public static string Bodies()
    {
        var report = new StringBuilder();
        foreach (EnemyBody body in Object.FindObjectsByType<EnemyBody>(FindObjectsInactive.Exclude))
        {
            if (!body.IsDead)
                continue;
            var ragdoll = body.GetComponent<EnemyRagdoll>();
            Rigidbody hips = body.GetComponentsInChildren<Rigidbody>().FirstOrDefault();
            Collider search = body.Loot != null ? body.Loot.SearchCollider : null;
            report.AppendLine($"{body.name}: limp {ragdoll != null && ragdoll.IsLimp}, kinematic {(hips != null ? hips.isKinematic.ToString() : "-")}, " +
                $"hips {(hips != null ? (hips.position - body.transform.position).ToString("F2") : "-")} from root, speed {(hips != null ? hips.linearVelocity.magnitude : 0f):0.00}, " +
                $"loot search at {(search != null ? (search.transform.position - body.transform.position).ToString("F2") : "-")} (on {search != null && search.enabled}), holds loot {body.HoldsLoot}");
        }
        return report.Length > 0 ? report.ToString() : "no dead bodies";
    }

    public static async Task<string> Search(float seconds, float every)
    {
        var report = new StringBuilder();
        var enemies = Container.Resolve<EnemyRegistry>();
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
        {
            report.Append($"t={Time.time:0.0}");
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBrain e = enemies[i];
                report.Append($" | {e.name}: alerted {e.Alerted} searching {e.Searching} to-last {Vector3.Distance(e.transform.position, e.LastKnown):0.0} m, speed {e.Mover.OwnSpeed:0.0}, {State(e)}");
            }
            report.AppendLine();
            await Task.Delay((int)(every * 1000));
        }
        return report.ToString();
    }
}
