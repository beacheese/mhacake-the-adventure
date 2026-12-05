using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Parent object holding one zone's ParallaxLayers (e.g. "BG_Meadow").
    /// Zone triggers call ParallaxGroup.ShowOnly(group) so backgrounds crossfade between
    /// Cookie Meadow / Chocolate Cave / Castle Approach inside the Outdoor scene.
    /// Rooms (Castle Hall, Boss Room) only need one group with startVisible = true.
    /// </summary>
    public class ParallaxGroup : MonoBehaviour
    {
        public float fadeTime = 0.8f;
        public bool startVisible = false;

        static readonly List<ParallaxGroup> All = new List<ParallaxGroup>();

        SpriteRenderer[] _renderers;
        float _alpha, _target;

        public static void ShowOnly(ParallaxGroup group)
        {
            foreach (var g in All) g.Show(g == group);
        }

        public void Show(bool on) => _target = on ? 1f : 0f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            _alpha = _target = startVisible ? 1f : 0f;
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
            // ParallaxLayer builds its tile copies in Start, so re-collect renderers when needed
            if (refresh || _renderers == null) _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var r in _renderers)
            {
                if (!r) continue;
                var c = r.color;
                c.a = _alpha;
                r.color = c;
                r.enabled = _alpha > 0f && r.sprite != null && !r.GetComponent<ParallaxLayer>();
            }
        }

        // ParallaxLayer.Start runs after this Start on the same frame for children created later;
        // refresh once more on the first frame so the generated copies get the right alpha.
        bool _refreshedOnce;
        void Update()
        {
            if (_refreshedOnce) return;
            _refreshedOnce = true;
            Apply(true);
        }
    }
}
