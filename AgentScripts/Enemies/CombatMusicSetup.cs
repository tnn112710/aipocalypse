using System;
using Ami.BroAudio;
using Ami.BroAudio.Data;
using MB13.Aipocalypse.Core.EnemySystem;
using UnityEditor;
using UnityEngine;

// The combat music (user, 2026-12-11): a Music/CombatMusic entity looping PlaceHolder Inc's "Epic Combat Music Loop" (RPG &
// Fantasy Sounds Bundle, Bonus Music), set on EnemySystemSettings.CombatMusic for CombatMusic to fade in and out. Safe to re-run.
// unity command script run --file AgentScripts/Enemies/CombatMusicSetup.cs --entry CombatMusicSetup.All
public static class CombatMusicSetup
{
    const string Clip = "Assets/_StoreAssets/Audio/PlaceHolder Inc/RPG & Fantasy Sounds Bundle/Bonus Music/Epic Combat Music Loop.wav";
    const string Library = "Assets/_Game/Data/Audio/Music.asset";
    const string EntityPath = "Assets/_Game/Data/Audio/Music/CombatMusic.asset";

    public static string All()
    {
        var library = AssetDatabase.LoadAssetAtPath<AudioAsset>(Library) ?? throw new Exception("no Music library");
        var entity = AssetDatabase.LoadAssetAtPath<AudioEntity>(EntityPath);
        if (entity == null)
        {
            entity = AudioEntity.CreateNewInstance(library, "CombatMusic", BroAudioType.Music);
            AssetDatabase.CreateAsset(entity, EntityPath);
        }
        var so = new SerializedObject(entity);
        so.FindProperty("<AudioType>k__BackingField").intValue = (int)BroAudioType.Music;
        so.FindProperty("<Loop>k__BackingField").boolValue = true;
        so.FindProperty("<MasterVolume>k__BackingField").floatValue = 0.55f;
        so.FindProperty("<Pitch>k__BackingField").floatValue = 1f;
        SerializedProperty clips = so.FindProperty("Clips");
        clips.arraySize = 1;
        clips.GetArrayElementAtIndex(0).FindPropertyRelative("AudioClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Clip) ?? throw new Exception("missing " + Clip);
        clips.GetArrayElementAtIndex(0).FindPropertyRelative("Volume").floatValue = 1f;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(entity);

        var settings = AssetDatabase.LoadAssetAtPath<EnemySystemSettings>("Assets/_Game/Data/Enemies/EnemySystemSettings.asset");
        var s = new SerializedObject(settings);
        s.FindProperty("CombatMusic").FindPropertyRelative("_entity").objectReferenceValue = entity;
        s.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(settings);
        return $"{EntityPath} looping {System.IO.Path.GetFileName(Clip)}, set on EnemySystemSettings";
    }
}
