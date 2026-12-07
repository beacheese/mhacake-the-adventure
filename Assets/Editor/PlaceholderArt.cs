using System.IO;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Draws simple placeholder sprite strips for every animation in <see cref="ArtCatalog"/>.
    /// It only creates files that do not exist yet and never overwrites real art. The one exception
    /// is an old pixel-art placeholder (frames still at the low draw size, 16 or 32 px): it is
    /// redrawn at the HD frame size (128 or 256 px). Real art is never that small.
    ///
    /// Frames are drawn at frameSize / 8 and scaled up 8x, so a placeholder reads clearly at any size.
    ///
    /// Each placeholder is a coloured shape with a small nub and an eye on its right side (the
    /// facing direction), squash and stretch from frame to frame, a coloured square in the top-left
    /// corner that is unique per animation name, and one white dot per frame number along the top.
    /// </summary>
    public static class PlaceholderArt
    {
        public static void Run()
        {
            int created = 0;
            foreach (SpriteSetSpec set in ArtCatalog.Sets)
            {
                string folder = ArtCatalog.SpritesRoot + "/" + set.folder;
                foreach (AnimSpec anim in set.anims)
                {
                    string assetPath = folder + "/" + set.id + "_" + anim.name + ".png";
                    if (File.Exists(EditorUtil.FullPath(assetPath)) && !IsOldPixelPlaceholder(assetPath, set)) continue;

                    EditorUtil.EnsureFolder(folder);
                    WriteStrip(assetPath, set, anim);
                    created++;
                }
            }

            if (created > 0) AssetDatabase.Refresh();
            Debug.Log("PlaceholderArt: " + created + " placeholder strip(s) created. Existing PNGs were left alone.");
        }

        /// <summary>A strip whose frames are still at the low draw size: a placeholder from before the HD switch.</summary>
        static bool IsOldPixelPlaceholder(string assetPath, SpriteSetSpec set)
        {
            return EditorUtil.TryReadPngSize(assetPath, out _, out int height) && height == set.DrawSize && height < set.frameSize;
        }

        static void WriteStrip(string assetPath, SpriteSetSpec set, AnimSpec anim)
        {
            // Draw at the low size, then scale up by whole pixels (nearest neighbour).
            int size = set.DrawSize;
            int width = size * anim.frames;
            var pixels = new Color32[width * size];

            for (int frame = 0; frame < anim.frames; frame++)
                DrawFrame(pixels, width, frame * size, set, anim, frame);

            int scale = ArtCatalog.PlaceholderScale;
            int bigWidth = width * scale;
            int bigHeight = size * scale;
            var big = new Color32[bigWidth * bigHeight];
            for (int y = 0; y < bigHeight; y++)
                for (int x = 0; x < bigWidth; x++)
                    big[y * bigWidth + x] = pixels[(y / scale) * width + x / scale];

            var texture = new Texture2D(bigWidth, bigHeight, TextureFormat.RGBA32, false);
            texture.SetPixels32(big);
            texture.Apply();
            File.WriteAllBytes(EditorUtil.FullPath(assetPath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        static void DrawFrame(Color32[] pixels, int texWidth, int offsetX, SpriteSetSpec set, AnimSpec anim, int frame)
        {
            int s = set.DrawSize;
            float phase = anim.frames > 1 ? Mathf.Sin((float)frame / anim.frames * Mathf.PI * 2f) : 0f;
            float progress = anim.frames > 1 ? (float)frame / (anim.frames - 1) : 0f;

            // Squash and stretch, plus a few animation-specific tweaks so they read differently.
            float widthScale = 0.72f + 0.06f * phase;
            float heightScale = 0.72f - 0.06f * phase;
            int lift = 0;
            switch (anim.name)
            {
                case "die":
                    heightScale *= 1f - 0.55f * progress;
                    widthScale *= 1f + 0.2f * progress;
                    break;
                case "dash":
                    widthScale *= 1.25f;
                    heightScale *= 0.8f;
                    break;
                case "hurt":
                    widthScale *= 0.9f;
                    heightScale *= 1.08f;
                    break;
                case "jump":
                case "fall":
                    widthScale *= 0.92f;
                    heightScale *= 1.08f;
                    lift = 1;
                    break;
                case "attack_down":
                    heightScale *= 0.8f;
                    lift = s / 4;
                    break;
            }

            int bodyW = Mathf.Clamp(Mathf.RoundToInt(s * widthScale), 4, s - 2);
            int bodyH = Mathf.Clamp(Mathf.RoundToInt(s * heightScale), 3, s - 6);
            int x0 = (s - bodyW) / 2;
            int y0 = 1 + lift;

            Color32 body = set.body;
            Color32 outline = new Color32((byte)(body.r * 0.55f), (byte)(body.g * 0.55f), (byte)(body.b * 0.55f), 255);
            Color32 accent = set.accent;
            var eyeColor = new Color32(30, 20, 20, 255);
            var white = new Color32(255, 255, 255, 255);

            void Put(int x, int y, Color32 color)
            {
                if (x < 0 || y < 0 || x >= s || y >= s) return;
                pixels[y * texWidth + offsetX + x] = color;
            }

            bool Inside(int x, int y)
            {
                if (x < x0 || x >= x0 + bodyW || y < y0 || y >= y0 + bodyH) return false;

                float cx = x0 + bodyW / 2f;
                float cy = y0 + bodyH / 2f;
                float dx = (x + 0.5f - cx) / (bodyW / 2f);
                float dy = (y + 0.5f - cy) / (bodyH / 2f);

                switch (set.shape)
                {
                    case PlaceholderShape.Circle:
                        return dx * dx + dy * dy <= 1f;
                    case PlaceholderShape.Diamond:
                        return Mathf.Abs(dx) + Mathf.Abs(dy) <= 1f;
                    default:
                        // Rounded rectangle: cut the corners with a small radius.
                        int radius = Mathf.Max(2, s / 8);
                        int ix = Mathf.Min(x - x0, x0 + bodyW - 1 - x);
                        int iy = Mathf.Min(y - y0, y0 + bodyH - 1 - y);
                        if (ix < radius && iy < radius)
                        {
                            float ox = radius - ix - 0.5f;
                            float oy = radius - iy - 0.5f;
                            return ox * ox + oy * oy <= radius * radius;
                        }
                        return true;
                }
            }

            // Body with a darker outline.
            for (int y = y0; y < y0 + bodyH; y++)
            {
                for (int x = x0; x < x0 + bodyW; x++)
                {
                    if (!Inside(x, y)) continue;
                    bool edge = !Inside(x - 1, y) || !Inside(x + 1, y) || !Inside(x, y - 1) || !Inside(x, y + 1);
                    Put(x, y, edge ? outline : body);
                }
            }

            int midY = y0 + bodyH / 2;

            // Facing marks on the right side: a nub and, for characters, an eye.
            Put(x0 + bodyW, midY, accent);
            Put(x0 + bodyW, midY - 1, accent);
            if (!set.isObject)
            {
                int eyeSize = s >= 32 ? 3 : 2;
                int eyeX = x0 + Mathf.RoundToInt(bodyW * 0.62f);
                int eyeY = y0 + Mathf.RoundToInt(bodyH * 0.6f);
                for (int ey = 0; ey < eyeSize; ey++)
                    for (int ex = 0; ex < eyeSize; ex++)
                        if (Inside(eyeX + ex, eyeY + ey)) Put(eyeX + ex, eyeY + ey, eyeColor);
            }

            // Top mark (cherry, crown, bell).
            if (set.topMark.HasValue)
            {
                int markSize = s >= 32 ? 4 : 2;
                int markX = x0 + bodyW / 2 - markSize / 2;
                for (int my = 0; my < markSize; my++)
                    for (int mx = 0; mx < markSize; mx++)
                        Put(markX + mx, y0 + bodyH + my, set.topMark.Value);
            }

            // Action extras so attacks read differently from idling.
            if (anim.name == "attack")
            {
                int length = 2 + frame * 2;
                for (int px = 0; px < length; px++)
                    for (int py = -1; py <= 1; py++)
                        Put(x0 + bodyW + px, midY + py, accent);
            }
            else if (anim.name == "attack_down")
            {
                int length = 2 + frame;
                int centerX = x0 + bodyW / 2;
                for (int py = 1; py <= length; py++)
                    for (int px = -1; px <= 1; px++)
                        Put(centerX + px, y0 - py, accent);
            }
            else if (anim.name == "shoot")
            {
                Put(x0 + bodyW + 2 + frame * 2, midY, white);
                Put(x0 + bodyW + 2 + frame * 2, midY - 1, white);
            }

            // Animation marker: a coloured square unique to the animation name.
            Color32 marker = MarkerColor(anim.name);
            int markerSize = s >= 32 ? 3 : 2;
            for (int my = 0; my < markerSize; my++)
                for (int mx = 0; mx < markerSize; mx++)
                    Put(1 + mx, s - 2 - my, marker);

            // Frame counter: one white dot per frame number along the top row.
            for (int k = 0; k <= frame; k++)
                Put(1 + k * 2, s - 1, white);
        }

        static Color32 MarkerColor(string animName)
        {
            int hash = 17;
            foreach (char c in animName) hash = hash * 31 + c;
            float hue = (Mathf.Abs(hash) % 360) / 360f;
            Color color = Color.HSVToRGB(hue, 0.75f, 0.95f);
            return new Color32((byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f), 255);
        }
    }
}
