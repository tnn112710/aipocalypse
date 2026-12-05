using UnityEditor;

namespace FimpossibleC.AnimationDesigner
{
    internal static class ADPackageDirectories
    {
        internal const string BuiltInModules = "Packages/com.fimpossiblec.animationdesigner/Editor/Module Setups";

        internal static void Initialize(AnimationDesignerWindow window)
        {
            string path = "Assets";

            foreach (string folder in new string[] { "FImpossible Creations", "Editor", "ADesigner Saves Directory" })
            {
                if (!AssetDatabase.IsValidFolder(path + "/" + folder)) AssetDatabase.CreateFolder(path, folder);

                path += "/" + folder;
            }

            if (!window.BaseDirectory) window.BaseDirectory = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path);

            if (!AssetDatabase.IsValidFolder(path + "/Custom Module Setups")) AssetDatabase.CreateFolder(path, "Custom Module Setups");

            window.ModuleSetupsDirectory = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path + "/Custom Module Setups");
        }
    }

}
