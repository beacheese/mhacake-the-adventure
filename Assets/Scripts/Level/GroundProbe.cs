using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Ground checks shared by Creampup and walking enemies, with the same rules for everyone:
    /// solid ground includes 45° slopes, anything steeper is a wall, and pink one-way platforms
    /// (trigger strips that physics ignores) count as ground only from above.
    /// </summary>
    public static class GroundProbe
    {
        /// <summary>A surface whose normal has y above this is walkable ground (45° slopes give 0.707).</summary>
        public const float MinWalkableNormalY = 0.6f;

        static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        static readonly List<Collider2D> overlaps = new List<Collider2D>();

        public static bool IsWalkable(Vector2 normal) => normal.y > MinWalkableNormalY;

        /// <summary>
        /// Looks straight down from <paramref name="from"/> for at most <paramref name="maxDown"/> and
        /// returns the highest walkable surface: solid ground (flat or slope), or the top of a pink
        /// platform no higher than <paramref name="oneWayMaxTop"/> (pass the feet height, so a walker
        /// only stands on platforms it is above). <paramref name="height"/> is the surface's y.
        /// </summary>
        public static bool FindGround(Vector2 from, float maxDown, out float height, out Vector2 normal,
                                      float oneWayMaxTop = float.NegativeInfinity)
        {
            bool includeOneWay = !float.IsNegativeInfinity(oneWayMaxTop);
            height = 0f;
            normal = Vector2.up;
            bool found = false;

            var solidFilter = new ContactFilter2D { useTriggers = false };
            solidFilter.SetLayerMask(LayerMask.GetMask(Layers.GroundName));
            int count = Physics2D.Raycast(from, Vector2.down, solidFilter, hits, maxDown);
            for (int i = 0; i < count; i++)
            {
                if (!IsWalkable(hits[i].normal)) continue;
                if (found && hits[i].point.y <= height) continue;
                found = true;
                height = hits[i].point.y;
                normal = hits[i].normal;
            }

            if (includeOneWay)
            {
                // Pink platforms are triggers: look for any strip under the ray whose top is below us.
                var platformFilter = new ContactFilter2D { useTriggers = true };
                platformFilter.SetLayerMask(LayerMask.GetMask(Layers.OneWayName));
                overlaps.Clear();
                var center = new Vector2(from.x, from.y - maxDown / 2f);
                Physics2D.OverlapBox(center, new Vector2(0.05f, maxDown), 0f, platformFilter, overlaps);
                foreach (Collider2D platform in overlaps)
                {
                    float top = platform.bounds.max.y;
                    if (top > from.y + 0.001f || top > oneWayMaxTop + 0.001f) continue;
                    if (found && top <= height) continue;
                    found = true;
                    height = top;
                    normal = Vector2.up;
                }
            }

            return found;
        }

        /// <summary>
        /// True if there is a wall (solid ground steeper than 45°) within <paramref name="distance"/>
        /// of <paramref name="from"/> in direction <paramref name="direction"/> (+1 right, -1 left).
        /// A slope ahead is not a wall.
        /// </summary>
        public static bool WallAhead(Vector2 from, int direction, float distance)
        {
            var solidFilter = new ContactFilter2D { useTriggers = false };
            solidFilter.SetLayerMask(LayerMask.GetMask(Layers.GroundName));
            int count = Physics2D.Raycast(from, new Vector2(direction, 0f), solidFilter, hits, distance);
            for (int i = 0; i < count; i++)
            {
                if (!IsWalkable(hits[i].normal)) return true;
            }
            return false;
        }
    }
}
