using System;
using System.Linq;
using Ami.BroAudio;
using Ami.BroAudio.Data;
using MB13.Aipocalypse.Core.Feedback;
using MB13.Aipocalypse.Core.PlayerSystem;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEngine;

// Hit and kill feedback on the player's side (user, 2026-12-09), safe to re-run:
//   Headshot — Combat/Headshot entity (RPG & Fantasy Sounds Bundle "Blood & Gore" crunches), on HUD.prefab's
//              HitFeedbackHud._headshotSound: played over the hit or kill sound on every critical hit.
//   KillStop — a tiny MMF_HitStop on Player.prefab's LandedHitFeedback._kill player (every kill that isn't a headshot kill,
//              which keeps its bigger stop).
// Run: unity command script run --file AgentScripts/Enemies/KillFeelSetup.cs --entry KillFeelSetup.All
public static class KillFeelSetup
{
    const string Audio = "Assets/_Game/Data/Audio/";
    const string Gore = "Assets/_StoreAssets/Audio/PlaceHolder Inc/RPG & Fantasy Sounds Bundle/Weapons and Combat/";
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";
    const string PlayerPath = "Assets/_Game/_Core/PlayerSystem/Prefabs/Player.prefab";
    // Medium-small tier (tools-unity-feel §6): felt, never read as lag; real seconds.
    const float KillStop = 0.04f, KillStopScale = 0.1f;

    public static string All() => Headshot() + "\n" + KillStopOnKills();

    public static string Headshot()
    {
        var library = AssetDatabase.LoadAssetAtPath<AudioAsset>(Audio + "Combat.asset") ?? throw new Exception("no Combat library");
        string path = Audio + "Combat/Headshot.asset";
        var entity = AssetDatabase.LoadAssetAtPath<AudioEntity>(path);
        if (entity == null)
        {
            entity = AudioEntity.CreateNewInstance(library, "Headshot", BroAudioType.SFX);
            AssetDatabase.CreateAsset(entity, path);
        }
        // The three short ones (most of their sound in the first 0.15-0.23 s): a crunch, not a splash.
        string[] clips = { "Blood & Gore 2-1.wav", "Blood & Gore 2-3.wav", "Blood & Gore 2-4.wav" };
        var so = new SerializedObject(entity);
        so.FindProperty("<AudioType>k__BackingField").intValue = (int)BroAudioType.SFX;
        so.FindProperty("<Loop>k__BackingField").boolValue = false;
        so.FindProperty("<MasterVolume>k__BackingField").floatValue = 0.8f;
        so.FindProperty("<Pitch>k__BackingField").floatValue = 1f;
        so.FindProperty("MulticlipsPlayMode").intValue = (int)MulticlipsPlayMode.Shuffle;
        so.FindProperty("<PitchRandomRange>k__BackingField").floatValue = 0.06f;
        so.FindProperty("<RandomFlags>k__BackingField").intValue = 1;
        SerializedProperty list = so.FindProperty("Clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("AudioClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Gore + clips[i]) ?? throw new Exception("missing " + clips[i]);
            element.FindPropertyRelative("Volume").floatValue = 1f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(entity);

        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            var view = hud.GetComponentInChildren<MB13.Aipocalypse.Core.UI.HitFeedbackHud>(true) ?? throw new Exception("no HitFeedbackHud");
            var field = new SerializedObject(view);
            field.FindProperty("_headshotSound._entity").objectReferenceValue = entity;
            field.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
        return $"{path}: {clips.Length} clips, on the HUD's HitFeedbackHud";
    }

    public static string KillStopOnKills()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
        try
        {
            var landed = root.GetComponentInChildren<LandedHitFeedback>(true) ?? throw new Exception("no LandedHitFeedback");
            var player = new SerializedObject(landed).FindProperty("_kill").objectReferenceValue as MMF_Player ?? throw new Exception("no kill player");
            var stop = player.FeedbacksList.OfType<MMF_HitStop>().FirstOrDefault();
            if (stop == null)
            {
                stop = new MMF_HitStop { Label = "Hit Stop" };
                player.FeedbacksList.Add(stop);
            }
            stop.Duration = KillStop;
            stop.TimeScale = KillStopScale;
            EditorUtility.SetDirty(player);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            return $"kill player: {player.FeedbacksList.Count} feedbacks, hit stop {KillStop} s at {KillStopScale}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
