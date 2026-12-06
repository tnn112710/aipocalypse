using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Common.Editor
{
    /// <summary>
    /// Inspector for <see cref="SunfishWaterSurface"/>. Offers a one-click install of the underwater camera effect while
    /// any URP renderer in the project is still missing it.
    /// </summary>
    [CustomEditor(typeof(SunfishWaterSurface))]
    public class SunfishWaterSurfaceEditor : UnityEditor.Editor
    {
        private const string MissingEffectMessage = "The camera won't look underwater when it dips below this water until the underwater effect is added.";
        private const float ButtonSpacing = 4f;

        private static readonly GUIContent AddEffectLabel = new GUIContent("Add Underwater Effect",
            "URP: adds the Sunfish Underwater renderer feature to every URP renderer. HDRP: adds a global Sunfish Underwater custom pass volume to the scene. Built-in: adds a Sunfish Water Camera to the main camera. Anything already set up is left as it is.");

        /// <summary>Draws the default inspector plus the underwater effect install prompt when needed.</summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            IUnderwaterEffectInstaller installer = UnderwaterEffectInstallers.Current;
            if (installer == null || installer.IsInstalledEverywhere())
            {
                return;
            }

            GUILayout.Space(ButtonSpacing);
            EditorGUILayout.HelpBox(MissingEffectMessage, MessageType.Info);
            if (GUILayout.Button(AddEffectLabel))
            {
                installer.Install();
            }
        }
    }
}
