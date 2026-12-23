using UnityEditor;
using UnityEngine;

public sealed class AgedPaperCardImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        bool card = assetPath == "Assets/Resources/UI/aged-card.png";
        bool brush = assetPath == "Assets/Resources/UI/brush-primary.png" ||
            assetPath == "Assets/Resources/UI/brush-secondary.png";
        if (!card && !brush) return;
        var texture = (TextureImporter)assetImporter;
        texture.npotScale = TextureImporterNPOTScale.None;
        if (brush)
        {
            texture.textureType = TextureImporterType.Default;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = false;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.maxTextureSize = 2048;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        texture.textureType = TextureImporterType.Sprite;
        texture.spriteImportMode = SpriteImportMode.Single;
        texture.spriteBorder = new Vector4(96, 96, 96, 96);
        texture.spritePixelsPerUnit = 100;
        texture.alphaIsTransparency = true;
        texture.mipmapEnabled = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.maxTextureSize = 2048;
        texture.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
