using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>Builds uGUI pieces from code. The HUD, menus and screens all use these helpers.</summary>
    public static class UIFactory
    {
        /// <summary>Canvas reference size. At a 1280x720 window everything is drawn at 2x.</summary>
        public static readonly Vector2 ReferenceSize = new Vector2(640f, 360f);

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>A rectangle anchored to a corner or edge point: anchor and pivot share one value.</summary>
        public static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image CreateImage(Transform parent, string name, Color color, Sprite sprite = null)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color,
                                                 TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            RectTransform rect = CreateRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.fontStyle = FontStyles.Bold;
            return label;
        }

        /// <summary>Makes sure one EventSystem with the Input System UI module exists (needed for mouse clicks on menus).</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // --- Pixel-art heart, drawn in code so the HUD needs no art files ---

        static Sprite heartFull;
        static Sprite heartEmpty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            heartFull = null;
            heartEmpty = null;
        }

        const string HeartShape =
            ".##.##." +
            "#######" +
            "#######" +
            ".#####." +
            "..###.." +
            "...#...";

        public static Sprite HeartSprite(bool full)
        {
            if (full && heartFull != null) return heartFull;
            if (!full && heartEmpty != null) return heartEmpty;

            const int w = 7, h = 6;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32 fill = full ? new Color32(232, 52, 74, 255) : new Color32(64, 44, 56, 255);
            Color32 shine = full ? new Color32(255, 150, 160, 255) : new Color32(84, 62, 74, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool on = HeartShape[y * w + x] == '#';
                    // Row 0 of the shape is the top; textures start at the bottom.
                    bool highlight = on && y == 1 && x == 1;
                    texture.SetPixel(x, h - 1 - y, on ? (highlight ? shine : fill) : new Color32(0, 0, 0, 0));
                }
            }
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
            if (full) heartFull = sprite;
            else heartEmpty = sprite;
            return sprite;
        }
    }
}
