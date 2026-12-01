using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Sets the import settings of every PNG under Assets/Art/Sprites (spec section 2) and slices
    /// each horizontal strip into square frames. Frame size = PNG height, so a 64x16 file has four
    /// 16x16 frames and a 160x32 file has five 32x32 frames. Frames are named &lt;file&gt;_0, _1, ...
    /// Characters get a bottom-centre pivot; files in the Objects folder get a centre pivot.
    /// Running it again only touches files whose settings are out of date.
    /// </summary>
    public static class SpriteImportSetup
    {
        public static void Run()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtCatalog.SpritesRoot });
            int changed = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png")) continue;
                if (Configure(path)) changed++;
            }

            Debug.Log("SpriteImportSetup: " + changed + " sprite sheet(s) configured, " + (guids.Length - changed) + " already up to date.");
        }

        static bool Configure(string path)
        {
            if (!EditorUtil.TryReadPngSize(path, out int width, out int height))
            {
                Debug.LogWarning("SpriteImportSetup: could not read " + path);
                return false;
            }

            if (width % height != 0)
                Debug.LogWarning("SpriteImportSetup: " + path + " is " + width + "x" + height + ". Frames must be squares, so the width should be a multiple of the height.");

            int frameSize = height;
            int frameCount = Mathf.Max(1, width / frameSize);
            bool isObject = path.Replace('\\', '/').Contains("/Objects/");
            Vector2 pivot = isObject ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            string baseName = Path.GetFileNameWithoutExtension(path);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return false;

            if (SettingsMatch(importer) && SlicesMatch(importer, frameSize, frameCount, pivot)) return false;

            // Phase 1: texture settings.
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ArtCatalog.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            // Phase 2: slice into frames, keeping the sprite ids of frames that already existed.
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
            ISpriteEditorDataProvider provider = GetProvider(importer);
            SpriteRect[] oldRects = provider.GetSpriteRects();

            var rects = new SpriteRect[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                string frameName = baseName + "_" + i;
                SpriteRect rect = oldRects.FirstOrDefault(r => r.name == frameName);
                if (rect == null) rect = new SpriteRect { name = frameName, spriteID = GUID.Generate() };
                rect.rect = new Rect(i * frameSize, 0, frameSize, frameSize);
                rect.alignment = SpriteAlignment.Custom;
                rect.pivot = pivot;
                rects[i] = rect;
            }

            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameProvider.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        static ISpriteEditorDataProvider GetProvider(TextureImporter importer)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            return provider;
        }

        static bool SettingsMatch(TextureImporter importer)
        {
            return importer.textureType == TextureImporterType.Sprite
                   && importer.spriteImportMode == SpriteImportMode.Multiple
                   && Mathf.Approximately(importer.spritePixelsPerUnit, ArtCatalog.PixelsPerUnit)
                   && importer.filterMode == FilterMode.Point
                   && importer.textureCompression == TextureImporterCompression.Uncompressed
                   && !importer.mipmapEnabled
                   && importer.alphaIsTransparency;
        }

        static bool SlicesMatch(TextureImporter importer, int frameSize, int frameCount, Vector2 pivot)
        {
            SpriteRect[] rects = GetProvider(importer).GetSpriteRects();
            if (rects.Length != frameCount) return false;

            foreach (SpriteRect rect in rects)
            {
                if (Mathf.RoundToInt(rect.rect.width) != frameSize || Mathf.RoundToInt(rect.rect.height) != frameSize) return false;
                if (rect.alignment != SpriteAlignment.Custom || (rect.pivot - pivot).sqrMagnitude > 0.0001f) return false;
            }
            return true;
        }
    }
}
