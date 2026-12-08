using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEngine;
using VContainer;
using VContainer.Unity;

// Play-mode smoothness probe for the Kobolds (Prototype_Functionalities, Creature Lab). Enter Play, spawn some
// (ProbeLab.Spawn koboldknight), then:
//   unity command script run --file AgentScripts/Characters/Kobolds/ProbeKoboldMotion.cs --entry ProbeKoboldMotion.Sample --args '[10]' --timeout 30000
// Every frame for `seconds`, per enemy: how fast its planted foot slides over the ground while it walks or runs (0 = the
// clip's stride matches its speed), the Animator's Speed against its real ground speed, its turn rate, and the base-layer
// states it went through. Moving frames only count when it moves on its own legs (not swinging, not knocked back).
public static class ProbeKoboldMotion
{
    sealed class Track
    {
        public EnemyBrain Enemy;
        public Animator Animator;
        public Transform LeftToe, RightToe;
        public Vector3 LastLeft, LastRight;
        public bool LeftWasDown, RightWasDown;
        public float LastYaw;
        public readonly List<float> Slide = new(), SlideRun = new(), SlideWalk = new(), SpeedError = new(), Turn = new();
        public float StillTurnMax, MaxSpeed;
        public int Frames, Moving;
        public readonly List<string> States = new();
        public int LastState;
    }

    static IObjectResolver Container => LifetimeScope.Find<GameLifetimeScope>().Container;

