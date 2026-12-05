//  Distant Lands 2026
//  COZY: Stylized Weather 4
//  All code included in this file is protected under the Unity Asset Store Eula

using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace DistantLands.Cozy.EditorScripts
{
    [CustomEditor(typeof(CloudVolume))]
    public class CozyCloudVolumeEditor : Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();

            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/space.distantlands.cozyweather.core/Editor/UI/Globals.uss"));

            Tooltip tooltip = new Tooltip("Volumes are disabled on the current style.", StatusType.Warning);
            if (!CozyPreferences.CurrentStyle.UseCloudsVolumetricVolumes)
                root.Add(tooltip);

            VisualElement operationSection = new VisualElement();
            operationSection.AddToClassList("section-bg");
            root.Add(operationSection);

            PropertyField shape = new PropertyField();
            shape.BindProperty(serializedObject.FindProperty("shape"));
            operationSection.Add(shape);

            PropertyField operation = new PropertyField();
            operation.BindProperty(serializedObject.FindProperty("operation"));
            operationSection.Add(operation);

            PropertyField blend = new PropertyField();
            blend.BindProperty(serializedObject.FindProperty("blend"));
            operationSection.Add(blend);

            PropertyField order = new PropertyField();
            order.BindProperty(serializedObject.FindProperty("order"));
            operationSection.Add(order);

            PropertyField sdfTexture = new PropertyField();
            sdfTexture.BindProperty(serializedObject.FindProperty("sdfTexture"));
            sdfTexture.style.display = serializedObject.FindProperty("shape").intValue == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            operationSection.Add(sdfTexture);

            shape.RegisterValueChangeCallback(evt =>
            {
                sdfTexture.style.display = serializedObject.FindProperty("shape").intValue == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            });

            return root;
        }
    }
}