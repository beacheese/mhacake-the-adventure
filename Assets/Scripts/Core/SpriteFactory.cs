using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>Small helpers that build animated sprite objects and plain placeholder sprites in code.</summary>
    public static class SpriteFactory
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        /// <summary>
        /// Creates a GameObject with a SpriteRenderer and the Animator of sprite set <paramref name="setId"/>
        /// (for example "bark" or "campfire"), and starts <paramref name="startAnimation"/>.
        /// </summary>
        public static GameObject CreateAnimated(string setId, string objectName, AssetCatalog catalog, int sortingOrder, string startAnimation)
        {
            var go = new GameObject(objectName);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;

            SpriteSetEntry set = catalog != null ? catalog.FindSpriteSet(setId) : null;
            if (set == null || set.controller == null)
            {
                Debug.LogWarning("SpriteFactory: no sprite set '" + setId + "' in the catalog. Run Tools > Cake Dog > Build All.");
                renderer.sprite = Box();
                return go;
            }

            var animator = go.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = set.controller;
            if (!string.IsNullOrEmpty(startAnimation)) animator.Play(startAnimation, 0, 0f);
            return go;
        }

        /// <summary>Plays an animation on an object made by <see cref="CreateAnimated"/> (does nothing without an Animator).</summary>
        public static void Play(GameObject go, string animation)
        {
            var animator = go.GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null) animator.Play(animation, 0, 0f);
        }

        /// <summary>A white 16x16 pixel square (1 world unit). Tint it with SpriteRenderer.color.</summary>
        public static Sprite Box()
        {
            return Solid("box", 16, 16);
        }

        /// <summary>A solid white sprite of the given pixel size at 16 pixels per unit.</summary>
        public static Sprite Solid(string key, int width, int height)
        {
            string cacheKey = key + width + "x" + height;
            if (cache.TryGetValue(cacheKey, out Sprite existing) && existing != null) return existing;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), Tuning.PixelsPerUnit);
            cache[cacheKey] = sprite;
            return sprite;
        }
    }
}
