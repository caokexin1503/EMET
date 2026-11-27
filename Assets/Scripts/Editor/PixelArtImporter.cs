using UnityEditor;
using UnityEngine;

namespace EMET.EditorTools
{
    /// <summary>Assets/Art/ 下的贴图统一：Sprite、Point、无压缩、PPU 16、无 mipmap。</summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") || assetPath.StartsWith("Assets/Art/Models/")) return;
            var ti = (TextureImporter)assetImporter;
            if (ti.importSettingsMissing)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
            }
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spritePixelsPerUnit = 16;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
        }
    }
}
