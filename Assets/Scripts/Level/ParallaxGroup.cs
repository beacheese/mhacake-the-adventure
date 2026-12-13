using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Parent object holding one zone's ParallaxLayers (e.g. "BG_Meadow").
    /// Zone triggers call ParallaxGroup.ShowOnly(group) so backgrounds crossfade between
    /// Cookie Meadow / Chocolate Cave / Castle Approach inside the Outdoor scene.
    /// Rooms (Castle Hall, Boss Room) only need one group with startVisible = true.
    ///
    /// During a crossfade the group's back layer (the sky, lowest sorting order) of the incoming group
    /// shows at once and only the outgoing sky fades, so the camera's clear colour never shows through.
    /// The outgoing group is moved a hair toward the camera, so with equal sorting orders it draws on top.
    /// </summary>
    public class ParallaxGroup : MonoBehaviour
    {
        public float fadeTime = 0.8f;
        public bool startVisible = false;

        static readonly List<ParallaxGroup> All = new List<ParallaxGroup>();

        SpriteRenderer[] _renderers;
        int _backOrder;
        float _alpha, _target;
        bool _refreshedOnce;
        bool _commanded;

        public static void ShowOnly(ParallaxGroup group, bool instant = false)
        {
            foreach (var g in All) g.Show(g == group, instant);
        }

        public void Show(bool on, bool instant = false)
        {
            _commanded = true;
            _target = on ? 1f : 0f;
            if (instant) _alpha = _target;

            Vector3 p = transform.localPosition;
            p.z = on ? 0f : -0.1f;
            transform.localPosition = p;
            Apply(false);
        }

        /// <summary>Sets the anchor of every layer in the group (for example the lowest camera position in a zone).</summary>
        public void SetAnchor(Vector2 anchor)
        {
            foreach (ParallaxLayer layer in GetComponentsInChildren<ParallaxLayer>(true))
                layer.anchor = anchor;
        }

        /// <summary>A layer made more copies of its picture (a wider view); give them this group's alpha and visibility.</summary>
        public void RefreshRenderers() => Apply(true);

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            // A zone may already have chosen before this Start ran.
            if (!_commanded) _alpha = _target = startVisible ? 1f : 0f;
            Apply(true);
        }

        void Update()
        {
            // ParallaxLayer builds its tile copies in its own Start, which may run after this Start;
            // refresh once on the first frame so the copies get the right alpha too.
            if (_refreshedOnce) return;
            _refreshedOnce = true;
            Apply(true);
        }

        void LateUpdate()
        {
            if (Mathf.Approximately(_alpha, _target)) return;
            _alpha = Mathf.MoveTowards(_alpha, _target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime));
            Apply(false);
        }

        void Apply(bool refresh)
        {
            if (refresh || _renderers == null)
            {
                _renderers = GetComponentsInChildren<SpriteRenderer>(true);
                _backOrder = int.MaxValue;
                foreach (var r in _renderers)
                    if (r) _backOrder = Mathf.Min(_backOrder, r.sortingOrder);
            }

            foreach (var r in _renderers)
            {
                if (!r) continue;
                // The incoming sky is opaque at once; everything else follows the fade.
                float a = r.sortingOrder == _backOrder && _target > 0f ? 1f : _alpha;
                var c = r.color;
                c.a = a;
                r.color = c;
                r.enabled = a > 0f && r.sprite != null && !r.GetComponent<ParallaxLayer>();
            }
        }
    }
}
