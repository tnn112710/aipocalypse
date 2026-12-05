using UnityEditor;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADCollectionUtils
    {

        #region GUI or Editor GUI Related

#if UNITY_EDITOR

#endif

        public static bool IsRightMouseButton()
        {
            if (UnityEngine.Event.current == null) return false;

            if (UnityEngine.Event.current.type == UnityEngine.EventType.Used)
                if (UnityEngine.Event.current.button == 1)
                    return true;

            return false;
        }

#if UNITY_EDITOR

#endif

#if UNITY_EDITOR

#endif

        #endregion

        #region Scriptable Related

        public static string lastPath = "";

#if UNITY_EDITOR

        /// <summary> Open the modal after the calling window has finished its IMGUI layout </summary>
        internal static void RequestRename(EditorWindow owner, UnityEngine.Object asset, string startNameIfNull = "", Action<string> onRenamed = null)
        {
            EditorApplication.delayCall += () =>
            {
                if (!owner) return;
                if (!ReferenceEquals(asset, null) && !asset) return;

                string name = ShowRenamePopup(owner.position, asset, startNameIfNull, true);

                if (!string.IsNullOrEmpty(name)) onRenamed?.Invoke(name);
            };
        }

        /// <summary> Shows a modal name prompt and returns an empty string when cancelled </summary>
        public static string RenamePopup(UnityEngine.Object asset, string startNameIfNull = "", bool assetDatabaseRename = true)
        {
            EditorWindow owner = EditorWindow.focusedWindow;
            Rect bounds = owner ? owner.position : EditorGUIUtility.GetMainWindowPosition();

            return ShowRenamePopup(bounds, asset, startNameIfNull, assetDatabaseRename);
        }

        private static string ShowRenamePopup(Rect ownerBounds, UnityEngine.Object asset, string startNameIfNull, bool assetDatabaseRename)
        {
            string result = "";

            RenamePopupWindow window = ScriptableObject.CreateInstance<RenamePopupWindow>();
            window.titleContent = new GUIContent(asset == null ? "Enter Name" : "Rename");
            window.wantsMouseMove = true;
            window.wantsMouseEnterLeaveWindow = true;
            // Keep the modal fixed so its native border does not request a resize cursor
            window.minSize = new Vector2(440f, 140f);
            window.maxSize = window.minSize;
            window.Name = asset == null ? startNameIfNull ?? "" : asset.name;
            window.Description = asset == null ? "Enter a name. This dialog does not create a file." : "Renames the existing object. No new file will be created.";
            window.ConfirmLabel = asset == null ? "OK" : "Rename";

            if (asset != null && assetDatabaseRename)
            {
                window.Description = "Renames the existing asset in its current folder. No new file will be created.";
                window.AssetPath = AssetDatabase.GetAssetPath(asset);
            }

            window.Confirm = newName =>
            {
                if (asset != null)
                {
                    if (assetDatabaseRename)
                    {
                        string path = AssetDatabase.GetAssetPath(asset);

                        if (string.IsNullOrEmpty(path)) return "The object has no asset path and cannot be renamed as a file.";
                        if (AssetDatabase.IsSubAsset(asset)) return "This object is a sub-asset. Its name cannot be changed by renaming the containing file.";

                        string error = AssetDatabase.RenameAsset(path, newName);

                        if (!string.IsNullOrEmpty(error)) return error;
                    }

                    asset.name = newName;

                    EditorUtility.SetDirty(asset);
                    AssetDatabase.SaveAssets();
                }

                result = newName;

                return "";
            };

            window.position = new Rect(ownerBounds.center - window.minSize * 0.5f, window.minSize);

#if UNITY_EDITOR_WIN
            window.CaptureOwnerWindow();
#endif

            try
            {
                window.ShowModalUtility();
            }
            finally
            {
                if (window != null) UnityEngine.Object.DestroyImmediate(window);
            }

            return result;
        }

        private class RenamePopupWindow : EditorWindow
        {
            public string Name;
            public string Description;
            public string ConfirmLabel;
            public string AssetPath;
            public Func<string, string> Confirm;

            private string error = "";
            private bool focusName = true;
            private KeyCode pendingShortcut = KeyCode.None;

#if UNITY_EDITOR_WIN
            private IntPtr ownerWindow;

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr GetActiveWindow();

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool IsWindow(IntPtr window);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool IsWindowEnabled(IntPtr window);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern bool EnableWindow(IntPtr window, bool enabled);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr SetActiveWindow(IntPtr window);

            public void CaptureOwnerWindow()
            {
                IntPtr activeWindow = GetActiveWindow();

                if (activeWindow == IntPtr.Zero) return;
                if (!IsWindowEnabled(activeWindow)) return;

                ownerWindow = activeWindow;
            }

            /// <summary> Enables the owner before destroying the modal window to avoid activating another application </summary>
            private void RestoreOwnerWindow()
            {
                if (ownerWindow == IntPtr.Zero) return;

                IntPtr owner = ownerWindow;
                ownerWindow = IntPtr.Zero;

                if (!IsWindow(owner)) return;

                EnableWindow(owner, true);
                SetActiveWindow(owner);
            }

            private void OnDisable()
            {
                RestoreOwnerWindow();
            }
#endif

            private void CloseDialog()
            {
#if UNITY_EDITOR_WIN
                RestoreOwnerWindow();
#endif

                Close();
            }

            private void OnGUI()
            {
                #region Keyboard Input

                Event currentEvent = Event.current;

                bool shortcutKey = currentEvent.keyCode == KeyCode.Escape || currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter;

                if (currentEvent.type == EventType.KeyDown && shortcutKey)
                {
                    pendingShortcut = currentEvent.keyCode;
                    currentEvent.Use();

                    return;
                }

                // Keep the dialog open until key release so the shortcut cannot reach the restored window
                if (currentEvent.type == EventType.KeyUp && shortcutKey)
                {
                    KeyCode releasedKey = currentEvent.keyCode;
                    currentEvent.Use();

                    if (pendingShortcut != releasedKey) return;

                    pendingShortcut = KeyCode.None;

                    if (releasedKey == KeyCode.Escape)
                    {
                        CloseDialog();

                        return;
                    }

                    if (GUI.enabled && !string.IsNullOrEmpty(Name.Trim())) ConfirmName();

                    return;
                }

                #endregion

                if (currentEvent.type == EventType.MouseMove || currentEvent.type == EventType.MouseEnterWindow) Repaint();

                EditorGUIUtility.AddCursorRect(new Rect(0f, 0f, position.width, position.height), MouseCursor.Arrow);

                EditorGUILayout.BeginVertical(ADGUIResources.BGInBoxStyle);
                GUILayout.Space(8f);
                EditorGUILayout.LabelField("Rename", ADGUIResources.HeaderStyle);
                //if (!string.IsNullOrEmpty(AssetPath)) EditorGUILayout.LabelField(new GUIContent(AssetPath, AssetPath), EditorStyles.miniLabel);
                GUILayout.Space(8f);
                GUI.SetNextControlName("RenameName");
                EditorGUI.BeginChangeCheck();
                Name = EditorGUILayout.TextField("New name", Name);

                if (EditorGUI.EndChangeCheck()) error = "";

                if (focusName && currentEvent.type == EventType.Repaint)
                {
                    EditorGUI.FocusTextInControl("RenameName");
                    focusName = false;
                }

                if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);

                GUILayout.FlexibleSpace();
                EditorGUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                bool cancelClicked = GUILayout.Button("Cancel");
                bool previousEnabled = GUI.enabled;

                GUI.enabled = previousEnabled && !string.IsNullOrEmpty(Name.Trim());
                bool confirmClicked = GUILayout.Button(ConfirmLabel);
                GUI.enabled = previousEnabled;

                EditorGUILayout.EndHorizontal();
                GUILayout.Space(8f);
                EditorGUILayout.EndVertical();

                if (cancelClicked)
                {
                    CloseDialog();

                    return;
                }

                if (confirmClicked) ConfirmName();
            }

            private void ConfirmName()
            {
                string newName = Name.Trim();

                if (string.IsNullOrEmpty(newName))
                {
                    error = "Enter a name.";

                    return;
                }

                if (newName == "." || newName == "..")
                {
                    error = "Enter a name other than a dot or two dots.";

                    return;
                }

                if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || newName.IndexOfAny(new char[] { '/', '\\' }) >= 0)
                {
                    error = "Enter a valid name without a folder path or invalid filename characters.";

                    return;
                }

                error = Confirm(newName);

                if (!string.IsNullOrEmpty(error)) return;

                CloseDialog();
            }
        }

        public static string GenerateScriptablePath(ScriptableObject reference, string exampleFilename = "", string playerPrefId = "LastFGenSaveDir")
        {
            if (lastPath == "")
            {
                if (EditorPrefs.HasKey(playerPrefId))
                {
                    lastPath = EditorPrefs.GetString(playerPrefId);
                    if (!System.IO.File.Exists(lastPath)) lastPath = Application.dataPath;
                }
                else lastPath = Application.dataPath;
            }

            string path = UnityEditor.EditorUtility.SaveFilePanelInProject("Generate Preset File", exampleFilename, "asset", "Enter name of file", lastPath);

            try
            {
                if (path != "")
                {
                    lastPath = System.IO.Path.GetDirectoryName(path);
                    EditorPrefs.SetString(playerPrefId, lastPath);
                    return path;
                }
            }
            catch (System.Exception)
            {
                Debug.LogError("Something went wrong when creating scriptable file in your project.");
            }

            return path;
        }
