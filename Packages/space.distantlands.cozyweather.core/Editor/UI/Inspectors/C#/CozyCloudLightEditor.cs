//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace DistantLands.Cozy.EditorScripts
{
    [CustomEditor(typeof(CozyCloudLight))]
    public class CozyCloudLightEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();

            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/space.distantlands.cozyweather.core/Editor/UI/Globals.uss"));

            Tooltip tooltip = new Tooltip("Volumes are disabled on the current style.", StatusType.Warning);
            if (!CozyPreferences.CurrentStyle.UseCloudsVolumetricPointLights)
                root.Add(tooltip);

            VisualElement operationSection = new VisualElement();
            operationSection.AddToClassList("section-bg");
            root.Add(operationSection);

            PropertyField color = new PropertyField();
            color.BindProperty(serializedObject.FindProperty("color"));
            operationSection.Add(color);

            PropertyField range = new PropertyField();
            range.BindProperty(serializedObject.FindProperty("range"));
            operationSection.Add(range);

            PropertyField intensity = new PropertyField();
            intensity.BindProperty(serializedObject.FindProperty("intensity"));
            operationSection.Add(intensity);

            return root;
        }
    }
}