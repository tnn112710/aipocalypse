using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ami.BroAudio;
using Ami.BroAudio.Data;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;

// The enemies' search calls (user, 2026-12-11: item 63): a questioning call when a search starts (EnemySoundSet.Suspicious) and
// the call to the others on finding a body (Alarm). One entity per family in the Enemies library, on the enemies' 3D range,
// each role capped across all enemies (Kobold_<Role>_Group, as BuildKobolds.VoiceGroup makes them). Clips picked by name and
// length (short mutters for the question, short angry calls for the alarm), not by ear.
// Run: unity command script run --file AgentScripts/Enemies/EnemyCallsSetup.cs --entry EnemyCallsSetup.Run
public static class EnemyCallsSetup
{
    const string Audio = "Assets/_Game/Data/Audio/";
    const string Enemies = "Assets/_Game/Content/Enemies/";
    const string Olivier = "Assets/_StoreAssets/Audio/Olivier Girardot/Monster_SFX_Pack_2020_2/";

    static readonly (string Name, float Volume, float Pitch, string Role, int Cap, string[] Clips)[] Calls =
    {
        ("Kobold_Suspicious", 0.8f, 1f, "Suspicious", 2, Files(Olivier + "Goblins/", "Goblin Speech 20", "Goblin Speech 21", "Goblin Speech 39", "Goblin Speech 40", "Goblin Speech 42")),
        ("Kobold_Alarm", 0.95f, 1f, "Alarm", 2, Files(Olivier + "Goblins/", "Goblin Speech 14-Angry", "Goblin Speech 16-Angry", "Goblin Speech 19-Angry")),
        ("MushroomMinion_Suspicious", 0.75f, 1f, "Suspicious", 2, Files(Olivier + "Cute Creature/", "Cute Creature_2", "Cute Creature_3", "Cute Creature_4", "Cute Creature_5", "Cute Creature_6")),
        ("MushroomMinion_Alarm", 0.9f, 1f, "Alarm", 2, Files(Olivier + "Cute Creature/", "Cute Creature_7", "Cute Creature_8")),
        ("MushroomGuardian_Suspicious", 0.85f, 0.9f, "Suspicious", 2, Files(Olivier + "Large Beast/", "Large beast_1 - Snort", "Large beast_2 - Snort", "Large beast_11 - Snort")),
        ("MushroomGuardian_Alarm", 1f, 0.95f, "Alarm", 2, Files(Olivier + "Giant/", "Giant growl 1", "Giant growl 2")),
    };

    // Each kind's sound set and the family it speaks for.
    static readonly (string Kind, string Family)[] Kinds =
    {
        ("KoboldKnight", "Kobold"), ("KoboldWarrior", "Kobold"), ("KoboldThief", "Kobold"),
        ("MushroomMinionFighter", "MushroomMinion"), ("MushroomMinionArcher", "MushroomMinion"), ("MushroomGuardianFighter", "MushroomGuardian"),
    };

    static string[] Files(string folder, params string[] names) => names.Select(n => folder + n + ".wav").ToArray();

    public static string Run()
    {
        var library = AssetDatabase.LoadAssetAtPath<AudioAsset>(Audio + "Enemies.asset") ?? throw new Exception("no Enemies library");
        var spatial = AssetDatabase.LoadAssetAtPath<SpatialSetting>(Audio + "Enemies/Enemy_Spatial.asset") ?? throw new Exception("no Enemy_Spatial");
        var built = new Dictionary<string, AudioEntity>();
        foreach (var call in Calls)
            built[call.Name] = Entity(library, spatial, call.Name, call.Volume, call.Pitch, Group(call.Role, call.Cap), call.Clips);

        var report = new List<string>();
        foreach ((string kind, string family) in Kinds)
        {
            string path = $"{Enemies}{kind}/{kind}_Sounds.asset";
            var sounds = AssetDatabase.LoadAssetAtPath<EnemySoundSet>(path) ?? throw new Exception("no " + path);
            var so = new SerializedObject(sounds);
            so.FindProperty("Suspicious").FindPropertyRelative("_entity").objectReferenceValue = built[family + "_Suspicious"];
            so.FindProperty("Alarm").FindPropertyRelative("_entity").objectReferenceValue = built[family + "_Alarm"];
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(sounds);
            report.Add($"{kind}: {family}");
        }
        return "calls: " + string.Join(", ", built.Keys) + " | " + string.Join(", ", report);
    }

    static AudioEntity Entity(AudioAsset library, SpatialSetting spatial, string name, float volume, float pitch, PlaybackGroup group, string[] clips)
    {
        foreach (string clip in clips)
            if (!File.Exists(clip))
                throw new Exception("missing " + clip);
        string path = $"{Audio}Enemies/{name}.asset";
        var entity = AssetDatabase.LoadAssetAtPath<AudioEntity>(path);
        if (entity == null)
        {
            entity = AudioEntity.CreateNewInstance(library, name, BroAudioType.SFX);
            AssetDatabase.CreateAsset(entity, path);
        }
        var so = new SerializedObject(entity);
        so.FindProperty("<AudioType>k__BackingField").intValue = (int)BroAudioType.SFX;
        so.FindProperty("<Loop>k__BackingField").boolValue = false;
        so.FindProperty("<MasterVolume>k__BackingField").floatValue = volume;
        so.FindProperty("<Pitch>k__BackingField").floatValue = pitch;
        so.FindProperty("MulticlipsPlayMode").intValue = (int)(clips.Length > 1 ? MulticlipsPlayMode.Shuffle : MulticlipsPlayMode.Single);
        so.FindProperty("<PitchRandomRange>k__BackingField").floatValue = 0.08f;
        so.FindProperty("<RandomFlags>k__BackingField").intValue = 1;
        SerializedProperty list = so.FindProperty("Clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("AudioClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(clips[i]) ?? throw new Exception("not imported " + clips[i]);
            element.FindPropertyRelative("Volume").floatValue = 1f;
        }
        so.FindProperty("<SpatialSetting>k__BackingField").objectReferenceValue = spatial;
        so.FindProperty("_group").objectReferenceValue = group;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(entity);
        return entity;
    }

    static PlaybackGroup Group(string role, int maxPlaying)
    {
        string path = $"{Audio}Enemies/Kobold_{role}_Group.asset";
        var group = AssetDatabase.LoadAssetAtPath<DefaultPlaybackGroup>(path);
        if (group == null)
        {
            group = ScriptableObject.CreateInstance<DefaultPlaybackGroup>();
            AssetDatabase.CreateAsset(group, path);
        }
        var so = new SerializedObject(group);
        so.FindProperty("_maxPlayableCount.Value").intValue = maxPlaying;
        so.FindProperty("_maxPlayableCount._isOverride").boolValue = true;
        so.FindProperty("_logCombFilteringWarning").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(group);
        return group;
    }
}
