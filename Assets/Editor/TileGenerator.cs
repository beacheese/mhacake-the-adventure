using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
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
    /// ladder (H), spikes (^), river (~), bounce (J), melting (I), and the 45° slopes per theme:
    /// &lt;theme&gt;_slope_r (/ rising to the right) and &lt;theme&gt;_slope_l (\ rising to the left).
    ///
    /// Slope tiles use their sprite's physics shape as the collider. The shape is set to an exact
    /// triangle here (not traced from the pixels, which would give a staircase), so it merges into
    /// the same smooth solid collider as the # tiles. Real art for a slope keeps that triangle.
    /// </summary>
    public static class TileGenerator
    {
        public const string TilesRoot = "Assets/Art/Tiles";
        const int Size = 16;

        /// <summary>slope: 0 = not a slope, 1 = rises to the right (/), -1 = rises to the left (\).</summary>
        static readonly (string name, Tile.ColliderType collider, int slope)[] Specs =
        {
            ("meadow_solid", Tile.ColliderType.Grid, 0),
            ("cave_solid", Tile.ColliderType.Grid, 0),
            ("castle_solid", Tile.ColliderType.Grid, 0),
            ("meadow_slope_r", Tile.ColliderType.Sprite, 1),
            ("meadow_slope_l", Tile.ColliderType.Sprite, -1),
            ("cave_slope_r", Tile.ColliderType.Sprite, 1),
            ("cave_slope_l", Tile.ColliderType.Sprite, -1),
            ("castle_slope_r", Tile.ColliderType.Sprite, 1),
            ("castle_slope_l", Tile.ColliderType.Sprite, -1),
            ("oneway", Tile.ColliderType.Grid, 0),
            ("ladder", Tile.ColliderType.None, 0),
            ("spikes", Tile.ColliderType.None, 0),
            ("river", Tile.ColliderType.None, 0),
            ("bounce", Tile.ColliderType.None, 0),
            ("melting", Tile.ColliderType.None, 0),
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
                if (spec.slope != 0) ApplyTriangleOutline(pngPath, spec.slope > 0);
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

        /// <summary>
        /// Gives a slope sprite an exact right-triangle physics shape. Outline points are in pixels,
        /// measured from the centre of the sprite rect (that is how the Sprite Editor stores them).
        /// Does nothing when the shape is already right, so re-running Build All costs no reimport.
        /// </summary>
        static void ApplyTriangleOutline(string pngPath, bool risingRight)
        {
            var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
            if (importer == null) return;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
            {
                Debug.LogWarning("TileGenerator: could not edit the physics shape of " + pngPath);
                return;
            }
            provider.InitSpriteEditorDataProvider();

            SpriteRect[] rects = provider.GetSpriteRects();
            var outlines = provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            if (rects == null || rects.Length == 0 || outlines == null) return;

            float half = rects[0].rect.width / 2f;
            Vector2[] triangle = risingRight
                ? new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(half, half) }
                : new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(-half, half) };

            GUID id = rects[0].spriteID;
            List<Vector2[]> current = outlines.GetOutlines(id);
            if (current != null && current.Count == 1 && SameShape(current[0], triangle)) return;

            outlines.SetOutlines(id, new List<Vector2[]> { triangle });
            provider.Apply();
            importer.SaveAndReimport();
        }

        static bool SameShape(Vector2[] a, Vector2[] b)
        {
            if (a == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if ((a[i] - b[i]).sqrMagnitude > 0.0001f) return false;
            }
            return true;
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
            if (tileName.Contains("_slope_")) return SlopePixel(tileName, x, y);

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

        /// <summary>The theme's ground cut on the diagonal, with a lighter edge along the slope.</summary>
        static Color32 SlopePixel(string tileName, int x, int y)
        {
            string theme = tileName.Substring(0, tileName.IndexOf('_'));
            bool risingRight = tileName.EndsWith("_r");

            // How many pixels below the diagonal this pixel is (negative = above it, empty).
            int depth = risingRight ? x - y : (Size - 1 - x) - y;
            if (depth < 0) return Clear;

            if (theme == "meadow")
            {
                if (depth == 0) return Rgb(140, 214, 110);
                if (depth <= 2) return Rgb(96, 186, 84);
                return Pixel("meadow_solid", x, Mathf.Min(y, 12)); // cookie body, no grass band
            }

            if (depth == 0) return theme == "cave" ? Rgb(130, 84, 62) : Rgb(255, 235, 160);
            return Pixel(theme + "_solid", x, y);
        }
    }
}
