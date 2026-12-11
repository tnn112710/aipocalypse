using System;
using System.Collections.Generic;
using System.Linq;
using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.Feedback;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.WeaponSystem;
using MoreMountains.Feedbacks;
using MoreMountains.FeedbacksForThirdParty;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Hit feel, safe to re-run:
//   Blood    — blood material and Blood_Hit / Blood_Headshot / Blood_Kill effects (Content/Enemies/_Shared/Effects), set on
//              Data/Enemies/EnemyReactionSettings.asset.
//   Feedback — Player.prefab: LandedHitFeedback (under GunJamFeedback, for its FeedbackContext) with Stagger and HeadshotKill
//              MMF_Players (hit stop + camera impulse), copied from the jam's Punch player.
// Each kind's death clips are set by its builder (Characters/Kobolds/BuildKobolds), the raid banner and its sounds by
// Hud/RaidBannerSetup.
// Run: unity command script run --file AgentScripts/Enemies/HitJuiceSetup.cs --entry HitJuiceSetup.All
public static class HitJuiceSetup
{
    const string EffectsDir = "Assets/_Game/Content/Enemies/_Shared/Effects";
    const string BloodMaterialPath = EffectsDir + "/Blood.mat";
    const string ReactionPath = "Assets/_Game/Data/Enemies/EnemyReactionSettings.asset";
    const string PlayerPath = "Assets/_Game/_Core/PlayerSystem/Prefabs/Player.prefab";
    const string UrpParticles = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    static readonly Color BloodColor = new(0.55f, 0.04f, 0.03f, 1f);

    public static string All() => string.Join("\n", Blood(), Spores(), Corpses(), Feedback());

