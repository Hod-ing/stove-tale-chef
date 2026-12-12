using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class FarmUiSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/FarmUiSkin/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        var name = Path.GetFileNameWithoutExtension(assetPath);
        if (name == "Parchment") importer.spriteBorder = new Vector4(23, 13, 23, 13);
        else if (name.StartsWith("Button")) importer.spriteBorder = new Vector4(15, 9, 15, 9);
        else if (name == "Heading" || name == "Slot") importer.spriteBorder = new Vector4(12, 9, 12, 9);
    }
}

