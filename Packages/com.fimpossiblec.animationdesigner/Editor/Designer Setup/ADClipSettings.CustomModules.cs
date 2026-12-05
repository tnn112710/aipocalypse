using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


namespace FimpossibleC.AnimationDesigner
{
    [Flags]
    internal enum EADIKTargetChannels
    {
        None = 0,
        Position = 1,
        Rotation = 2,
        Hint = 4,
        Both = Position | Rotation
    }

    internal interface IADIKTargetModule
    {
        void ApplyIKTarget(ADArmatureLimb limb, ADClipSettings_CustomModules.CustomModuleSet set, float frame, float progress, float blend, EADIKTargetChannels channels, ref Pose target);
    }


    public partial class AnimationDesignerSave : ScriptableObject
    {
        public List<ADClipSettings_CustomModules> CustomModules = new List<ADClipSettings_CustomModules>();

    }


#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    /// <summary>
    /// Hips setups for single AnimationClip
    /// </summary>
    [System.Serializable]
    public partial class ADClipSettings_CustomModules : IADSettings
    {
        public AnimationClip settingsForClip;
        public List<CustomModuleSet> CustomModules = new List<CustomModuleSet>();

        public bool TurnOnModules = true;
        public float AllModulesBlend = 1f;

        public ADClipSettings_CustomModules() { }

