using FimpossibleC.AnimationDesignerInternal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules;

namespace FimpossibleC.AnimationDesigner
{
    public abstract class ADCustomModuleBase : ScriptableObject
    {
        /// <summary> Title name which will be used for the module selector menu </summary>
        public abstract string ModuleTitleName { get; }

        public virtual bool SupportsTimelineMotionGeneration => false;


        [NonSerialized] Vector2 inlineTimeRange = new Vector2(0f, 100f);

        protected void DrawInlineKeyframeTimeline(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window)
        {
            Rect viewport = GUILayoutUtility.GetRect(80f, 46f, GUILayout.ExpandWidth(true), GUILayout.Height(46f));
            viewport.width = Mathf.Max(1f, viewport.width - 18f);

            Rect fullTrack = ADTimelineGUI.ModuleTrackRect(viewport, new Vector2(0f, 100f));
            ADTimelineGUI.NavigateTimeRange(viewport, fullTrack, ref inlineTimeRange, window.LastKeyframeIndex, window);

            bool inside = viewport.Contains(Event.current.mousePosition);
            GUI.BeginGroup(viewport);
            Rect background = new Rect(0f, 0f, viewport.width, viewport.height);
            Rect track = ADTimelineGUI.ModuleTrackRect(background, inlineTimeRange);

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && (Event.current.type != EventType.MouseDown || inside);
            DrawKeyframeTrack(set, save, window, background, track);
            GUI.enabled = previousEnabled;
            GUI.EndGroup();

            Rect reset = new Rect(viewport.xMax, viewport.y + 1f, 18f, 18f);
            ADTimelineGUI.DrawTimeRangeReset(reset, ref inlineTimeRange, window);
        }

        internal virtual void DrawKeyframeTrack(CustomModuleSet set, AnimationDesignerSave save, AnimationDesignerWindow window, Rect background, Rect track) { }

        #region Shortcut Fields

        protected CustomModuleSet relevantSet { get; private set; }

        [NonSerialized] AnimationDesignerSave SessionSave;
        public AnimationDesignerWindow OwnerWindow => SessionSave ? SessionSave.EditorOwner : null;
        protected AnimationDesignerSave S => SessionSave;

        internal void BindSession(AnimationDesignerSave save, CustomModuleSet set)
        {
            SessionSave = save;
            relevantSet = set;
        }
        protected ADArmatureSetup Ar { get { return S ? S.Armature : null; } }

        public UnityEngine.Object SaveDirectory { get { return OwnerWindow ? OwnerWindow.ModuleSetupsDirectory : null; } }

        #endregion


        /// <summary> True when this module can evaluate a pose at an arbitrary time without previous simulation steps </summary>
        public virtual bool SupportsDirectPoseSampling => false;

        /// <summary> If you allow to display blending GUI elements like slider / curve </summary>
        public virtual bool SupportBlending { get { return false; } }
        /// <summary> Allow to draw foldout button </summary>
        public virtual bool GUIFoldable { get { return false; } }

        /// <summary> Depending on the module's destination, you sometimes want to execute it before or after other features of animation designer </summary>
        public enum EExecutionPriority { Default, First, Last }
        /// <summary> Order within each update stage; equal priorities preserve the module list order </summary>
        public virtual EExecutionPriority ExecutionPriority => EExecutionPriority.Default;

        public enum EScriptableInstanceType { Single, Preset }
        /// <summary> If module desntination is to be used like preset, then it can be easily generated through custom module view </summary>
        public virtual EScriptableInstanceType InstanceType => EScriptableInstanceType.Single;

        /// <summary> Resolve priority for this module setup while preserving the fixed-priority API </summary>
        public virtual EExecutionPriority GetExecutionPriority(CustomModuleSet set) => ExecutionPriority;


