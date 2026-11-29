// COZY 4 kit for the Unity CLI (`unity command script run`, package com.unity.pipeline). Editor-only; keep it outside Assets/
// so running it triggers no import or domain reload. Checked against COZY 4.0.1 on Unity 6000.6 / URP 17.6.
// Usage: unity command script run --file <absolute path>/CozyKit.cs --entry CozyKit.Status
// Entry points and argument order are documented in the unity-cozy-weather skill's SKILL.md ("The kit").
using System;
using System.Collections.Generic;
using System.Linq;
using DistantLands.Cozy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class CozyKit
{
    static readonly Dictionary<string, string> ProfileTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Weather"] = "WeatherProfile",
        ["Atmosphere"] = "AtmosphereProfile",
        ["Ambience"] = "AmbienceProfile",
        ["Forecast"] = "ForecastProfile",
        ["Climate"] = "ClimateProfile",
        ["Eclipse"] = "EclipseProfile",
        ["Block"] = "BlockProfile",
        ["Horizon"] = "CozyHorizonProfile",
        ["Style"] = "CozyStyle",
    };

    // Overview: COZY object and modules, time, weather, style toggles, preferences and the renderer feature per URP renderer.
    public static object Status()
    {
        var scene = SceneManager.GetActiveScene();
        var cozy = FindCozy();
        CozyStyle style = CozyPreferences.CurrentStyle;
        return new
        {
            version = PackageVersion("space.distantlands.cozyweather.core"),
            scene = scene.path,
            scene.isDirty,
            playing = Application.isPlaying,
            cozy = cozy == null ? null : DescribeCozy(cozy),
            preferences = new
            {
                CozyPreferences.HandleSceneLighting,
                style = style != null ? style.name : null,
                styles = CozyPreferences.Styles.Where(s => s != null).Select(s => s.name).ToArray(),
                cloudDownsampling = CozyPreferences.CloudDownsampling.ToString(),
                fogDownsampling = CozyPreferences.FogDownsampling.ToString(),
                CozyPreferences.RenderFXBlocking,
                CozyPreferences.FXBlockingRendererIndex,
                CozyPreferences.SkyRotation,
                CozyPreferences.SkyPitch,
            },
            styleToggles = style == null ? null : StyleToggles(style),
            rendererFeatures = RendererData().Select(d => new
            {
                path = AssetDatabase.GetAssetPath(d),
                cozy = d.rendererFeatures.Where(IsCozyFeature).Select(f => new { f.name, f.isActive }).ToArray(),
            }).Where(r => r.cozy.Length > 0).ToArray(),
        };
    }

    // Asset paths of COZY profiles of one kind (Weather, Atmosphere, Ambience, Forecast, Climate, Eclipse, Block, Horizon, Style).
    public static object Profiles(string kind, string filter = "")
    {
        if (!ProfileTypes.TryGetValue(kind ?? "", out string typeName))
            return new { error = $"Unknown kind '{kind}'. Use: {string.Join(", ", ProfileTypes.Keys)}" };
        filter ??= "";
        return AssetDatabase.FindAssets("t:" + typeName)
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
            .OrderBy(p => p)
            .ToArray();
    }

    // Builds "COZY Weather" like Tools/COZY: Weather 4/Setup Scene, without its dialogs (which can delete directional lights).
    // modules: comma-separated class names, e.g. "CozyAtmosphereModule,CozyTimeModule,CozyWeatherModule". Not saved.
    public static object Create(string modules)
    {
        if (FindCozy() != null)
            return new { error = "A CozyWeather already exists in the open scenes." };

        var root = new GameObject("COZY Weather");
        Undo.RegisterCreatedObjectUndo(root, "Create COZY");
        var cozy = root.AddComponent<CozyWeather>();
        AddLight(root, "Sun Light", true, false).transform.localEulerAngles = new Vector3(45f, 0f, 0f);
        AddLight(root, "Moon Light", false, false);
        AddLight(root, "Sun Flare", false, true);
        AddLight(root, "Moon Flare", false, true);
        var wind = new GameObject("Wind Zone");
        wind.transform.SetParent(root.transform, false);
        wind.AddComponent<WindZone>();

        var added = new List<string>();
        var failed = new List<string>();
        foreach (string name in (modules ?? "").Split(',').Select(s => s.Trim()).Where(s => s.Length > 0))
        {
            Type type = FindModuleType(name);
            if (type == null)
            {
                failed.Add(name + " (type not found)");
                continue;
            }
            try
            {
                cozy.AddModule(type);
                added.Add(type.Name);
            }
            catch (Exception e)
            {
                failed.Add($"{name} ({e.Message})");
            }
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        return new { created = root.name, added, failed, cozy = DescribeCozy(cozy) };
    }

    // Writes COZY's time (and date) and pauses or resumes its own clock. hour 0–24; absoluteDay -1 = keep.
    public static object SetTime(float hour, int absoluteDay = -1, bool pause = true)
    {
        var cozy = FindCozy();
        if (cozy == null || cozy.Time is not CozyTimeModule time)
            return new { error = "No CozyWeather with a CozyTimeModule." };
        time.PauseTime = pause;
        time.CurrentTime = Mathf.Repeat(hour, 24f) / 24f;
        if (absoluteDay >= 0)
            time.CurrentDate = absoluteDay;
        Refresh();
        return DescribeCozy(cozy);
    }

    // Sets the weather profile (name or asset path). transitionSeconds 0 = cut.
    public static object SetWeather(string profile, float transitionSeconds = 0f)
    {
        var cozy = FindCozy();
        if (cozy == null || cozy.Weather is not CozyWeatherModule weather)
            return new { error = "No CozyWeather with a CozyWeatherModule." };
        var asset = LoadProfile<WeatherProfile>(profile);
        if (asset == null)
            return new { error = $"WeatherProfile '{profile}' not found." };
        weather.TransitionTime = transitionSeconds;
        weather.SetProfile(asset, true, transitionSeconds > 0f);
        Refresh();
        return DescribeCozy(cozy);
    }

    // Activates or deactivates CozyRendererFeature on every URP renderer whose path contains rendererFilter; saves changed ones.
    public static object Feature(bool active, string rendererFilter = "")
    {
        var changed = new List<string>();
        foreach (var data in RendererData())
        {
            string path = AssetDatabase.GetAssetPath(data);
            if (path.IndexOf(rendererFilter ?? "", StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            bool dirty = false;
            foreach (var feature in data.rendererFeatures.Where(IsCozyFeature))
            {
                if (feature.isActive == active)
                    continue;
                feature.SetActive(active);
                EditorUtility.SetDirty(feature);
                dirty = true;
            }
            if (!dirty)
                continue;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            changed.Add(path);
        }
        return new { active, changed };
    }

    // Writes one style toggle (private field name, e.g. "useSky", "useCloudsVolumetric") on a style (default: current) and saves it.
    public static object Style(string toggle, bool value, string styleName = "")
    {
        CozyStyle style = string.IsNullOrEmpty(styleName)
            ? CozyPreferences.CurrentStyle
            : CozyPreferences.Styles.FirstOrDefault(s => s != null && s.name == styleName);
        if (style == null)
            return new { error = $"Style '{styleName}' not found." };
        var so = new SerializedObject(style);
        var property = so.FindProperty(toggle);
        if (property == null || property.propertyType != SerializedPropertyType.Boolean)
            return new { error = $"'{toggle}' is not a bool field on CozyStyle. Fields: {string.Join(", ", StyleToggles(style).Keys)}" };
        property.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(style);
        FindCozy()?.ResetQuality();
        return new { style = style.name, toggle, value };
    }

    // CozyPreferences.HandleSceneLighting (project-global, saved). false = COZY leaves lights and ambient alone.
    public static object Lighting(bool handleSceneLighting)
    {
        CozyPreferences.HandleSceneLighting = handleSceneLighting;
        EditorUtility.SetDirty(CozyPreferences.Instance);
        AssetDatabase.SaveAssetIfDirty(CozyPreferences.Instance);
        return new { CozyPreferences.HandleSceneLighting };
    }

    static CozyWeather FindCozy() => UnityEngine.Object.FindAnyObjectByType<CozyWeather>(FindObjectsInactive.Include);

    static object DescribeCozy(CozyWeather cozy)
    {
        var modules = cozy.GetComponentsInChildren<MonoBehaviour>(true).OfType<ICozyModule>().Select(m => m.GetType().Name).ToArray();
        var time = cozy.Time as CozyTimeModule;
        var weather = cozy.Weather as CozyWeatherModule;
        var atmosphere = cozy.Atmosphere as CozyAtmosphereModule;
        return new
        {
            cozy.name,
            cozy.enabled,
            activeInHierarchy = cozy.gameObject.activeInHierarchy,
            modules,
            time = time == null ? null : (object)new
            {
                hour = (float)time.CurrentTime * 24f,
                absoluteDay = time.CurrentDate.AbsoluteDay,
                time.PauseTime,
                modifiedTime = time.ModifiedTime,
            },
            weather = weather == null ? null : (object)new
            {
                current = weather.CurrentProfile != null ? weather.CurrentProfile.name : null,
                mode = weather.WeatherChangeMode.ToString(),
                weather.TransitionTime,
            },
            atmosphere = atmosphere == null ? null : (object)new
            {
                profile = atmosphere.AtmosphereProfile != null ? atmosphere.AtmosphereProfile.name : null,
                sunDirection = atmosphere.SunDirection.ToString("F3"),
                sunLight = atmosphere.SunLight != null ? atmosphere.SunLight.name : null,
            },
        };
    }

    static Dictionary<string, bool> StyleToggles(CozyStyle style)
    {
        var result = new Dictionary<string, bool>();
        var iterator = new SerializedObject(style).GetIterator();
        for (bool enter = true; iterator.NextVisible(enter); enter = false)
        {
            if (iterator.propertyType == SerializedPropertyType.Boolean)
                result[iterator.name] = iterator.boolValue;
        }
        return result;
    }

    static GameObject AddLight(GameObject root, string name, bool enabled, bool flare)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.bounceIntensity = 0f;
        light.enabled = enabled;
        if (flare)
        {
            var lensFlare = go.AddComponent<LensFlareComponentSRP>();
            lensFlare.enabled = false;
            lensFlare.lightOverride = light;
            lensFlare.useOcclusion = true;
        }
        return go;
    }

    static Type FindModuleType(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .SelectMany(a =>
        {
            try { return a.GetTypes(); }
            catch { return Array.Empty<Type>(); }
        })
        .FirstOrDefault(t => (t.Name == name || t.FullName == name) && typeof(ICozyModule).IsAssignableFrom(t) && !t.IsAbstract);

    static T LoadProfile<T>(string nameOrPath) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(nameOrPath))
            return null;
        var direct = AssetDatabase.LoadAssetAtPath<T>(nameOrPath);
        if (direct != null)
            return direct;
        return AssetDatabase.FindAssets($"t:{typeof(T).Name} {nameOrPath}")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<T>)
            .FirstOrDefault(a => a != null && a.name == nameOrPath);
    }

    static IEnumerable<UniversalRendererData> RendererData() => AssetDatabase.FindAssets("t:UniversalRendererData")
        .Select(AssetDatabase.GUIDToAssetPath)
        .Select(AssetDatabase.LoadAssetAtPath<UniversalRendererData>)
        .Where(d => d != null);

    static bool IsCozyFeature(ScriptableRendererFeature feature) => feature != null && feature.GetType().Name == "CozyRendererFeature";

    static string PackageVersion(string name)
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForPackageName(name);
        return info != null ? info.version : null;
    }

    static void Refresh()
    {
        if (!Application.isPlaying)
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