    // A steady gait, away from the fight's starts and stops: freezes the trees and walks every enemy `distance` m along
    // +X or -X (towards the far side of the area) at `speed` m/s, then samples. Unfreeze after: ProbeLab.Freeze false.
    //   --entry ProbeKoboldMotion.Run --args '[4.5, 30, 8]'
    public static async Task<string> Run(float speed, float distance, float seconds)
    {
        Container.Resolve<EnemyManager>().Frozen = true;
        var enemies = Container.Resolve<EnemyRegistry>();
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyBrain e = enemies[i];
            Vector3 from = e.transform.position;
            Vector3 to = from + new Vector3(from.x > 0f ? -distance : distance, 0f, 0f);
            e.Mover.SetSpeed(speed);
            e.Mover.MoveTo(to, seconds + 5f);
        }
        return $"{speed} m/s over {distance} m, " + await Sample(seconds);
    }

    public static async Task<string> Sample(float seconds)
    {
        var enemies = Container.Resolve<EnemyRegistry>();
        var tracks = new List<Track>();
        for (int i = 0; i < enemies.Count; i++)
        {
            Animator a = enemies[i].Animation != null ? enemies[i].Animation.Animator : null;
            if (a == null || !a.isHuman)
                continue;
            Transform left = a.GetBoneTransform(HumanBodyBones.LeftToes) ?? a.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform right = a.GetBoneTransform(HumanBodyBones.RightToes) ?? a.GetBoneTransform(HumanBodyBones.RightFoot);
            tracks.Add(new Track { Enemy = enemies[i], Animator = a, LeftToe = left, RightToe = right, LastLeft = left.position, LastRight = right.position, LastYaw = enemies[i].transform.eulerAngles.y });
        }
        if (tracks.Count == 0)
            return "no humanoid enemies in play";

        float end = Time.realtimeSinceStartup + seconds;
        int lastFrame = Time.frameCount;
        while (Time.realtimeSinceStartup < end)
        {
            await Task.Yield();
            if (Time.frameCount == lastFrame)
                continue;
            lastFrame = Time.frameCount;
            float dt = Time.deltaTime;
            if (dt <= 0f)
                continue;
            foreach (Track t in tracks)
                Step(t, dt);
        }
        var report = new StringBuilder($"{seconds:0} s, {Time.frameCount} frames\n");
        foreach (Track t in tracks)
            report.AppendLine(Report(t));
        return report.ToString();
    }

    // A toe is down when it is within 6 cm of the lower toe's height and that is within 12 cm of the ground (the root).
    static void Step(Track t, float dt)
    {
        if (t.Enemy == null || !t.Enemy.isActiveAndEnabled || t.Enemy.IsDead)
            return;
        t.Frames++;
        Transform body = t.Enemy.transform;
        float ground = body.position.y;
        Vector3 l = t.LeftToe.position, r = t.RightToe.position;
        float lowest = Mathf.Min(l.y, r.y) - ground;
        bool leftDown = lowest < 0.12f && l.y - ground < lowest + 0.06f;
        bool rightDown = lowest < 0.12f && r.y - ground < lowest + 0.06f;

        Vector3 velocity = t.Enemy.Mover.Velocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        t.MaxSpeed = Mathf.Max(t.MaxSpeed, speed);
        float yaw = body.eulerAngles.y;
        float turn = Mathf.Abs(Mathf.DeltaAngle(t.LastYaw, yaw)) / dt;
        t.LastYaw = yaw;

        AnimatorStateInfo state = t.Animator.GetCurrentAnimatorStateInfo(0);
        bool swinging = state.tagHash == Animator.StringToHash("Attack");
        float own = t.Enemy.Mover.OwnSpeed;
        if (state.shortNameHash != t.LastState)
        {
            t.LastState = state.shortNameHash;
            t.States.Add(StateName(t.Animator, state.shortNameHash));
        }

        if (!swinging && own > 0.3f && Mathf.Abs(own - speed) < 0.3f)
        {
            t.Moving++;
            t.SpeedError.Add(t.Animator.GetFloat("Speed") - speed);
            t.Turn.Add(turn);
            // The planted toe's ground speed: a toe that stays down from one frame to the next should not move.
            float slide = -1f;
            if (leftDown && t.LeftWasDown)
                slide = Flat(l - t.LastLeft) / dt;
            if (rightDown && t.RightWasDown)
                slide = slide < 0f ? Flat(r - t.LastRight) / dt : Mathf.Min(slide, Flat(r - t.LastRight) / dt);
            if (slide >= 0f)
            {
                t.Slide.Add(slide);
                (speed > 2f ? t.SlideRun : t.SlideWalk).Add(slide);
            }
        }
        else if (speed < 0.15f && !swinging)
            t.StillTurnMax = Mathf.Max(t.StillTurnMax, turn);
        t.LastLeft = l;
        t.LastRight = r;
        t.LeftWasDown = leftDown;
        t.RightWasDown = rightDown;
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    static string StateName(Animator animator, int hash)
    {
        foreach (string name in new[] { "Locomotion", "Combat", "Appear", "Death_0", "Fall", "Attack_0", "Attack_1", "Celebrate_0" })
            if (Animator.StringToHash(name) == hash)
                return name;
        return animator.GetCurrentAnimatorClipInfoCount(0) > 0 ? animator.GetCurrentAnimatorClipInfo(0)[0].clip.name : hash.ToString();
    }

    static string P(List<float> values, float q)
    {
        if (values.Count == 0)
            return "-";
        var sorted = values.OrderBy(v => v).ToList();
        return sorted[Mathf.Clamp(Mathf.RoundToInt(q * (sorted.Count - 1)), 0, sorted.Count - 1)].ToString("0.00");
    }

    static string Report(Track t) =>
        $"{t.Enemy.name}: {t.Frames} frames, {t.Moving} moving (max {t.MaxSpeed:0.0} m/s)\n" +
        $"  planted-toe slide m/s: walk median {P(t.SlideWalk, 0.5f)} p90 {P(t.SlideWalk, 0.9f)} ({t.SlideWalk.Count}) | run median {P(t.SlideRun, 0.5f)} p90 {P(t.SlideRun, 0.9f)} ({t.SlideRun.Count})\n" +
        $"  Speed param - ground speed: median {P(t.SpeedError, 0.5f)} p10 {P(t.SpeedError, 0.1f)} p90 {P(t.SpeedError, 0.9f)}\n" +
        $"  turn deg/s moving: median {P(t.Turn, 0.5f)} p90 {P(t.Turn, 0.9f)} max {P(t.Turn, 1f)}; standing max {t.StillTurnMax:0}\n" +
        $"  states: {string.Join(" > ", t.States.Take(40))}";
}
