using UnityEditor;

namespace SunfishCreations.Controller.Mobile.Editor
{
    /// <summary>Imports every texture in the Mobile Controls Sprites folder as a UI sprite.</summary>
    public class MobileControlSpriteImporter : AssetPostprocessor
    {
        // Found by GUID so the folder can be moved with the rest of the package.
        private const string SpritesFolderGuid = "f21a287b71fab6e4a9e07e98d1145407";

        /// <summary>Current path of the Mobile Controls Sprites folder, or an empty string if it is missing.</summary>
        private static string SpritesFolder => AssetDatabase.GUIDToAssetPath(SpritesFolderGuid);

        private void OnPreprocessTexture()
        {
            string spritesFolder = SpritesFolder;
            if (string.IsNullOrEmpty(spritesFolder) || !assetPath.StartsWith(spritesFolder))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }
    }
}
