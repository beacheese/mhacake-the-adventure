using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog
{
    /// <summary>
    /// Reads a baked level scene on Play (spec §2, workflow rule 1): finds the painted tilemaps by
    /// layer (Ground, OneWay, Climbable), builds the one-way platform strips and ladder climb zones
    /// from the painted tiles, takes the level bounds from the CameraBounds object (or the painted
    /// tiles) and finds the player start. Whatever the
    /// team paints or places in the scene is what the game uses; no ASCII is read at runtime.
    /// </summary>
    public static class LevelRuntime
    {
        /// <summary>Thickness of a one-way platform's trigger strip, flush with the top of the wafer art.</summary>
        public const float OneWayThickness = 3f / 16f;

        /// <summary>Width of a ladder's climb zone: its rails span 96 of the tile's 128 pixels.</summary>
        public const float LadderWidth = 0.75f;

        public class Result
        {
            public Rect bounds;
            public Vector2 playerStart;
            public bool foundStart;
            public Transform zones;
        }

        /// <summary>Reads the open scene. Returns null when it has no painted ground (not baked yet).</summary>
        public static Result Read()
        {
            Tilemap solid = null, oneWay = null, ladder = null;
            foreach (Tilemap map in Object.FindObjectsByType<Tilemap>())
            {
                int layer = map.gameObject.layer;
                if (layer == Layers.Ground && solid == null) solid = map;
                else if (layer == Layers.OneWay && oneWay == null) oneWay = map;
                else if (layer == Layers.Climbable && ladder == null) ladder = map;
            }
            if (solid == null) return null;

            // Rebuild the merged ground collider from the painted tiles, so a scene saved with stale or
            // empty collider shapes (or tiles painted by hand) still has solid ground.
            if (!RebuildGroundCollider(solid))
                Debug.LogError("LevelRuntime: the ground tilemap '" + solid.name + "' has no collider shapes; Brownie would fall through it. Check that its tiles have a collider type.");

            // The camera stays inside the CameraBounds rectangle, or the painted tiles if there is none.
            CameraBounds cameraBounds = Object.FindAnyObjectByType<CameraBounds>();
            var result = new Result { bounds = cameraBounds != null ? cameraBounds.Bounds : Bounds(solid, oneWay, ladder) };

            PlayerStart start = Object.FindAnyObjectByType<PlayerStart>();
            if (start != null)
            {
                result.playerStart = start.transform.position;
                result.foundStart = true;
            }
            else
            {
                Debug.LogWarning("LevelRuntime: no PlayerStart in the scene; Brownie starts at the middle of the level.");
                result.playerStart = result.bounds.center;
            }

            result.zones = new GameObject("RuntimeZones").transform;
            if (oneWay != null) BuildOneWayStrips(oneWay, result.zones);
            if (ladder != null) BuildLadderZones(ladder, result.zones);
            return result;
        }

        /// <summary>
        /// Makes the ground tilemap's collider match its tiles right away: the tilemap collider applies
        /// pending tile changes and the composite collider regenerates its merged shapes. Unity
        /// normally does this a frame later, which is too late for a bake that saves the scene at once
        /// (it saved an empty collider). Returns false when the result has no shapes.
        /// </summary>
        public static bool RebuildGroundCollider(Tilemap solid)
        {
            var tileCollider = solid.GetComponent<TilemapCollider2D>();
            if (tileCollider == null) return false;
            tileCollider.ProcessTilemapChanges();

            var composite = solid.GetComponent<CompositeCollider2D>();
            if (composite == null) return tileCollider.shapeCount > 0;
            composite.GenerateGeometry();
            Physics2D.SyncTransforms();
            return composite.pathCount > 0;
        }

        /// <summary>The rectangle covered by the painted tiles (all tilemaps together).</summary>
        static Rect Bounds(params Tilemap[] maps)
        {
            bool any = false;
            Vector3Int min = Vector3Int.zero, max = Vector3Int.zero;
            foreach (Tilemap map in maps)
            {
                if (map == null) continue;
                map.CompressBounds();
                BoundsInt b = map.cellBounds;
                if (b.size.x <= 0 || b.size.y <= 0) continue;
                if (!any)
                {
                    min = b.min;
                    max = b.max;
                    any = true;
                }
                else
                {
                    min = Vector3Int.Min(min, b.min);
                    max = Vector3Int.Max(max, b.max);
                }
            }
            return any ? new Rect(min.x, min.y, max.x - min.x, max.y - min.y) : new Rect(0f, 0f, 1f, 1f);
        }

        /// <summary>
        /// One thin trigger box per horizontal run of one-way tiles, flush with the top of the tiles (the
        /// wafer art starts at the top of its cell). Physics never collides with them; PlayerController
        /// decides standing, landing and dropping through in code, which is what makes them one-way.
        /// </summary>
        static void BuildOneWayStrips(Tilemap map, Transform parent)
        {
            int layer = Layers.OneWay;
            BoundsInt b = map.cellBounds;
            for (int y = b.yMin; y < b.yMax; y++)
            {
                int x = b.xMin;
                while (x < b.xMax)
                {
                    if (!map.HasTile(new Vector3Int(x, y, 0)))
                    {
                        x++;
                        continue;
                    }

                    int start = x;
                    while (x < b.xMax && map.HasTile(new Vector3Int(x, y, 0))) x++;
                    int length = x - start;

                    Vector3 cellOrigin = map.CellToWorld(new Vector3Int(start, y, 0));
                    var go = new GameObject("OneWayStrip");
                    go.transform.SetParent(parent, false);
                    go.transform.position = cellOrigin + new Vector3(length / 2f, 1f - OneWayThickness / 2f, 0f);
                    if (layer >= 0) go.layer = layer;

                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(length, OneWayThickness);
                    box.isTrigger = true;
                }
            }
        }

        /// <summary>
        /// One trigger box per vertical run of ladder tiles, so the climb code can read the ladder's top
        /// and bottom. A ladder painted into a one-way platform's cell reaches up through it, so climbing
        /// to the top puts Brownie on the platform. The box is as wide as the ladder's rails.
        /// </summary>
        static void BuildLadderZones(Tilemap map, Transform parent)
        {
            int layer = Layers.Climbable;
            BoundsInt b = map.cellBounds;
            for (int x = b.xMin; x < b.xMax; x++)
            {
                int y = b.yMin;
                while (y < b.yMax)
                {
                    if (!map.HasTile(new Vector3Int(x, y, 0)))
                    {
                        y++;
                        continue;
                    }

                    int start = y;
                    while (y < b.yMax && map.HasTile(new Vector3Int(x, y, 0))) y++;
                    int length = y - start;

                    Vector3 cellOrigin = map.CellToWorld(new Vector3Int(x, start, 0));
                    var go = new GameObject("LadderZone");
                    go.transform.SetParent(parent, false);
                    go.transform.position = cellOrigin + new Vector3(0.5f, length / 2f, 0f);
                    if (layer >= 0) go.layer = layer;

                    var box = go.AddComponent<BoxCollider2D>();
                    box.isTrigger = true;
                    box.size = new Vector2(LadderWidth, length);
                }
            }
        }
    }
}