    // What lingers on a body until it sinks (EnemyReactionSettings.CorpseEffect; user, 2026-12-11): blood drips on every shared
    // reaction (the Kobolds), spore wisps on the Mushrooms' (BuildMushrooms sets those).
    public static string Corpses()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(BloodMaterialPath) ?? throw new Exception("run Blood first");
        PooledEffect drips = Lingering("BloodDrip", material, BloodColor, rate: 5f, size: new Vector2(0.04f, 0.08f), speed: new Vector2(0f, 0.2f),
            gravity: 1.2f, lifetime: new Vector2(0.4f, 0.8f), seconds: 4f, radius: 0.25f, height: 0.6f);
        Lingering("SporeWisps", material, new Color(SporeColor.r, SporeColor.g, SporeColor.b, 0.6f), rate: 4f, size: new Vector2(0.15f, 0.35f),
            speed: new Vector2(0.1f, 0.35f), gravity: -0.05f, lifetime: new Vector2(1.5f, 2.5f), seconds: 12f, radius: 0.35f, height: 0.4f);
        int set = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyReactionSettings", new[] { "Assets/_Game/Data/Enemies" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("_Mushroom_"))
                continue;
            var reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(path);
            reaction.CorpseEffect = drips;
            Save(reaction);
            set++;
        }
        return $"corpses: BloodDrip on {set} reactions, SporeWisps (Mushrooms)";
    }

    // A slow emitter lingering for `seconds` round a point a little above the ground (parented to the body: it sinks with it).
    static PooledEffect Lingering(string name, Material material, Color color, float rate, Vector2 size, Vector2 speed, float gravity,
        Vector2 lifetime, float seconds, float radius, float height)
    {
        var root = new GameObject(name);
        try
        {
            var pooled = root.AddComponent<PooledEffect>();
            var so = new SerializedObject(pooled);
            so.FindProperty("_lifetime").floatValue = seconds;
            so.FindProperty("_maxActive").intValue = 20;
            so.ApplyModifiedPropertiesWithoutUndo();
            ParticleSystem particles = Particles("Particles", root.transform, material, color);
            particles.transform.localPosition = Vector3.up * height;
            var main = particles.main;
            main.duration = seconds;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            main.maxParticles = 40;
            var emission = particles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, rate, 1f, 0f));
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            string path = $"{EffectsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved)
                throw new Exception("failed to save " + path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<PooledEffect>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // The Mushroom folk's "blood": yellow-green spore puffs that drift instead of falling (Spore_Hit / _Headshot / _Kill), and the
    // spore clouds their GroundHazards show (SporeCloud_Small: a minion's death burst, SporeCloud_Large: the Guardian's ground
    // pound). Set on the Mushroom reactions by BuildMushrooms.
    static readonly Color SporeColor = new(0.78f, 0.86f, 0.3f, 1f);

    public static string Spores()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(BloodMaterialPath) ?? throw new Exception("run Blood first");
        Effect("Spore_Hit", material, 1.1f, droplets: 8, cone: 35f, speed: new Vector2(0.8f, 2f), mist: 0.8f, maxActive: 24, SporeColor, 0.15f);
        Effect("Spore_Headshot", material, 1.5f, droplets: 16, cone: 45f, speed: new Vector2(1.2f, 3f), mist: 1.1f, maxActive: 8, SporeColor, 0.15f);
        Effect("Spore_Kill", material, 1.8f, droplets: 24, cone: 60f, speed: new Vector2(1.5f, 3.5f), mist: 1.5f, maxActive: 8, SporeColor, 0.1f);
        Cloud("SporeCloud_Small", material, 2f, 4f);
        Cloud("SporeCloud_Large", material, 3.5f, 5f);
        return "spores: Spore_Hit / Spore_Headshot / Spore_Kill, SporeCloud_Small / _Large in " + EffectsDir;
    }

    // A low cloud over a disc of `radius` that keeps puffing for `seconds`, then fades.
    static void Cloud(string name, Material material, float radius, float seconds)
    {
        var root = new GameObject(name);
        try
        {
            var pooled = root.AddComponent<PooledEffect>();
            var so = new SerializedObject(pooled);
            so.FindProperty("_lifetime").floatValue = seconds + 2f;
            so.FindProperty("_maxActive").intValue = 12;
            so.ApplyModifiedPropertiesWithoutUndo();
            ParticleSystem cloud = Particles("Cloud", root.transform, material, new Color(SporeColor.r, SporeColor.g, SporeColor.b, 0.45f));
            var main = cloud.main;
            main.duration = seconds;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.5f, radius * 0.9f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 80;
            var emission = cloud.emission;
            emission.rateOverTime = 14f * radius / 2f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(8 * radius)) });
            var shape = cloud.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.8f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var grow = cloud.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));
            cloud.transform.localPosition = Vector3.up * 0.4f;
            string path = $"{EffectsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved)
                throw new Exception("failed to save " + path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static string Blood()
    {
        Folder(EffectsDir);
        if (AssetDatabase.LoadAssetAtPath<Material>(BloodMaterialPath) == null && !AssetDatabase.CopyAsset(UrpParticles, BloodMaterialPath))
            throw new Exception("couldn't copy " + UrpParticles);
        var material = AssetDatabase.LoadAssetAtPath<Material>(BloodMaterialPath);
        material.SetColor("_BaseColor", Color.white);
        Save(material);

        PooledEffect hit = Effect("Blood_Hit", material, 1f, droplets: 10, cone: 25f, speed: new Vector2(1.5f, 3.5f), mist: 0.55f, maxActive: 24);
        PooledEffect head = Effect("Blood_Headshot", material, 1.4f, droplets: 22, cone: 35f, speed: new Vector2(2.5f, 5.5f), mist: 0.8f, maxActive: 8);
        PooledEffect kill = Effect("Blood_Kill", material, 1.6f, droplets: 30, cone: 30f, speed: new Vector2(3f, 7f), mist: 1.1f, maxActive: 8);

        var reaction = AssetDatabase.LoadAssetAtPath<EnemyReactionSettings>(ReactionPath);
        reaction.HitEffect = hit;
        reaction.CriticalEffect = head;
        reaction.KillEffect = kill;
        Save(reaction);
        return $"blood: {BloodMaterialPath}, Blood_Hit / Blood_Headshot / Blood_Kill, set on {ReactionPath}";
    }

    // Droplets in a cone along +Z (the effect's facing) that fall, plus a mist puff that grows and fades.
    static PooledEffect Effect(string name, Material material, float scale, int droplets, float cone, Vector2 speed, float mist, int maxActive) =>
        Effect(name, material, scale, droplets, cone, speed, mist, maxActive, BloodColor, 1.6f);

    static PooledEffect Effect(string name, Material material, float scale, int droplets, float cone, Vector2 speed, float mist, int maxActive,
        Color color, float gravity)
    {
        var root = new GameObject(name);
        try
        {
            var pooled = root.AddComponent<PooledEffect>();
            var so = new SerializedObject(pooled);
            so.FindProperty("_lifetime").floatValue = 1.2f;
            so.FindProperty("_maxActive").intValue = maxActive;
            so.ApplyModifiedPropertiesWithoutUndo();

            ParticleSystem drops = Particles("Droplets", root.transform, material, color);
            var main = drops.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f * scale, 0.14f * scale);
            main.gravityModifier = gravity;
            main.maxParticles = droplets * 2;
            var emission = drops.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)droplets) });
            var shape = drops.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = 0.03f;

            ParticleSystem puff = Particles("Mist", root.transform, material, color);
            var puffMain = puff.main;
            puffMain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            puffMain.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            puffMain.startSize = new ParticleSystem.MinMaxCurve(mist * 0.6f, mist);
            puffMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            puffMain.maxParticles = 6;
            var puffEmission = puff.emission;
            puffEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 3) });
            var puffShape = puff.shape;
            puffShape.shapeType = ParticleSystemShapeType.Cone;
            puffShape.angle = cone * 0.6f;
            puffShape.radius = 0.02f;
            var grow = puff.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));

            string path = $"{EffectsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            if (!saved)
                throw new Exception("failed to save " + path);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<PooledEffect>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // A one-shot, world-space system that fades out; EffectPool plays it (PooledEffect.Restart).
    static ParticleSystem Particles(string name, Transform parent, Material material, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.duration = 0.5f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = color;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }

    public static string Feedback()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            Transform jam = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GunJamFeedback")
                ?? throw new Exception("no GunJamFeedback in " + PlayerPath);
            Transform punch = jam.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Punch")
                ?? throw new Exception("no Punch feedback to copy");
            Transform old = jam.Find("LandedHitFeedback");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var node = new GameObject("LandedHitFeedback");
            node.transform.SetParent(jam, false);
            var view = node.AddComponent<LandedHitFeedback>();
            MMF_Player stagger = CopyPunch(punch, node.transform, "Stagger", hitStop: 0.045f, kick: 0.35f);
            MMF_Player headshot = CopyPunch(punch, node.transform, "HeadshotKill", hitStop: 0.07f, kick: 0.6f);
            var so = new SerializedObject(view);
            so.FindProperty("_stagger").objectReferenceValue = stagger;
            so.FindProperty("_headshotKill").objectReferenceValue = headshot;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath, out bool saved);
            return saved ? "Player.prefab: LandedHitFeedback (Stagger, HeadshotKill)" : "failed to save " + PlayerPath;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // The jam Punch player's impulse and hit stop, softer: `kick` scales its impulse velocity.
    static MMF_Player CopyPunch(Transform punch, Transform parent, string name, float hitStop, float kick)
    {
        GameObject copy = Object.Instantiate(punch.gameObject, parent);
        copy.name = name;
        var player = copy.GetComponent<MMF_Player>();
        for (int i = player.FeedbacksList.Count - 1; i >= 0; i--)
        {
            switch (player.FeedbacksList[i])
            {
                case MMF_CinemachineImpulse impulse:
                    impulse.Velocity *= kick;
                    impulse.Label = name + " kick";
                    break;
                case MMF_HitStop stop:
                    stop.Duration = hitStop;
                    stop.TimeScale = 0.05f;
                    break;
                default:
                    player.FeedbacksList.RemoveAt(i);
                    break;
            }
        }
        if (!player.FeedbacksList.Any(f => f is MMF_HitStop))
            player.FeedbacksList.Add(new MMF_HitStop { Duration = hitStop, TimeScale = 0.05f, Label = "Hit Stop" });
        return player;
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static void Save(Object asset)
    {
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssetIfDirty(asset);
    }
}
