using System.Collections.Generic;
using System.IO;
using Tcherex.SepeSouls.Art;
using UnityEditor;
using UnityEngine;

namespace Tcherex.SepeSouls.EditorTools
{
    /// <summary>
    /// Gera a arte do ArtBook em PNG dentro de Assets/_Game/Art/Generated e configura a importação:
    /// sprite, 32 px por unidade, filtro Point, sem compressão e normal map como textura secundária.
    /// </summary>
    public static class ArtImporter
    {
        public const string Folder = "Assets/_Game/Art/Generated";

        public static Dictionary<string, Sprite> ImportAll()
        {
            Directory.CreateDirectory(Folder);
            var pieces = ArtBook.All();
            foreach (var piece in pieces)
            {
                WritePng(piece.Image, $"{Folder}/{piece.Name}.png");
                if (piece.Normal != null) WritePng(piece.Normal, $"{Folder}/{piece.Name}_n.png");
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var piece in pieces)
                    if (piece.Normal != null) ConfigureNormal($"{Folder}/{piece.Name}_n.png", piece.Tiled);
            }
            finally { AssetDatabase.StopAssetEditing(); }

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var piece in pieces) ConfigureSprite(piece);
            }
            finally { AssetDatabase.StopAssetEditing(); }

            var map = new Dictionary<string, Sprite>();
            foreach (var piece in pieces)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{piece.Name}.png");
                if (sprite == null) Debug.LogError($"[Tcherex] Sprite não importado: {piece.Name}");
                map[piece.Name] = sprite;
            }
            return map;
        }

        static void WritePng(PixelCanvas canvas, string path)
        {
            var tex = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(canvas.ToRgba32BottomUp());
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static void ConfigureNormal(string path, bool tiled)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            ti.textureType = TextureImporterType.NormalMap;
            ti.sRGBTexture = false;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        static void ConfigureSprite(ArtPiece piece)
        {
            string path = $"{Folder}/{piece.Name}.png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = U.PixelsPerUnit;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = piece.Tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(piece.PivotX, piece.PivotY);
            settings.spriteMeshType = piece.Tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteExtrude = piece.Tiled ? 0u : 1u;
            ti.SetTextureSettings(settings);

            if (piece.Normal != null)
            {
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{piece.Name}_n.png");
                ti.secondarySpriteTextures = new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } };
            }
            else
            {
                ti.secondarySpriteTextures = new SecondarySpriteTexture[0];
            }
            ti.SaveAndReimport();
        }

        public static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");
    }
}
