using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Sets the import settings of every PNG under Assets/Art by folder (spec §2a):
    /// <list type="bullet">
    /// <item>Sprites/ (characters, placeholder objects): strips of square frames, no gutter. The frame size is
    ///       read from each strip's own height, so it can differ per animation (a 192 px idle beside 128 px
    ///       placeholders); PPU stays 128, so a bigger frame is only more empty canvas, not a bigger character.
    ///       Characters get a bottom-centre pivot, Sprites/Objects a centre pivot.</item>
    /// <item>Tiles/: sheets of 128x128 cells with the 4 px gutter (Offset 4, Padding 8), centre pivot.</item>
    /// <item>Objects/: strips with the gutter (ArtSpecs.ObjectStrips) or single images with the pivot from OBJECTS.md.</item>
    /// <item>Deco/: single, bottom pivot. Items/ and UI/: single, centre pivot.</item>
    /// <item>Tiles/ladder.png: the drawn ladder, two slices (whole cell, and the part below a wafer), ArtSpecs.LadderSlices.</item>
    /// <item>Backgrounds/*_hd.png: single, PPU 64, Full Rect mesh.</item>
    /// <item>Backgrounds/&lt;set&gt;/*.png (DessertForest, Town, Castle; hand-drawn): single, PPU 115.2, Full Rect.</item>
    /// </list>
    /// Every sprite: PPU 128 (backgrounds 64 or 115.2), Bilinear, no compression, no mip maps, Clamp, max size 4096.
    /// Slices are named &lt;file&gt;_0, _1, ... left to right, top to bottom.
    /// Running it again only touches files whose settings are out of date.
    /// </summary>
    public static class SpriteImportSetup
    {
        const int MaxTextureSize = 4096;

        class Rule
        {
            public float ppu = ArtSpecs.SpritePpu;
            public bool multiple;
            public Vector2 pivot = ArtSpecs.Center;
            public bool fullRect;
            public bool physicsShape;

            // Multiple: square frames with no gutter, a grid of cells with the gutter, or listed slices.
            public bool squareStrip;
            public int cellWidth;
            public int cellHeight;
            public (Rect rect, Vector2 pivot)[] slices;

            /// <summary>The pivot of slice <paramref name="index"/> (listed slices have their own).</summary>
            public Vector2 PivotAt(int index) =>
                slices != null && index < slices.Length ? slices[index].pivot : pivot;
        }

        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(ArtSpecs.ArtRoot)) return;

            int changed = 0, total = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtSpecs.ArtRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png")) continue;

                Rule rule = RuleFor(path);
                if (rule == null) continue;
                total++;
                if (Configure(path, rule)) changed++;
            }

            Debug.Log("SpriteImportSetup: " + changed + " image(s) configured, " + (total - changed) + " already up to date.");
        }

        static Rule RuleFor(string path)
        {
            path = path.Replace('\\', '/');
            string file = Path.GetFileNameWithoutExtension(path);
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');

            // King Cheddar's hand-made frames (KingCheddar/KingCheddar/<anim>/ and KingCheddar_p2/<anim>/):
            // one 768x448 picture per file, PPU 128, bottom-centre pivot, never sliced or scaled down.
            if (ArtSpecs.IsBossFrame(path))
                return new Rule { pivot = ArtSpecs.Bottom };

            if (path.StartsWith(ArtCatalog.SpritesRoot + "/"))
            {
                bool isObject = folder.EndsWith("/Objects");
                return new Rule { multiple = true, squareStrip = true, pivot = isObject ? ArtSpecs.Center : ArtSpecs.Bottom };
            }

            if (folder == ArtSpecs.TilesFolder && file == ArtSpecs.LadderFile)
                return new Rule { multiple = true, slices = ArtSpecs.LadderSlices, fullRect = true };

            if (folder == ArtSpecs.TilesFolder)
                return new Rule { multiple = true, cellWidth = 128, cellHeight = 128, fullRect = true, physicsShape = true };

            if (folder == ArtSpecs.ObjectsFolder)
            {
                if (ArtSpecs.ObjectStrips.TryGetValue(file, out StripSpec strip))
                    return new Rule { multiple = true, cellWidth = strip.cellWidth, cellHeight = strip.cellHeight, pivot = strip.pivot };
                return new Rule { pivot = ArtSpecs.CenterPivotObjects.Contains(file) ? ArtSpecs.Center : ArtSpecs.Bottom };
            }

            // Deco and its set folders (Deco/Town): bottom-centre pivot. Tiled pieces need Full Rect.
            if (folder == ArtSpecs.DecoFolder || folder.StartsWith(ArtSpecs.DecoFolder + "/"))
                return new Rule { pivot = ArtSpecs.Bottom, fullRect = ArtSpecs.TiledDecoFiles.Contains(file) };
            if (folder == ArtSpecs.ItemsFolder || folder.StartsWith(ArtSpecs.UIFolder)) return new Rule();

            if (folder == ArtSpecs.BackgroundsFolder)
            {
                if (!file.EndsWith("_hd"))
                {
                    Debug.LogWarning("SpriteImportSetup: " + path + " is not an _hd background; only the _hd files are used (spec §2a).");
                    return null;
                }
                return new Rule { ppu = ArtSpecs.BackgroundPpu, fullRect = true };
            }

            // The team's hand-drawn sets, one subfolder each: one picture = one screen.
            if (folder.StartsWith(ArtSpecs.BackgroundsFolder + "/"))
                return new Rule { ppu = ArtSpecs.HandDrawnBackgroundPpu, fullRect = true };

            return null; // Panels and anything else: not handled yet.
        }

        static bool Configure(string path, Rule rule)
        {
            if (!EditorUtil.TryReadPngSize(path, out int width, out int height))
            {
                Debug.LogWarning("SpriteImportSetup: could not read " + path);
                return false;
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            string baseName = Path.GetFileNameWithoutExtension(path);
            List<Rect> frames = rule.multiple ? FrameRects(path, rule, width, height) : null;
            if (SettingsMatch(importer, rule) && (!rule.multiple || SlicesMatch(importer, frames, rule, baseName))) return false;

            // Phase 1: texture settings.
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = rule.multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = rule.ppu;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = MaxTextureSize; // backgrounds are 2560 px wide; the default 2048 would shrink them

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = rule.fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsShape = rule.physicsShape;
            if (!rule.multiple)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = rule.pivot;
            }
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            if (!rule.multiple) return true;

            // Phase 2: slice, keeping the sprite ids of frames that already existed.
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            ISpriteEditorDataProvider provider = GetProvider(importer);
            SpriteRect[] oldRects = provider.GetSpriteRects();

            var rects = new SpriteRect[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                string frameName = baseName + "_" + i;
                SpriteRect rect = oldRects.FirstOrDefault(r => r.name == frameName);

                // A renamed file (old_idle.png -> new_idle.png) keeps the ids of its frames by index.
                if (rect == null && i < oldRects.Length && !oldRects[i].name.StartsWith(baseName + "_")) rect = oldRects[i];
                if (rect == null) rect = new SpriteRect { spriteID = GUID.Generate() };
                rect.name = frameName;
                rect.rect = frames[i];
                rect.alignment = SpriteAlignment.Custom;
                rect.pivot = rule.PivotAt(i);
                rects[i] = rect;
            }

            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        /// <summary>Frame rectangles in texture pixels (y = 0 is the bottom row), in slice order.</summary>
        static List<Rect> FrameRects(string path, Rule rule, int width, int height)
        {
            var rects = new List<Rect>();

            if (rule.slices != null)
            {
                foreach (var slice in rule.slices)
                {
                    if (slice.rect.xMax > width || slice.rect.yMax > height)
                        Debug.LogWarning("SpriteImportSetup: " + path + " (" + width + "x" + height + ") is smaller than its slice " + slice.rect + ".");
                    rects.Add(slice.rect);
                }
                return rects;
            }

            if (rule.squareStrip)
            {
                if (width % height != 0)
                    Debug.LogWarning("SpriteImportSetup: " + path + " is " + width + "x" + height + ". Frames must be squares, so the width should be a multiple of the height.");
                int count = Mathf.Max(1, width / height);
                for (int i = 0; i < count; i++) rects.Add(new Rect(i * height, 0, height, height));
                return rects;
            }

            int strideX = rule.cellWidth + 2 * ArtSpecs.Gutter;
            int strideY = rule.cellHeight + 2 * ArtSpecs.Gutter;
            int columns = width / strideX;
            int rows = height / strideY;
            if (columns * strideX != width || rows * strideY != height)
                Debug.LogWarning("SpriteImportSetup: " + path + " (" + width + "x" + height + ") is not a whole number of " +
                                 rule.cellWidth + "x" + rule.cellHeight + " cells with a 4 px gutter.");

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    float x = ArtSpecs.Gutter + column * strideX;
                    float y = height - ArtSpecs.Gutter - rule.cellHeight - row * strideY;
                    rects.Add(new Rect(x, y, rule.cellWidth, rule.cellHeight));
                }
            }
            return rects;
        }

        static ISpriteEditorDataProvider GetProvider(TextureImporter importer)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            return provider;
        }

        static bool SettingsMatch(TextureImporter importer, Rule rule)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            bool common = importer.textureType == TextureImporterType.Sprite
                          && importer.spriteImportMode == (rule.multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single)
                          && Mathf.Approximately(importer.spritePixelsPerUnit, rule.ppu)
                          && importer.filterMode == FilterMode.Bilinear
                          && importer.textureCompression == TextureImporterCompression.Uncompressed
                          && !importer.mipmapEnabled
                          && importer.wrapMode == TextureWrapMode.Clamp
                          && importer.alphaIsTransparency
                          && importer.maxTextureSize == MaxTextureSize
                          && settings.spriteMeshType == (rule.fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight)
                          && settings.spriteGenerateFallbackPhysicsShape == rule.physicsShape;
            if (!common || rule.multiple) return common;

            return settings.spriteAlignment == (int)SpriteAlignment.Custom
                   && (settings.spritePivot - rule.pivot).sqrMagnitude < 0.0001f;
        }

        /// <summary>Same frame rectangles, pivots and slice names (&lt;file&gt;_0, _1, ...; a renamed file gets its slices renamed).</summary>
        static bool SlicesMatch(TextureImporter importer, List<Rect> frames, Rule rule, string baseName)
        {
            SpriteRect[] rects = GetProvider(importer).GetSpriteRects();
            if (rects.Length != frames.Count) return false;

            for (int i = 0; i < rects.Length; i++)
            {
                SpriteRect rect = rects[i];
                if (rect.rect != frames[i] || rect.name != baseName + "_" + i) return false;
                if (rect.alignment != SpriteAlignment.Custom || (rect.pivot - rule.PivotAt(i)).sqrMagnitude > 0.0001f) return false;
            }
            return true;
        }
    }
}
