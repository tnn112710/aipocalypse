using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FimpossibleC.AnimationDesigner
{
    /// <summary> Exercises paired editing against temporary copies without changing the user's scene or saves </summary>
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADSecondarySessionValidation
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static AnimationDesignerSecondaryWindow VisualWindow;
        static AnimationDesignerSave VisualSave;
        static GameObject VisualActor;
        static Scene VisualScene;

        public static void OpenVisualPreview()
        {
            CloseVisualPreview();

            var primary = AnimationDesignerWindow.Get;

            if (!primary || !primary.S || !primary.AnimatorTransform) return;

            VisualScene = EditorSceneManager.NewPreviewScene();
            VisualActor = Object.Instantiate(primary.AnimatorTransform.gameObject);
            VisualActor.name = "Secondary Preview Character";
            
            SceneManager.MoveGameObjectToScene(VisualActor, VisualScene);
            VisualSave = Object.Instantiate(primary.S);
            VisualSave.name = "Secondary Preview Save";
            VisualSave.DampSessionSkeletonReferences();
            VisualSave.CustomModuleSetupsForClips.Clear();
            VisualSave.SecondaryAnimationBindings.Clear();

            VisualWindow = primary.OpenSecondaryWindow(VisualSave, VisualActor.transform, (AnimationClip)Get(primary, "TargetClip"));
            VisualWindow.position = new Rect(40f, 80f, 420f, 620f);
            VisualWindow.Category = AnimationDesignerWindow.ECategory.Setup;
            AssemblyReloadEvents.beforeAssemblyReload += CloseVisualPreview;
        }

        public static void CloseVisualPreview()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= CloseVisualPreview;

            if (VisualWindow) VisualWindow.Close();
            if (VisualSave) Object.DestroyImmediate(VisualSave);
            if (VisualActor) Object.DestroyImmediate(VisualActor);
            if (VisualScene.IsValid()) EditorSceneManager.ClosePreviewScene(VisualScene);

            VisualWindow = null;
            VisualSave = null;
            VisualActor = null;
            VisualScene = default;
        }

        [MenuItem("Window/FImpossible Creations/Animation Designer/Validate Secondary Sessions")]
        public static void Run()
        {
            AnimationDesignerWindow original = AnimationDesignerWindow.Get;
            var owned = new List<Object>();
            Scene scene = default;
            string report = "";
            string validationAssetPath = null;
            bool createdValidationFolder = false;

            try
            {
                Require(original && original.S && original.AnimatorTransform, "Open a prepared primary Animation Designer first");
                AnimationClip clip = (AnimationClip)Get(original, "TargetClip");
                Require(clip, "Choose an animation clip first");

                scene = EditorSceneManager.NewPreviewScene();
                
                var main = ScriptableObject.CreateInstance<AnimationDesignerWindow>();
                owned.Add(main);
                
                var primarySave = Object.Instantiate(original.S);
                owned.Add(primarySave);
               
                GameObject actor = Object.Instantiate(original.AnimatorTransform.gameObject);
                owned.Add(actor);
                SceneManager.MoveGameObjectToScene(actor, scene);
                primarySave.DampSessionSkeletonReferences();
                primarySave.CustomModuleSetupsForClips.Clear();
                Set(main, "ProjectFileSave", primarySave);
                Set(main, "DisplaySave", primarySave);
                Set(main, "latestAnimator", actor.transform);
                Set(main, "TargetClip", clip);
                Call(main, "InitializeSecondarySession");

                var secondarySave = Object.Instantiate(original.S);
                owned.Add(secondarySave);
                secondarySave.DampSessionSkeletonReferences();
                secondarySave.CustomModuleSetupsForClips.Clear();
                secondarySave.SecondaryAnimationBindings.Clear();
                
                GameObject otherActor = Object.Instantiate(original.AnimatorTransform.gameObject);
                owned.Add(otherActor);
                
                SceneManager.MoveGameObjectToScene(otherActor, scene);
                Set(main, "latestSecondaryAnimator", otherActor.transform);
                Set(main, "latestSecondaryAnimatorClip", clip);

                var secondary = ScriptableObject.CreateInstance<AnimationDesignerSecondaryWindow>();
                owned.Add(secondary);
                secondary.ConnectSecondary(main, secondarySave, otherActor.transform, clip);
                ((List<AnimationDesignerSecondaryWindow>)Get(main, "SecondaryWindows")).Add(secondary);

                Require(AnimationDesignerWindow.Get == main, "Secondary must not replace the primary singleton");
                Require((Transform)Get(main, "latestSecondaryAnimator") == otherActor.transform, "Legacy secondary animator reference must be preserved");
                Require((AnimationClip)Get(main, "latestSecondaryAnimatorClip") == clip, "Legacy secondary clip reference must be preserved");
                Require(secondarySave.EditorOwner == secondary && primarySave.EditorOwner == main, "Each save must have its own owner");
                Require(!ReferenceEquals(main.Anim_MainSet, secondary.Anim_MainSet), "Clip settings must be independent");
                Require(!ReferenceEquals(main.Anim_MainSet.HipsElasticness, secondary.Anim_MainSet.HipsElasticness), "Hips simulation must be independent");

                main.RefreshClipLengthModValues();
                main.SetAnimationProgressManually(0.35f);
                Call(main, "SimulateKeyframePreview", 0f);
                Call(main, "UpdateLinkedSessions");
                Require(Mathf.Abs((float)Get(main, "animationElapsed") - (float)Get(secondary, "animationElapsed")) < 0.001f, "Main slider must synchronize secondary time");

                secondary.SetAnimationProgressManually(0.65f);
                Call(main, "SimulateKeyframePreview", 0f);
                Call(main, "UpdateLinkedSessions");
                Require(Mathf.Abs((float)Get(main, "animationElapsed") - clip.length * 0.65f) < 0.05f, "Secondary slider must update the primary playhead");
                Require(Mathf.Abs((float)Get(main, "animationElapsed") - (float)Get(secondary, "animationElapsed")) < 0.001f, "Both sliders must share the same clock");

                var moduleAsset = ScriptableObject.CreateInstance<ADSecondaryValidationModule>();
                owned.Add(moduleAsset);
                
                var first = new ADClipSettings_CustomModules.CustomModuleSet { ModuleReference = moduleAsset };
                var second = new ADClipSettings_CustomModules.CustomModuleSet { ModuleReference = moduleAsset };
                first.CheckInitialization(primarySave);
                second.CheckInitialization(secondarySave);
                
                var firstModules = primarySave.GetSetupForClip(primarySave.CustomModuleSetupsForClips, clip, main.SelectedSetupHash);
                var secondModules = secondarySave.GetSetupForClip(secondarySave.CustomModuleSetupsForClips, clip, secondary.SelectedSetupHash);
                firstModules.CustomModules.Add(first);
                secondModules.CustomModules.Add(second);

                try
                {
                    var firstProcessor = (ADSecondaryValidationModule)first.Processor;
                    var secondProcessor = (ADSecondaryValidationModule)second.Processor;
                    firstProcessor.Counter = 7;
                    Require(firstProcessor != secondProcessor && firstProcessor != moduleAsset, "Module processors must be distinct from each other and the asset");
                    Require(secondProcessor.Counter == 0 && moduleAsset.Counter == 0, "Module private state must not leak between participants");
                    Require(firstProcessor.OwnerWindow == main && secondProcessor.OwnerWindow == secondary, "Modules must use their own editor context");

                    main.Anim_MainSet.TurnOnModules = true;
                    secondary.Anim_MainSet.TurnOnModules = true;
                    Vector3 primaryPelvis = primarySave.ReferencePelvis.position;
                    Call(secondary, "SimulateKeyframePreview", 1f / 60f);
                    Require(firstProcessor.Counter == 7 && secondProcessor.Counter > 0, "Evaluating secondary must only execute its module processor");
                    Require(Vector3.Distance(primarySave.ReferencePelvis.position, primaryPelvis) < 0.00001f, "Secondary evaluation must not modify the primary rig");

                    secondary.Anim_MainSet.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.Playable;
                    main.Anim_MainSet.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.Playable;
                    Call(main, "SimulateKeyframePreview", 0f);
                    Call(secondary, "SimulateKeyframePreview", 0f);
                    Require(!ReferenceEquals(Get(main, "playablePreview"), Get(secondary, "playablePreview")), "Playable graphs must be owned separately");

                    secondary.Anim_MainSet.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.Mecanim;
                    main.Anim_MainSet.Additional_AnimationSampling = ADClipSettings_Main.EAnimationSamplingMode.Mecanim;
                    Call(main, "SimulateKeyframePreview", 0f);
                    Call(secondary, "SimulateKeyframePreview", 0f);
                    Require(main.SessionMecanimController && secondary.SessionMecanimController && main.SessionMecanimController != secondary.SessionMecanimController, "Mecanim controllers must be independent");
                }
                finally
                {
                    firstModules.CustomModules.Remove(first);
                    secondModules.CustomModules.Remove(second);
                    first.ReleaseProcessor();
                    second.ReleaseProcessor();
                }

                Require(secondarySave.FindSecondaryBinding(primarySave, clip, main.SelectedSetupHash) != null, "Pair binding must identify main save, clip and variant");
                var sourceModifiers = new ADClipSettings_Modificators();
                sourceModifiers.BonesModificators.Add(new ADClipSettings_Modificators.ModificatorSet(primarySave.ReferencePelvis, primarySave));
                
                var pastedModifiers = new ADClipSettings_Modificators();
                ADClipSettings_Modificators.PasteValuesTo(sourceModifiers, pastedModifiers, secondarySave);
                Require(pastedModifiers.BonesModificators[0].T == secondarySave.ReferencePelvis, "Pasting modifiers must resolve bones on the receiving participant");

                float originalDuration = secondary.Anim_MainSet.ClipDurationMultiplier;
                main.SelectedSetupHash = 12345;
                Call(secondary, "BindSecondaryToMain", false);

                Require((AnimationClip)Get(secondary, "TargetClip") == null, "Unlinked main variants must not reuse the previous pair");
                Require(secondarySave.SecondaryAnimationBindings.Count == 1, "Switching variants must preserve existing pair settings");
                Set(secondary, "TargetClip", clip);
                Call(secondary, "BindSecondaryToMain", true);
                Call(secondary, "RefreshSecondaryClip");

                Require(secondary.SelectedSetupHash != 0, "A second pair must have its own settings variant");
                secondary.Anim_MainSet.ClipDurationMultiplier = 1.25f;
                main.SelectedSetupHash = 0;
                Call(secondary, "BindSecondaryToMain", false);
                Call(secondary, "RefreshSecondaryClip");
                Require((AnimationClip)Get(secondary, "TargetClip") == clip, "Returning to a pair must restore its clip");
                Require(Mathf.Approximately(secondary.Anim_MainSet.ClipDurationMultiplier, originalDuration), "Editing another pair must not modify the first pair's settings");

                var thirdSave = Object.Instantiate(secondarySave);
                owned.Add(thirdSave);
                thirdSave.DampSessionSkeletonReferences();
                thirdSave.Armature = null;
                thirdSave.TPose = null;
                thirdSave.SecondaryAnimationBindings.Clear();

                var thirdActor = Object.Instantiate(actor);
                owned.Add(thirdActor);
                SceneManager.MoveGameObjectToScene(thirdActor, scene);

                var third = ScriptableObject.CreateInstance<AnimationDesignerSecondaryWindow>();
                owned.Add(third);
                third.ConnectSecondary(main, thirdSave, thirdActor.transform, clip);
                ((List<AnimationDesignerSecondaryWindow>)Get(main, "SecondaryWindows")).Add(third);
                main.SetAnimationProgressManually(0.4f);

                Call(main, "UpdateLinkedSessions");
                Require(Mathf.Abs((float)Get(third, "animationElapsed") - (float)Get(secondary, "animationElapsed")) < 0.001f, "The shared transport must support more than one additional participant");

                var serializedCopy = ScriptableObject.CreateInstance<AnimationDesignerSave>();
                owned.Add(serializedCopy);

                // Persistent references use GUIDs; transient copies have no reloadable asset identity
                if (!AssetDatabase.IsValidFolder("Assets/__ADSecondaryValidation"))
                {
                    AssetDatabase.CreateFolder("Assets", "__ADSecondaryValidation");
                    createdValidationFolder = true;
                }

                validationAssetPath = "Assets/__ADSecondaryValidation/Main-" + Guid.NewGuid().ToString("N") + ".asset";
                AssetDatabase.CreateAsset(primarySave, validationAssetPath);
                AssetDatabase.SaveAssetIfDirty(primarySave);

                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(secondarySave), serializedCopy);
                Require(serializedCopy.FindSecondaryBinding(primarySave, clip, 0)?.Clip == clip, "Pair bindings must survive serialization");

                report = "PASS: independent saves, settings, hips simulation, module state and execution, Playable graphs and Mecanim controllers; both slider directions; preserved legacy references; isolated pair variants and serialization; three synchronized participants.";
                Debug.Log("[AD Secondary Validation] " + report);
            }
            catch (Exception exception)
            {
                report = "FAIL: " + exception;
                Debug.LogError("[AD Secondary Validation] " + report);
            }
            finally
            {
                // Dispose windows before the temporary objects they own
                foreach (Object item in owned)
                {
                    if (item is AnimationDesignerWindow window && window) Object.DestroyImmediate(window);
                }

                foreach (Object item in owned)
                {
                    if (item && !EditorUtility.IsPersistent(item)) Object.DestroyImmediate(item);
                }

                if (validationAssetPath != null) AssetDatabase.DeleteAsset(validationAssetPath);
                if (createdValidationFolder) AssetDatabase.DeleteAsset("Assets/__ADSecondaryValidation");
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);

                AnimationDesignerWindow.Get = original;
                File.WriteAllText(Path.Combine(Application.temporaryCachePath, "ADSecondaryValidation.txt"), report);
            }
        }

        static object Get(object target, string name) => typeof(AnimationDesignerWindow).GetField(name, Fields).GetValue(target);
        static void Set(object target, string name, object value) => typeof(AnimationDesignerWindow).GetField(name, Fields).SetValue(target, value);
        static void Call(object target, string name, params object[] arguments) => typeof(AnimationDesignerWindow).GetMethod(name, Fields).Invoke(target, arguments);

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private class ADSecondaryValidationModule : ADCustomModuleBase
        {
            [NonSerialized] public int Counter;
            public override string ModuleTitleName => "Tests/Secondary State Isolation";

            public override void OnLateUpdate(float animationProgress, float deltaTime, AnimationDesignerSave save, ADClipSettings_Main main, ADClipSettings_CustomModules modules, ADClipSettings_CustomModules.CustomModuleSet set)
            {
                base.OnLateUpdate(animationProgress, deltaTime, save, main, modules, set);
                Counter++;

                if (save.ReferencePelvis) save.ReferencePelvis.localPosition += Vector3.up * 0.01f;
            }
        }
    }

}