        /// <summary> [Base is calling Variables Refresh] When module file starts to work for a first time </summary>
        public virtual void OnInitialize(CustomModuleSet customModuleSet)
        {
            relevantSet = customModuleSet;

            if (customModuleSet == null) return;
            if (customModuleSet.TransformsMemory == null) return;

            for (int i = 0; i < customModuleSet.TransformsMemory.Count; i++)
            {
                customModuleSet.TransformsMemory[i].InitializeReference(S);
            }
        }


        /// <summary> When module file starts to serve other animation clip setup </summary>
        public virtual void OnSetupChange(CustomModuleSet customModuleSet) { customModuleSet.ModuleVariables.Clear(); relevantSet = customModuleSet; }

        /// <summary> Update() method simulation in Animation Designer loop.
        /// Base is checking Initialization! 
        /// It's before Elasticness update. </summary>
        public virtual void OnInheritElasticnessUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set)
        {
            relevantSet = set;
            CheckInitialization(set);
        }

        /// <summary> [base need to be executed on the beginning of the override!] After Update() method simulation in Animation Designer loop </summary>
        public virtual void OnBeforeIKUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set) { relevantSet = set; }

        /// <summary> [base need to be executed on the beginning of the override!] After IK - LateUpdate() method simulation in Animation Designer loop </summary>
        public virtual void OnLateUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set) { relevantSet = set; }

        /// <summary> [base need to be executed on the beginning of the override!] After all Animation Designer LateUpdates() simulation in Animation Designer loop </summary>
        public virtual void OnLastUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set) { relevantSet = set; }

        /// <summary> [base need to be executed on the beginning of the override!] Called when sampling target clip animation </summary>
        public virtual void OnPreUpdateSampling(AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, CustomModuleSet set, ref float animProgress, ref float animationProgressClipTime) { relevantSet = set; }
        /// <summary> [base need to be executed on the beginning of the override!] </summary>
        public virtual void OnPreUpdateSamplingMorph(AnimationDesignerSave s, AnimationClip clip, ADClipSettings_Morphing.MorphingSet morphSet, CustomModuleSet set, ref float clipTime) { relevantSet = set; }

        /// <summary> [base need to be executed on the beginning of the override!] After IK Offsets Update but before applying IK to the bones </summary>
        public virtual void OnInfluenceIKUpdate(float animationProgress, float deltaTime, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set) { relevantSet = set; }


        /// <summary> ! EDITOR ONLY ! USE #if UNITY_EDITOR ! Request full baked curves before module export processing </summary>
        public virtual bool RequiresUnoptimizedExport(CustomModuleSet set) => false;

        /// <summary> ! EDITOR ONLY ! USE #if UNITY_EDITOR ! Observe an actual captured export frame, excluding pre-simulation </summary>
        public virtual void OnExportFrameCaptured(float time, CustomModuleSet set) { }

        /// <summary> [base need to be executed on the beginning of the override!] Called when animation clip compleated baking and is finalizing target animation clip </summary>
        public virtual void OnExportFinalizing(AnimationClip originalClip, AnimationClip newClip, AnimationDesignerSave s, ADClipSettings_Main anim_MainSet, ADClipSettings_CustomModules customModules, CustomModuleSet set, List<AnimationEvent> addingEvents) { relevantSet = set; }



        public virtual void OnResetState(CustomModuleSet customModuleSet) { relevantSet = customModuleSet; }

        /// <summary> Called after removing this setup from the save, without destroying the shared module asset </summary>
        public virtual void OnRemovedFromSave(AnimationDesignerSave save, CustomModuleSet customModuleSet)
        {
            if (relevantSet == customModuleSet) relevantSet = null;
        }

        /// <summary> Capture the base pose immediately after sampling, before any module effects </summary>
        public virtual void OnAfterAnimationSampling(AnimationDesignerSave s, ADClipSettings_Main main, CustomModuleSet set) { }


        #region Utils

        private bool _wasInitialized = false;
        void CheckInitialization(CustomModuleSet set)
        {
            if (_wasInitialized) return;

            OnInitialize(set);

            _wasInitialized = true;
        }


        protected float GetEvaluatedBlend(CustomModuleSet set, float animProgress)
        {
            return set.Blend * set.BlendEvaluation.EvaluateWithTimeOffset(animProgress);
        }


        public ADArmatureLimb GetLimbByID(AnimationDesignerSave s, int id)
        {
            if (id < 0) return null; // No limb with the provided ID

            if (s == null) return null;
            if (s.Limbs == null) return null;

            if (id >= s.Limbs.Count) return null; // No limb with the provided ID

            ADArmatureLimb limb = s.Limbs[id];
            if (limb == null) return null; // No limb with the provided ID

            return limb;
        }


        public ADClipSettings_IK GetIKClipSettings(AnimationDesignerSave s, ADClipSettings_Main main)
        {
            if (s == null) return null;
            if (main == null) return null;
            ADClipSettings_IK ik = s.GetSetupForClip<ADClipSettings_IK>(s.IKSetupsForClips, main.settingsForClip, main.SetIDHash);
            return ik;
        }

        #endregion


        #region Undo Support

        /// <summary> Records the owning save or module asset before editing, respecting the designer Undo setting </summary>
        public static void RecordUndo(UnityEngine.Object target, string action)
        {
            if (target == null) return;

            AnimationDesignerWindow window = target is AnimationDesignerSave save ? save.EditorOwner : AnimationDesignerWindow.DrawingWindow;

            if (window == null) return;
            if (!window.EnableUndo) return;

            Undo.RecordObject(target, action);
        }

        /// <summary> Applies a module variable selection with Undo and marks its owning save as modified </summary>
        protected static void SetVariableWithUndo(AnimationDesignerSave save, ADVariable variable, object value, string action)
        {
            if (save == null) return;
            if (variable == null) return;

            RecordUndo(save, action);

            variable.SetValue(value);

            EditorUtility.SetDirty(save);
        }

        #endregion

        #region Variables Related

        string _selectorHelperID = "";
        protected Transform ArmatureTransformField(ADVariable transformVar, ADVariable transformNameVar, AnimationDesignerSave s, string title, string fieldID = "1")
        {
            Transform preT = transformVar.GetUnityObjRef() as Transform;

            bool searchableWasSet = ADSearchable.IsSetted;

            if (_selectorHelperID == fieldID)
            {
                var getTr = ADSearchable.Get<Transform>();
                #region Undo Support

                if (searchableWasSet && getTr != preT)
                {
                    RecordUndo(s, "Select Extra Module Bone");

                    transformVar.SetValue(getTr);
                    transformNameVar.SetValue(getTr != null ? getTr.name : "");
                    preT = getTr;

                    EditorUtility.SetDirty(s);
                }

                #endregion
            }

            if (preT == null)
            {
                if (!string.IsNullOrEmpty(transformNameVar.GetStringValue()))
                {
                    preT = s.GetBoneByName(transformNameVar.GetStringValue());
                    transformVar.SetValue(preT);
                }
            }

            EditorGUILayout.BeginHorizontal();

            Transform newT = (Transform)EditorGUILayout.ObjectField(title, preT, typeof(Transform), true);
            if (preT != newT) { transformVar.SetValue(newT); if ( newT != null) transformNameVar.SetValue(newT.name); }

            if (GUILayout.Button(new GUIContent(ADGUIResources.Tex_DownFold, "Display quick selection menu for available bone transform to choose"), EditorStyles.label, GUILayout.Width(16), GUILayout.Height(16)))
            {
                _selectorHelperID = fieldID;
                AnimationDesignerWindow.ShowBonesSelector("Choose Your Character Model Bone", s.GetAllArmatureBonesList, AnimationDesignerWindow.GetMenuDropdownRect(), true);
            }

            EditorGUILayout.EndHorizontal();

            return newT;
        }

        protected void ReadTransformForIDVariables(ADVariable transformVar, ADVariable transformNameVar, AnimationDesignerSave s)
        {
            Transform preT = transformVar.GetUnityObjRef() as Transform;

            if (preT == null)
            {
                if (!string.IsNullOrEmpty(transformNameVar.GetStringValue()))
                {
                    preT = s.GetBoneByName(transformNameVar.GetStringValue());
                    transformVar.SetValue(preT);
                }
            }
        }


        protected ADTransformMemory GetMemorizedTransform(string id)
        {
            return GetMemorizedTransform(id, id, "");
        }

        protected ADTransformMemory GetMemorizedTransform(string id, string displayName, string tooltip)
        {
            if (relevantSet == null) return null;

            for (int i = 0; i < relevantSet.TransformsMemory.Count; i++)
            {
                if (relevantSet.TransformsMemory[i].ID == id)
                {
                    var tm = relevantSet.TransformsMemory[i];
                    return tm;
                }
            }

            ADTransformMemory ntm = new ADTransformMemory();
            ntm.Allocate(S, id, displayName, tooltip);
            relevantSet.TransformsMemory.Add(ntm);
            return relevantSet.TransformsMemory[relevantSet.TransformsMemory.Count - 1];
        }


        /// <summary>
        /// Should be called on initialize to keep Animation Clip specific variable values
        /// </summary>
        protected ADVariable AddModuleSetVariable(CustomModuleSet customModuleSet, string varName, object initialValue)
        {
            customModuleSet.ModuleVariables.Add(new ADVariable(varName, initialValue));
            return customModuleSet.ModuleVariables[customModuleSet.ModuleVariables.Count - 1];
        }

        /// <summary>
        /// Getting universal variable reference of the specific animation clip working on
        /// </summary>
        protected ADVariable GetVariable(string id, CustomModuleSet customModuleSet = null, object autoGenerateIfNotFound = null)
        {
            if (customModuleSet == null) customModuleSet = relevantSet;
            if (customModuleSet == null) return null;

            //int hash = name.GetHashCode();

            for (int i = 0; i < customModuleSet.ModuleVariables.Count; i++)
            {
                //if (customModuleSet.ModuleVariables[i].NameHash == hash) return customModuleSet.ModuleVariables[i];
                if (customModuleSet.ModuleVariables[i].ID == id) return customModuleSet.ModuleVariables[i];
            }

            if (autoGenerateIfNotFound != null)
            {
                return AddModuleSetVariable(customModuleSet, id, autoGenerateIfNotFound);
            }

            return null;
        }

        protected ADVariable RequestVariable(string id, object autoGenerateIfNotFound = null)
        {
            if (relevantSet == null) return null;

            //int hash = name.GetHashCode();

            for (int i = 0; i < relevantSet.ModuleVariables.Count; i++)
            {
                //if (customModuleSet.ModuleVariables[i].NameHash == hash) return customModuleSet.ModuleVariables[i];
                if (relevantSet.ModuleVariables[i].ID == id) return relevantSet.ModuleVariables[i];
            }

            if (autoGenerateIfNotFound != null)
            {
                return AddModuleSetVariable(relevantSet, id, autoGenerateIfNotFound);
            }

            return null;
        }


        protected int GetIntVariable(string name)
        {
            var v = GetVariable(name);
            if (v == null) return 1;
            return v.IntV;
        }

        protected float GetFloatVariable(string name)
        {
            var v = GetVariable(name);
            if (v == null) return 1f;
            return v.Float;
        }

        protected Vector3 GetVector3Variable(string name)
        {
            var v = GetVariable(name);
            if (v == null) return Vector3.one;
            return v.GetVector3Value();
        }

        protected Vector3 GetVector2Variable(string name)
        {
            var v = GetVariable(name);
            if (v == null) return Vector2.one;
            return v.GetVector2Value();
        }

        protected AnimationCurve GetCurveVariable(string name)
        {
            var v = GetVariable(name, null, AnimationCurve.EaseInOut(0f, 1f, 1f, 1f));
            if (v == null) return null;
            return v.GetCurve();
        }

        #endregion


        #region Editor GUI Related Code

        /// <summary> Draw a module curve variable with automatic inline switching, Undo and preview handling </summary>
        protected bool DrawCurve(CustomModuleSet set, string variableID, string label = null, Rect? range = null)
        {
            ADVariable variable = GetVariable(variableID, set, AnimationCurve.Linear(0f, 1f, 1f, 1f));

            if (variable == null) return false;
            if (variable.ValueType != ADVariable.EVarType.Curve) return false;

            AnimationCurve curve = variable.GetCurve();
            bool changed = ADCurveField.Draw(ref curve, set, variableID, label ?? variableID, range, refreshPreview: false);
            variable.SetValue(curve);

            if (!changed) return false;

            AnimationDesignerWindow owner = AnimationDesignerWindow.DrawingWindow;

            if (owner)
            {
                owner.SampleCurrentAnimation();
                owner.Repaint();
            }

            SceneView.RepaintAll();

            return true;
        }




        private UnityEditor.SerializedObject _baseSO = null;


        public UnityEditor.SerializedObject baseSerializedObject
        {
            get
            {
                if (_baseSO == null || _baseSO.targetObject != this)
                {
                    _baseSO = new UnityEditor.SerializedObject(this);
                }

                return _baseSO;
            }
        }


        /// <summary> ! EDITOR ONLY ! USE #if UNITY_EDITOR ! Draw optional controls immediately before the module rename button </summary>
        public virtual void InspectorGUI_Toolbar(CustomModuleSet customModuleSet) { }

        /// <summary> ! EDITOR ONLY ! USE #if UNITY_EDITOR ! Tint the shared module blending controls </summary>
        public virtual Color InspectorGUI_BlendColor(CustomModuleSet customModuleSet) => Color.white;

        /// <summary> Base is checking Initialization! </summary>
        public virtual void InspectorGUI_Header(float animProgress, CustomModuleSet customModuleSet)
        {
            relevantSet = customModuleSet;
            CheckInitialization(customModuleSet);
        }

        /// <summary> [No need for base execution] Called only if GUIFoldable returns true </summary>
        public virtual void InspectorGUI_HeaderFoldown(CustomModuleSet customModuleSet)
        {

        }

        /// <summary> Base tries to display all ModuleVariables by default </summary>
        public virtual void InspectorGUI_ModuleBody(float progress, ADClipSettings_Main _anim_MainSet, AnimationDesignerSave s, ADClipSettings_CustomModules cModule, CustomModuleSet set)
        {
            for (int i = 0; i < set.ModuleVariables.Count; i++)
            {
                if (set.ModuleVariables[i].HideFlag) continue;
                set.ModuleVariables[i].DrawGUI();
            }
        }

        /// <summary> [No need for base execution] </summary>
        public virtual void SceneView_DrawSceneHandles(CustomModuleSet customModuleSet, float alphaAnimation = 1f, float progress = 0f)
        {
        }

        #endregion


        #region Global Modules Utilities

        public static List<Type> GetCustomModulesTypes()
        {
            Type baseType = typeof(ADCustomModuleBase);

            List<Type> types = new List<System.Type>();
            System.Reflection.Assembly[] assemblies = ADFUVH.GetCurrentAssemblies();

            foreach (Assembly assembly in assemblies)
            {
                try { types.AddRange(assembly.GetTypes().Where(t => !t.IsAbstract && baseType.IsAssignableFrom(t)).ToArray()); }
                catch (ReflectionTypeLoadException) { }
            }

            List<Type> myTypes = new List<Type>();
            for (int i = 0; i < types.Count; i++)
            {
                Type type = types[i];
                if (type == baseType) continue;
                if (type.IsNestedPrivate) continue;
                myTypes.Add(type);
            }

            return myTypes;
        }


        #endregion

    }

}
