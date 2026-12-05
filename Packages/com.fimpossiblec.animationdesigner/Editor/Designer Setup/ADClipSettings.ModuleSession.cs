using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class ADClipSettings_CustomModules
    {
        internal void RemoveModule(AnimationDesignerSave save, int index)
        {
            CustomModuleSet module = CustomModules[index];
            var clips = new HashSet<AnimationClip>();

            module.CollectModuleClips(clips);

            Undo.RegisterCompleteObjectUndo(save, "Remove Module");
            CustomModules.RemoveAt(index);

            module.ReleaseProcessor();
            save.RemoveUnusedModuleClips(clips);

            save._SetDirty();
        }

        internal void ReleaseModules(HashSet<AnimationClip> clips)
        {
            foreach (CustomModuleSet module in CustomModules)
            {
                if (module == null) continue;

                module.CollectModuleClips(clips);
                module.ReleaseProcessor();
            }
        }

        public partial class CustomModuleSet
        {
            [NonSerialized] internal AnimationDesignerSave OwnerSave;
            [NonSerialized] ADCustomModuleBase SessionProcessor;
            [NonSerialized] ADCustomModuleBase ProcessorSource;
            [NonSerialized] int ProcessorSourceVersion;

            /// <summary> Each setup executes its own module instance, including private caches and initialization flags </summary>
            internal ADCustomModuleBase Processor
            {
                get
                {
                    if (!ModuleReference)
                    {
                        ReleaseProcessor();

                        return null;
                    }

                    if (!SessionProcessor || ProcessorSource != ModuleReference)
                    {
                        ReleaseProcessor();
                        SessionProcessor = UnityEngine.Object.Instantiate(ModuleReference);
                        SessionProcessor.hideFlags = HideFlags.HideAndDontSave;
                        SessionProcessor.name = ModuleReference.name;
                        ProcessorSource = ModuleReference;
                        ProcessorSourceVersion = EditorUtility.GetDirtyCount(ModuleReference);
                    }
                    else if (ProcessorSourceVersion != EditorUtility.GetDirtyCount(ModuleReference))
                    {
                        EditorUtility.CopySerialized(ModuleReference, SessionProcessor);
                        SessionProcessor.hideFlags = HideFlags.HideAndDontSave;
                        SessionProcessor.name = ModuleReference.name;
                        ProcessorSourceVersion = EditorUtility.GetDirtyCount(ModuleReference);
                    }

                    SessionProcessor.BindSession(OwnerSave, this);

                    return SessionProcessor;
                }
            }

            internal void CollectModuleClips(HashSet<AnimationClip> clips)
            {
                foreach (ADVariable variable in ModuleVariables)
                {
                    if (!(variable?.GetUnityObjRef() is AnimationClip clip)) continue;
                    if (!AnimationDesignerSave.IsGeneratedModuleClip(clip)) continue;

                    clips.Add(clip);
                }
            }

            internal void ReleaseProcessor()
            {
                if (SessionProcessor)
                {
                    SessionProcessor.OnRemovedFromSave(OwnerSave, this);
                    UnityEngine.Object.DestroyImmediate(SessionProcessor);
                }

                SessionProcessor = null;
                ProcessorSource = null;
            }

            internal void SaveProcessorProperties()
            {
                if (!SessionProcessor) return;
                if (!ModuleReference) return;

                // Module variables live in the save; explicitly serialized module properties still belong to the source asset
                string before = JsonUtility.ToJson(ModuleReference);
                string after = JsonUtility.ToJson(SessionProcessor);

                if (before == after) return;

                Undo.RecordObject(ModuleReference, "Module Properties");
                HideFlags sourceFlags = ModuleReference.hideFlags;
                EditorUtility.CopySerialized(SessionProcessor, ModuleReference);
                ModuleReference.hideFlags = sourceFlags;
                EditorUtility.SetDirty(ModuleReference);
                ProcessorSourceVersion = EditorUtility.GetDirtyCount(ModuleReference);
            }
        }
    }

}
