using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADGUIResources
    {
        /// Background Icons ----------------------------------------------------
        public static GUIStyle HeaderBoxStyle { get { if (__headerBoxStyle != null) return __headerBoxStyle; __headerBoxStyle = new GUIStyle(EditorStyles.helpBox); Texture2D bg = Resources.Load<Texture2D>("ADPackage/AD_HelpBox"); __headerBoxStyle.normal.background = bg; __headerBoxStyle.border = new RectOffset(6, 6, 6, 6); return __headerBoxStyle; } }
        private static GUIStyle __headerBoxStyle = null;

        private static GUIStyle GenerateButtonStyle(string bg, string hover, string press, int lr = 3, int ud = 2, bool stretchable = true)
        {
            var s = new GUIStyle(EditorStyles.label);
            s.fixedHeight = 0;
            s.imagePosition = ImagePosition.ImageLeft;
            s.alignment = TextAnchor.MiddleCenter;
            s.border = new RectOffset(lr, lr, ud, ud);
            s.padding = new RectOffset(1, 1, 3, 3);
            s.margin = new RectOffset(0, 0, 0, 0);

            s.stretchWidth = stretchable;
            s.stretchHeight = stretchable;

            s.normal.background = Resources.Load<Texture2D>(bg);
            s.hover.background = Resources.Load<Texture2D>(hover);
            s.focused.background = s.hover.background;
            s.active.background = Resources.Load<Texture2D>(press);
            return s;
        }

        public static GUIStyle ViewBoxStyle { get { if (__viewBoxStyle != null) return __viewBoxStyle; __viewBoxStyle = new GUIStyle(EditorStyles.helpBox); Texture2D bg = Resources.Load<Texture2D>("ADPackage/AD_ViewBox"); __viewBoxStyle.normal.background = bg; __viewBoxStyle.border = new RectOffset(6, 6, 6, 6); __viewBoxStyle.padding = new RectOffset(0, 0, 0, 5); return __viewBoxStyle; } }
        private static GUIStyle __viewBoxStyle = null;

        public static GUIStyle BGInBoxStyle { get { if (__inBoxStyle != null) return __inBoxStyle; __inBoxStyle = new GUIStyle(EditorStyles.helpBox); Texture2D bg = Resources.Load<Texture2D>("ADPackage/AD_InBox"); __inBoxStyle.normal.background = bg; __inBoxStyle.border = new RectOffset(4, 4, 4, 4); __inBoxStyle.padding = new RectOffset(8, 6, 5, 5); __inBoxStyle.margin = new RectOffset(0, 0, 0, 0); return __inBoxStyle; } }
        private static GUIStyle __inBoxStyle = null;
        public static GUIStyle BGInBoxStyleH { get { if (__inBoxStyleH != null) return __inBoxStyleH; __inBoxStyleH = new GUIStyle(EditorStyles.helpBox); Texture2D bg = Resources.Load<Texture2D>("ADPackage/AD_InBoxHighlight"); __inBoxStyleH.normal.background = bg; __inBoxStyleH.border = new RectOffset(4, 4, 4, 4); __inBoxStyleH.padding = new RectOffset(8, 6, 5, 5); __inBoxStyleH.margin = new RectOffset(0, 0, 0, 0); return __inBoxStyleH; } }
        private static GUIStyle __inBoxStyleH = null;

        public static GUIStyle BGInBoxBlankStyle { get { if (__inBoxBlankStyle != null) return __inBoxBlankStyle; __inBoxBlankStyle = new GUIStyle(); __inBoxBlankStyle.padding = BGInBoxStyle.padding; __inBoxBlankStyle.margin = BGInBoxStyle.margin; return __inBoxBlankStyle; } }
        private static GUIStyle __inBoxBlankStyle = null;

        public static GUIStyle ButtonStyle
        {
            get
            {
                if (__buttStyle != null) return __buttStyle;
                __buttStyle = GenerateButtonStyle("ADPackage/AD_Button", "ADPackage/AD_ButtonHover", "ADPackage/AD_ButtonPressed");
                return __buttStyle;
            }
        }

        private static GUIStyle __buttStyle = null;

        public static GUIStyle ButtonStyleR { get { if (__buttStyler != null) return __buttStyler; __buttStyler = new GUIStyle(ButtonStyle); __buttStyler.richText = true; return __buttStyler; } }
        private static GUIStyle __buttStyler = null;

        /// Text Styles ----------------------------------------------------
#if UNITY_2019_3_OR_NEWER
        public static GUIStyle HeaderStyle { get { if (__headerStyle != null) return __headerStyle; __headerStyle = new GUIStyle(EditorStyles.boldLabel); __headerStyle.richText = true; __headerStyle.padding = new RectOffset(0, 0, 0, 0); __headerStyle.margin = __headerStyle.padding; __headerStyle.alignment = TextAnchor.MiddleCenter; __headerStyle.active.textColor = Color.white; return __headerStyle; } }
        private static GUIStyle __headerStyle = null;

        public static GUIStyle HeaderStyleBig { get { if (__headerStyleBig != null) return __headerStyleBig; __headerStyleBig = new GUIStyle(HeaderStyle); __headerStyleBig.fontSize = 17; __headerStyleBig.fontStyle = FontStyle.Normal; return __headerStyle; } }
        private static GUIStyle __headerStyleBig = null;
#else

#endif

#if UNITY_2019_3_OR_NEWER
        public static GUIStyle FoldStyle { get { if (__foldStyle != null) return __foldStyle; __foldStyle = new GUIStyle(EditorStyles.boldLabel); __foldStyle.richText = true; __foldStyle.padding = new RectOffset(0, 0, 0, 0); __foldStyle.margin = __foldStyle.padding; __foldStyle.alignment = TextAnchor.MiddleLeft; __foldStyle.active.textColor = Color.white; return __foldStyle; } }
        private static GUIStyle __foldStyle = null;

        public static GUIStyle FoldStyleBig { get { if (__foldStyleBig != null) return __foldStyleBig; __foldStyleBig = new GUIStyle(FoldStyle); __foldStyleBig.fontSize = 16; __foldStyleBig.fontStyle = FontStyle.Normal; return __foldStyleBig; } }
        private static GUIStyle __foldStyleBig = null;
#else

#endif

        public static Texture2D Tex_GearSetup { get { if (__texSetup != null) return __texSetup; __texSetup = Resources.Load<Texture2D>("ADPackage/AD_GearSetup"); return __texSetup; } }
        private static Texture2D __texSetup = null;

        public static Texture2D Tex_Sliders { get { if (__texSld != null) return __texSld; __texSld = Resources.Load<Texture2D>("ADPackage/AD_Sliders"); return __texSld; } }
        private static Texture2D __texSld = null;

        public static Texture2D Tex_Add { get { if (__texAdd != null) return __texAdd; __texAdd = Resources.Load<Texture2D>("ADPackage/AD_Add"); return __texAdd; } }
        private static Texture2D __texAdd = null;

        public static Texture2D Tex_Expose { get { if (__texExpose != null) return __texExpose; __texExpose = Resources.Load<Texture2D>("ADPackage/AD_Expose"); return __texExpose; } }
        private static Texture2D __texExpose = null;

        public static Texture2D Tex_Tweaks { get { if (__texTweaks != null) return __texTweaks; __texTweaks = Resources.Load<Texture2D>("ADPackage/AD_Tweaks"); return __texTweaks; } }
        private static Texture2D __texTweaks = null;

        public static Texture2D Tex_Limits { get { if (__texLimts != null) return __texLimts; __texLimts = Resources.Load<Texture2D>("ADPackage/AD_Limits"); return __texLimts; } }
        private static Texture2D __texLimts = null;
        public static Texture2D Tex_ExportIcon { get { if (_texExportIc != null) return _texExportIc; _texExportIc = Resources.Load<Texture2D>("ADPackage/AD_Export"); return _texExportIc; } }
        private static Texture2D _texExportIc = null;
        public static Texture2D Tex_Load { get { if (__texLoadIc != null) return __texLoadIc; __texLoadIc = Resources.Load<Texture2D>("ADPackage/AD_Load"); return __texLoadIc; } }
        private static Texture2D __texLoadIc = null;

        public static Texture2D Tex_ArrowLeft { get { if (__texArrL != null) return __texArrL; __texArrL = Resources.Load<Texture2D>("ADPackage/AD_ArrowLeft"); return __texArrL; } }
        private static Texture2D __texArrL = null;
        public static Texture2D Tex_ArrowRight { get { if (__texArrR != null) return __texArrR; __texArrR = Resources.Load<Texture2D>("ADPackage/AD_ArrowRight"); return __texArrR; } }
        private static Texture2D __texArrR = null;

        public static Texture2D Tex_AB { get { if (__texAB != null) return __texAB; __texAB = Resources.Load<Texture2D>("ADPackage/AD_ABSwitch"); return __texAB; } }
        private static Texture2D __texAB = null;

        public static Texture2D Tex_Gizmos { get { if (__texGizm != null) return __texGizm; __texGizm = Resources.Load<Texture2D>("ADPackage/AD_Gizmos"); return __texGizm; } }
        private static Texture2D __texGizm = null;
        public static Texture2D Tex_GizmosOff { get { if (__texGizmOff != null) return __texGizmOff; __texGizmOff = Resources.Load<Texture2D>("ADPackage/AD_GizmosOff"); return __texGizmOff; } }
        private static Texture2D __texGizmOff = null;

        public static Texture2D Tex_Website { get { if (__texWeb != null) return __texWeb; __texWeb = Resources.Load<Texture2D>("ADPackage/AD_Website"); return __texWeb; } }
        private static Texture2D __texWeb = null;
        public static Texture2D Tex_Tutorials { get { if (__texTutorials != null) return __texTutorials; __texTutorials = Resources.Load<Texture2D>("ADPackage/AD_Tutorials"); return __texTutorials; } }
        private static Texture2D __texTutorials = null;
        public static Texture2D Tex_Default { get { if (__texDef != null) return __texDef; __texDef = Resources.Load<Texture2D>("ADPackage/AD_Default"); return __texDef; } }
        private static Texture2D __texDef = null;

        public static Texture2D Tex_Rectangle { get { if (__texRect != null) return __texRect; __texRect = Resources.Load<Texture2D>("ADPackage/AD_Rectangle"); return __texRect; } }
        private static Texture2D __texRect = null;
        public static Texture2D Tex_RightFold { get { if (__texRightFold != null) return __texRightFold; __texRightFold = Resources.Load<Texture2D>("ADPackage/AD_FoldRight"); return __texRightFold; } }
        private static Texture2D __texRightFold = null;

        public static Texture2D Tex_UpFold { get { if (__texUpFold != null) return __texUpFold; __texUpFold = Resources.Load<Texture2D>("ADPackage/AD_FoldUp"); return __texUpFold; } }
        private static Texture2D __texUpFold = null;
        public static Texture2D Tex_DownFold { get { if (__texDownFold != null) return __texDownFold; __texDownFold = Resources.Load<Texture2D>("ADPackage/AD_FoldDown"); return __texDownFold; } }
        private static Texture2D __texDownFold = null;

        public static Texture2D TexWaitIcon { get { if (__texWaitIcon != null) return __texWaitIcon; __texWaitIcon = Resources.Load<Texture2D>("ADPackage/AD_Wait"); return __texWaitIcon; } }
        private static Texture2D __texWaitIcon = null;
        public static Texture2D Tex_Random { get { if (__texRand != null) return __texRand; __texRand = Resources.Load<Texture2D>("ADPackage/AD_Random"); return __texRand; } }
        private static Texture2D __texRand = null;

        public static GUIContent GUIC_Info { get { if (__guicInfo != null) return __guicInfo; __guicInfo = new GUIContent(Tex_Info, "Click to display info dialog."); return __guicInfo; } }
        private static GUIContent __guicInfo = null;
        public static GUIContent GUIC_More { get { if (__guicMore != null) return __guicMore; __guicMore = new GUIContent(Tex_MoreMenu, "Click to display more options menu"); return __guicMore; } }
        private static GUIContent __guicMore = null;
        public static GUIContent GUIC_Remove { get { if (__guicRemv != null) return __guicRemv; __guicRemv = new GUIContent(Tex_Remove, "Click to remove element"); return __guicRemv; } }
        private static GUIContent __guicRemv = null;

        public static Texture2D Tex_Info { get { if (__texInfo != null) return __texInfo; __texInfo = Resources.Load<Texture2D>("ADPackage/AD_Info"); return __texInfo; } }
        private static Texture2D __texInfo = null;

        public static Texture2D Tex_Warning { get { if (__texWarning != null) return __texWarning; __texWarning = Resources.Load<Texture2D>("ADPackage/AD_Warning"); return __texWarning; } }
        private static Texture2D __texWarning = null;

        public static Texture2D Tex_Bone { get { if (__texBone != null) return __texBone; __texBone = Resources.Load<Texture2D>("ADPackage/AD_Bone"); return __texBone; } }
        private static Texture2D __texBone = null;

        public static Texture2D TexTargetingIcon { get { if (__texTargIcon != null) return __texTargIcon; __texTargIcon = Resources.Load<Texture2D>("ADPackage/AD_Target"); return __texTargIcon; } }
        private static Texture2D __texTargIcon = null;

        public static Texture2D TexBehaviourIcon { get { if (__texBehIcon != null) return __texBehIcon; __texBehIcon = Resources.Load<Texture2D>("ADPackage/AD_Behaviour"); return __texBehIcon; } }
        private static Texture2D __texBehIcon = null;

        public static Texture2D Tex_Debug { get { if (__texDebg != null) return __texDebg; __texDebg = Resources.Load<Texture2D>("ADPackage/AD_Debug"); return __texDebg; } }
        private static Texture2D __texDebg = null;
        public static Texture2D Tex_Customize { get { if (__texCstm != null) return __texCstm; __texCstm = Resources.Load<Texture2D>("ADPackage/AD_Customize"); return __texCstm; } }
        private static Texture2D __texCstm = null;
        public static Texture2D Tex_Refresh { get { if (__texRefresh != null) return __texRefresh; __texRefresh = Resources.Load<Texture2D>("ADPackage/AD_Refresh"); return __texRefresh; } }
        private static Texture2D __texRefresh = null;
        public static Texture2D Tex_MiniMotion { get { if (__texMiniMotion != null) return __texMiniMotion; __texMiniMotion = Resources.Load<Texture2D>("ADPackage/AD_MiniMotion"); return __texMiniMotion; } }
        private static Texture2D __texMiniMotion = null;

        public static Texture2D Tex_Curve { get { if (__texCurve != null) return __texCurve; __texCurve = Resources.Load<Texture2D>("ADPackage/AD_Curve"); return __texCurve; } }
        private static Texture2D __texCurve = null;
        public static Texture2D Tex_Remove { get { if (__texRemove != null) return __texRemove; __texRemove = Resources.Load<Texture2D>("ADPackage/AD_Remove"); return __texRemove; } }
        private static Texture2D __texRemove = null;
        public static Texture2D Tex_Drag { get { if (__texDrag != null) return __texDrag; __texDrag = Resources.Load<Texture2D>("ADPackage/AD_DragAndDrop"); return __texDrag; } }
        private static Texture2D __texDrag = null;
        public static Texture2D Tex_Rename { get { if (__texRename != null) return __texRename; __texRename = Resources.Load<Texture2D>("ADPackage/AD_Rename"); return __texRename; } }
        private static Texture2D __texRename = null;
        public static Texture2D Tex_Distance { get { if (__texDistanc != null) return __texDistanc; __texDistanc = Resources.Load<Texture2D>("ADPackage/AD_Distance"); return __texDistanc; } }
        private static Texture2D __texDistanc = null;
        public static Texture2D Tex_Movement { get { if (__texMovement != null) return __texMovement; __texMovement = Resources.Load<Texture2D>("ADPackage/AD_Movement"); return __texMovement; } }
        private static Texture2D __texMovement = null;
        public static Texture2D Tex_Rotation { get { if (__texRotation != null) return __texRotation; __texRotation = Resources.Load<Texture2D>("ADPackage/AD_Rotation"); return __texRotation; } }
        private static Texture2D __texRotation = null;

        public static Texture2D Tex_MoreMenu { get { if (__texMoreMnu != null) return __texMoreMnu; __texMoreMnu = Resources.Load<Texture2D>("ADPackage/AD_More"); return __texMoreMnu; } }
        private static Texture2D __texMoreMnu = null;
        public static Texture2D Tex_Preview { get { if (__texPrev != null) return __texPrev; __texPrev = Resources.Load<Texture2D>("ADPackage/AD_Preview"); return __texPrev; } }
        private static Texture2D __texPrev = null;

        public static Texture2D Tex_Anchor { get { if (__texAnchor != null) return __texAnchor; __texAnchor = Resources.Load<Texture2D>("ADPackage/AD_Anchor"); return __texAnchor; } }
        private static Texture2D __texAnchor = null;

        public static Texture2D Tex_Symmetry { get { if (__texSymm != null) return __texSymm; __texSymm = Resources.Load<Texture2D>("ADPackage/AD_Symmetry"); return __texSymm; } }
        private static Texture2D __texSymm = null;

        // Additional ----------------------------

        public static Texture2D Tex_SearchDirectory { get { if (__texSearchDir != null) return __texSearchDir; __texSearchDir = Resources.Load<Texture2D>("ADPackage/AD_SearchDirectory"); return __texSearchDir; } }

        private static Texture2D __texSearchDir = null;

        static Dictionary<string, Texture2D> _Icons = null;

        /// <summary> Loading texture and remembering reference in the dictionary </summary>
        public static Texture FindIcon(string path)
        {
            if (_Icons == null) _Icons = new Dictionary<string, Texture2D>();

            Texture2D iconTex = null;

            if (_Icons.TryGetValue(path, out iconTex))
            {
                if (iconTex == null) _Icons.Remove(path);
                else return iconTex;
            }

            if (iconTex == null)
            {
                iconTex = Resources.Load<Texture2D>(path);
                _Icons.Add(path, iconTex);
            }

            return iconTex;
        }

        public static string GetFoldSimbol(bool foldout = false, int size = 8, string hidden = "▲")
        {
            // ►
#if UNITY_2019_3_OR_NEWER

            if (EditorGUIUtility.isProSkin)
            {
                if (foldout) return "<size=" + size + "><color=#90909099>▼</color></size>";
                else
                    return "<size=" + size + "><color=#90909099>" + hidden + "</color></size>";
            }
            else
            {
                if (foldout) return "<size=" + (size) + "><color=#50505099>▼</color></size>";
                else
                    return "<size=" + (size) + "><color=#50505099>" + hidden + "</color></size>";
            }
#else

            if (EditorGUIUtility.isProSkin)
            {
                if (foldout) return "<size=" + (size + 2) + "><color=#80808088>▼</color></size>";
                else
                    return "<size=" + (size + 2) + "><color=#80808088>" + hidden + "</color></size>";
            }
            else
            {
                if (foldout) return "<size=" + (size + 2) + "><color=#50505099>▼</color></size>";
                else
                    return "<size=" + (size + 2) + "><color=#50505099>" + hidden + "</color></size>";
            }

#endif
        }

        public static string GetFoldSimbol(bool foldout, bool rightArrow)
        {
            if (foldout) { return "▼"; } else { if (rightArrow) return "►"; else return "▲"; }
        }

    }

}
