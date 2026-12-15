using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog
{
    /// <summary>
    /// Reads a level scene on Play (spec §2, workflow rule 1): finds the painted tilemaps by layer
    /// (Ground, OneWay, Climbable; any number of each), builds the one-way platform strips and ladder
    /// climb zones from the painted tiles, and finds the PlayerStart and CameraBounds. Whatever the
    /// team paints or places in the scene is what the game uses; no ASCII is read at runtime.
    /// Common setup mistakes are reported in the Console.
    /// </summary>
    public static class LevelRuntime
    {
        /// <summary>Thickness of a one-way platform's trigger strip, flush with the top of the wafer art.</summary>
        public const float OneWayThickness = 3f / 16f;

        /// <summary>Width of a ladder's climb zone: its rails span 96 of the tile's 128 pixels.</summary>
        public const float LadderWidth = 0.75f;

        public class Result
        {
            /// <summary>The rectangle covered by the painted tiles. Falling below it is falling out of the level.</summary>
            public Rect levelBounds;
            /// <summary>Where the camera view stays: the CameraBounds object, or else the painted tiles.</summary>
            public Rect cameraBounds;
            public Vector2 playerStart;
            public bool foundStart;
            public Transform zones;
        }

        /// <summary>Reads the open scene. Returns null when it has no painted ground (not baked yet).</summary>
        public static Result Read()
        {
            var solid = new List<Tilemap>();
            var oneWay = new List<Tilemap>();
            var ladder = new List<Tilemap>();
            var hazard = new List<Tilemap>();
            foreach (Tilemap map in Object.FindObjectsByType<Tilemap>())
            {
                int layer = map.gameObject.layer;
                if (layer == Layers.Ground) solid.Add(map);
                else if (layer == Layers.OneWay) oneWay.Add(map);
                else if (layer == Layers.Climbable) ladder.Add(map);
                else if (layer == Layers.Hazard) hazard.Add(map);
            }
            if (solid.Count == 0) return null;

            // Rebuild the merged ground colliders from the painted tiles, so a scene saved with stale or
            // empty collider shapes (or tiles painted by hand) still has solid ground.
            foreach (Tilemap map in solid)
            {
                if (!RebuildGroundCollider(map))
                    Debug.LogError("LevelRuntime: the ground tilemap '" + map.name + "' has no collider shapes; Creampup would fall through it. It needs a TilemapCollider2D and painted tiles with a collider type.", map);
            }

            var all = new List<Tilemap>(solid);
            all.AddRange(oneWay);
            all.AddRange(ladder);
            all.AddRange(hazard);
            var result = new Result { levelBounds = PaintedBounds(all) };
            result.cameraBounds = FindCameraBounds(result.levelBounds);
            FindPlayerStart(result);

            ExtendLaddersThroughPlatforms(ladder, oneWay);

            result.zones = new GameObject("RuntimeZones").transform;
            foreach (Tilemap map in oneWay) BuildOneWayStrips(map, result.zones);
            foreach (Tilemap map in ladder) BuildLadderZones(map, result.zones);
            foreach (Tilemap map in hazard) BuildHazardStrips(map, result.zones);

            CheckCampfireIds();
            return result;
        }

        static Rect FindCameraBounds(Rect fallback)
        {
            CameraBounds[] found = Object.FindObjectsByType<CameraBounds>();
            if (found.Length == 0) return fallback;
            if (found.Length > 1)
                Debug.LogWarning("LevelRuntime: " + found.Length + " CameraBounds in the scene; only '" + found[0].name + "' is used. Delete the others.", found[0]);
            return found[0].Bounds;
        }

        static void FindPlayerStart(Result result)
        {
            PlayerStart[] found = Object.FindObjectsByType<PlayerStart>();
            if (found.Length == 0)
            {
                Debug.LogWarning("LevelRuntime: no PlayerStart in the scene; Creampup starts at the middle of the camera area. Drag in Assets/Prefabs/Level/PlayerStart.");
                result.playerStart = result.cameraBounds.center;
                return;
            }

            if (found.Length > 1)
                Debug.LogWarning("LevelRuntime: " + found.Length + " PlayerStarts in the scene; only '" + found[0].name + "' is used. Delete the others.", found[0]);

            result.playerStart = found[0].transform.position;
            result.foundStart = true;
            if (!result.cameraBounds.Contains(result.playerStart))
                Debug.LogWarning("LevelRuntime: the PlayerStart is outside the CameraBounds, so Creampup may start off screen.", found[0]);
        }

        /// <summary>Two candles with one id would light and save as one. Say so.</summary>
        static void CheckCampfireIds()
        {
            var seen = new Dictionary<string, Campfire>();
            foreach (Campfire fire in Object.FindObjectsByType<Campfire>())
            {
                if (seen.ContainsKey(fire.Id))
                    Debug.LogWarning("LevelRuntime: two campfires share the id '" + fire.Id + "'. Give one of them a different Campfire Id in the Inspector.", fire);
                else
                    seen.Add(fire.Id, fire);
            }
        }

        /// <summary>
        /// Makes the ground tilemap's collider match its tiles right away: the tilemap collider applies
        /// pending tile changes and the composite collider regenerates its merged shapes. Unity
        /// normally does this a frame later, which is too late for a bake that saves the scene at once
        /// (it saved an empty collider). The tiles are refreshed first, so a tile asset whose Collider
        /// Type changed after it was painted (HandTileSetup) gives its new shape.
        /// Returns false when the result has no shapes.
        /// </summary>
        public static bool RebuildGroundCollider(Tilemap solid)
        {
            var tileCollider = solid.GetComponent<TilemapCollider2D>();
            if (tileCollider == null) return false;
            solid.RefreshAllTiles();
            tileCollider.ProcessTilemapChanges();

            var composite = solid.GetComponent<CompositeCollider2D>();
            if (composite == null) return tileCollider.shapeCount > 0;
            composite.GenerateGeometry();
            Physics2D.SyncTransforms();
            return composite.pathCount > 0;
        }

        /// <summary>The world rectangle covered by the painted tiles (all tilemaps together).</summary>
        static Rect PaintedBounds(List<Tilemap> maps)
        {
            bool any = false;
            Vector2 min = Vector2.zero, max = Vector2.zero;
            foreach (Tilemap map in maps)
            {
                map.CompressBounds();
                BoundsInt b = map.cellBounds;
                if (b.size.x <= 0 || b.size.y <= 0) continue;

                Vector2 low = map.CellToWorld(b.min);
                Vector2 high = map.CellToWorld(b.max);
                min = any ? Vector2.Min(min, low) : low;
                max = any ? Vector2.Max(max, high) : high;
                any = true;
            }
            return any ? Rect.MinMaxRect(min.x, min.y, max.x, max.y) : new Rect(0f, 0f, 1f, 1f);
        }

        /// <summary>
        /// A ladder reaches up through a one-way platform directly above it, so climbing to the top puts
        /// Creampup on the platform. The baker paints that top cell already; for a ladder painted by hand
        /// that stops under the wafer, it is filled in here (for this Play only; the scene is not changed).
        /// </summary>
        static void ExtendLaddersThroughPlatforms(List<Tilemap> ladders, List<Tilemap> platforms)
        {
            foreach (Tilemap ladder in ladders)
            {
                var tops = new List<(Vector3Int cell, TileBase tile)>();
                foreach (Vector3Int cell in ladder.cellBounds.allPositionsWithin)
                {
                    Vector3Int above = cell + Vector3Int.up;
                    if (!ladder.HasTile(cell) || ladder.HasTile(above)) continue;

                    Vector3 abovePoint = ladder.GetCellCenterWorld(above);
                    bool platformHere = HasTileAt(platforms, ladder.GetCellCenterWorld(cell));
                    if (!platformHere && HasTileAt(platforms, abovePoint) && !HasTileAt(ladders, abovePoint))
                        tops.Add((above, ladder.GetTile(cell)));
                }
                foreach (var (cell, tile) in tops) ladder.SetTile(cell, tile);
            }
        }

        static bool HasTileAt(List<Tilemap> maps, Vector3 worldPoint)
        {
            foreach (Tilemap map in maps)
            {
                if (map.HasTile(map.WorldToCell(worldPoint))) return true;
            }
            return false;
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
        /// The part of a hazard cell that hurts, relative to the cell centre, before the tile's own
        /// rotation. Smaller than the art, to be forgiving (Docs/Art/TILESET.md).
        /// </summary>
        static Rect HazardShape(TileBase tile)
        {
            string tileName = tile != null ? tile.name : "";
            if (tileName.StartsWith("spike")) return Rect.MinMaxRect(-0.38f, -0.5f, 0.38f, 0.15f); // crystal tips are left out
            if (tileName.Contains("surface")) return Rect.MinMaxRect(-0.5f, -0.5f, 0.5f, 0.1f);   // chocolate line at 0.3 below the top
            return Rect.MinMaxRect(-0.5f, -0.5f, 0.5f, 0.5f);                                       // river body: the whole cell
        }

        /// <summary>
        /// Trigger boxes on the Hazard layer for the painted spikes and river (PlayerHealth checks
        /// them). Each cell's shape is turned with the tile (spikes on walls and ceilings), and
        /// neighbouring cells of a row with the same shape are joined into one box.
        /// </summary>
        static void BuildHazardStrips(Tilemap map, Transform parent)
        {
            int layer = Layers.Hazard;
            map.CompressBounds();
            BoundsInt b = map.cellBounds;
            var misplaced = new List<Vector3Int>();
            for (int y = b.yMin; y < b.yMax; y++)
            {
                bool open = false;
                Rect run = default;
                for (int x = b.xMin; x <= b.xMax; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    bool has = x < b.xMax && map.HasTile(cell);
                    // A ladder or rope painted on the Hazard tilemap by mistake must not hurt.
                    if (has && IsClimbableTile(map.GetTile(cell)))
                    {
                        misplaced.Add(cell);
                        has = false;
                    }
                    Rect rect = default;
                    if (has)
                    {
                        Rect shape = HazardShape(map.GetTile(cell));
                        Quaternion turn = map.GetTransformMatrix(cell).rotation;
                        Vector2 a = turn * new Vector3(shape.xMin, shape.yMin, 0f);
                        Vector2 c = turn * new Vector3(shape.xMax, shape.yMax, 0f);
                        Vector2 centre = map.GetCellCenterWorld(cell);
                        rect = Rect.MinMaxRect(centre.x + Mathf.Min(a.x, c.x), centre.y + Mathf.Min(a.y, c.y),
                                               centre.x + Mathf.Max(a.x, c.x), centre.y + Mathf.Max(a.y, c.y));
                    }

                    bool joins = has && open && Mathf.Abs(rect.xMin - run.xMax) < 0.01f
                                 && Mathf.Abs(rect.yMin - run.yMin) < 0.01f && Mathf.Abs(rect.yMax - run.yMax) < 0.01f;
                    if (joins)
                    {
                        run.xMax = rect.xMax;
                        continue;
                    }

                    if (open) AddHazardBox(run, layer, parent);
                    open = has;
                    run = rect;
                }
            }

            if (misplaced.Count > 0)
                Debug.LogWarning("LevelRuntime: " + misplaced.Count + " ladder/rope tile(s) are painted on the Hazard tilemap '" + map.name +
                                 "' (first at " + misplaced[0].x + "," + misplaced[0].y + "). They don't hurt, but they can't be climbed either. " +
                                 "Run Tools > Cake Dog > Move Misplaced Ladder Tiles to put them on the Ladder tilemap.", map);
        }

        /// <summary>A ladder or rope tile (by name: "ladder" or "rope"), wherever it was painted.</summary>
        public static bool IsClimbableTile(TileBase tile)
        {
            if (tile == null) return false;
            string n = tile.name.ToLowerInvariant();
            return n.Contains("ladder") || n.Contains("rope");
        }

        static void AddHazardBox(Rect rect, int layer, Transform parent)
        {
            var go = new GameObject("HazardStrip");
            go.transform.SetParent(parent, false);
            go.transform.position = rect.center;
            if (layer >= 0) go.layer = layer;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = rect.size;
        }

        /// <summary>
        /// One trigger box per vertical run of ladder tiles, so the climb code can read the ladder's top
        /// and bottom. The box is as wide as the ladder's rails.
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
