using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Creates 16x16 placeholder tile art in Assets/Art/Tiles and one Tile asset per image, so the
    /// level loader can find them by name. Like the character art, an existing PNG is never
    /// overwritten: drop real art over a placeholder (same name, 16x16) and re-run Build All.
    ///
    /// Names: meadow_solid, cave_solid, castle_solid (the # tile per level theme), oneway (=),
    /// ladder (H), spikes (^), river (~), bounce (J), melting (I).
    /// </summary>
    public static class TileGenerator
    {
        public const string TilesRoot = "Assets/Art/Tiles";
        const int Size = 16;

        static readonly (string name, Tile.ColliderType collider)[] Specs =
        {
            ("meadow_solid", Tile.ColliderType.Grid),
            ("cave_solid", Tile.ColliderType.Grid),
            ("castle_solid", Tile.ColliderType.Grid),
            ("oneway", Tile.ColliderType.Grid),
            ("ladder", Tile.ColliderType.None),
            ("spikes", Tile.ColliderType.None),
            ("river", Tile.ColliderType.None),
            ("bounce", Tile.ColliderType.None),
            ("melting", Tile.ColliderType.None),
        };

        public static void Run()
        {
            EditorUtil.EnsureFolder(TilesRoot);

            int created = 0;
            foreach (var spec in Specs)
            {
                string pngPath = TilesRoot + "/" + spec.name + ".png";
                if (File.Exists(EditorUtil.FullPath(pngPath))) continue;
                WriteTexture(pngPath, spec.name);
                created++;
            }
            if (created > 0) AssetDatabase.Refresh();

            foreach (var spec in Specs)
            {
                string pngPath = TilesRoot + "/" + spec.name + ".png";
                ConfigureImporter(pngPath);
                CreateOrUpdateTile(spec.name, pngPath, spec.collider);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("TileGenerator: " + created + " placeholder tile image(s) created, " + Specs.Length + " tile asset(s) up to date.");
        }

        static void WriteTexture(string pngPath, string tileName)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = Pixel(tileName, x, y);

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(EditorUtil.FullPath(pngPath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        static void ConfigureImporter(string pngPath)
        {
            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer == null) return;

            bool upToDate = importer.textureType == TextureImporterType.Sprite
                            && importer.spriteImportMode == SpriteImportMode.Single
                            && Mathf.Approximately(importer.spritePixelsPerUnit, ArtCatalog.PixelsPerUnit)
                            && importer.filterMode == FilterMode.Point
                            && importer.textureCompression == TextureImporterCompression.Uncompressed
                            && !importer.mipmapEnabled
                            && importer.alphaIsTransparency;
            if (upToDate) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ArtCatalog.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        static void CreateOrUpdateTile(string tileName, string pngPath, Tile.ColliderType collider)
        {
            string assetPath = TilesRoot + "/" + tileName + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, assetPath);
            }

            tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
            tile.colliderType = collider;
            EditorUtility.SetDirty(tile);
        }

        // --- Placeholder drawing. y = 0 is the bottom row of the tile. ---

        static Color32 Rgb(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        static int Noise(int x, int y, int seed)
        {
            unchecked
            {
                return ((x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)) & 255;
            }
        }

        static Color32 Pixel(string tileName, int x, int y)
        {
            switch (tileName)
            {
                case "meadow_solid":
                    // Grass on top of a cookie-brown base.
                    if (y >= 13)
                    {
                        if (y == 13 && Noise(x, y, 1) < 90) return Rgb(176, 120, 70);
                        return y == 15 ? Rgb(140, 214, 110) : Rgb(96, 186, 84);
                    }
                    return Noise(x, y, 2) < 22 ? Rgb(146, 96, 54) : Rgb(176, 120, 70);

                case "cave_solid":
                {
                    int n = Noise(x, y, 3);
                    if (n < 30) return Rgb(120, 76, 54);
                    return n < 60 ? Rgb(64, 38, 28) : Rgb(88, 54, 38);
                }

                case "castle_solid":
                {
                    bool mortar = y % 8 == 0 || x == ((y / 8) % 2 == 0 ? 0 : 8);
                    if (mortar) return Rgb(205, 165, 70);
                    return Noise(x, y, 4) < 20 ? Rgb(250, 225, 130) : Rgb(245, 215, 110);
                }

                case "oneway":
                    // A 3-pixel wafer strip; the collider is the same 3 pixels (LevelLoader.OneWayThickness).
                    if (y < 13) return Clear;
                    if (y == 15) return Rgb(255, 215, 225);
                    return y == 14 ? Rgb(240, 190, 200) : Rgb(200, 140, 160);

                case "ladder":
                {
                    bool rail = x == 3 || x == 4 || x == 11 || x == 12;
                    if (rail) return (y / 4) % 2 == 0 ? Rgb(220, 50, 70) : Rgb(250, 245, 245);
                    bool rung = y % 5 == 2 && x >= 5 && x <= 10;
                    return rung ? Rgb(220, 50, 70) : Clear;
                }

                case "spikes":
                {
                    int height = 9 - Mathf.Abs(x % 5 - 2) * 3;
                    if (y >= height) return Clear;
                    bool tip = x % 5 == 2 && y == height - 1;
                    return tip ? Rgb(230, 250, 255) : Rgb(170, 220, 250);
                }

                case "river":
                    if (y > 12) return Clear;
                    if (y == 12) return x % 4 < 2 ? Rgb(130, 84, 60) : Rgb(96, 58, 40);
                    return Noise(x, y, 5) < 12 ? Rgb(60, 34, 24) : Rgb(96, 58, 40);

                case "bounce":
                {
                    float dx = (x - 7.5f) / 7f;
                    float dy = y / 8f;
                    if (dx * dx + dy * dy > 1f) return Clear;
                    bool shine = x >= 4 && x <= 6 && y >= 5 && y <= 6;
                    return shine ? Rgb(235, 190, 255) : Rgb(186, 92, 224);
                }

                case "melting":
                {
                    if (y >= 12) return Rgb(255, 243, 248);
                    if (y >= 10) return Rgb(250, 190, 215);
                    bool drip = Noise(x, 0, 6) < 100 && y >= 6 + Noise(x, 1, 7) % 3;
                    return drip ? Rgb(250, 190, 215) : Clear;
                }
            }
            return Clear;
        }
    }
}