#endif

        #endregion

        #region Utilities

        public static void AdjustCount<T>(List<T> list, int targetCount, bool addNulls = false) where T : class, new()
        {
            if (list.Count == targetCount) return;

            if (list.Count < targetCount)
            {
                if (addNulls)
                {
                    while (list.Count < targetCount) list.Add(null);
                }
                else
                {
                    while (list.Count < targetCount) list.Add(new T());
                }
            }
            else
            {
                while (list.Count > targetCount) list.RemoveAt(list.Count - 1);
            }

            //if (list.Count < targetCount)
            //{
            //    for (int i = 0; i < targetCount - list.Count; i++)
            //    {
            //        if (addNulls)
            //            list.Add(null);
            //        else
            //            list.Add(new T());
            //    }
            //}
            //else
            //{
            //    for (int i = 0; i < list.Count - targetCount; i++)
            //    {
            //        list.RemoveAt(list.Count - 1);
            //    }
            //}
        }

#if UNITY_EDITOR

#endif

        #region Other Editor Related

#if UNITY_EDITOR

#endif

        #endregion

        #endregion

    }

    #region Prefab Helper

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    /// <summary>
    /// Class helping drawing prefabs inside inspector window and referencing to them by ADCollectionUtils
    /// </summary>
    [System.Serializable]
    public class ADPrefabReference
    {

#if UNITY_6000_4_OR_NEWER
        EntityId eid;
#else

#endif

    }

    #endregion

}
