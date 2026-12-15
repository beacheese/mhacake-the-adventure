using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// One parallax background layer (put it on a GameObject that has a SpriteRenderer with the layer sprite).
    ///
    /// Rule (Docs/Art/BACKGROUNDS.md): layer.pos = cam.pos * (1 - speed) + speed * anchor + screenOffset,
    /// so when the camera is at <see cref="anchor"/> the sprite's centre sits at screen centre + screenOffset.
    /// speed 0 = stuck to the camera (the sky), speed 1 = moves with the tiles.
    ///
    /// <b>The layer always covers the camera view</b>, whatever the screen shape and wherever the camera is
    /// in a map that is many screens wide and tall:
    /// <list type="bullet">
    /// <item>Horizontally, a wrapping layer is drawn as many times side by side as the view needs (a wider
    /// Game view just gets more copies). A cave layer (wrapY) also repeats vertically.</item>
    /// <item>Vertically, a layer that doesn't wrap only drifts <see cref="maxDriftY"/> tiles away from where it
    /// was drawn, so climbing the 9-screen Outdoor map never carries the hills off screen; below it, the
    /// sprite's bottom pixel row is stretched down to the bottom of the view (<see cref="extendBottom"/>).</item>
    /// <item>A <see cref="coverView"/> layer (the sky and room backs: speed 0, one picture) is scaled up
    /// evenly until it fills the whole view, so no camera clear colour ever shows at the sides.</item>
    /// </list>
    /// Works for any sprite size and pixels-per-unit (the 2560 x 720 HD layers, 2304 x 1296 Dessert Forest).
    ///
    /// <b>Alternating pictures:</b> with an <see cref="alternateSprite"/> (same size as the main one), every
    /// other side-by-side copy shows it instead, for example Dessert Forest trees with and without the
    /// waterfall. Which copy shows which follows its place in the world, so nothing flips while scrolling.
    ///
    /// <b>Anchor:</b> the baker sets it on each layer. A layer whose anchor was never set (still 0, 0), for
    /// example one added later to a background group already baked into a scene, takes it on Play from the
    /// zone that shows its group, with the baker's rule (zone centre x, zone bottom + half a screen).
    /// So does every layer with <see cref="anchorFromZone"/> on (hand-built zones), whatever is stored.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the camera follow script
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        /// <summary>No layer draws more copies than this (a safety cap for tiny sprites).</summary>
        const int MaxCopies = 64;

        [Tooltip("0 = stuck to the camera, 1 = scrolls exactly like the tiles")]
        [Range(0f, 1f)] public float speed = 0.3f;

        [Tooltip("Vertical speed. Negative = use the same value as speed.")]
        public float speedY = -1f;

        [Tooltip("World position of the CAMERA at which this layer's centre sits at screen centre + screenOffset. " +
                 "Outdoor zones: the lowest camera position in that zone. Rooms: the room centre.")]
        public Vector2 anchor;

        [Tooltip("On Play, take the anchor from the zone that shows this group (its centre x, its bottom + half a screen), " +
                 "ignoring the stored one. Set on hand-built zones, so the background follows the zone when it is resized.")]
        public bool anchorFromZone;

        [Tooltip("Game pixels (16 per tile), y up. Where the centre sits relative to the screen centre when the camera is at the anchor.")]
        public Vector2 screenOffset;

        public bool wrapX = true;
        public bool wrapY = false;

        [Tooltip("Optional: drawn on every other side-by-side copy instead of the main sprite (same size). Needs Wrap X.")]
        public Sprite alternateSprite;

        [Tooltip("Stretch the sprite's bottom pixel row down to the bottom of the view, so the ground of the layer " +
                 "never ends. Use on layers whose bottom row is opaque.")]
        public bool extendBottom = true;

        [Tooltip("The bottom extension reaches at least this far, in tiles (it grows further if the view needs it).")]
        public float extendBottomTiles = 30f;

        [Tooltip("Scale the picture up evenly so it always fills the whole view (sky and room backs). " +
                 "Layers with speed 0 that don't wrap do this anyway.")]
        public bool coverView = false;

        [Tooltip("A layer that doesn't wrap vertically moves at most this many tiles up or down from where it was " +
                 "drawn, so it never leaves the view however far the camera climbs.")]
        public float maxDriftY = 1.5f;

        [Tooltip("Extra tiles covered around the view, for screen shake.")]
        public float viewMargin = 0.5f;

        [Tooltip("Game pixels per tile for screenOffset (keep 16).")]
        public int pixelsPerUnit = 16;

        [Tooltip("Snap the position to the screenOffset pixel grid. Off for the smooth HD camera.")]
        public bool snapToPixels = false;

        public Camera cam;

        SpriteRenderer _source;
        Transform _tileRoot;
        Vector2 _size;          // sprite size in world units at scale 1
        Vector2 _centre;        // sprite centre relative to its pivot
        Sprite _bottomStrip;
        Sprite _alternate;           // the alternate sprite, when it can be used
        Sprite _bottomStripAlternate;
        readonly List<Transform> _copies = new List<Transform>();
        readonly List<Transform> _extensions = new List<Transform>();
        readonly List<SpriteRenderer> _copyRenderers = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _extensionRenderers = new List<SpriteRenderer>();
        bool _built;

        float SpeedY => speedY < 0f ? speed : speedY;

        /// <summary>The sky and room backs fill the whole view.</summary>
        bool Covers => coverView || (speed <= 0f && !wrapX && !wrapY);

        void Start()
        {
            Build();
            LateUpdate();
        }

        void Build()
        {
            if (_built) return;
            _built = true;
            _source = GetComponent<SpriteRenderer>();
            Sprite sprite = _source.sprite;
            if (sprite == null) return;

            Bounds b = sprite.bounds;
            _size = b.size;
            _centre = b.center;

            // Everything visual lives under a child so the root only carries the parallax position.
            _tileRoot = new GameObject("tiles").transform;
            _tileRoot.SetParent(transform, false);

            if (alternateSprite != null)
            {
                if (!wrapX)
                    Debug.LogWarning("ParallaxLayer: '" + name + "' has an alternate sprite but doesn't wrap horizontally; it is not used.", this);
                else if (Vector2.Distance(alternateSprite.bounds.size, _size) > 0.01f)
                    Debug.LogWarning("ParallaxLayer: '" + name + "': the alternate sprite " + alternateSprite.name +
                                     " is not the same size as " + sprite.name + "; it is not used.", this);
                else
                    _alternate = alternateSprite;
            }

            if (extendBottom && !wrapY)
            {
                _bottomStrip = BottomRow(sprite);
                if (_alternate != null) _bottomStripAlternate = BottomRow(_alternate);
            }
            _source.enabled = false; // the copies draw instead

            if (anchorFromZone || anchor == Vector2.zero) TakeAnchorFromZone();
        }

        /// <summary>The sprite's bottom pixel row, stretched down by the bottom extension.</summary>
        static Sprite BottomRow(Sprite sprite)
        {
            Rect rect = sprite.rect; // texture pixels, y = 0 is the bottom row
            Sprite strip = Sprite.Create(sprite.texture, new Rect(rect.x, rect.y, rect.width, 1f),
                                         new Vector2(0.5f, 1f), sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            strip.name = sprite.name + " (bottom row)";
            return strip;
        }

        /// <summary>
        /// For a layer the baker never anchored: the zone whose background is this layer's group gives
        /// the anchor, by the baker's rule (zone centre x, zone bottom + half a screen).
        /// </summary>
        void TakeAnchorFromZone()
        {
            ParallaxGroup group = GetComponentInParent<ParallaxGroup>();
            if (group == null) return;
            foreach (ZoneTrigger zone in FindObjectsByType<ZoneTrigger>(FindObjectsInactive.Include))
            {
                if (zone.Background != group) continue;
                Rect r = zone.Bounds;
                anchor = new Vector2(r.center.x, r.yMin + GameCamera.OrthographicSize);
                return;
            }
        }

        void LateUpdate()
        {
            // The game camera is built at runtime, possibly after this layer started.
            if (!cam) cam = Camera.main;
            if (!cam || _tileRoot == null || _size.x <= 0.01f || _size.y <= 0.01f) return;

            Vector2 c = cam.transform.position;
            Vector2 pos = PositionFor(c);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            float halfH = cam.orthographicSize + viewMargin;
            float halfW = cam.orthographicSize * cam.aspect + viewMargin;

            // Even scale-up so a single picture fills the view (only ever bigger, never smaller).
            float scale = 1f;
            if (Covers)
            {
                Vector2 middle = pos + _centre;
                float needW = wrapX ? 0f : 2f * (halfW + Mathf.Abs(middle.x - c.x));
                float needH = wrapY ? 0f : 2f * (halfH + Mathf.Abs(middle.y - c.y));
                scale = Mathf.Max(1f, needW / _size.x, needH / _size.y);
            }
            _tileRoot.localScale = new Vector3(scale, scale, 1f);
            float w = _size.x * scale, h = _size.y * scale;
            Vector2 centre = pos + _centre * scale;

            // Which copies (in whole sprite widths / heights from the centre one) the view touches.
            int x0 = 0, x1 = 0, y0 = 0, y1 = 0;
            if (wrapX)
            {
                x0 = Mathf.FloorToInt((c.x - halfW - centre.x) / w + 0.5f);
                x1 = Mathf.FloorToInt((c.x + halfW - centre.x) / w + 0.5f);
            }
            if (wrapY)
            {
                y0 = Mathf.FloorToInt((c.y - halfH - centre.y) / h + 0.5f);
                y1 = Mathf.FloorToInt((c.y + halfH - centre.y) / h + 0.5f);
            }

            int columns = Mathf.Clamp(x1 - x0 + 1, 1, MaxCopies);
            int rows = Mathf.Clamp(y1 - y0 + 1, 1, Mathf.Max(1, MaxCopies / columns));
            EnsureCopies(columns * rows);

            // How far down the bottom extension has to reach (local units, before the scale).
            float spriteBottom = centre.y - h / 2f;
            float reach = Mathf.Max(extendBottomTiles, spriteBottom - (c.y - halfH) + 1f) / scale;

            int used = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    Transform copy = _copies[used];
                    if (!copy.gameObject.activeSelf) copy.gameObject.SetActive(true);
                    copy.localPosition = new Vector3((x0 + column) * _size.x, (y0 + row) * _size.y, 0f);

                    // Every other column (by its place in the world) shows the alternate picture.
                    bool alternate = _alternate != null && ((x0 + column) & 1) != 0;
                    Sprite picture = alternate ? _alternate : _source.sprite;
                    if (_copyRenderers[used].sprite != picture) _copyRenderers[used].sprite = picture;

                    Transform extension = _extensions[used];
                    if (extension != null)
                    {
                        Sprite strip = alternate && _bottomStripAlternate != null ? _bottomStripAlternate : _bottomStrip;
                        if (_extensionRenderers[used].sprite != strip) _extensionRenderers[used].sprite = strip;
                        extension.localScale = new Vector3(1f, reach * _bottomStrip.pixelsPerUnit, 1f);
                    }
                    used++;
                }
            }
            for (int i = used; i < _copies.Count; i++)
            {
                if (_copies[i].gameObject.activeSelf) _copies[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Makes sure at least <paramref name="count"/> copies exist; tells the group about new ones.</summary>
        void EnsureCopies(int count)
        {
            if (_copies.Count >= count) return;
            while (_copies.Count < count)
            {
                Transform copy = CopyRenderer(_source, _source.sprite, "tile " + _copies.Count, _tileRoot);
                Transform extension = null;
                if (_bottomStrip != null)
                {
                    extension = CopyRenderer(_source, _bottomStrip, "bottom extension", copy);
                    // Start a hair inside the picture so no hairline gap shows at the seam.
                    float overlap = 0.5f / _bottomStrip.pixelsPerUnit;
                    extension.localPosition = new Vector3(_centre.x, _centre.y - _size.y / 2f + overlap, 0f);
                }
                _copies.Add(copy);
                _extensions.Add(extension);
                _copyRenderers.Add(copy.GetComponent<SpriteRenderer>());
                _extensionRenderers.Add(extension != null ? extension.GetComponent<SpriteRenderer>() : null);
            }

            // The group sets alpha and visibility on every renderer; let it see the new ones.
            ParallaxGroup group = GetComponentInParent<ParallaxGroup>();
            if (group != null) group.RefreshRenderers();
        }

        static Transform CopyRenderer(SpriteRenderer src, Sprite sprite, string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = src.color;
            r.sortingLayerID = src.sortingLayerID;
            r.sortingOrder = src.sortingOrder;
            r.sharedMaterial = src.sharedMaterial;
            r.flipX = src.flipX;
            return go.transform;
        }

        /// <summary>Where the layer's pivot goes for a camera at <paramref name="c"/>.</summary>
        Vector2 PositionFor(Vector2 c)
        {
            float ppu = pixelsPerUnit;
            Vector2 pos;
            pos.x = c.x * (1f - speed) + speed * anchor.x + screenOffset.x / ppu;

            // Vertical parallax: unlimited for layers that repeat vertically (the cave), otherwise at most
            // maxDriftY from where the layer was drawn, so it never leaves the view.
            float driftY = SpeedY * (anchor.y - c.y);
            if (!wrapY) driftY = Mathf.Clamp(driftY, -Mathf.Abs(maxDriftY), Mathf.Abs(maxDriftY));
            pos.y = c.y + driftY + screenOffset.y / ppu;

            if (snapToPixels)
            {
                pos.x = Mathf.Round(pos.x * ppu) / ppu;
                pos.y = Mathf.Round(pos.y * ppu) / ppu;
            }
            return pos;
        }

        /// <summary>
        /// Puts the layer where it would be for a camera at <paramref name="cameraPosition"/>, without
        /// building the copies. Used by the editor preview, where Start and LateUpdate don't run.
        /// </summary>
        public void PlaceFor(Vector2 cameraPosition)
        {
            Vector2 pos = PositionFor(cameraPosition);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        void OnDestroy()
        {
            if (_bottomStrip != null) Destroy(_bottomStrip);
            if (_bottomStripAlternate != null) Destroy(_bottomStripAlternate);
        }

#if UNITY_EDITOR
        [ContextMenu("Set Anchor To Current Camera Position")]
        void SetAnchorToCamera()
        {
            var c = cam ? cam : Camera.main;
            if (c) anchor = c.transform.position;
        }
#endif
    }
}
