using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// One parallax background layer (put it on a GameObject that has a SpriteRenderer with the layer sprite).
    ///
    /// Rule (from the background spec): layer.pos = cam.pos * (1 - speed)
    /// plus a constant so the art lands where it was drawn:
    ///     layer.pos = cam.pos * (1 - speed) + speed * anchor + screenOffset
    /// => when the camera is at <see cref="anchor"/>, the sprite pivot is at screen centre + screenOffset.
    ///
    /// speed 0 = stuck to the camera (layer 0), speed 1 = moves with the tiles.
    /// Outdoor layers repeat horizontally (wrapX); cave layers also repeat vertically (wrapY).
    /// Room layers (Castle Hall / Boss Room) use wrapX = wrapY = false and anchor = room centre.
    ///
    /// HD art: the camera moves smoothly, so positions are not snapped by default (snapping to 1/16
    /// tile would make layers jump by 4 screen pixels). screenOffset stays in game pixels (16 per tile).
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the camera follow script
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("0 = stuck to the camera, 1 = scrolls exactly like the tiles")]
        [Range(0f, 1f)] public float speed = 0.3f;

        [Tooltip("Vertical speed. Negative = use the same value as speed.")]
        public float speedY = -1f;

        [Tooltip("World position of the CAMERA at which this layer's pivot sits at screen centre + screenOffset. " +
                 "Outdoor zones: the lowest camera position in that zone. Rooms: the room centre.")]
        public Vector2 anchor;

        [Tooltip("Game pixels (16 per tile), y up. Where the pivot sits relative to the screen centre when the camera is at the anchor.")]
        public Vector2 screenOffset;

        public bool wrapX = true;
        public bool wrapY = false;

        [Tooltip("Repeat the sprite's bottom pixel row downward, so the hills never end when the camera climbs/drops. " +
                 "Use on outdoor layers whose bottom row is opaque.")]
        public bool extendBottom = true;

        [Tooltip("How far the bottom extension reaches, in tiles.")]
        public float extendBottomTiles = 30f;

        [Tooltip("Game pixels per tile for screenOffset (keep 16).")]
        public int pixelsPerUnit = 16;

        [Tooltip("Snap the position to the screenOffset pixel grid. Off for the smooth HD camera.")]
        public bool snapToPixels = false;

        public Camera cam;

        Transform _tileRoot;
        Vector2 _size;
        bool _built;

        float SpeedY => speedY < 0f ? speed : speedY;

        void Start()
        {
            Build();
            LateUpdate();
        }

        void Build()
        {
            if (_built) return;
            _built = true;
            var sr = GetComponent<SpriteRenderer>();
            if (sr.sprite == null) return;
            _size = sr.sprite.bounds.size;

            // Everything visual lives under a child so the root only carries the parallax position.
            _tileRoot = new GameObject("tiles").transform;
            _tileRoot.SetParent(transform, false);

            int nx = wrapX ? 1 : 0;
            int ny = wrapY ? 1 : 0;
            for (int iy = -ny; iy <= ny; iy++)
            for (int ix = -nx; ix <= nx; ix++)
            {
                var t = CopyRenderer(sr, $"tile {ix},{iy}", _tileRoot);
                t.localPosition = new Vector3(ix * _size.x, iy * _size.y, 0f);
                if (extendBottom && !wrapY && iy == 0) AddBottomExtension(sr, t);
            }
            sr.enabled = false; // the copies draw instead
        }

        static Transform CopyRenderer(SpriteRenderer src, string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = src.sprite;
            r.color = src.color;
            r.sortingLayerID = src.sortingLayerID;
            r.sortingOrder = src.sortingOrder;
            r.sharedMaterial = src.sharedMaterial;
            r.flipX = src.flipX;
            return go.transform;
        }

        void AddBottomExtension(SpriteRenderer src, Transform tile)
        {
            var sp = src.sprite;
            var rect = sp.rect; // texture pixels, y = 0 is the bottom row
            var strip = Sprite.Create(sp.texture, new Rect(rect.x, rect.y, rect.width, 1f),
                                      new Vector2(0.5f, 1f), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var go = new GameObject("bottom extension");
            go.transform.SetParent(tile, false);
            var b = sp.bounds;
            // Start a hair inside the picture so no hairline gap shows at the seam.
            float overlap = 0.5f / sp.pixelsPerUnit;
            go.transform.localPosition = new Vector3(b.center.x, b.min.y + overlap, 0f);
            // The strip is one texel tall (1 / ppu tiles); stretch it to extendBottomTiles.
            go.transform.localScale = new Vector3(1f, extendBottomTiles * sp.pixelsPerUnit, 1f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = strip;
            r.color = src.color;
            r.sortingLayerID = src.sortingLayerID;
            r.sortingOrder = src.sortingOrder;
            r.sharedMaterial = src.sharedMaterial;
        }

        void LateUpdate()
        {
            // The game camera is built at runtime, possibly after this layer started.
            if (!cam) cam = Camera.main;
            if (!cam) return;
            Vector2 c = cam.transform.position;
            Vector2 pos = PositionFor(c);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);

            // wrapping: shift the tile grid by whole sprite sizes so it always covers the camera
            if (_tileRoot != null && (wrapX || wrapY))
            {
                Vector2 shift = Vector2.zero;
                if (wrapX && _size.x > 0f) shift.x = Mathf.Round((c.x - pos.x) / _size.x) * _size.x;
                if (wrapY && _size.y > 0f) shift.y = Mathf.Round((c.y - pos.y) / _size.y) * _size.y;
                _tileRoot.localPosition = new Vector3(shift.x, shift.y, 0f);
            }
        }

        /// <summary>Where the layer's pivot goes for a camera at <paramref name="c"/>.</summary>
        Vector2 PositionFor(Vector2 c)
        {
            float ppu = pixelsPerUnit;
            Vector2 pos;
            pos.x = c.x * (1f - speed) + speed * anchor.x + screenOffset.x / ppu;
            pos.y = c.y * (1f - SpeedY) + SpeedY * anchor.y + screenOffset.y / ppu;

            if (snapToPixels)
            {
                pos.x = Mathf.Round(pos.x * ppu) / ppu;
                pos.y = Mathf.Round(pos.y * ppu) / ppu;
            }
            return pos;
        }

        /// <summary>
        /// Puts the layer where it would be for a camera at <paramref name="cameraPosition"/>, without
        /// building the wrap copies. Used by the editor preview, where Start and LateUpdate don't run.
        /// </summary>
        public void PlaceFor(Vector2 cameraPosition)
        {
            Vector2 pos = PositionFor(cameraPosition);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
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
