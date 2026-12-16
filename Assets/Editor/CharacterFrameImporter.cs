using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Where one character's drawn frames live, and how to line them up.</summary>
    public class FrameSourceSpec
    {
        /// <summary>Sprite set id in <see cref="ArtCatalog"/> ("creampup").</summary>
        public string setId;

        /// <summary>One sub-folder per animation, named like the animation (any case).</summary>
        public string sourceFolder;

        /// <summary>
        /// Source px per output px. The character is drawn at one scale on every canvas, so the output
        /// frame is canvas / sourceScale: 512 -> 128 px, 768 -> 192 px. At PPU 128 the character is the
        /// same size in game whatever the canvas.
        /// </summary>
        public int sourceScale = 4;

        /// <summary>
        /// How far every frame moves down, in source px, so the feet touch the bottom edge (the
        /// bottom-centre pivot). Larger canvases are enlarged with a bottom-centre anchor, so the gap
        /// under the feet, and this offset, is the same on every canvas. Tune per character.
        /// </summary>
        public int baselineOffset;

        /// <summary>
        /// Mirror every frame left-right. The game's strips face right (enemies flip the sprite when
        /// they face left), so art drawn facing left is flipped here.
        /// </summary>
        public bool flipX;

        /// <summary>
        /// Source folders whose names aren't the game's animation names, or one folder split into two
        /// animations by frame number. Null = every sub-folder is an animation of the same name.
        /// </summary>
        public FolderMap[] folderMap;
    }

    /// <summary>One source folder (or a frame range of it) feeding one animation.</summary>
    public class FolderMap
    {
        public string folder;
        public string anim;
        /// <summary>First and last frame number used (from the file names); 0 = no limit.</summary>
        public int first;
        public int last;

        public FolderMap(string folder, string anim, int first = 0, int last = 0)
        {
            this.folder = folder;
            this.anim = anim;
            this.first = first;
            this.last = last;
        }
    }

    /// <summary>
    /// Turns drawn character frames into the game's sprite strips:
    /// Assets/ArtSource/&lt;Character&gt;/&lt;anim&gt;/&lt;Anim&gt;NN.png (square frames, 512 px or a larger canvas,
    /// the same for every frame of one animation) becomes Assets/Art/Sprites/&lt;folder&gt;/&lt;id&gt;_&lt;anim&gt;.png,
    /// a horizontal strip of square frames of canvas / sourceScale px (128 px from 512, 192 px from 768),
    /// overwriting the placeholder. The frame size is per animation: the slicer reads it from each
    /// strip's height and the animator generator uses those slices. Each frame is shifted down by the
    /// character's baseline offset, scaled down with a Mitchell filter in premultiplied alpha, and
    /// its edge colours are bled into the transparent pixels so bilinear filtering shows no dark fringe.
    ///
    /// Animations without a source folder keep their placeholder. A strip is only rewritten when its
    /// pixels change, so re-running Build All does not reimport anything. ArtSource is editor input
    /// only: nothing there is referenced at runtime.
    ///
    /// Single images: Assets/ArtSource/Items/&lt;name&gt;.png (drawn at 512 px) becomes Assets/Art/Items/&lt;name&gt;.png
    /// scaled down by <see cref="ItemScale"/> (128 px = 1 tile), with the same filter and edge bleed and no shift.
    /// </summary>
    public static class CharacterFrameImporter
    {
        public static readonly FrameSourceSpec[] Sources =
        {
            new FrameSourceSpec { setId = "creampup", sourceFolder = "Assets/ArtSource/Creampup", baselineOffset = 29 },
            // Feet at y = 460 on the 512 px canvas; drawn facing left.
            new FrameSourceSpec { setId = "soldiersnail", sourceFolder = "Assets/ArtSource/SoldierSnail", baselineOffset = 51, flipX = true },
            // Rat Guard (the elite), 768 px canvases, drawn facing left (the shield side is the front).
            // Feet 104-107 px above the bottom; the block frames dip a little lower (shield edge).
            new FrameSourceSpec
            {
                setId = "ratguard", sourceFolder = "Assets/ArtSource/RatGuard", baselineOffset = 104, flipX = true,
                folderMap = new[]
                {
                    new FolderMap("walk", "walk"), new FolderMap("attack", "telegraph", 1, 2), new FolderMap("attack", "lunge", 3, 4),
                    new FolderMap("skill", "block"), new FolderMap("die", "die"),
                }
            },
            // Soldier Bee art for the Mercenary Bee, 512 px canvases, drawn facing left.
            new FrameSourceSpec
            {
                setId = "bee", sourceFolder = "Assets/ArtSource/SoldierBee", baselineOffset = 109, flipX = true,
                folderMap = new[]
                {
                    new FolderMap("walk", "fly"), new FolderMap("attack", "telegraph", 1, 2), new FolderMap("attack", "swoop", 3, 4),
                    new FolderMap("die", "die"),
                }
            },
            // Mr. Maneki (768 px) and Princess Cudding (512 px): feet 21 px above the bottom.
            new FrameSourceSpec { setId = "maneki", sourceFolder = "Assets/ArtSource/Maneki", baselineOffset = 21 },
            new FrameSourceSpec { setId = "cudding", sourceFolder = "Assets/ArtSource/Cudding", baselineOffset = 21 },
        };

        /// <summary>Single item images: one PNG per item, any size that divides by <see cref="ItemScale"/>.</summary>
        public const string ItemsSourceFolder = "Assets/ArtSource/Items";

        /// <summary>Source px per output px for items: 512 -&gt; 128 px.</summary>
        public const int ItemScale = 4;

        static readonly Regex FrameNumber = new Regex(@"(\d+)$");

        public static void Run()
        {
            int written = 0, unchanged = 0;
            foreach (FrameSourceSpec source in Sources)
            {
                SpriteSetSpec set = ArtCatalog.FindSet(source.setId);
                if (set == null)
                {
                    Debug.LogWarning("CharacterFrameImporter: no sprite set '" + source.setId + "' in ArtCatalog.");
                    continue;
                }

                string sourceFull = EditorUtil.FullPath(source.sourceFolder);
                if (!Directory.Exists(sourceFull)) continue;

                if (source.folderMap != null)
                {
                    foreach (FolderMap map in source.folderMap)
                    {
                        string animFolder = Directory.GetDirectories(sourceFull)
                            .FirstOrDefault(d => string.Equals(Path.GetFileName(d), map.folder, StringComparison.OrdinalIgnoreCase));
                        AnimSpec anim = set.anims.FirstOrDefault(a => a.name == map.anim);
                        if (animFolder == null || anim == null)
                        {
                            Debug.LogWarning("CharacterFrameImporter: " + source.sourceFolder + "/" + map.folder + " -> " + set.id + " " +
                                             map.anim + " skipped (folder or animation missing).");
                            continue;
                        }
                        bool? mapped = ImportAnim(source, set, anim, animFolder, map.first, map.last);
                        if (mapped == true) written++;
                        else if (mapped == false) unchanged++;
                    }
                    continue;
                }

                foreach (string animFolder in Directory.GetDirectories(sourceFull).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    string folderName = Path.GetFileName(animFolder);
                    AnimSpec anim = set.anims.FirstOrDefault(a => string.Equals(a.name, folderName, StringComparison.OrdinalIgnoreCase));
                    if (anim == null)
                    {
                        Debug.LogWarning("CharacterFrameImporter: " + source.sourceFolder + "/" + folderName + " is not one of " +
                                         set.id + "'s animations (" + string.Join(", ", set.anims.Select(a => a.name)) + "); skipped.");
                        continue;
                    }

                    bool? result = ImportAnim(source, set, anim, animFolder);
                    if (result == true) written++;
                    else if (result == false) unchanged++;
                }
            }

            ImportItems(ref written, ref unchanged);

            if (written > 0) AssetDatabase.Refresh();
            Debug.Log("CharacterFrameImporter: " + written + " image(s) written, " + unchanged + " already up to date.");
        }

        /// <summary>True when the strip was written, false when it was already identical, null on an error.</summary>
        static bool? ImportAnim(FrameSourceSpec source, SpriteSetSpec set, AnimSpec anim, string animFolder, int first = 0, int last = 0)
        {
            string label = source.sourceFolder + "/" + Path.GetFileName(animFolder) +
                           (first > 0 || last > 0 ? " (frames " + first + "-" + (last > 0 ? last.ToString() : "end") + ")" : "");

            var files = new List<(int number, string path)>();
            foreach (string path in Directory.GetFiles(animFolder))
            {
                if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase)) continue;
                Match match = FrameNumber.Match(Path.GetFileNameWithoutExtension(path));
                if (!match.Success)
                {
                    Debug.LogWarning("CharacterFrameImporter: " + label + "/" + Path.GetFileName(path) + " has no frame number at the end of its name; skipped.");
                    continue;
                }
                int number = int.Parse(match.Groups[1].Value);
                if (first > 0 && number < first) continue;
                if (last > 0 && number > last) continue;
                files.Add((number, path));
            }
            if (files.Count == 0)
            {
                Debug.LogWarning("CharacterFrameImporter: " + label + " has no frames; the placeholder stays.");
                return null;
            }
            files.Sort((a, b) => a.number != b.number ? a.number.CompareTo(b.number) : string.CompareOrdinal(a.path, b.path));

            // One canvas size per animation, read from the PNG headers; it sets this animation's frame size.
            int canvas = 0;
            foreach ((int _, string path) in files)
            {
                string name = label + "/" + Path.GetFileName(path);
                if (!EditorUtil.TryReadPngSize(path, out int w, out int h))
                {
                    Debug.LogWarning("CharacterFrameImporter: could not read " + name + "; the placeholder stays.");
                    return null;
                }
                if (w != h)
                {
                    Debug.LogWarning("CharacterFrameImporter: " + name + " is " + w + "x" + h + "; frames must be square. The placeholder stays.");
                    return null;
                }
                if (canvas == 0) canvas = w;
                else if (w != canvas)
                {
                    Debug.LogWarning("CharacterFrameImporter: " + name + " is " + w + " px but the first frame of " + label + " is " +
                                     canvas + " px; every frame of one animation needs the same canvas. The placeholder stays.");
                    return null;
                }
            }
            if (canvas % source.sourceScale != 0 || canvas / source.sourceScale < 1)
            {
                Debug.LogWarning("CharacterFrameImporter: " + label + " uses a " + canvas + " px canvas, which is not a multiple of " +
                                 source.sourceScale + ". The placeholder stays.");
                return null;
            }

            int size = canvas / source.sourceScale;
            int width = size * files.Count;
            var strip = new Color32[width * size];
            for (int i = 0; i < files.Count; i++)
            {
                string frameLabel = label + "/" + Path.GetFileName(files[i].path);
                Color32[] frame = ProcessFrame(files[i].path, frameLabel, source, size);
                if (frame == null) return null;
                for (int y = 0; y < size; y++)
                    Array.Copy(frame, y * size, strip, y * width + i * size, size);
            }

            var texture = new Texture2D(width, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(strip);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);

            string folder = ArtCatalog.SpritesRoot + "/" + set.folder;
            string assetPath = folder + "/" + set.id + "_" + anim.name + ".png";
            string fullPath = EditorUtil.FullPath(assetPath);
            if (File.Exists(fullPath) && File.ReadAllBytes(fullPath).SequenceEqual(png)) return false;

            EditorUtil.EnsureFolder(folder);
            File.WriteAllBytes(fullPath, png);
            Debug.Log("CharacterFrameImporter: " + assetPath + " written: " + files.Count + " frame(s) of " + size + " px from " +
                      canvas + " px canvases in " + label + ".");
            return true;
        }

        /// <summary>One source frame lined up, scaled to size x size and edge-bled. Null on an error.</summary>
        static Color32[] ProcessFrame(string path, string label, FrameSourceSpec source, int size)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                Debug.LogWarning("CharacterFrameImporter: could not read " + label + "; the placeholder stays.");
                return null;
            }
            int w = texture.width, h = texture.height;
            Color32[] pixels = texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);

            // Shift down (rows count from the bottom) and premultiply. Rows below the new bottom edge are cut off.
            // The offset is in source px and the same on every canvas (bottom-centre anchor).
            int shift = source.baselineOffset;
            var premultiplied = new Vector4[w * h];
            int cutDepth = 0; // how many rows of visible pixels end up below the bottom edge
            for (int y = 0; y < h; y++)
            {
                if (y < shift && cutDepth == 0)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (pixels[y * w + x].a <= 8) continue;
                        cutDepth = shift - y;
                        break;
                    }
                }

                int sourceY = y + shift;
                if (sourceY >= h) continue; // stays transparent
                for (int x = 0; x < w; x++)
                {
                    Color32 c = pixels[sourceY * w + (source.flipX ? w - 1 - x : x)];
                    float a = c.a / 255f;
                    premultiplied[y * w + x] = new Vector4(c.r / 255f * a, c.g / 255f * a, c.b / 255f * a, a);
                }
            }
            // A row or two of faint anti-aliasing is fine; more than one output pixel means the feet get clipped.
            if (cutDepth > h / size)
                Debug.LogWarning("CharacterFrameImporter: " + label + " loses its bottom " + cutDepth + " rows of visible pixels (source px) " +
                                 "to the baseline offset of " + shift + "; lower the offset if the feet look clipped.");

            Vector4[] scaled = Resample(premultiplied, w, h, size, size);
            Color32[] result = Unpremultiply(scaled);
            BleedEdges(result, size, size);
            return result;
        }

        // --- Single item images ---

        static void ImportItems(ref int written, ref int unchanged)
        {
            string sourceFull = EditorUtil.FullPath(ItemsSourceFolder);
            if (!Directory.Exists(sourceFull)) return;

            foreach (string path in Directory.GetFiles(sourceFull).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase)) continue;
                bool? result = ImportItem(path);
                if (result == true) written++;
                else if (result == false) unchanged++;
            }
        }

        /// <summary>True when the item was written, false when it was already identical, null on an error.</summary>
        static bool? ImportItem(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            string label = ItemsSourceFolder + "/" + Path.GetFileName(path);

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                Debug.LogWarning("CharacterFrameImporter: could not read " + label + "; skipped.");
                return null;
            }
            int w = texture.width, h = texture.height;
            Color32[] pixels = texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);

            if (w % ItemScale != 0 || h % ItemScale != 0)
            {
                Debug.LogWarning("CharacterFrameImporter: " + label + " is " + w + "x" + h + ", which does not divide by " + ItemScale + "; skipped.");
                return null;
            }

            var premultiplied = new Vector4[w * h];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                float a = c.a / 255f;
                premultiplied[i] = new Vector4(c.r / 255f * a, c.g / 255f * a, c.b / 255f * a, a);
            }

            int width = w / ItemScale, height = h / ItemScale;
            Color32[] result = Unpremultiply(Resample(premultiplied, w, h, width, height));
            BleedEdges(result, width, height);

            var output = new Texture2D(width, height, TextureFormat.RGBA32, false);
            output.SetPixels32(result);
            output.Apply();
            byte[] png = output.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(output);

            string assetPath = ArtSpecs.ItemsFolder + "/" + name + ".png";
            string fullPath = EditorUtil.FullPath(assetPath);
            if (File.Exists(fullPath) && File.ReadAllBytes(fullPath).SequenceEqual(png)) return false;

            EditorUtil.EnsureFolder(ArtSpecs.ItemsFolder);
            File.WriteAllBytes(fullPath, png);
            Debug.Log("CharacterFrameImporter: " + assetPath + " written: " + width + "x" + height + " px from " + label + ".");
            return true;
        }

        // --- Scaling (separable Mitchell-Netravali filter, B = C = 1/3, widened by the scale factor) ---

        static Vector4[] Resample(Vector4[] source, int sourceWidth, int sourceHeight, int width, int height)
        {
            var horizontal = new Vector4[width * sourceHeight];
            (int index, float weight)[][] columns = Weights(sourceWidth, width);
            for (int y = 0; y < sourceHeight; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector4 sum = Vector4.zero;
                    foreach ((int index, float weight) in columns[x]) sum += source[y * sourceWidth + index] * weight;
                    horizontal[y * width + x] = sum;
                }
            }

            var result = new Vector4[width * height];
            (int index, float weight)[][] rows = Weights(sourceHeight, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector4 sum = Vector4.zero;
                    foreach ((int index, float weight) in rows[y]) sum += horizontal[index * width + x] * weight;
                    result[y * width + x] = sum;
                }
            }
            return result;
        }

        /// <summary>For each output pixel, the source pixels and normalised weights that make it (edges clamped).</summary>
        static (int, float)[][] Weights(int sourceLength, int length)
        {
            float scale = (float)sourceLength / length;
            float filterScale = Mathf.Max(1f, scale);
            float radius = 2f * filterScale;
            var weights = new (int, float)[length][];

            for (int i = 0; i < length; i++)
            {
                float center = (i + 0.5f) * scale - 0.5f;
                int first = Mathf.CeilToInt(center - radius);
                int last = Mathf.FloorToInt(center + radius);
                var taps = new Dictionary<int, float>();
                float total = 0f;
                for (int j = first; j <= last; j++)
                {
                    float weight = Mitchell((j - center) / filterScale);
                    if (weight == 0f) continue;
                    int clamped = Mathf.Clamp(j, 0, sourceLength - 1);
                    taps.TryGetValue(clamped, out float existing);
                    taps[clamped] = existing + weight;
                    total += weight;
                }
                weights[i] = taps.Select(t => (t.Key, t.Value / total)).ToArray();
            }
            return weights;
        }

        static float Mitchell(float x)
        {
            const float B = 1f / 3f, C = 1f / 3f;
            x = Mathf.Abs(x);
            if (x < 1f)
                return ((12f - 9f * B - 6f * C) * x * x * x + (-18f + 12f * B + 6f * C) * x * x + (6f - 2f * B)) / 6f;
            if (x < 2f)
                return ((-B - 6f * C) * x * x * x + (6f * B + 30f * C) * x * x + (-12f * B - 48f * C) * x + (8f * B + 24f * C)) / 6f;
            return 0f;
        }

        static Color32[] Unpremultiply(Vector4[] pixels)
        {
            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                // The filter's small negative lobes can push values out of range; clamp to valid premultiplied colour.
                float a = Mathf.Clamp01(pixels[i].w);
                byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                if (alpha == 0)
                {
                    result[i] = new Color32(0, 0, 0, 0);
                    continue;
                }
                result[i] = new Color32(
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(pixels[i].x / a) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(pixels[i].y / a) * 255f),
                    (byte)Mathf.RoundToInt(Mathf.Clamp01(pixels[i].z / a) * 255f),
                    alpha);
            }
            return result;
        }

        /// <summary>
        /// Fills the colour of fully transparent pixels from their nearest visible neighbours, one ring
        /// at a time (alpha stays 0), so bilinear filtering at the sprite edge blends towards the edge
        /// colour instead of black.
        /// </summary>
        static void BleedEdges(Color32[] pixels, int width, int height)
        {
            var filled = new bool[pixels.Length];
            var queued = new bool[pixels.Length];
            var ring = new List<int>();
            for (int i = 0; i < pixels.Length; i++) filled[i] = pixels[i].a > 0;

            // First ring: transparent pixels touching a visible one.
            for (int i = 0; i < pixels.Length; i++)
            {
                if (!filled[i]) continue;
                foreach (int n in Neighbours(i, width, height))
                {
                    if (filled[n] || queued[n]) continue;
                    queued[n] = true;
                    ring.Add(n);
                }
            }

            var next = new List<int>();
            while (ring.Count > 0)
            {
                foreach (int i in ring)
                {
                    int r = 0, g = 0, b = 0, count = 0;
                    foreach (int n in Neighbours(i, width, height))
                    {
                        if (!filled[n]) continue;
                        r += pixels[n].r;
                        g += pixels[n].g;
                        b += pixels[n].b;
                        count++;
                    }
                    pixels[i] = new Color32((byte)(r / count), (byte)(g / count), (byte)(b / count), 0);
                }

                // Mark the ring filled only after all of it is coloured, so each ring reads only the one before it.
                next.Clear();
                foreach (int i in ring) filled[i] = true;
                foreach (int i in ring)
                {
                    foreach (int n in Neighbours(i, width, height))
                    {
                        if (filled[n] || queued[n]) continue;
                        queued[n] = true;
                        next.Add(n);
                    }
                }
                (ring, next) = (next, ring);
            }
        }

        static IEnumerable<int> Neighbours(int index, int width, int height)
        {
            int x = index % width, y = index / width;
            for (int dy = -1; dy <= 1; dy++)
            {
                int ny = y + dy;
                if (ny < 0 || ny >= height) continue;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    if ((dx == 0 && dy == 0) || nx < 0 || nx >= width) continue;
                    yield return ny * width + nx;
                }
            }
        }
    }
}
