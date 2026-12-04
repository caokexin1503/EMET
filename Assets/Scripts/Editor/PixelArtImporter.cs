using UnityEditor;
using UnityEngine;

namespace EMET.EditorTools
{
    /// <summary>
    /// Textures under Assets/Art/ are normalized: Sprite, Point, uncompressed, PPU 16, no mipmaps. Pivots are set by folder:
    ///   Characters/*_Sheet.png → Multiple (EMET/Import Art slices square frames by frame height, pivot at the bottom center);
    ///   Props/S01_Study.png → top-left (the study is placed on the 16 px grid);
    ///   Tiles/** → bottom-left (Tilemap tileAnchor is 0,0, so the 48×64 bookshelf modules can be placed directly).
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
            // Starfield accents are stamped into procedural textures at runtime, so they must be readable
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
