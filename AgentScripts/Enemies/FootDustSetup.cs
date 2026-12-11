using MB13.Aipocalypse.Core.Effects;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;

// The footstep dust (user, 2026-12-12): a small pooled puff of soft grey-brown particles that EnemySoundManager kicks up at each
// stride of a running enemy (EnemySystemSettings.FootDust), scaled to its body. A first-party copy of the soft particle material
// the blood and spores use (Content/Enemies/_Shared/Effects/Blood.mat: URP Particles/Unlit, the default particle sprite), tinted
// by the particles' colour. Safe to re-run (rebuilds the prefab in place).
// unity command script run --file AgentScripts/Enemies/FootDustSetup.cs --entry FootDustSetup.Build
public static class FootDustSetup
{
    const string Folder = "Assets/_Game/Content/Enemies/_Shared/Effects/";
    const string SourceMaterial = Folder + "Blood.mat";
    const string MaterialPath = Folder + "Dust.mat";
    const string PrefabPath = Folder + "FootDust.prefab";
    const string SettingsPath = "Assets/_Game/Data/Enemies/EnemySystemSettings.asset";

    public static string Build()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            AssetDatabase.CopyAsset(SourceMaterial, MaterialPath);
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) ?? throw new System.Exception("no " + MaterialPath);
        }
        material.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);

        var root = new GameObject("FootDust");
        try
        {
            var effect = root.AddComponent<PooledEffect>();
            var ps = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.55f, 0.45f, 0.38f), new Color(0.5f, 0.46f, 0.4f, 0.28f));
            main.gravityModifier = -0.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 12;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5, 8) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.VelocityOverLifetimeModule drift = ps.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.Local;
            drift.y = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            drift.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            drift.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.SizeOverLifetimeModule grow = ps.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.6f)));
            ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var so = new SerializedObject(effect);
            so.FindProperty("_lifetime").floatValue = 1.2f;
            so.FindProperty("_maxActive").intValue = 24;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            if (!saved)
                return "failed to save " + PrefabPath;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>(SettingsPath) ?? throw new System.Exception("no " + SettingsPath);
        settings.FootDust = AssetDatabase.LoadAssetAtPath<PooledEffect>(PrefabPath);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
        return $"{PrefabPath} (material {MaterialPath}); EnemySystemSettings.FootDust set";
    }
}
