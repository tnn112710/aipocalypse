using System;
using Ami.BroAudio;
using Ami.BroAudio.Data;
using UnityEditor;
using UnityEngine;

// Adds the Fire_AK47 entity (Arven-AV-74-Shot) to the Guns library and points AK47's Fire sound at it. Safe to re-run.
// Run: unity command script run --file AgentScripts/Audio/Ak47FireSound.cs --entry Ak47FireSound.Run
public static class Ak47FireSound
{
    const string LibraryPath = "Assets/_Game/Data/Audio/Guns.asset";
    const string EntityPath = "Assets/_Game/Data/Audio/Guns/Fire_AK47.asset";
    const string ClipPath = "Assets/_StoreAssets/Weapons/ArmoryCore/Audio/Weapons/Rifles/Arven-AV-74-Shot.ogg";
    const string GunPath = "Assets/_Game/Content/Weapons/AK47/AK47.asset";

    public static string Run()
    {
        var library = AssetDatabase.LoadAssetAtPath<AudioAsset>(LibraryPath) ?? throw new Exception("missing " + LibraryPath);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath) ?? throw new Exception("missing " + ClipPath);
        var entity = AssetDatabase.LoadAssetAtPath<AudioEntity>(EntityPath);
        if (entity == null)
        {
            entity = AudioEntity.CreateNewInstance(library, "Fire_AK47", BroAudioType.SFX);
            AssetDatabase.CreateAsset(entity, EntityPath);
        }
        var so = new SerializedObject(entity);
        so.FindProperty("<AudioAsset>k__BackingField").objectReferenceValue = library;
        so.FindProperty("<AudioType>k__BackingField").intValue = (int)BroAudioType.SFX;
        so.FindProperty("<Loop>k__BackingField").boolValue = false;
        so.FindProperty("<MasterVolume>k__BackingField").floatValue = 1f;
        so.FindProperty("<Pitch>k__BackingField").floatValue = 1f;
        so.FindProperty("MulticlipsPlayMode").intValue = (int)MulticlipsPlayMode.Single;
        so.FindProperty("<SpatialSetting>k__BackingField").objectReferenceValue = null;
        var list = so.FindProperty("Clips");
        list.arraySize = 1;
        var element = list.GetArrayElementAtIndex(0);
        element.FindPropertyRelative("AudioClip").objectReferenceValue = clip;
        element.FindPropertyRelative("Volume").floatValue = 1f;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(entity);
        AssetDatabase.SaveAssetIfDirty(entity);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssetIfDirty(library);

        var gun = AssetDatabase.LoadMainAssetAtPath(GunPath) ?? throw new Exception("missing " + GunPath);
        var gunSo = new SerializedObject(gun);
        var prop = gunSo.FindProperty("_sounds.Fire._entity") ?? throw new Exception("no _sounds.Fire._entity");
        prop.objectReferenceValue = entity;
        gunSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gun);
        AssetDatabase.SaveAssetIfDirty(gun);
        return "Fire_AK47 -> " + AssetDatabase.GetAssetPath(entity);
    }
}
