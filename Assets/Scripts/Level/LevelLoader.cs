using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog
{
    /// <summary>
    /// Paints a level from an ASCII map in Resources/Data/levels into tilemaps (1 character = 1 tile =
    /// 1 world unit) and lists its entities and deco. Used by the level baker in the editor: the result
    /// is saved into a scene, and on Play <see cref="LevelRuntime"/> reads the scene (it never parses ASCII).
    /// Lines starting with '@' are header lines, not map rows. The first map line is the top row.
    /// Understood so far:
    /// <code>
    ///   #  solid ground     =  one-way platform     H  ladder     P  player start     . or space  empty
    ///   /  45° slope rising to the right     \  45° slope rising to the left
    ///   [[ 22.5° slope rising to the right (low cell, high cell)
    ///   ]] 22.5° slope rising to the left (high cell, low cell)
    ///   C  campfire   S  tutorial sign   $  crumb   *  golden cherry   m  medicine   (placed by the baker)
    ///   a  soldier snail  b  mercenary bee   t  bitter beetle   r  rat guard
    ///   ~  chocolate river (Hazard tilemap; the top cell of each column gets the animated surface)
    ///   ^  rock-candy spikes (Hazard tilemap; turned to point away from the solid tile they sit on)
    ///   J  jelly bounce pad   I  melting platform   (prefabs, placed by the baker)
    ///   D  door to the next scene (SceneDoor prefab, 2 tiles wide: the D cell and the one to its right)
    ///   |  licorice rope (climbable, on the Ladder tilemap like H)
    ///   d  training dummy   z  spiky dummy   (test objects)
    /// </code>
    /// A slope foot tile replaces the '#' under the low end of every slope (TILESET.md), so the slope's
    /// frosting continues into the cell below.
    /// Header lines:
    /// <code>
    ///   @deco name x y    a deco prefab (Deco_name, for example meadow_flower_pink): x = world x of its
    ///                     centre, y = the row it stands in (0 = bottom row); sunk 1/32 tile into the frosting
    /// </code>
    /// <code>
    ///   @zone id x y width height "TITLE" ambient difficulty [hand]    a zone rectangle (spec §3);
    ///                                                           hand = built by hand in the scene, never baked
    ///   @pit x y width height                                   the bottom of a pit (a Pit prefab)
    ///   @rope x y length [closed]                               a HangingRope prefab: x = its column,
    ///                                                           y = the ledge height it hangs from;
    ///                                                           closed = a shortcut dropped with E from the top
    /// </code>
    /// Other characters from the spec are skipped with a warning until their milestone.
    /// </summary>
    public static class LevelLoader
    {
        /// <summary>Deco and props stand this far into the frosting lip so they look planted (DECO.md).</summary>
        public const float GroundSink = 1f / 32f;

        /// <summary>One entity character found in the map, with its grid cell (x right, y up from the bottom row).</summary>
        public struct Spawn
        {
            public char symbol;
            public int x;
            public int y;

            /// <summary>Stable id for collected-pickup tracking: level name plus grid position.</summary>
            public string Id(string levelName) => levelName + ":" + x + "," + y;
        }

        /// <summary>One deco piece from an @deco header line.</summary>
        public struct Deco
        {
            public string name;
            public Vector2 position;
        }

        /// <summary>One hanging rope from an @rope header line.</summary>
        public struct Rope
        {
            public int x;          // column
            public float top;      // world y of the anchor (the ledge surface)
            public int length;     // tiles
            public bool closed;    // a one-way shortcut, dropped with E from the top
        }

        public class Result
        {
            public GameObject root;
            public Rect bounds;
            public Vector2 playerStart;
            public bool foundStart;
            public readonly List<Spawn> spawns = new List<Spawn>();
            public readonly List<Deco> decos = new List<Deco>();
            public readonly List<Zone> zones = new List<Zone>();
            public readonly List<Rect> pits = new List<Rect>();
            public readonly List<Rope> ropes = new List<Rope>();
            public Tilemap solid;
            public Tilemap oneWay;
            public Tilemap ladder;
            public Tilemap hazard;
        }

        public class Zone
        {
            public string id, title, ambient, difficulty;
            /// <summary>Built by hand in the scene: the Bake window only sets up its trigger and background.</summary>
            public bool handBuilt;
            public Rect rect;
        }

        struct Foot
        {
            public int x, y;
            public TileBase tile;
        }

        public static Result Build(string levelName, string theme, AssetCatalog catalog)
        {
            string text = DataLoader.LoadText("levels/" + levelName);
            if (string.IsNullOrEmpty(text)) return null;

            var header = new List<string>();
            var lines = new List<string>();
            foreach (string raw in text.Replace("\r", "").Split('\n'))
            {
                if (raw.StartsWith("@")) header.Add(raw);
                else lines.Add(raw);
            }
            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);

            int width = 0;
            foreach (string line in lines) width = Mathf.Max(width, line.Length);
            int height = lines.Count;
            if (width == 0 || height == 0)
            {
                Debug.LogError("LevelLoader: level '" + levelName + "' is empty.");
                return null;
            }

            var result = new Result { bounds = new Rect(0f, 0f, width, height) };
            ReadHeader(header, levelName, result);

            var root = new GameObject("Level_" + levelName);
            root.AddComponent<Grid>();
            result.root = root;

            Tilemap solid = CreateTilemap(root.transform, "Solid", Layers.GroundName, SortOrder.Tilemap, true);
            // One-way platforms: the tilemap only draws them; LevelRuntime builds thin trigger strips on Play.
            Tilemap oneWay = CreateTilemap(root.transform, "OneWay", Layers.OneWayName, SortOrder.OneWay, false);
            // Ladders and ropes draw in front of the wafer (the rope's top hangs over the platform's edge).
            // The drawn ladder's top piece only covers the part of the cell below the wafer.
            Tilemap ladder = CreateTilemap(root.transform, "Ladder", Layers.ClimbableName, SortOrder.Tilemap, false);
            // Spikes and the river: drawn only; LevelRuntime builds their trigger strips on Play.
            Tilemap hazard = CreateTilemap(root.transform, "Hazard", Layers.HazardName, SortOrder.Hazard, false);
            result.solid = solid;
            result.oneWay = oneWay;
            result.ladder = ladder;
            result.hazard = hazard;

            TileBase ground = FindTile(catalog, theme + "_ground");
            TileBase s45Right = FindTile(catalog, theme + "_s45_r");
            TileBase s45Left = FindTile(catalog, theme + "_s45_l");
            TileBase s22RightLow = FindTile(catalog, theme + "_s22_r_low");
            TileBase s22RightHigh = FindTile(catalog, theme + "_s22_r_high");
            TileBase s22LeftHigh = FindTile(catalog, theme + "_s22_l_high");
            TileBase s22LeftLow = FindTile(catalog, theme + "_s22_l_low");
            TileBase foot45Right = FindTile(catalog, theme + "_foot45_r");
            TileBase foot45Left = FindTile(catalog, theme + "_foot45_l");
            TileBase foot22Right = FindTile(catalog, theme + "_foot22_r");
            TileBase foot22Left = FindTile(catalog, theme + "_foot22_l");
            TileBase oneWayTile = FindTile(catalog, theme + "_oneway");
            TileBase ladderTile = FindTile(catalog, "ladder");
            TileBase ropeTile = FindTile(catalog, "rope");
            TileBase spikesTile = FindTile(catalog, "spikes");
            TileBase riverTile = FindTile(catalog, "river");
            TileBase riverSurfaceTile = FindTile(catalog, "river_surface");

            var skipped = new SortedSet<char>();
            var ladderCells = new bool[width, height];
            var ropeCells = new bool[width, height];
            var oneWayCells = new bool[width, height];
            var feet = new List<Foot>();

            for (int row = 0; row < height; row++)
            {
                string line = lines[row];
                int y = height - 1 - row;
                for (int x = 0; x < line.Length; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    char c = line[x];
                    char next = x + 1 < line.Length ? line[x + 1] : '\0';
                    switch (c)
                    {
                        case '.':
                        case ' ':
                            break;
                        case '#':
                            solid.SetTile(cell, ground);
                            break;
                        case '/':   // 45° slope rising to the right
                            solid.SetTile(cell, s45Right);
                            feet.Add(new Foot { x = x, y = y - 1, tile = foot45Right });
                            break;
                        case '\\':  // 45° slope rising to the left
                            solid.SetTile(cell, s45Left);
                            feet.Add(new Foot { x = x, y = y - 1, tile = foot45Left });
                            break;
                        case '[':   // 22.5° rising to the right: low cell, then high cell
                            if (next != '[')
                            {
                                Debug.LogWarning("LevelLoader: a 22.5° slope needs two cells, '[['. Single '[' at " + x + "," + y + " skipped.");
                                break;
                            }
                            solid.SetTile(cell, s22RightLow);
                            solid.SetTile(cell + Vector3Int.right, s22RightHigh);
                            feet.Add(new Foot { x = x, y = y - 1, tile = foot22Right });
                            x++;
                            break;
                        case ']':   // 22.5° rising to the left: high cell, then low cell
                            if (next != ']')
                            {
                                Debug.LogWarning("LevelLoader: a 22.5° slope needs two cells, ']]'. Single ']' at " + x + "," + y + " skipped.");
                                break;
                            }
                            solid.SetTile(cell, s22LeftHigh);
                            solid.SetTile(cell + Vector3Int.right, s22LeftLow);
                            feet.Add(new Foot { x = x + 1, y = y - 1, tile = foot22Left });
                            x++;
                            break;
                        case '=':
                            oneWay.SetTile(cell, oneWayTile);
                            oneWayCells[x, y] = true;
                            break;
                        case 'H':
                            ladder.SetTile(cell, ladderTile);
                            ladderCells[x, y] = true;
                            break;
                        case '|':   // licorice rope: climbed like a ladder
                            ladder.SetTile(cell, ropeTile);
                            ropeCells[x, y] = true;
                            break;
                        case '~':   // chocolate river: the animated surface on the top cell of each column
                            bool riverAbove = row > 0 && x < lines[row - 1].Length && lines[row - 1][x] == '~';
                            hazard.SetTile(cell, riverAbove ? riverTile : riverSurfaceTile);
                            break;
                        case '^':   // rock-candy spikes, pointing away from the solid tile they stand on
                            hazard.SetTile(cell, spikesTile);
                            float angle = SpikeAngle(lines, row, x);
                            if (angle != 0f)
                            {
                                hazard.SetTileFlags(cell, TileFlags.None);
                                hazard.SetTransformMatrix(cell, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)));
                            }
                            break;
                        case 'P':
                            result.playerStart = new Vector2(x + 0.5f, y);
                            result.foundStart = true;
                            break;
                        // Entities: placed by the baker from the list below.
                        case 'C':   // campfire
                        case 'S':   // tutorial sign
                        case 'd':   // training dummy (test)
                        case 'z':   // spiky dummy (test)
                        case '$':   // crumb
                        case '*':   // golden cherry
                        case 'a':   // soldier snail
                        case 'b':   // mercenary bee
                        case 't':   // bitter beetle
                        case 'm':   // medicine
                        case 'r':   // rat guard
                        case 'J':   // jelly bounce pad
                        case 'I':   // melting platform
                        case 'K':   // King Cheddar (Boss Room)
                        case 'D':   // door to the next scene (the castle gate)
                            result.spawns.Add(new Spawn { symbol = c, x = x, y = y });
                            break;
                        default:
                            skipped.Add(c);
                            break;
                    }
                }
            }

            PlaceFeet(feet, lines, width, height, solid);
            solid.RefreshAllTiles(); // the ground rule tiles look at their final neighbours
            LevelRuntime.RebuildGroundCollider(solid); // now, not at the next editor update: the bake saves right away

            PaintLadderTops(ladderCells, oneWayCells, width, height, ladder, ladderTile);
            PaintLadderTops(ropeCells, oneWayCells, width, height, ladder, ropeTile);

            if (skipped.Count > 0)
            {
                var message = new StringBuilder("LevelLoader: skipped map characters that are not built yet: ");
                foreach (char c in skipped) message.Append('\'').Append(c).Append("' ");
                Debug.LogWarning(message.ToString());
            }
            if (!result.foundStart) Debug.LogWarning("LevelLoader: no 'P' player start in level '" + levelName + "'.");

            return result;
        }

        static void ReadHeader(List<string> header, string levelName, Result result)
        {
            foreach (string line in header)
            {
                string[] parts = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;

                if (parts[0] == "@zone")
                {
                    Zone zone = ParseZone(line);
                    if (zone != null)
                    {
                        result.zones.Add(zone);
                        continue;
                    }
                }

                if (parts[0] == "@pit" && parts.Length == 5 && TryNumbers(parts, 1, out float[] pit))
                {
                    result.pits.Add(new Rect(pit[0], pit[1], pit[2], pit[3]));
                    continue;
                }

                if (parts[0] == "@rope" && (parts.Length == 4 || (parts.Length == 5 && parts[4] == "closed"))
                    && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ropeX)
                    && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float ropeTop)
                    && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ropeLength))
                {
                    result.ropes.Add(new Rope { x = ropeX, top = ropeTop, length = Mathf.Max(2, ropeLength), closed = parts.Length == 5 });
                    continue;
                }

                if (parts[0] == "@deco"
                    && parts.Length >= 4
                    && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                {
                    result.decos.Add(new Deco { name = parts[1], position = new Vector2(x, y - GroundSink) });
                    continue;
                }

                Debug.LogWarning("LevelLoader: header line not understood in level '" + levelName + "': " + line);
            }
        }

        static bool TryNumbers(string[] parts, int from, out float[] numbers)
        {
            numbers = new float[4];
            for (int i = 0; i < numbers.Length; i++)
            {
                if (!float.TryParse(parts[from + i], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return false;
            }
            return true;
        }

        /// <summary>The zones declared in a level draft's header (for the bake window).</summary>
        public static List<Zone> ReadZones(string levelName)
        {
            var zones = new List<Zone>();
            string text = DataLoader.LoadText("levels/" + levelName);
            if (string.IsNullOrEmpty(text)) return zones;

            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                if (!line.StartsWith("@zone")) continue;
                Zone zone = ParseZone(line);
                if (zone != null) zones.Add(zone);
            }
            return zones;
        }

        /// <summary>@zone id x y width height "TITLE" ambient difficulty. Null when the line is malformed.</summary>
        static Zone ParseZone(string line)
        {
            string[] quoted = line.Split('"');
            if (quoted.Length != 3) return null;

            var spaces = new[] { ' ', '\t' };
            string[] before = quoted[0].Split(spaces, System.StringSplitOptions.RemoveEmptyEntries);
            string[] after = quoted[2].Split(spaces, System.StringSplitOptions.RemoveEmptyEntries);
            bool hand = after.Length == 3 && after[2] == "hand";
            if (before.Length != 6 || (after.Length != 2 && !hand)) return null;

            var n = new float[4];
            for (int i = 0; i < n.Length; i++)
            {
                if (!float.TryParse(before[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i])) return null;
            }

            return new Zone
            {
                id = before[1],
                rect = new Rect(n[0], n[1], n[2], n[3]),
                title = quoted[1],
                ambient = after[0],
                difficulty = after[1],
                handBuilt = hand
            };
        }

        static bool SolidChar(List<string> lines, int row, int x)
        {
            if (row < 0 || row >= lines.Count || x < 0 || x >= lines[row].Length) return false;
            char c = lines[row][x];
            return c == '#' || c == '/' || c == '\\' || c == '[' || c == ']';
        }

        /// <summary>
        /// Spikes point up when they stand on solid ground; otherwise they hang from the ceiling (180°)
        /// or stick out of a wall on their left (-90°, pointing right) or right (90°, pointing left).
        /// </summary>
        static float SpikeAngle(List<string> lines, int row, int x)
        {
            if (SolidChar(lines, row + 1, x)) return 0f;   // the row below is the next line
            if (SolidChar(lines, row - 1, x)) return 180f;
            if (SolidChar(lines, row, x - 1)) return -90f;
            if (SolidChar(lines, row, x + 1)) return 90f;
            return 0f;
        }

        /// <summary>Puts a foot tile under the low end of each slope, where the map has '#'.</summary>
        static void PlaceFeet(List<Foot> feet, List<string> lines, int width, int height, Tilemap solid)
        {
            foreach (Foot foot in feet)
            {
                int row = height - 1 - foot.y;
                bool groundBelow = foot.y >= 0 && row < lines.Count && foot.x < lines[row].Length && lines[row][foot.x] == '#';
                if (groundBelow)
                    solid.SetTile(new Vector3Int(foot.x, foot.y, 0), foot.tile);
                else
                    Debug.LogWarning("LevelLoader: the slope above " + foot.x + "," + foot.y + " has no '#' under its low end; its frosting will look pinched.");
            }
        }

        static TileBase FindTile(AssetCatalog catalog, string tileName)
        {
            TileBase tile = catalog != null ? catalog.FindTile(tileName) : null;
            if (tile == null) Debug.LogWarning("LevelLoader: tile '" + tileName + "' is missing. Run Tools > Cake Dog > Build All.");
            return tile;
        }

        /// <summary>An empty level tilemap on the given layer; <paramref name="collide"/> for solid ground.</summary>
        public static Tilemap CreateTilemap(Transform parent, string objectName, string layerName, int sortingOrder, bool collide)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);

            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0) go.layer = layer;

            var tilemap = go.AddComponent<Tilemap>();
            var renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;

            if (collide)
            {
                // One merged collider per tilemap keeps the shapes smooth (no seams to catch on).
                var tileCollider = go.AddComponent<TilemapCollider2D>();
                tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
                var composite = go.AddComponent<CompositeCollider2D>();
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
                go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            }

            return tilemap;
        }

        /// <summary>
        /// A ladder with a one-way platform directly above it reaches up through that platform, so
        /// climbing to the top puts Creampup on the platform. The ladder is painted into that cell too:
        /// its top piece (candy-cane hooks) shows over the wafer, and LevelRuntime's climb zone covers it.
        /// </summary>
        static void PaintLadderTops(bool[,] cells, bool[,] oneWayCells, int width, int height, Tilemap ladderMap, TileBase ladderTile)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y + 1 < height; y++)
                {
                    bool runTop = cells[x, y] && !cells[x, y + 1];
                    if (runTop && oneWayCells[x, y + 1]) ladderMap.SetTile(new Vector3Int(x, y + 1, 0), ladderTile);
                }
            }
        }
    }
}
