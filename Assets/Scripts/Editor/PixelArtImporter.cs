using UnityEditor;
using UnityEngine;

namespace EMET.EditorTools
{
    /// <summary>
    /// Assets/Art/ 下的贴图统一：Sprite、Point、无压缩、PPU 16、无 mipmap。另按目录设轴心：
    ///   Characters/*_Sheet.png → Multiple（切片由 EMET/Import Art 按帧高切成正方形，轴心脚底中点）；
    ///   Props/S01_Study.png → 左上角（书房按 16 像素网格摆放）；
    ///   Tiles/** → 左下角（Tilemap 的 tileAnchor 设为 0,0，48×64 的书架模块也能直接放）。
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Art/";

        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot) || assetPath.StartsWith(ArtRoot + "Models/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.spritePixelsPerUnit = 16;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            // 星空点缀要在运行时盖印进程序纹理，需要可读
            ti.isReadable = assetPath.StartsWith(ArtRoot + "Sprites/Starfield/");

            if (IsSheet(assetPath))
            {
                ti.spriteImportMode = SpriteImportMode.Multiple;
                return;
            }
            ti.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (assetPath.EndsWith("/S01_Study.png")) { settings.spriteAlignment = (int)SpriteAlignment.TopLeft; }
            else if (assetPath.StartsWith(ArtRoot + "Tiles/")) { settings.spriteAlignment = (int)SpriteAlignment.BottomLeft; }
            else if (assetPath.StartsWith(ArtRoot + "Sprites/Props/")) { settings.spriteAlignment = (int)SpriteAlignment.BottomCenter; }
            else settings.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);
        }

        public static bool IsSheet(string path) =>
            path.StartsWith(ArtRoot + "Sprites/Characters/") && path.EndsWith("_Sheet.png");
    }
}