        internal void ResetState()
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                var cModl = CustomModules[i];
                cModl.OnResetState();
            }
        }

        /// <summary> Used for identifying different variants when modifying the same AnimationClip multiple times </summary>
        [SerializeField, HideInInspector] private string setId = "";
        [SerializeField, HideInInspector] private int setIdHash = 0;
        public void AssignID(string name) { setId = name; setIdHash = setId.GetHashCode(); }
        public string SetID { get { return setId; } }
        public int SetIDHash { get { return setIdHash; } }
        public AnimationClip SettingsForClip { get { return settingsForClip; } }

        public static ADClipSettings_CustomModules CopyingFrom = null;
        public static ADClipSettings_CustomModules CopyingFromRef = null;

        public void OnConstructed(AnimationClip clip, int hash) { settingsForClip = clip; setIdHash = hash; }


        public void RefreshWithSetup(AnimationDesignerSave save) { }


        internal void CheckInitialization(AnimationDesignerSave s)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                CustomModules[i].CheckInitialization(s);
            }
        }

        internal void AddNewModule(AnimationDesignerSave setup, ADCustomModuleBase module = null)
        {
            CustomModuleSet newSet = new CustomModuleSet();
            newSet.OwnerSave = setup;

            if (module != null) newSet.SetModuleReference(module);

            CustomModules.Add(newSet);

            if (setup != null) setup._SetDirty();
        }


        public ADClipSettings_CustomModules Copy(ADClipSettings_CustomModules to, AnimationDesignerSave save, bool noCopy)
        {
            ADClipSettings_CustomModules cpy = to;
            if (noCopy == false) cpy = (ADClipSettings_CustomModules)MemberwiseClone();

            cpy.CustomModules = new List<CustomModuleSet>();
            for (int i = 0; i < CustomModules.Count; i++)
            {
                CustomModuleSet nSet = new CustomModuleSet();
                nSet.Enabled = CustomModules[i].Enabled;
                nSet.Blend = CustomModules[i].Blend;
                nSet.Index = i;
                cpy.CustomModules.Add(nSet);
                CustomModuleSet.PasteValuesTo(CustomModules[i], nSet);
            }

            cpy.setId = to.setId;
            cpy.setIdHash = to.setIdHash;

            return cpy;
        }



        #region Backup

        //internal static void PasteValuesTo(ADClipSettings_Modificators from, ADClipSettings_Modificators to)
        //{
        //    for (int i = 0; i < from.BonesModificators.Count; i++)
        //        if (from.BonesModificators[i].Index == to.BonesModificators[i].Index)
        //            ModificatorSet.PasteValuesTo(from.BonesModificators[i], to.BonesModificators[i]);
        //}

        #endregion


        [System.Serializable]
        public partial class CustomModuleSet : INameAndIndex
        {
            public ADCustomModuleBase ModuleReference;

            /// <summary> Can be used to define if some variables needs to be refreshed </summary>
            public string ModuleIDHelper = "";

            AnimationDesignerSave S { get { return OwnerSave; } }
            ADArmatureSetup Ar { get { return S.Armature; } }


            public bool SupportingBlending
            {
                get
                {
                    if (ModuleReference == null) return false;
                    return Processor.SupportBlending;
                }
            }

            public List<ADVariable> ModuleVariables = new List<ADVariable>();
            public List<ADTransformMemory> TransformsMemory = new List<ADTransformMemory>();


            internal void CheckInitialization(AnimationDesignerSave s)
            {
                OwnerSave = s;
            }


            const string DefaultModName = "Module Processor";

            enum EModuleNameMode
            {
                Legacy,
                Automatic,
                Manual
            }

            [SerializeField] EModuleNameMode ModuleNameMode;
            public string ModName;
            public string GetName { get { return ModName; } }

            public int Index;

            public int GetIndex { get { return Index; } }

            public float GUIAlpha { get { if (Enabled == false) return 0.1f; if (Blend < 0.5f) return 0.2f + Blend; return 1f; } }


            public CustomModuleSet()
            {
                ModName = DefaultModName;

                Enabled = true;
                Blend = 1f;
                BlendEvaluation = AnimationCurve.EaseInOut(0f, 1f, 1f, 1f);
            }

            // Settings
            public bool Enabled = false;
            public float Blend = 1f;
            public AnimationCurve BlendEvaluation;

            [NonSerialized] public bool RemoveMe = false;
            /// <summary> Non Serialized false at reload, helper for refresh on project start </summary>
            [NonSerialized] public bool HelpFlag = false;
            public bool Foldown = false;



            public static void PasteValuesTo(CustomModuleSet from, CustomModuleSet to)
            {
                Keyframe[] evalKeys = new Keyframe[from.BlendEvaluation.keys.Length];

                from.BlendEvaluation.keys.CopyTo(evalKeys, 0);
                to.BlendEvaluation = new AnimationCurve(evalKeys);
                to.Blend = from.Blend;
                to.Enabled = from.Enabled;

                to.ModuleVariables = new List<ADVariable>();
                for (int i = 0; i < from.ModuleVariables.Count; i += 1) to.ModuleVariables.Add(from.ModuleVariables[i].Copy());

                to.TransformsMemory = new List<ADTransformMemory>();
                for (int i = 0; i < from.TransformsMemory.Count; i += 1) to.TransformsMemory.Add(from.TransformsMemory[i].Copy());

                to.ModuleIDHelper = from.ModuleIDHelper;
                to.ModuleReference = from.ModuleReference;

                to.ModName = from.ModName;
                to.ModuleNameMode = from.ModuleNameMode;
            }



            #region Module Forwarding Methods

            internal void OnPreUpdateSampling(AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ref float animProgress, ref float animationProgressClipTime)
            {
                if (ModuleReference == null) return;
                Processor.OnPreUpdateSampling(s, anim_MainSet, this, ref animProgress, ref animationProgressClipTime);
            }

            internal void OnPreUpdateSamplingMorph(AnimationDesignerSave s, AnimationClip clip, ADClipSettings_Morphing.MorphingSet morphSet, ref float clipTime)
            {
                if (ModuleReference == null) return;
                Processor.OnPreUpdateSamplingMorph(s, clip, morphSet, this, ref clipTime);
            }

            internal void OnResetState()
            {
                if (ModuleReference == null) return;
                Processor.OnResetState(this);
            }


            #endregion



            #region GUI Related

            internal void DrawHeaderGUI(AnimationDesignerWindow window)
            {
                Color preBg = GUI.backgroundColor;
                EditorGUILayout.BeginHorizontal();

                Enabled = EditorGUILayout.Toggle(Enabled, GUILayout.Width(24));

                if (ModuleReference != null)
                {
                    if (Processor.GUIFoldable)
                        if (GUILayout.Button(ADGUIResources.GetFoldSimbol(Foldown, true), EditorStyles.label, GUILayout.Width(22), GUILayout.Height(19)))
                        {
                            Foldown = !Foldown;
                        }
                }

                EditorGUI.BeginChangeCheck();
                string editedName = EditorGUILayout.TextField(ModName);
                if (EditorGUI.EndChangeCheck() && editedName != ModName)
                {
                    ModName = editedName;
                    ModuleNameMode = EModuleNameMode.Manual;

                    EditorUtility.SetDirty(S);
                }

                EditorGUI.BeginChangeCheck();
                var selectedModule = (ADCustomModuleBase)EditorGUILayout.ObjectField(ModuleReference, typeof(ADCustomModuleBase), true, GUILayout.MaxWidth(110));
                if (EditorGUI.EndChangeCheck()) SetModuleReference(selectedModule, "Select Extra Module");

                GUILayout.Space(4);


                #region Left - Right Arrow Keys

                //if (advanced)
                //    if (modsList != null)
                //    {
                //        if (Index > 0)
                //            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowLeft, "Moving modificator to be executed before other modificators"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //            {
                //                modsList[Index] = modsList[Index - 1];
                //                modsList[Index - 1] = this;
                //            }

                //        if (Index < modsList.Count - 1)
                //            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_ArrowRight, "Moving modificator to be executed after other modificators"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //            {
                //                modsList[Index] = modsList[Index + 1];
                //                modsList[Index + 1] = this;
                //            }
                //    }

                #endregion

                #region Copy Paste Buttons

                //if (CopyingFrom != null)
                //{
                //    if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("Clipboard").image, "Paste copied values"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //    {
                //        PasteValuesTo(CopyingFrom, this);
                //    }
                //}

                //if (CopyingFrom == this) GUI.backgroundColor = new Color(0.6f, 1f, 0.6f, 1f);
                //if (GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent("TreeEditor.Duplicate").image, "Copy spring parameters values below to paste them into other spring"), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                //{
                //    CopyingFrom = this;
                //}
                //if (CopyingFrom == this) GUI.backgroundColor = preBg;

                #endregion


                if (ModuleReference != null)
                {
                    Processor.InspectorGUI_Toolbar(this);

                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Rename, "Opens popup for renaming Custom Module filename"), EditorStyles.label, GUILayout.Width(20), GUILayout.Height(19))) ADCollectionUtils.RequestRename(window, ModuleReference);

                    if (Processor.SaveDirectory)
                    {
                        //GUI.color = Color.white * 0.89f;
                        //if (GUILayout.Button(new GUIContent("+", "Generate new separated settings file for selected module")))
                        //{
                        //    GenerateInstanceOf(ModuleReference);
                        //}
                        //GUI.color = Color.white;
                    }

                    GUILayout.Space(4);
                }




                // Quick selector foldown

                #region Button to display menu of draft setup files

                UnityEngine.Object modulesDirectory = window ? window.ModuleSetupsDirectory : null;
                if (modulesDirectory)
                {
                    if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Display quick selection menu for Module Instances contained in the target directory"), EditorStyles.label, GUILayout.Width(16), GUILayout.Height(16)))
                    {
                        GenericMenu draftsMenu = new GenericMenu();
                        draftsMenu.AddItem(new GUIContent("None"), ModuleReference == null, () =>
                        {
                            SetModuleReference(null, "Clear Extra Module");
                        });

                        AddQuickSelectionMenuItems(draftsMenu, modulesDirectory, ModuleReference, module =>
                        {
                            SetModuleReference(module, "Select Extra Module");
                        });

                        draftsMenu.ShowAsContext();
                    }

                    GUILayout.Space(3);
                }


                #endregion




                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Expose, "Create setup file of scripted modules. Left-click for presets, right-click for any module instance creation."), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(18)))
                {
                    GenericMenu menu = new GenericMenu();

                    if (Event.current.button == 1)
                    {
                        AddSetupFileMenuItems(menu, modType => GenerateInstanceOf(modType, window), presetsOnly: false);

                        menu.AddSeparator("");
                        menu.AddItem(new GUIContent("+ Create Custom Module Script File"), false, () => GenerateCustomModuleTemplate(window));
                    }
                    else
                    {
                        AddPresetSetupFileMenuItems(menu, modType => GenerateInstanceOf(modType, window));
                    }

                    menu.ShowAsContext();
                }

                GUILayout.Space(6);
                GUI.backgroundColor = new Color(1f, 0.5f, 0.5f, 1f);
                if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_Remove), ADGUIResources.ButtonStyle, GUILayout.Width(22), GUILayout.Height(19)))
                {
                    RemoveMe = true;
                }
                GUI.backgroundColor = preBg;

                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);
            }


            internal static void AddQuickSelectionMenuItems(GenericMenu menu, UnityEngine.Object modulesDirectory, ADCustomModuleBase selectedModule, Action<ADCustomModuleBase> selectModule)
            {
                AddModuleDirectoryItems(menu, ADPackageDirectories.BuiltInModules, string.Empty, selectedModule, selectModule);

                foreach (var folder in ADModuleDirectories.Registered)
                {
                    if (AssetDatabase.IsValidFolder(folder.Key)) AddModuleDirectoryItems(menu, folder.Key, folder.Value + "/", selectedModule, selectModule);
                }

                if (!modulesDirectory) return;

                string directory = AssetDatabase.GetAssetPath(modulesDirectory);

                if (!AssetDatabase.IsValidFolder(directory)) return;
                AddModuleDirectoryItems(menu, directory, "User/", selectedModule, selectModule);
            }

            static void AddModuleDirectoryItems(GenericMenu menu, string directory, string group, ADCustomModuleBase selectedModule, Action<ADCustomModuleBase> selectModule)
            {

                foreach (string guid in AssetDatabase.FindAssets("t:ADCustomModuleBase", new string[] { directory }))
                {
                    ADCustomModuleBase module = AssetDatabase.LoadAssetAtPath<ADCustomModuleBase>(AssetDatabase.GUIDToAssetPath(guid));

                    if (!module) continue;

                    string name = group + module.name.Replace("ADM-", "").Replace("_", "/");
                    menu.AddItem(new GUIContent(name), selectedModule == module, () =>
                    {
                        if (module) selectModule(module);
                    });
                }
            }


            static void AddPresetSetupFileMenuItems(GenericMenu menu, Action<Type> createSetup)
            {
                int initialItemCount = menu.GetItemCount();

                AddSetupFileMenuItems(menu, createSetup, presetsOnly: true);

                if (menu.GetItemCount() == initialItemCount) menu.AddDisabledItem(new GUIContent("No preset modules available"));
            }


            static void AddSetupFileMenuItems(GenericMenu menu, Action<Type> createSetup, bool presetsOnly)
            {
                var moduleTypes = ADCustomModuleBase.GetCustomModulesTypes();

                foreach (Type moduleType in moduleTypes)
                {
                    ADCustomModuleBase module = (ADCustomModuleBase)ScriptableObject.CreateInstance(moduleType);

                    if (!module) continue;

                    try
                    {
                        if (presetsOnly && module.InstanceType != ADCustomModuleBase.EScriptableInstanceType.Preset) continue;

                        menu.AddItem(new GUIContent("New '" + module.ModuleTitleName + "' Setup File"), false, () => createSetup(moduleType));
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(module);
                    }
                }
            }


            internal void SetModuleReference(ADCustomModuleBase module, string undoName = null)
            {
                if (module && module == ModuleReference) return;
                if (!module && !ModuleReference && ModuleVariables.Count == 0 && TransformsMemory.Count == 0) return;

                AnimationDesignerSave save = OwnerSave;
                var clips = new HashSet<AnimationClip>();

                CollectModuleClips(clips);

                if (save && undoName != null) Undo.RegisterCompleteObjectUndo(save, undoName);

                if (ModuleNameMode == EModuleNameMode.Legacy)
                {
                    bool automaticName = ModName == DefaultModName || ModName == GetAutomaticModuleName(ModuleReference);
                    ModuleNameMode = automaticName ? EModuleNameMode.Automatic : EModuleNameMode.Manual;
                }

                ReleaseProcessor();

                ModuleReference = module;
                ModuleVariables.Clear();
                TransformsMemory.Clear();

                if (ModuleNameMode == EModuleNameMode.Automatic) ModName = GetAutomaticModuleName(module);
                if (module) Processor.OnSetupChange(this);

                if (!save) return;
                if (undoName == null) return;

                save.RemoveUnusedModuleClips(clips);
                save._SetDirty();
            }

            static string GetAutomaticModuleName(ADCustomModuleBase module)
            {
                if (module == null) return DefaultModName;

                string title = module.ModuleTitleName;

                if (string.IsNullOrWhiteSpace(title)) return DefaultModName;

                int separatorIndex = title.LastIndexOf('/');
                string moduleName = title.Substring(separatorIndex + 1).Trim();

                if (moduleName.Length == 0) return DefaultModName;

                return moduleName;
            }


            static void GenerateCustomModuleTemplate(AnimationDesignerWindow window)
            {
                TextAsset template = AssetDatabase.LoadAssetAtPath<TextAsset>("Packages/com.fimpossiblec.animationdesigner/Editor/Resources/ADPackage/ADCustomModuleTemplate.cs.txt");

                if (!template || !window) return;

                Selection.activeObject = window.ModuleSetupsDirectory;
                ProjectWindowUtil.CreateScriptAssetFromTemplateFile(AssetDatabase.GetAssetPath(template), "ADCustomModuleScript.cs");
            }

            void GenerateInstanceOf(Type moduleType, AnimationDesignerWindow window)
            {
                ADCustomModuleBase scrInstance = (ADCustomModuleBase)ScriptableObject.CreateInstance(moduleType);

                if (!scrInstance) return;

                string directory = window ? AssetDatabase.GetAssetPath(window.ModuleSetupsDirectory) : "";
                string pathName = "ADM-" + scrInstance.ModuleTitleName.Replace("/", " ");
                string path;

                if (AssetDatabase.IsValidFolder(directory))
                {
                    path = EditorUtility.SaveFilePanelInProject("Generate Preset File", pathName, "asset", "Enter name of file", directory);
                }
                else
                {
                    path = ADCollectionUtils.GenerateScriptablePath(scrInstance, pathName);
                }

                if (string.IsNullOrEmpty(path))
                {
                    UnityEngine.Object.DestroyImmediate(scrInstance);

                    return;
                }

                AssetDatabase.CreateAsset(scrInstance, path);
                AssetDatabase.SaveAssets();

                SetModuleReference(scrInstance, "Assign Extra Module Setup");
            }

            internal void DrawSceneHandles(float v, float progr)
            {
                if (ModuleReference == null) return;
                Processor.SceneView_DrawSceneHandles(this, v, progr);
            }

            internal void DrawTopGUI(float animationProgress)
            {
                if (!Enabled) GUI.enabled = false;

                bool drawBlending = false;

                if (ModuleReference != null)
                {
                    drawBlending = Processor.SupportBlending;
                    if (drawBlending == false && !Processor.GUIFoldable) Foldown = false;
                }

                Color previousBlendColor = GUI.color;
                Color blendColor = ModuleReference ? Processor.InspectorGUI_BlendColor(this) : Color.white;

                if (!Foldown)
                {
                    if (drawBlending)
                    {
                        GUI.color = previousBlendColor * blendColor;
                        EditorGUILayout.BeginHorizontal();
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("Module Blend:  "));
                        ADCurveField.Draw(ref BlendEvaluation, this, nameof(BlendEvaluation), "Module Blend Along Clip Time", progress: animationProgress, compactWidth: 120, inlinePass: false);
                        EditorGUILayout.EndHorizontal();

                        ADCurveField.Draw(ref BlendEvaluation, this, nameof(BlendEvaluation), "Module Blend Along Clip Time", progress: animationProgress, inlinePass: true);
                        GUI.color = previousBlendColor;
                    }
                }
                else
                {
                    if (drawBlending)
                    {
                        GUI.color = previousBlendColor * blendColor;
                        AnimationDesignerWindow.GUIDrawFloatPercentage(ref Blend, new GUIContent("Module Blend:  "));
                        ADCurveField.Draw(ref BlendEvaluation, this, nameof(BlendEvaluation), "Blend Along Clip Time:", progress: animationProgress);
                        GUI.color = previousBlendColor;
                    }

                    if (ModuleReference != null) Processor.InspectorGUI_HeaderFoldown(this);
                }

                GUILayout.Space(4);

                if (ModuleReference)
                {
                    Processor.InspectorGUI_Header(animationProgress, this);
                }

                GUI.enabled = true;
            }

            internal void DrawParamsGUI(float progress, ADClipSettings_Main _anim_MainSet, AnimationDesignerSave s, ADClipSettings_CustomModules cModule)
            {
                if (!Enabled) GUI.enabled = false;
                Color preC = GUI.color;

                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                EditorGUILayout.BeginVertical(ADGUIResources.ViewBoxStyle);
                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxBlankStyle);
                GUI.color = preC;

                if (ModuleReference == null)
                {
                    EditorGUILayout.HelpBox("  No Module Reference to Process!", MessageType.Info);
                }
                else
                {
                    Processor.InspectorGUI_ModuleBody(progress, _anim_MainSet, s, cModule, this);
                }

                EditorGUILayout.EndVertical();
                GUI.enabled = true;
                EditorGUILayout.EndVertical();
            }


            #endregion


        }

        internal void AfterLateUpdateModules(float deltaTime, float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADCustomModuleBase.EExecutionPriority priority = ADCustomModuleBase.EExecutionPriority.Default)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;

                if (mod.GetExecutionPriority(CustomModules[i]) != priority) continue;

                mod.OnLastUpdate(animationProgress, deltaTime, s, anim_MainSet, this, CustomModules[i]);
            }
        }

        internal void LateUpdateModules(float deltaTime, float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADCustomModuleBase.EExecutionPriority priority = ADCustomModuleBase.EExecutionPriority.Default)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;

                if (mod.GetExecutionPriority(CustomModules[i]) != priority) continue;

                mod.OnLateUpdate(animationProgress, deltaTime, s, anim_MainSet, this, CustomModules[i]);
            }
        }

        internal void BeforeElasticnessLateUpdateModules(float deltaTime, float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADCustomModuleBase.EExecutionPriority priority = ADCustomModuleBase.EExecutionPriority.Default)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;

                if (mod.GetExecutionPriority(CustomModules[i]) != priority) continue;

                mod.OnInheritElasticnessUpdate(animationProgress, deltaTime, s, anim_MainSet, this, CustomModules[i]);
            }
        }

        internal void BeforeIKUpdateModules(float deltaTime, float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADCustomModuleBase.EExecutionPriority priority = ADCustomModuleBase.EExecutionPriority.Default)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;

                if (mod.GetExecutionPriority(CustomModules[i]) != priority) continue;

                mod.OnBeforeIKUpdate(animationProgress, deltaTime, s, anim_MainSet, this, CustomModules[i]);
            }
        }

        internal void OnInfluenceIKUpdateModules(float deltaTime, float animationProgress, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADCustomModuleBase.EExecutionPriority priority = ADCustomModuleBase.EExecutionPriority.Default)
        {
            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;

                if (mod.GetExecutionPriority(CustomModules[i]) != priority) continue;

                mod.OnInfluenceIKUpdate(animationProgress, deltaTime, s, anim_MainSet, this, CustomModules[i]);
            }
        }

        internal void ApplyIKTargetModules(ADArmatureLimb limb, float frame, float progress, EADIKTargetChannels channels, ref Pose target, float solverBlend = 1f)
        {
            float blend = AllModulesBlend * solverBlend;

            foreach (CustomModuleSet set in CustomModules)
            {
                if (set == null || !set.Enabled) continue;
                if (!set.ModuleReference) continue;
                if (!(set.ModuleReference is IADIKTargetModule)) continue;

                if (set.Processor is IADIKTargetModule processor) processor.ApplyIKTarget(limb, set, frame, progress, blend, channels, ref target);
            }
        }

        internal bool RequiresUnoptimizedExport()
        {
            foreach (var set in CustomModules)
            {
                if (set == null) continue;
                if (!set.Enabled) continue;
                if (!set.ModuleReference) continue;
                if (set.Processor.RequiresUnoptimizedExport(set)) return true;
            }

            return false;
        }

        internal void OnExportFrameCaptured(float time)
        {
            foreach (var set in CustomModules)
            {
                if (set == null) continue;
                if (!set.Enabled) continue;
                if (!set.ModuleReference) continue;

                set.Processor.OnExportFrameCaptured(time, set);
            }
        }

        internal void OnExportFinalizeModules(AnimationClip originalClip, AnimationClip targetClip, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, List<AnimationEvent> addingEvents)
        {
            if (CustomModules == null) return;

            for (int i = 0; i < CustomModules.Count; i++)
            {
                if (CustomModules[i] == null) continue;
                if (CustomModules[i].Enabled == false) continue;
                if (CustomModules[i].ModuleReference == null) continue;
                var mod = CustomModules[i].Processor;
                mod.OnExportFinalizing(originalClip, targetClip, s, anim_MainSet, this, CustomModules[i], addingEvents);
            }
        }

        internal static void PasteValuesTo(ADClipSettings_CustomModules from, ADClipSettings_CustomModules to)
        {
            for (int i = 0; i < from.CustomModules.Count; i++)
            {
                var cpyModule = from.CustomModules[i];
                to.CustomModules.Add(new CustomModuleSet());
                CustomModuleSet.PasteValuesTo(from.CustomModules[i], to.CustomModules[to.CustomModules.Count - 1]);
            }
        }

    }

}
