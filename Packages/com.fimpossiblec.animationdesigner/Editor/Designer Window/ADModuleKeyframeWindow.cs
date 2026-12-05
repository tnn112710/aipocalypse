using UnityEditor;
using UnityEngine;
using CustomModuleSet = FimpossibleC.AnimationDesigner.ADClipSettings_CustomModules.CustomModuleSet;

namespace FimpossibleC.AnimationDesigner
{
    public class ADModuleKeyframeWindow : ADExtendedTimelineWindow
    {
        const float TrackHeight = 46f;
        const float ContentHeight = TrackHeight + 18f;

        [SerializeField] AnimationDesignerWindow owner;
        [SerializeField] AnimationDesignerSave save;
        [SerializeField] AnimationClip clip;
        [SerializeField] int setupHash;
        [SerializeField] ADCustomModuleBase source;
        [SerializeField] int moduleIndex;
        [System.NonSerialized] CustomModuleSet module;

        float lastTime;

        internal static void AddMenuItem(GenericMenu menu, CustomModuleSet set)
        {
            menu.AddItem(new GUIContent("Show extended keyframe timeline"), false, () => Open(set));
            ADTimelineGUI.AddScrubPlaybackMenuItem(menu);
        }

        static void Open(CustomModuleSet set)
        {
            var save = set.OwnerSave;
            if (!save || !save.EditorOwner) return;

            var owner = save.EditorOwner;
            var modules = owner.CurrentTimelineModules;
            if (modules == null) return;

            int index = modules.CustomModules.IndexOf(set);
            if (index < 0) return;

            var windows = Resources.FindObjectsOfTypeAll<ADModuleKeyframeWindow>();
            var window = windows.Length > 0 ? windows[0] : CreateInstance<ADModuleKeyframeWindow>();

            window.owner = owner;
            window.save = save;
            window.clip = owner.TargetClip;
            window.setupHash = owner.SelectedSetupHash;
            window.source = set.ModuleReference;
            window.module = set;
            window.moduleIndex = index;
            window.titleContent = new GUIContent("AD Keys - " + set.GetName);

            if (windows.Length == 0) window.ShowAlongEditor(owner);
            else window.Focus();

            window.Repaint();
        }

        void OnEnable()
        {
            minSize = new Vector2(140f, ContentHeight);
            ValidateRange();
        }

        void Update()
        {
            if (!owner) return;

            float time = owner.ExtendedPlaybackDisplay.time;
            if (lastTime == time) return;

            lastTime = time;
            Repaint();
        }

        // Keep external key edits and Undo visible while the playhead is stationary
        void OnInspectorUpdate() => Repaint();

        bool ResolveModule()
        {
            if (!owner || !save || !source) return false;
            if (owner.S != save || owner.TargetClip != clip || owner.SelectedSetupHash != setupHash) return false;
            if (!owner.ExtendedPlaybackDisplay.available || !save.LatestAnimator) return false;

            var modules = owner.CurrentTimelineModules;
            if (modules == null || !save.CustomModuleSetupsForClips.Contains(modules)) return false;
            if (modules.SettingsForClip != clip || modules.SetIDHash != setupHash) return false;

            var list = modules.CustomModules;
            if (module == null)
            {
                if (moduleIndex < 0 || moduleIndex >= list.Count) return false;
                if (list[moduleIndex]?.ModuleReference != source) return false;

                module = list[moduleIndex];
            }
            else
            {
                moduleIndex = list.IndexOf(module);
                if (moduleIndex < 0 || module.ModuleReference != source) return false;
            }

            return true;
        }

        void OnGUI()
        {
            if (!ResolveModule())
            {
                GUI.Label(new Rect(0f, 0f, position.width, position.height), "Open a keyframe timeline from its module in Animation Designer.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            owner.HandlePlaybackShortcuts(this);
            float top = Mathf.Max(0f, (position.height - ContentHeight) * 0.5f);
            Rect viewport = new Rect(0f, top, position.width, TrackHeight);
            Rect background = new Rect(0f, 0f, viewport.width, viewport.height);

            bool pointerOutside = Event.current.type == EventType.MouseDown && !viewport.Contains(Event.current.mousePosition);

            GUI.BeginGroup(viewport);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && owner.Anim_MainSet.TurnOnModules && module.Enabled && !pointerOutside;
            module.Processor.DrawKeyframeTrack(module, save, owner, background, ADTimelineGUI.ModuleTrackRect(background, VisibleRange));
            GUI.enabled = previousEnabled;
            GUI.EndGroup();

            bool compact = viewport.width < 260f;
            float zoomWidth = compact ? 38f : 98f;
            Rect range = new Rect(4f, viewport.yMax + 2f, viewport.width - zoomWidth - 12f, 16f);
            Rect zoom = new Rect(range.xMax + 4f, range.y, zoomWidth, range.height);
            DrawZoomControls(range, zoom, compact);
        }
    }

    public partial class AnimationDesignerWindow
    {
        internal ADClipSettings_CustomModules CurrentTimelineModules => _anim_cModuleSet;
    }

}
