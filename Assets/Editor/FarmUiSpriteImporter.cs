using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class FarmUiSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Textures/Resources/FarmUiSkin/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        var name = Path.GetFileNameWithoutExtension(assetPath);
        bool atlas = name == "Harvest" || name == "Kitchen" || name == "Dairy" || name == "Woodland" || name == "SupperClub" || name == "Pantry" || name == "Valley";
        importer.spriteImportMode = atlas ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = atlas || name == "OrchardCottage";
        if (importer.mipmapEnabled) importer.filterMode = FilterMode.Trilinear;
        if (name == "OrchardCottage") importer.maxTextureSize = 1024;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        if (name == "OrchardFrame")
        {
            importer.spritePixelsPerUnit = 210;
            importer.spriteBorder = new Vector4(258, 218, 258, 218);
        }
        else if (name == "Parchment") importer.spriteBorder = new Vector4(23, 13, 23, 13);
        else if (name.StartsWith("Button")) importer.spriteBorder = new Vector4(15, 9, 15, 9);
        else if (name == "Heading" || name == "Slot") importer.spriteBorder = new Vector4(12, 9, 12, 9);
    }
}

