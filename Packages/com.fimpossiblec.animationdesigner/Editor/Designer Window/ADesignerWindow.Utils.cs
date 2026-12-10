using FimpossibleC.AnimationDesignerInternal;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FimpossibleC.AnimationDesigner
{
    public partial class AnimationDesignerWindow : EditorWindow
    {

        #region Helper utils


        bool _utilTip_humanoidExportInfoTipDispl = false;
        bool _utilTip_displayArmSetupInfo = false;
        float _utilTip_humanoidExportInfoTipElapsed = 0f;

        void UtilsUpdate()
        {
            if( _utilTip_humanoidExportInfoTipDispl ) _utilTip_humanoidExportInfoTipElapsed += dt;
        }


        #endregion


        #region GUI Utils



        /// <summary> Use code like: AddEditorEvent(() => { your code });</summary>
        public static void AddEditorEvent( System.Action ac )
        {
            if (DrawingWindow) DrawingWindow.QueueEditorEvent(ac);
        }

        readonly List<System.Action> EditorEvents = new List<System.Action>();

        internal void QueueEditorEvent(System.Action action) => EditorEvents.Add(action);

        public void UseEditorEvents()
        {
            if (EditorEvents.Count == 0) return;

            try
            {
                for( int i = 0; i < EditorEvents.Count; i++ )
                {
                    if( EditorEvents[i] != null ) EditorEvents[i].Invoke();
                }
            }
            catch( System.Exception e )
            {
                UnityEngine.Debug.Log( "[Animation Designer Editor Events] Some error occured when executing editor event!" );
                UnityEngine.Debug.LogException( e );
            }

            EditorEvents.Clear();

            if (S) S._SetDirty();
        }


        public void AddDampReferencesEvent( bool preDamp = false )
        {
            preDamp = false;
            if( preDamp ) if( ProjectFileSave ) ProjectFileSave.DampSessionSkeletonReferences();

            QueueEditorEvent( () =>
            {
                if( preDamp == false ) if( ProjectFileSave ) ProjectFileSave.DampSessionSkeletonReferences();
                _switchingReferences = true;
                ProjectFileSave = null;
                _latest_DisplaySave = null;
                _latest_ProjectFileSave = null;
                _latest_SceneObj = null;
                latestAnimator = null;
                _validated_anim = null;
                _toSet_triedLoadFromDrafts = null;
                _serializationChanges = true;
            } );
        }


        void GizmosSwitchButton()
        {
            Texture icon = ShowSkeletonGizmos ? ADGUIResources.Tex_Gizmos : ADGUIResources.Tex_GizmosOff;

            if (!GUILayout.Button(new GUIContent(icon, "Show skeleton gizmos in linked Animation Designer windows"), ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(20))) return;

            Transport.drawGizmos = !ShowSkeletonGizmos;
            RepaintGizmoViews();
        }


        void FocusModeSwitchButton()
        {
            DebugBarIconsCall?.Invoke(this);

            Texture gizm = ADGUIResources.Tex_AB;

            int wid = 24;
            if( sectionFocusMode )
            {
                GUI.backgroundColor = new Color( 0.2f, 1f, 0.2f, 1f );
                GUI.color = new Color( 0.8f, 1f, 0.8f, 1f );
                wid = 50;
            }

            if( GUILayout.Button( new GUIContent( gizm, "Hiding some gui panels to focus on the design process" ), ADGUIResources.ButtonStyle, GUILayout.Width( wid ), GUILayout.Height( 20 ) ) ) sectionFocusMode = !sectionFocusMode;
            GUI.color = preGuiC;
            GUI.backgroundColor = preBG;
        }


        void GizmosModsButton()
        {
            Color previousColor = GUI.color;

            if (!ShowModifierGizmos) GUI.color = previousColor * 0.7f;
            bool clicked = GUILayout.Button(new GUIContent(ADGUIResources.Tex_Bone, "Show modifier gizmos in linked Animation Designer windows"), ADGUIResources.ButtonStyle, GUILayout.Width(24), GUILayout.Height(20));
            GUI.color = previousColor;

            if (!clicked) return;

            Transport.drawModsGizmos = !ShowModifierGizmos;
            RepaintGizmoViews();
        }


        public static void DrawSelectorGUI<T>(List<T> elements, ref int selection, float viewPaddingWidth = 18, float? maxWidth = null, int? deselectIndex = -1, bool addOption = false, System.Action<T> onRightClick = null) where T : INameAndIndex, new() => DrawSelectorGUI(elements, ref selection, viewPaddingWidth, maxWidth, deselectIndex, addOption, onRightClick, null);

        private static void DrawSelectorGUI<T>(List<T> elements, ref int selection, float viewPaddingWidth, float? maxWidth, int? deselectIndex, bool addOption, System.Action<T> onRightClick, System.Action onAdd) where T : INameAndIndex, new()
        {
            Color preC = GUI.backgroundColor;
            bool previousChanged = GUI.changed;
            bool addClicked = false;

            float cWidth = viewPaddingWidth;
            float width = maxWidth == null ? EditorGUIUtility.currentViewWidth : maxWidth.Value;

            GUILayout.BeginHorizontal();
            int column = 0;
            bool drawnAdd = false;

            for( int l = 0; l < elements.Count; l++ )
            {
                var toDraw = elements[l];

                GUIContent c = new GUIContent( toDraw.GetName );
                Vector2 guiSize = EditorStyles.miniButton.CalcSize( c );

                float maxWdth = width;
                if (addOption && column == 0) maxWdth -= 27;

                if (cWidth + guiSize.x + 8 > maxWdth)
                {
                    if( addOption && column == 0 )
                    {
                        drawnAdd = true;
                        GUILayout.FlexibleSpace();
                        GUI.backgroundColor = new Color( 0.7f, 1f, 0.8f, 1f );
                        addClicked = GUILayout.Button("+", GUILayout.Width(20));
                        GUI.backgroundColor = preC;
                        GUILayout.Space(5);
                    }

                    cWidth = viewPaddingWidth + guiSize.x + 8;
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    column += 1;
                }
                else
                {
                    cWidth += guiSize.x + 8;
                }

                if( selection == toDraw.GetIndex ) GUI.backgroundColor = new Color( 0f, 1f, 0f, toDraw.GUIAlpha );
                else GUI.backgroundColor = new Color( 1f, 1f, 1f, toDraw.GUIAlpha );

                if( GUILayout.Button( c, GUILayout.Width( guiSize.x + 8 ) ) )
                {
                    if (onRightClick != null && ADInspectorGUI.IsRightMouseButton())
                    {
                        onRightClick(toDraw);
                    }
                    else if( selection == toDraw.GetIndex )
                    {
                        if( deselectIndex != null ) selection = deselectIndex.Value;
                    }
                    else
                    {
                        EditorGUI.FocusTextInControl( "" );
                        selection = toDraw.GetIndex;
                    }
                }
            }

            if( addOption && column == 0 && !drawnAdd )
            {
                GUILayout.FlexibleSpace();
                GUI.backgroundColor = new Color( 0.7f, 1f, 0.8f, 1f );

                addClicked = GUILayout.Button("+", GUILayout.Width(20));
                GUI.backgroundColor = preC;
                GUILayout.Space(5);
            }

            GUILayout.EndHorizontal();

            GUI.backgroundColor = preC;

            bool elementsAdded = addClicked && onAdd == null;

            if (elementsAdded)
            {
                elements.Add(new T());
                selection = elements.Count - 1;
            }

            GUI.changed = previousChanged || elementsAdded;

            if (addClicked && onAdd != null) onAdd();
        }

        //static bool _expandCurves = false;
        static GUIContent _curvGC = null;

        /// <summary> Number of export keyframe intervals in one normalized curve time unit </summary>
        internal float GetNormalizedCurveSnap()
        {
            if (!KeyframeMode) return 0f;
            if (!TargetClip) return 0f;

            RefreshClipLengthModValues();
            RefreshKeyframeInterval();

            if (KeyframeInterval <= 0f) return 0f;

            return _play_mod_Length / KeyframeInterval;
        }

        public static void DrawCurve(ref AnimationCurve curve, string label = "", int width = 0, float startTime = 0f, float startValue = 0f, float endTime = 1f, float endValue = 1f, float r = 0f, float g = 1f, float b = 1f, float a = 1f, string tooltip = "", bool unboundedY = false, System.Action switchCurveView = null, AnimationUtility.TangentMode? newKeyInterpolation = null) => DrawCurve(ref curve, label, true, width, startTime, startValue, endTime, endValue, r, g, b, a, tooltip, unboundedY, switchCurveView, newKeyInterpolation);

        internal static void DrawCurve(ref AnimationCurve curve, string label, bool enablePlayback, int width = 0, float startTime = 0f, float startValue = 0f, float endTime = 1f, float endValue = 1f, float r = 0f, float g = 1f, float b = 1f, float a = 1f, string tooltip = "", bool unboundedY = false, System.Action switchCurveView = null, AnimationUtility.TangentMode? newKeyInterpolation = null, string curveName = null)
        {
            if( curve == null ) curve = new AnimationCurve();

            if( _curvGC == null ) _curvGC = new GUIContent();
            _curvGC.text = label;
            _curvGC.tooltip = tooltip;

            Event e = Event.current;

            Rect rect;
            if (switchCurveView != null)
            {
                rect = width < 1 ? EditorGUILayout.GetControlRect(false, 22f) : EditorGUILayout.GetControlRect(false, 22f, GUILayout.Width(width));
                rect.width -= 16f;
            }
            else
            {
                if (width < 1) rect = EditorGUILayout.GetControlRect();
                else rect = EditorGUILayout.GetControlRect(GUILayout.Width(width));
            }

            Rect curveRange = ADInlineCurveEditor.GetCurveRange(curve, new Rect(startTime, startValue, endTime - startTime, endValue - startValue));

            Rect curveClickRect = rect;

            if (!string.IsNullOrEmpty(_curvGC.text)) curveClickRect.xMin += EditorGUIUtility.labelWidth;
            if (DrawingWindow)
            {
                DrawingWindow.NotifyCurveFieldDrawn(curve);
                DrawingWindow.ScrubDefaultCurve(curve, curveClickRect, startTime, endTime);
                ADInlineCurveEditor.DrawCompactKeyDrag(curve, curveClickRect, curveRange, DrawingWindow.GetCurvePlaybackProgress(curve), newKeyInterpolation, DrawingWindow.EnableUndo ? DrawingWindow.S : null);
                DrawingWindow.CurveOptionsMenu(ref curve, curveClickRect, curveRange, newKeyInterpolation, enablePlayback, unboundedY, curveName ?? label);
            }

            #region Curve shortcuts

            if( DrawingWindow )
            {
                if( Event.current != null )
                {
                    if( e.type == EventType.MouseDown && curveClickRect.Contains( e.mousePosition ) )
                    {
                        if( e.button == 0 )
                        {
                            if( e.shift )
                            {
                                ADAnimationGenerateUtils.LoopCurve( ref curve, false, endTime );
                                e.Use();
                            }
                        }

                    }

                }
            }

            #endregion

            if (GUI.enabled && e.type == EventType.MouseDown && e.button == 0 && curveClickRect.Contains(e.mousePosition) && DrawingWindow)
            {
                AnimationDesignerWindow owner = DrawingWindow;
                AnimationCurve target = curve;
                e.Use();

                ADCurveEditorWindow.Open(owner, target, curveRange, edited => owner.QueueCurveEdit(target, edited), enablePlayback, interpolation: newKeyInterpolation, unboundedY: unboundedY, curveName: curveName ?? label);
            }

            Color color = new Color(r, g, b, a);
            curve = EditorGUI.CurveField(rect, _curvGC, curve, color, curveRange);
            ADInlineCurveEditor.DrawCompactKeyHints(curve, curveClickRect, curveRange, color);

            Rect timeline = new Rect(curveClickRect.x, curveClickRect.y + 2f, curveClickRect.width, curveClickRect.height - 4f);
            if (enablePlayback && DrawingWindow && drawGUIGosting) ADCurveTimeWindow.DrawPlaybackTime(timeline, DrawingWindow.GetCurvePlaybackProgress(curve), startTime, endTime);
            if (DrawingWindow) ADCurveTimeWindow.DrawEvaluationTime(timeline, curve, DrawingWindow.GetCurvePlaybackProgress(curve), startTime, endTime);

            if (DrawingWindow && switchCurveView != null)
            {
                Rect switchRect = new Rect(rect.xMax + 2f, rect.y + 2f, 14f, 18f);
                bool previousChanged = GUI.changed;

                if (GUI.Button(switchRect, new GUIContent(ADGUIResources.Tex_AB, "Switch to inline curve view"), EditorStyles.label)) switchCurveView();

                GUI.changed = previousChanged;
            }
        }

        int curveFieldScrubControl;

        /// <summary> Reserve Alt drag for playback before the native CurveField opens its popup </summary>
        void ScrubDefaultCurve(AnimationCurve curve, Rect rect, float start, float end)
        {
            int id = GUIUtility.GetControlID(FocusType.Keyboard, rect);
            Event evt = Event.current;

            if (curveFieldScrubControl != 0 && GUIUtility.hotControl != curveFieldScrubControl)
            {
                curveFieldScrubControl = 0;
                SetPreviewScrubbing(false);
            }

            if (GUI.enabled && evt.type == EventType.MouseDown && evt.button == 0 && evt.alt && rect.Contains(evt.mousePosition))
            {
                GUI.FocusControl(null);
                EditorGUIUtility.editingTextField = false;
                GUIUtility.keyboardControl = id;
                GUIUtility.hotControl = id;
                curveFieldScrubControl = id;
                SetPreviewScrubbing(true);
            }

            if (curveFieldScrubControl != id) return;

            if (evt.type == EventType.MouseDown || evt.type == EventType.MouseDrag)
            {
                float progress = Mathf.Lerp(start, end, Mathf.InverseLerp(rect.xMin, rect.xMax, evt.mousePosition.x));
                PreviewCurvePlaybackProgress(curve, progress);
                evt.Use();
            }
            else if ((evt.type == EventType.MouseUp && evt.button == 0) || (evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape))
            {
                GUIUtility.hotControl = 0;
                curveFieldScrubControl = 0;
                SetPreviewScrubbing(false);
                evt.Use();
            }
        }

        void CurveOptionsMenu(ref AnimationCurve curve, Rect r, Rect range, AnimationUtility.TangentMode? newKeyInterpolation, bool enablePlayback, bool unboundedY, string curveName)
        {

            if (ReferenceEquals(curve, pendingCurveEdit.PendingTarget) && ADInlineCurveEditor.ApplyPendingCurve(curve, pendingCurveEdit, EnableUndo ? S : null)) GUI.changed = true;

            Event e = Event.current;
            bool macControlClick = Application.platform == RuntimePlatform.OSXEditor && e.control && (e.button == 0 || e.button == 1);
            bool plainRightClick = e.button == 1 && !e.shift && !e.control && !e.command;
            bool contextButton = plainRightClick || macControlClick;

            // Consume the press without opening a popup; Unity sends ContextClick for the same gesture
            if (GUI.enabled && contextButton && r.Contains(e.mousePosition) && e.type == EventType.MouseDown) e.Use();

            bool contextClick = e.type == EventType.ContextClick && contextButton;

            if (GUI.enabled && contextClick && r.Contains(e.mousePosition))
            {
                e.Use();

                AnimationCurve targetCurve = curve;
                GenericMenu menu = new GenericMenu();
                void Apply(AnimationCurve edited) => QueueCurveEdit(targetCurve, edited);

                AddCurveMenuItems(menu, curve, range, GetCurvePlaybackProgress(curve), true, Apply, newKeyInterpolation: newKeyInterpolation);

                var uniform = ADInlineCurveEditor.GetUniformInterpolation(curve);

                void AddInterpolation(string label, AnimationUtility.TangentMode mode)
                {
                    menu.AddItem(new GUIContent("More/Set All Keys " + label), uniform == mode, () =>
                    {
                        AnimationCurve copy = CopyCurve(targetCurve);

                        for (int i = 0; i < copy.length; i++) ADInlineCurveEditor.SetKeyInterpolation(copy, i, mode);

                        Apply(copy);
                    });
                }

                AddInterpolation("Linear", AnimationUtility.TangentMode.Linear);
                AddInterpolation("Smooth", AnimationUtility.TangentMode.Auto);
                AddInterpolation("Step", AnimationUtility.TangentMode.Constant);
                AddInterpolation("Clamped Auto", AnimationUtility.TangentMode.ClampedAuto);
                ADCurveEditorWindow.AddDockableOption(menu, this, targetCurve, range, Apply, enablePlayback, newKeyInterpolation, unboundedY, curveName: curveName);

                menu.ShowAsContext();
            }
        }

        internal static void AddCurveMenuItems(GenericMenu menu, AnimationCurve curve, Rect range, float progress, bool showShortcuts, System.Action<AnimationCurve> apply, bool enableTimeOffset = true, AnimationUtility.TangentMode? newKeyInterpolation = null)
        {
            range = ADInlineCurveEditor.GetCurveRange(curve, range);
            ADCurveEditorWindow.AddStandardEditor(menu, DrawingWindow, curve, range, apply);
            ADInlineCurveEditor.AddRangeMenu(menu, curve, range);

            if (enableTimeOffset) ADCurveTimeWindow.AddMenu(menu, curve, range.xMin, range.xMax);
            menu.AddItem(new GUIContent(showShortcuts ? "Add Key in current animation time (CTRL+LMB)" : "Add Key in current animation time"), false, () =>
            {
                AnimationCurve copy = CopyCurve(curve);
                float time = Mathf.Clamp(progress, range.xMin, range.xMax);

                int index = ADInlineCurveEditor.AddPlaybackKey(copy, time, newKeyInterpolation);

                if (index < 0) return;

                apply(copy);
            });
            menu.AddItem(new GUIContent(showShortcuts ? "Loop Curve (SHIFT+LMB)" : "Loop Curve"), false, () =>
            {
                AnimationCurve copy = CopyCurve(curve);
                ADAnimationGenerateUtils.LoopCurve(ref copy, true, range.xMax);
                apply(copy);
            });

            menu.AddSeparator("");
            for (int i = 0; i <= 1; i++)
            {
                int value = i;
                menu.AddItem(new GUIContent("Reset To value " + value), false, () =>
                {
                    AnimationCurve copy = CopyCurve(curve);
                    Keyframe[] keys = copy.keys;

                    for (int k = 0; k < keys.Length; k++) keys[k].value = value;

                    copy.keys = keys;
                    apply(copy);
                });
            }
            menu.AddItem(new GUIContent("Set linear from 0 to 1"), false, () => apply(AnimationCurve.Linear(range.xMin, 0f, range.xMax, 1f)));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reverse Time"), false, () => apply(ADInlineCurveEditor.TransformCurve(curve, range, true, false)));
            menu.AddItem(new GUIContent("Inverse Values"), false, () => apply(ADInlineCurveEditor.TransformCurve(curve, range, false, false)));

            menu.AddSeparator("");
            menu.AddItem(new GUIContent(showShortcuts ? "Reduce Keys (Simplify)" : "Reduce Keys (Simplify)"), false, () =>
            {
                AnimationCurve copy = CopyCurve(curve);
                float tolerance = 0.01f;
                if (copy.length > 10) tolerance = 0.08f;
                else if (copy.length > 5) tolerance = 0.05f;

                apply(ADAnimationGenerateUtils.ReduceKeyframes(copy, tolerance));
            });

            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Copy Curve"), false, () => CopiedCurve = curve);
            if (CopiedCurve != null) menu.AddItem(new GUIContent("Paste Curve"), false, () => apply(CopyCurve(CopiedCurve)));
            else menu.AddDisabledItem(new GUIContent("Paste Curve"));
        }

        readonly ADInlineCurveEditor.FieldState pendingCurveEdit = new ADInlineCurveEditor.FieldState();

        void QueueCurveEdit(AnimationCurve target, AnimationCurve edited)
        {
            pendingCurveEdit.Owner = this;
            pendingCurveEdit.QueueCurve(target, edited);
        }

        static AnimationCurve _latestModCurveCopy = null;

        internal static AnimationCurve CopiedCurve
        {
            get => _latestModCurveCopy;
            set => _latestModCurveCopy = CopyCurve(value);
        }



        public static Rect DrawCurveProgressOnR( float progr, float rOffset = 150f, float widthCorrByFieldAndPadding = 60f, Rect? rect = null, float yOff = 0f, float linesUp = 0 )
        {
            return DrawCurveProgress( progr, DrawingWindow.position.width - rOffset, widthCorrByFieldAndPadding, rect, yOff, linesUp );
        }

        public static Rect DrawCurveProgress( float progr, float xOffByLabel = 150f, float widthCorrByFieldAndPadding = 60f, Rect? rect = null, float yOff = 0f, float linesUp = 0 )
        {
            if( !drawGUIGosting ) return new Rect();

            Color preC = GUI.color;

            Rect r = rect == null ? GUILayoutUtility.GetLastRect() : rect.Value;
            Rect initRect = r;

            r.position += new Vector2( xOffByLabel, 0 );
            r.width -= xOffByLabel;
            r.width = r.width * progr;
            r.position -= new Vector2( 0, EditorGUIUtility.singleLineHeight * linesUp + yOff );

            float alph;
            if( progr < 0.04f ) alph = ( progr / 0.04f ) * 0.4f;
            else if( progr < 0.96f ) alph = 0.4f; else alph = ( ( 1 - progr ) / 0.04f ) * 0.4f;
            GUI.color = new Color( 0.4f, 1f, 0.4f, alph );
            GUI.Box( r, GUIContent.none );

            GUI.color = new Color( 1f, 0.29f, 0.29f, 0.6f );
            r.y += 2;
            r.height -= 4;
            r.x += r.width - 1;
            r.width = 1;
            GUI.DrawTexture( r, TexPixel );

            GUI.color = preC;
            GUI.Label(new Rect(r.x - 1f, r.y, 3f, r.height), ADCurveTimeWindow.PlaybackTimeTooltip, GUIStyle.none);

            return initRect;
        }

        static Texture TexPixel => ADGUIResources.FindIcon( "ADPackage/AD_Pixel" );


        public static Rect DrawSliderProgress( float progr, float xOffByLabel = 150f, float widthCorrByFieldAndPadding = 58f, Rect? rect = null, float yOff = 0f, float linesUp = 0 )
        {
            if (!drawGUIGosting) return new Rect();
            if (float.IsNaN(progr) || float.IsInfinity(progr)) return new Rect();

            Color preC = GUI.color;

            Rect r = rect == null ? GUILayoutUtility.GetLastRect() : rect.Value;
            Rect initRect = r;

            r.position += new Vector2( xOffByLabel, 0 );
            r.width -= xOffByLabel + widthCorrByFieldAndPadding;
            r.position -= new Vector2( 0, EditorGUIUtility.singleLineHeight * linesUp + yOff );
            GUI.color = new Color( 1f, 1f, 1f, 0.15f );

            // Ghost progress is decoration, not an interactive slider that can capture the mouse or shift control IDs
            if (Event.current.type == EventType.Repaint)
            {
                GUIStyle trackStyle = GUI.skin.horizontalSlider;
                GUIStyle thumbStyle = GUI.skin.horizontalSliderThumb;
                trackStyle.Draw(r, GUIContent.none, false, false, false, false);

                float thumbWidth = thumbStyle.fixedWidth != 0f ? thumbStyle.fixedWidth : thumbStyle.padding.horizontal;
                Rect contentRect = thumbStyle.margin.Remove(trackStyle.padding.Remove(r));

                Rect thumbRect = contentRect;
                thumbRect.x += Mathf.Clamp01(progr) * Mathf.Max(0f, r.width - trackStyle.padding.horizontal - thumbWidth);
                thumbRect.width = thumbWidth;
                thumbRect.height = thumbStyle.fixedHeight != 0f ? thumbStyle.fixedHeight : contentRect.height;

                thumbStyle.Draw(thumbRect, GUIContent.none, false, false, false, false);
            }
            GUI.color = preC;

            return initRect;
        }


        public static void DrawNullTweakGUI( ADArmatureLimb limb, int limbIndex )
        {
            if( DrawingWindow == null ) return;

            if( limb.HaveNullBones() )
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.HelpBox( "Your limb have undefined bones! It will not animate!", MessageType.Error );
                AnimationDesignerWindow owner = DrawingWindow;

                if (GUILayout.Button(" Go Tweak It ", GUILayout.Height(36)))
                {
                    owner.QueueEditorEvent(() =>
                    {
                        owner.Category = ECategory.Setup;
                        owner._sel_SetupDisplayLimb = limbIndex;
                    });
                }
                EditorGUILayout.EndHorizontal();
                GUILayout.Space( 3 );
            }
        }

        public static void LogCurve( AnimationCurve c )
        {
            if( c == null ) return;

            string report = "Curve.Length = " + c.length;

            for( int i = 0; i < c.length; i++ )
            {
                var key = c.keys[i];
                report += "\n";
                report += "[" + i + "] time: " + key.time + "  value: " + key.value;
                report += "  inTan: " + key.inTangent + "  outTan: " + key.outTangent;
                report += "  inWght: " + key.inWeight + "  outWght: " + key.outWeight;
                report += "  mode: " + key.weightedMode;
            }

            UnityEngine.Debug.Log( report );
        }


        #endregion


        #region Classes Utils

        public static float GetAmplified02Range( float enterValue, float amplifyAfter1UpTo2 = 5f )
        {
            if( enterValue <= 1f ) return enterValue;
            float a = ( 1f - enterValue );
            return enterValue + a * amplifyAfter1UpTo2;
        }

        public static AnimationCurve GetExampleCurve( float startTime = 0f, float endTime = 1f, float startValue = 0f, float midValues = 0.75f, float endValue = 0f )
        {
            AnimationCurve c = new AnimationCurve();

            c.AddKey( startTime, startValue );

            c.AddKey( Mathf.Lerp( startTime, endTime, 0.25f ), midValues );
            c.AddKey( Mathf.Lerp( startTime, endTime, 0.75f ), midValues * 1f );

            c.AddKey( endTime, endValue );

            c.SmoothTangents( 0, 0.5f );
            c.SmoothTangents( 1, 0.5f );
            c.SmoothTangents( 2, 0.5f );
            c.SmoothTangents( 3, 0.5f );

            return c;
        }




        /// <summary> Bake effective normalized curve values only when exporting, leaving source keys untouched </summary>
        internal static AnimationCurve CopyCurveForExport(AnimationCurve source, int samples)
        {
            ADCurveTime.Offset offset = ADCurveTime.Get(source);

            if (offset == null || offset.Seconds == 0f) return CopyCurve(source);

            samples = Mathf.Max(2, samples);
            Keyframe[] keys = new Keyframe[samples + 1];

            for (int i = 0; i <= samples; i++)
            {
                float time = i / (float)samples;
                keys[i] = new Keyframe(time, source.EvaluateWithTimeOffset(time));
            }

            AnimationCurve result = new AnimationCurve(keys);
            ADInlineCurveEditor.SetLinear(result);

            return result;
        }

        internal static AnimationCurve CopyCurve( AnimationCurve blendEvaluation )
        {
            if( blendEvaluation == null ) return null;
            AnimationCurve copy = new AnimationCurve( blendEvaluation.keys );
            copy.preWrapMode = blendEvaluation.preWrapMode;
            copy.postWrapMode = blendEvaluation.postWrapMode;
            ADCurveTime.Copy(blendEvaluation, copy);
            ADInlineCurveEditor.CopyCurveRange(blendEvaluation, copy);

            return copy;
        }


        #endregion


        #region Animator Get Clips Utils


        public static List<AnimationClip> GetAllClipsFrom( Animator anim )
        {
            List<AnimationClip> ClipDatas = new List<AnimationClip>();
            if( anim == null ) return ClipDatas;

            AnimatorController animContr = (AnimatorController)anim.runtimeAnimatorController;
            if( animContr == null ) return ClipDatas;

            for( int l = 0; l < animContr.layers.Length; l++ )
            {
                ChildAnimatorState[] animatorStates = animContr.layers[l].stateMachine.states;

                for( int i = 0; i < animatorStates.Length; i++ )
                {
                    AnimatorState animState = animatorStates[i].state;
                    if( animState.motion == null ) continue;

                    BlendTree bt = animState.motion as BlendTree;

                    if( bt == null )
                    {
                        AnimationClip clip = GetAnimationClip( anim.runtimeAnimatorController, animState.motion.name );
                        if( clip == null ) continue;
                        if( ClipDatas.Contains( clip ) == false ) ClipDatas.Add( clip );
                    }
                    else
                    {
                        var bClips = GetAllClipsFromBlendTree( anim, bt );
                        for( int b = 0; b < bClips.Count; b++ )
                        {
                            if( bClips[b] == null ) continue;
                            if( ClipDatas.Contains( bClips[b] ) == false ) ClipDatas.Add( bClips[b] );
                        }
                    }

                }


            }

            return ClipDatas;
        }

        public static AnimationClip GetAnimationClip( RuntimeAnimatorController animator, string name )
        {
            if( animator == null ) return null;
            foreach( var clip in animator.animationClips ) if( clip.name == name ) return clip;
            return null;
        }


        /// <summary>
        /// Get recursive clips from all sub blend trees
        /// </summary>
        public static List<AnimationClip> GetAllClipsFromBlendTree( Animator anim, BlendTree blendTree )
        {
            List<AnimationClip> clips = new List<AnimationClip>();
            if( anim == null ) return clips;
            if( anim.runtimeAnimatorController == null ) return clips;
            if( blendTree == null ) return clips;

            for( int i = 0; i < blendTree.children.Length; i++ )
            {
                if( blendTree.children[i].motion == null ) continue;

                BlendTree chBlendTree = blendTree.children[i].motion as BlendTree;
                if( chBlendTree != null )
                {
                    List<AnimationClip> chClips = GetAllClipsFromBlendTree( anim, chBlendTree );
                    foreach( var clp in chClips ) clips.Add( clp );
                }
                else
                {
                    clips.Add( GetAnimationClip( anim.runtimeAnimatorController, blendTree.children[i].motion.name ) );
                }
            }

            return clips;
        }


        public static string SaveClipPopup( bool rightMouseButton = false )
        {
            string lastPath = DrawingWindow.S ? DrawingWindow.S.GetExportDirectory() : "";

            if (string.IsNullOrEmpty(lastPath) && DrawingWindow.TargetClip)
                lastPath = Path.GetDirectoryName(AssetDatabase.GetAssetPath(DrawingWindow.TargetClip))?.Replace('\\', '/');

            if (!AnimationDesignerSave.IsValidExportDirectory(lastPath)) lastPath = "Assets";

            int ver = 0;
            if( DrawingWindow._anim_MainSet != null )
                if( DrawingWindow._anim_MainSet.SetIDHash != 0 )
                {
                    if( DrawingWindow._anim_MainSet != DrawingWindow.S.MainSetupsForClips[0] )
                    {
                        int v = 0;
                        for( int i = 0; i < DrawingWindow.S.MainSetupsForClips.Count; i++ )
                        {
                            if( DrawingWindow.S.MainSetupsForClips[i].settingsForClip == DrawingWindow._anim_MainSet.settingsForClip )
                            {
                                v += 1;
                                if( DrawingWindow.S.MainSetupsForClips[i] == DrawingWindow._anim_MainSet ) { ver = v; break; }
                            }
                        }
                    }
                }

            string verStr = "";
            if( DrawingWindow.ForceExportGeneric ) verStr = DrawingWindow.ExportLegacy ? " - Legacy" : " - Generic";
            if( ver > 0 ) verStr += " V" + ( ver );

            string clipName = DrawingWindow._anim_MainSet.AlternativeUsePrefix ? "Anim - " : "" + DrawingWindow._anim_MainSet.AlternativeName;
            if( string.IsNullOrWhiteSpace( DrawingWindow._anim_MainSet.AlternativeName ) ) clipName = DrawingWindow.TargetClip.name + " - Modified" + verStr;

            string filename = "";

            if( rightMouseButton )
            {
                filename = lastPath + "/" + clipName + ".anim";
            }
            else
                filename = EditorUtility.SaveFilePanelInProject( "Choose path to save animation clip file", clipName, "anim", "New Animation Clip Name", lastPath );

            //AnimationClip nClip = null;

            if( !string.IsNullOrEmpty( filename ) )
            {
                //filename = Path.GetFileNameWithoutExtension(filename);

                if( !string.IsNullOrEmpty( filename ) )
                {
                    try
                    {
                        if( filename != "" )
                        {
                            return filename;
                        }
                    }
                    catch( System.Exception )
                    {
                        Debug.LogError( "Something went wrong when creating animation clip file in your project." );
                    }

                }
            }

            return "";
        }


        #endregion


        #region Storage Utils

        Transform _validated_anim = null;

        /// <summary>
        /// Making sure if skeleton and limbs are prepared correctly
        /// </summary>
        private void ValidateSkeleton()
        {
            if( isReady == false ) return;
            if( Ar.BonesSetup.Count == 0 ) return;

            bool clipChanged = _validate_lastClipSwitch != TargetClip;

            if( latestAnimator != _validated_anim )
            {

                Ar.LatestAnimator = latestAnimator;

                var armatureBones = S.GetAllArmatureBonesList;
                bool forceReload = false;

                #region Check for limbs reload

                for( int l = 0; l < Limbs.Count; l++ )
                {
                    for( int b = 0; b < Limbs[l].Bones.Count; b++ )
                    {
                        var bone = Limbs[l].Bones[b];
                        if( bone.T != null )
                        {
                            if( armatureBones.Contains( bone.T ) == false ) forceReload = true;
                        }

                        if( forceReload ) break;
                    }

                    if( forceReload ) break;
                }

                #endregion

                if( forceReload )
                {
                    for( int l = 0; l < Limbs.Count; l++ ) Limbs[l].RefresTransformReferences( Ar );
                    S._SetDirty();
                }

                _validated_anim = latestAnimator;

                if (!clipChanged) RefreshClipSwitch(SelectedSetupHash);
            }

            if (clipChanged) OnClipSwitch();
        }


        private AnimationClip _validate_lastClipSwitch = null;
        private AnimationClipSettings _lastClipSettings = null;
        private bool _lastClipLooping = false;
        public void OnClipSwitch() => RefreshClipSwitch(0);

        void RefreshClipSwitch(int variantHash)
        {
            if (!TargetClip) return;

            SelectedSetupHash = variantHash;

            var main = S.GetSetupForClip( S.MainSetupsForClips, TargetClip, SelectedSetupHash );
            S.GetSetupForClip( S.ElasticnessSetupsForClips, TargetClip, SelectedSetupHash ).RefreshSetsWith( S );
            var modSet = S.GetSetupForClip( S.ModificatorsSetupsForClips, TargetClip, SelectedSetupHash );
            modSet.RefreshMods( S, main );
            modSet.RefreshTransformReferences( S );

            var ik = S.GetSetupForClip( S.IKSetupsForClips, TargetClip, SelectedSetupHash );
            for( int c = 0; c < ik.LimbIKSetups.Count; c++ ) ik.LimbIKSetups[c].RefreshMod( S, main );

            _validate_lastClipSwitch = TargetClip;

            if( TargetClip != null )
            {
                _lastClipSettings = AnimationUtility.GetAnimationClipSettings( TargetClip );
                _lastClipLooping = TargetClip.isLooping;

                if( _lastClipSettings != null )
                {
                    if( _lastClipSettings.loopBlend ) _lastClipLooping = true;
                    if( _lastClipSettings.loopTime ) _lastClipLooping = true;
                    if( TargetClip.legacy && TargetClip.wrapMode == WrapMode.Loop ) _lastClipLooping = true;
                }
            }
        }


        private List<TemporarySave> Temps = new List<TemporarySave>();

        public class TemporarySave
        {
            public Transform Anim;
            public AnimationDesignerSave Save;

            public TemporarySave( Transform anim, AnimationDesignerSave save )
            {
                Anim = anim;
                Save = save;
            }
        }

        public AnimationDesignerSave GetTempSaveFor( Transform anim )
        {
            for( int i = Temps.Count - 1; i >= 0; i-- )
            {
                if( Temps[i] == null || Temps[i].Anim == null )
                    Temps.RemoveAt( i );
                else
                    if( Temps[i].Save == null )
                    Temps[i].Save = CreateInstance<AnimationDesignerSave>();
            }

            for( int i = 0; i < Temps.Count; i++ )
                if( Temps[i].Anim == anim )
                    return Temps[i].Save;

            TemporarySave t = new TemporarySave( anim, CreateInstance<AnimationDesignerSave>() );
            Temps.Add( t );
            return t.Save;
        }

        #endregion


        #region Auto Detection Algorithms


        public void AutoDetection_Limbs()
        {
            if( latestAnimator == null ) return;

            int newLimbs = 0;

            bool rmb = false;
            if( Event.current != null ) if( Event.current.button == 1 ) rmb = true;

            ForceTPose(this);

            Transform rootT = latestAnimator;
            //if (!rmb) { if (S.Armature != null) if (S.Armature.RootBoneReference != null) if (S.Armature.RootBoneReference.TempTransform != null) rootT = S.Armature.RootBoneReference.TempTransform; }
            Transform pelvisT = null;
            if( S.Armature != null ) if( S.Armature.PelvisBoneReference != null ) pelvisT = S.Armature.PelvisBoneReference.TempTransform;

            ADSkeletonRecognize.SkeletonInfo info = new ADSkeletonRecognize.SkeletonInfo( rootT, rmb ? S.GetAllArmatureBonesList : null, pelvisT );

            if( info.Arms >= 2 )
            {
                for( int i = 0; i < info.ProbablyLeftArms.Count; i++ )
                {
                    ADArmatureLimb lArm = new ADArmatureLimb();
                    for( int b = 0; b < info.ProbablyLeftArms[i].Count; b++ )
                        lArm.Bones.Add( new ADBoneID( info.ProbablyLeftArms[i][b], latestAnimator.transform ) );
                    lArm.LimbType = ADArmatureLimb.ELimbType.Arm;
                    lArm.LimbName = "Left Arm";
                    if( lArm.Bones.Count > 0 ) { Limbs.Add( lArm ); newLimbs += 1; }
                }

                for( int i = 0; i < info.ProbablyRightArms.Count; i++ )
                {
                    ADArmatureLimb rArm = new ADArmatureLimb();
                    for( int b = 0; b < info.ProbablyRightArms[i].Count; b++ )
                        rArm.Bones.Add( new ADBoneID( info.ProbablyRightArms[i][b], latestAnimator.transform ) );
                    rArm.LimbName = "Right Arm";
                    rArm.LimbType = ADArmatureLimb.ELimbType.Arm;
                    if( rArm.Bones.Count > 0 ) { Limbs.Add( rArm ); newLimbs += 1; }
                }
            }


            if( info.SpineChainLength >= 3 )
            {
                ADArmatureLimb spn = new ADArmatureLimb();

                for( int b = 0; b < info.ProbablySpineChainShort.Count; b++ )
                {
                    if( info.ProbablySpineChainShort[b] == latestAnimator.transform ) continue;
                    if( latestAnimator.transform.childCount > 0 ) if( info.ProbablySpineChainShort[b] == latestAnimator.transform.GetChild( 0 ) ) continue;
                    spn.Bones.Add( new ADBoneID( info.ProbablySpineChainShort[b], latestAnimator.transform ) );
                }

                spn.LimbType = ADArmatureLimb.ELimbType.Spine;
                spn.LimbName = "Spine";
                spn.ExecuteFirst = true;
                spn.CheckComponentsBlendingInitialization( true );

                if( spn.Bones.Count > 0 ) { Limbs.Add( spn ); newLimbs += 1; }
            }

            if( info.Legs >= 2 )
            {
                for( int i = 0; i < info.ProbablyLeftLegs.Count; i++ )
                {
                    ADArmatureLimb lLeg = new ADArmatureLimb();
                    for( int b = 0; b < info.ProbablyLeftLegs[i].Count; b++ )
                        lLeg.Bones.Add( new ADBoneID( info.ProbablyLeftLegs[i][b], latestAnimator.transform ) );
                    lLeg.LimbType = ADArmatureLimb.ELimbType.Leg;
                    lLeg.LimbName = "Left Leg";
                    if( lLeg.Bones.Count > 0 ) { Limbs.Add( lLeg ); newLimbs += 1; }
                }

                for( int i = 0; i < info.ProbablyRightLegs.Count; i++ )
                {
                    ADArmatureLimb rLeg = new ADArmatureLimb();
                    for( int b = 0; b < info.ProbablyRightLegs[i].Count; b++ )
                        rLeg.Bones.Add( new ADBoneID( info.ProbablyRightLegs[i][b], latestAnimator.transform ) );
                    rLeg.LimbType = ADArmatureLimb.ELimbType.Leg;
                    rLeg.LimbName = "Right Leg";
                    if( rLeg.Bones.Count > 0 ) { Limbs.Add( rLeg ); newLimbs += 1; }
                }
            }

            if( newLimbs > 0 )
            {
                for( int i = 0; i < Limbs.Count; i++ )
                {
                    Limbs[i].Index = i;
                    Limbs[i].RefresTransformReferences( Ar );
                }


                EditorUtility.DisplayDialog( "Set Up Limbs", "Algorithm found " + info.Legs + " legs and " + info.Arms + " arms in the skeleton and setted up " + Limbs.Count + " limbs, please review them if everything is correct!\n\nAlgorithm recognized model as: " + info.WhatIsIt, "Ok" );
            }
            else
                EditorUtility.DisplayDialog( "Couldn't detect bones", "Algorithm was uneable to find limbs in the current skeleton.", "Ok" );


            if( debugLogs )
            {
                UnityEngine.Debug.Log( "--- AUTO LIMBS DETECTION REPORT BELOW ---\n\n" + info.GetLog() );
            }
        }


        #endregion

    }

}
