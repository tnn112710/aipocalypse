using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow
    {
        private void DuplicateClipElement<T, TSetup>(AnimationDesignerSave save, List<TSetup> setups, TSetup setup, List<T> elements, T source, ref int selection, Action<T, int> setIndex, string undoName) where T : class, INameAndIndex where TSetup : class, IADSettings
        {
            if (!save || save != S) return;

            int activeIndex = AnimationDesignerSave.FindSetupIndexForClip(setups, TargetClip, SelectedSetupHash);
            if (activeIndex < 0 || !ReferenceEquals(setups[activeIndex], setup)) return;

            int index = elements.IndexOf(source);
            if (index < 0) return;

            save.RefreshCurveTimeOffsets();
            T copy = save.CloneSettingsWithCurveOffsets(source);

            if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, undoName);
            selection = index + 1;
            elements.Insert(selection, copy);

            for (int i = selection; i < elements.Count; i++) setIndex(elements[i], i);

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        private class ClipTabClipboard
        {
            public string Main;
            public string Elasticity;
            public string IK;
            public string Modifiers;
            public string Morphs;
            public string Modules;
        }

        [Serializable]
        private class ClipSettingsIdentity
        {
            public AnimationClip settingsForClip;
            public string setId;
            public int setIdHash;
        }

        [NonSerialized] private ClipTabClipboard copiedElasticityTab;
        [NonSerialized] private ClipTabClipboard copiedEffectTabs;
        [NonSerialized] private ClipTabClipboard copiedAllClipSettings;

        /// <summary> Capture independent serialized settings for the active clip variant </summary>
        private ClipTabClipboard CaptureClipTabSettings(bool elasticityOnly)
        {
            ClipTabClipboard copy = new ClipTabClipboard();
            copy.Main = JsonUtility.ToJson(S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash));
            copy.Elasticity = JsonUtility.ToJson(S.GetSetupForClip(S.ElasticnessSetupsForClips, TargetClip, SelectedSetupHash));

            if (elasticityOnly) return copy;

            copy.IK = JsonUtility.ToJson(S.GetSetupForClip(S.IKSetupsForClips, TargetClip, SelectedSetupHash));
            copy.Modifiers = JsonUtility.ToJson(S.GetSetupForClip(S.ModificatorsSetupsForClips, TargetClip, SelectedSetupHash));
            copy.Morphs = JsonUtility.ToJson(S.GetSetupForClip(S.MorphingSetupsForClips, TargetClip, SelectedSetupHash));
            copy.Modules = JsonUtility.ToJson(S.GetSetupForClip(S.CustomModuleSetupsForClips, TargetClip, SelectedSetupHash));

            return copy;
        }

        /// <summary> Replace a settings record while preserving its clip and variant identity </summary>
        private T ReplaceClipTabSettings<T>(List<T> records, string json, AnimationClip clip, int hash) where T : class, IADSettings, new()
        {
            T target = S.GetSetupForClip(records, clip, hash);
            ClipSettingsIdentity identity = new ClipSettingsIdentity { settingsForClip = target.SettingsForClip, setId = target.SetID, setIdHash = target.SetIDHash };
            
            T replacement = new T();
            replacement.OnConstructed(clip, hash);

            if (!string.IsNullOrEmpty(json)) JsonUtility.FromJsonOverwrite(json, replacement);

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(identity), replacement);
            records[records.IndexOf(target)] = replacement;

            if (target is ADClipSettings_CustomModules modules)
            {
                var clips = new HashSet<AnimationClip>();

                modules.ReleaseModules(clips);
                S.RemoveUnusedModuleClips(clips);
            }

            return replacement;
        }

        /// <summary> Paste tab settings into the captured destination clip, or reset its elasticity </summary>
        private void ApplyClipTabSettings(AnimationDesignerSave save, AnimationClip clip, int hash, ClipTabClipboard copy, bool elasticityOnly, bool includeSetup, bool resetElasticity = false)
        {
            if (!save) return;
            if (S != save) return;
            if (!clip) return;
            if (TargetClip != clip) return;
            if (SelectedSetupHash != hash) return;
            if (!resetElasticity && copy == null) return;

            if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, resetElasticity ? "Reset All Elasticity Settings" : "Paste Clip Settings");

            ADClipSettings_Main sourceMain = new ADClipSettings_Main();

            if (!resetElasticity) JsonUtility.FromJsonOverwrite(copy.Main, sourceMain);

            ADClipSettings_Main main = save.GetSetupForClip(save.MainSetupsForClips, clip, hash);

            if (includeSetup) main = ReplaceClipTabSettings(save.MainSetupsForClips, copy.Main, clip, hash);

            ADClipSettings_Elasticness elasticity = ReplaceClipTabSettings(save.ElasticnessSetupsForClips, resetElasticity ? null : copy.Elasticity, clip, hash);
            elasticity.RefreshSetsWith(save);

            for (int i = 0; i < save.Limbs.Count; i++)
            {
                ADArmatureLimb limb = save.Limbs[i];
                elasticity.GetElasticnessSettingsForLimb(limb, save).EnsureBoneBlendOverrides(limb.Bones, true);
            }

            main.TurnOnElasticness = sourceMain.TurnOnElasticness;
            main.ElasticnessEvaluation = CopyCurve(sourceMain.ElasticnessEvaluation);

            if (!elasticityOnly)
            {
                ADClipSettings_IK ik = ReplaceClipTabSettings(save.IKSetupsForClips, copy.IK, clip, hash);

                for (int i = 0; i < ik.LimbIKSetups.Count; i++) ik.LimbIKSetups[i].FootDataAnalyze = null;

                ReplaceClipTabSettings(save.ModificatorsSetupsForClips, copy.Modifiers, clip, hash);
                ReplaceClipTabSettings(save.MorphingSetupsForClips, copy.Morphs, clip, hash);
                ReplaceClipTabSettings(save.CustomModuleSetupsForClips, copy.Modules, clip, hash);

                main.ElasticnesSettings = sourceMain.ElasticnesSettings;
                main.PelvisElasticityEvaluate = CopyCurve(sourceMain.PelvisElasticityEvaluate);
                main.TurnOnIK = sourceMain.TurnOnIK;
                main.TurnOnMorphs = sourceMain.TurnOnMorphs;
                main.TurnOnModules = sourceMain.TurnOnModules;
                main.ModsEvaluation = CopyCurve(sourceMain.ModsEvaluation);
            }

            save._SetDirty();
            CheckComponentsInitialization(true);
            RefreshClipLengthModValues();
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        [NonSerialized] private Dictionary<ECategory, ClipTabClipboard> copiedEffectTabSettings = new Dictionary<ECategory, ClipTabClipboard>();

        /// <summary> Capture only the selected effect tab and its global controls </summary>
        private ClipTabClipboard CaptureEffectTabSettings(ECategory category)
        {
            ClipTabClipboard copy = new ClipTabClipboard();
            copy.Main = JsonUtility.ToJson(S.GetSetupForClip(S.MainSetupsForClips, TargetClip, SelectedSetupHash));

            switch (category)
            {
                case ECategory.Modifiers: copy.Modifiers = JsonUtility.ToJson(S.GetSetupForClip(S.ModificatorsSetupsForClips, TargetClip, SelectedSetupHash)); break;
                case ECategory.Morphing: copy.Morphs = JsonUtility.ToJson(S.GetSetupForClip(S.MorphingSetupsForClips, TargetClip, SelectedSetupHash)); break;
                case ECategory.Custom: copy.Modules = JsonUtility.ToJson(S.GetSetupForClip(S.CustomModuleSetupsForClips, TargetClip, SelectedSetupHash)); break;
                case ECategory.IK: copy.IK = JsonUtility.ToJson(S.GetSetupForClip(S.IKSetupsForClips, TargetClip, SelectedSetupHash)); break;
            }

            return copy;
        }

        /// <summary> Paste or reset one effect tab without changing the remaining tabs </summary>
        private void ApplyEffectTabSettings(AnimationDesignerSave save, AnimationClip clip, int hash, ECategory category, ClipTabClipboard copy, bool reset)
        {
            if (!save) return;
            if (S != save) return;
            if (!clip) return;
            if (TargetClip != clip) return;
            if (SelectedSetupHash != hash) return;
            if (!reset && copy == null) return;

            ADClipSettings_Main sourceMain = new ADClipSettings_Main();
            sourceMain.OnConstructed(clip, hash);

            if (!reset) JsonUtility.FromJsonOverwrite(copy.Main, sourceMain);

            if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, reset ? "Reset All Tab Settings" : "Paste All Tab Settings");

            ADClipSettings_Main main = save.GetSetupForClip(save.MainSetupsForClips, clip, hash);

            switch (category)
            {
                case ECategory.Modifiers:
                    ReplaceClipTabSettings(save.ModificatorsSetupsForClips, reset ? null : copy.Modifiers, clip, hash);
                    main.ModsEvaluation = CopyCurve(sourceMain.ModsEvaluation);
                    _sel_mod_index = -1;
                    break;

                case ECategory.Morphing:
                    ReplaceClipTabSettings(save.MorphingSetupsForClips, reset ? null : copy.Morphs, clip, hash);
                    main.TurnOnMorphs = sourceMain.TurnOnMorphs;
                    _sel_morph_index = -1;
                    break;

                case ECategory.Custom:
                    ReplaceClipTabSettings(save.CustomModuleSetupsForClips, reset ? null : copy.Modules, clip, hash);
                    main.TurnOnModules = sourceMain.TurnOnModules;
                    _sel_cmodule_index = -1;
                    break;

                case ECategory.IK:
                    ADClipSettings_IK ik = ReplaceClipTabSettings(save.IKSetupsForClips, reset ? null : copy.IK, clip, hash);

                    for (int i = 0; i < ik.LimbIKSetups.Count; i++) ik.LimbIKSetups[i].FootDataAnalyze = null;

                    main.TurnOnIK = sourceMain.TurnOnIK;
                    main.ElasticnesSettings = sourceMain.ElasticnesSettings;
                    main.PelvisElasticityEvaluate = CopyCurve(sourceMain.PelvisElasticityEvaluate);
                    break;
            }

            save._SetDirty();
            CheckComponentsInitialization(true);
            SampleCurrentAnimation();
            Repaint();
            SceneView.RepaintAll();
        }

        /// <summary> Show whole-tab clipboard actions for modifiers, morphs, modules or IK </summary>
        private void ShowEffectTabSettingsMenu(ECategory category)
        {
            AnimationDesignerSave save = S;
            AnimationClip clip = TargetClip;
            int hash = SelectedSetupHash;

            if (!save) return;
            if (!clip) return;

            string label = category == ECategory.Modifiers ? "modifiers" : category == ECategory.Morphing ? "morphs" : category == ECategory.Custom ? "modules" : "IK";
            GenericMenu menu = new GenericMenu();

            menu.AddItem(new GUIContent("Copy all " + label + " settings"), false, () =>
            {
                if (S != save) return;
                if (TargetClip != clip) return;
                if (SelectedSetupHash != hash) return;

                copiedEffectTabSettings[category] = CaptureEffectTabSettings(category);
            });

            ClipTabClipboard copy;

            if (!copiedEffectTabSettings.TryGetValue(category, out copy))
            {
                menu.AddDisabledItem(new GUIContent("Paste all " + label + " settings"));
            }
            else
            {
                menu.AddItem(new GUIContent("Paste all " + label + " settings"), false, () =>
                {
                    ApplyEffectTabSettings(save, clip, hash, category, copy, false);
                });
            }

            menu.AddSeparator("");

            menu.AddItem(new GUIContent("Reset all " + label + " settings to default"), false, () =>
            {
                ApplyEffectTabSettings(save, clip, hash, category, null, true);
            });

            if (category == ECategory.IK)
            {
                menu.AddSeparator("");
                AddEnableFootIKsItem(menu, save, clip, hash);
            }

            menu.ShowAsContext();
        }

        private void AddEnableFootIKsItem(GenericMenu menu, AnimationDesignerSave save, AnimationClip clip, int hash)
        {
            GUIContent label = new GUIContent("Enable Foot IKs");
            ADClipSettings_Main main = _anim_MainSet;
            ADClipSettings_IK ik = _anim_ikSet;

            if (main == null || ik == null || !ik.CanEnableFootIKs(save, main))
            {
                menu.AddDisabledItem(label);
                return;
            }

            menu.AddItem(label, false, () =>
            {
                if (!save || S != save) return;
                if (TargetClip != clip || SelectedSetupHash != hash) return;
                if (main != save.GetSetupForClip(save.MainSetupsForClips, clip, hash)) return;
                if (ik != save.GetSetupForClip(save.IKSetupsForClips, clip, hash)) return;

                if (EnableUndo) Undo.RegisterCompleteObjectUndo(save, "Enable Foot IKs");

                main.TurnOnIK = true;
                ik.EnableFootIKs(save);

                save._SetDirty();
                if (CheckComponentsInitialization(false)) SampleCurrentAnimation();

                Repaint();
                SceneView.RepaintAll();
            });
        }

        /// <summary> Show whole-tab clipboard actions on the Elasticity and Setup navigation buttons </summary>
        private void ShowClipTabSettingsMenu(ECategory category)
        {
            AnimationDesignerSave save = S;
            AnimationClip clip = TargetClip;
            int hash = SelectedSetupHash;

            if (!save) return;
            if (!clip) return;

            GenericMenu menu = new GenericMenu();

            if (category == ECategory.Elasticity)
            {
                menu.AddItem(new GUIContent("Copy all elasticity settings"), false, () =>
                {
                    if (S != save) return;
                    if (TargetClip != clip) return;
                    if (SelectedSetupHash != hash) return;

                    copiedElasticityTab = CaptureClipTabSettings(true);
                });

                if (copiedElasticityTab == null) menu.AddDisabledItem(new GUIContent("Paste all elasticity settings"));
                else
                {
                    menu.AddItem(new GUIContent("Paste all elasticity settings"), false, () =>
                    {
                        ApplyClipTabSettings(save, clip, hash, copiedElasticityTab, true, false);
                    });
                }

                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Reset all elasticity settings to default"), false, () =>
                {
                    ApplyClipTabSettings(save, clip, hash, null, true, false, true);
                });
            }
            else if (category == ECategory.Setup)
            {
                menu.AddItem(new GUIContent("Copy all effect settings"), false, () =>
                {
                    if (S != save) return;
                    if (TargetClip != clip) return;
                    if (SelectedSetupHash != hash) return;

                    copiedEffectTabs = CaptureClipTabSettings(false);
                });

                if (copiedEffectTabs == null) menu.AddDisabledItem(new GUIContent("Paste all effect settings"));
                else
                {
                    menu.AddItem(new GUIContent("Paste all effect settings"), false, () =>
                    {
                        ApplyClipTabSettings(save, clip, hash, copiedEffectTabs, false, false);
                    });
                }

                menu.AddSeparator("");
                menu.AddItem(new GUIContent("Copy all settings"), false, () =>
                {
                    if (S != save) return;
                    if (TargetClip != clip) return;
                    if (SelectedSetupHash != hash) return;

                    copiedAllClipSettings = CaptureClipTabSettings(false);
                });

                if (copiedAllClipSettings == null) menu.AddDisabledItem(new GUIContent("Paste all settings"));
                else
                {
                    menu.AddItem(new GUIContent("Paste all settings"), false, () =>
                    {
                        ApplyClipTabSettings(save, clip, hash, copiedAllClipSettings, false, true);
                    });
                }
            }

            menu.ShowAsContext();
        }
    }

}
