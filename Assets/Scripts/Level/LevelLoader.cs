using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog
{
    /// <summary>
    /// Builds a level from an ASCII map in Resources/Data/levels (1 character = 1 tile = 1 world unit).
    /// The first text line is the top row. Understood so far:
    ///   #  solid ground     =  one-way platform     H  ladder     P  player start     . or space  empty
    ///   /  45° slope rising to the right     \  45° slope rising to the left (part of the solid ground)
    ///   C  campfire   $  crumb   *  golden cherry   m  medicine   (entities, built by EntitySpawner)
    ///   a  soldier ant   b  mercenary bee   t  bitter beetle
    ///   d  training dummy   z  spiky dummy   (test objects for Milestone 2)
    /// Other characters from the spec are skipped with a warning until their milestone.
    /// </summary>
    public static class LevelLoader
    {
        /// <summary>One entity character found in the map, with its grid cell (x right, y up from the bottom row).</summary>
        public struct Spawn
        {
            public char symbol;
            public int x;
            public int y;

            /// <summary>Stable id for collected-pickup tracking: level name plus grid position.</summary>
            public string Id(string levelName) => levelName + ":" + x + "," + y;
        }

        public class Result
        {
            public GameObject root;
            public Rect bounds;
            public Vector2 playerStart;
            public bool foundStart;
            public readonly List<Spawn> spawns = new List<Spawn>();
        }

        public static Result Build(string levelName, string theme, AssetCatalog catalog)
        {
            string text = DataLoader.LoadText("levels/" + levelName);
            if (string.IsNullOrEmpty(text)) return null;

            string[] lines = text.Replace("\r", "").Split('\n');
            int rowCount = lines.Length;
            while (rowCount > 0 && lines[rowCount - 1].Length == 0) rowCount--;

            int width = 0;
            for (int i = 0; i < rowCount; i++) width = Mathf.Max(width, lines[i].Length);
            int height = rowCount;
            if (width == 0 || height == 0)
            {
                Debug.LogError("LevelLoader: level '" + levelName + "' is empty.");
                return null;
            }

            var result = new Result { bounds = new Rect(0f, 0f, width, height) };

            var root = new GameObject("Level_" + levelName);
            root.AddComponent<Grid>();
            result.root = root;

            Tilemap solid = CreateTilemap(root.transform, "Solid", Layers.GroundName, -10, true);
            // One-way platforms: the tilemap only draws them; thin colliders are built per run below.
            Tilemap oneWay = CreateTilemap(root.transform, "OneWay", Layers.OneWayName, -8, false);
            Tilemap ladder = CreateTilemap(root.transform, "Ladder", Layers.ClimbableName, -9, false); // behind the pink strips

            TileBase solidTile = FindTile(catalog, theme + "_solid");
            TileBase slopeRightTile = FindTile(catalog, theme + "_slope_r");
            TileBase slopeLeftTile = FindTile(catalog, theme + "_slope_l");
            TileBase oneWayTile = FindTile(catalog, "oneway");
            TileBase ladderTile = FindTile(catalog, "ladder");

            var skipped = new SortedSet<char>();
            var ladderCells = new bool[width, height];
            var oneWayCells = new bool[width, height];

            for (int row = 0; row < height; row++)
            {
                string line = lines[row];
                int y = height - 1 - row;
                for (int x = 0; x < line.Length; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    switch (line[x])
                    {
                        case '.':
                        case ' ':
                            break;
                        case '/':   // 45° slope rising to the right
                            solid.SetTile(cell, slopeRightTile);
                            break;
                        case '\\':  // 45° slope rising to the left
                            solid.SetTile(cell, slopeLeftTile);
                            break;
                        case '#':
                            solid.SetTile(cell, solidTile);
                            break;
                        case '=':
                            oneWay.SetTile(cell, oneWayTile);
                            oneWayCells[x, y] = true;
                            break;
                        case 'H':
                            ladder.SetTile(cell, ladderTile);
                            ladderCells[x, y] = true;
                            break;
                        case 'P':
                            result.playerStart = new Vector2(x + 0.5f, y);
                            result.foundStart = true;
                            break;
                        // Entities: built by EntitySpawner from the list below.
                        case 'C':   // campfire
                        case 'd':   // training dummy (test)
                        case 'z':   // spiky dummy (test)
                        case '$':   // crumb
                        case '*':   // golden cherry
                        case 'a':   // soldier ant
                        case 'b':   // mercenary bee
                        case 't':   // bitter beetle
                        case 'm':   // medicine
                            result.spawns.Add(new Spawn { symbol = line[x], x = x, y = y });
                            break;
                        default:
                            skipped.Add(line[x]);
                            break;
                    }
                }
            }

            BuildOneWayColliders(root.transform, oneWayCells, width, height);
            BuildLadderColliders(root.transform, ladderCells, oneWayCells, width, height, ladder, ladderTile);

            if (skipped.Count > 0)
            {
                var message = new StringBuilder("LevelLoader: skipped map characters that are not built yet: ");
                foreach (char c in skipped) message.Append('\'').Append(c).Append("' ");
                Debug.LogWarning(message.ToString());
            }
            if (!result.foundStart) Debug.LogWarning("LevelLoader: no 'P' player start in level '" + levelName + "'.");

            return result;
        }

        static TileBase FindTile(AssetCatalog catalog, string tileName)
        {
            TileBase tile = catalog != null ? catalog.FindTile(tileName) : null;
            if (tile == null) Debug.LogWarning("LevelLoader: tile '" + tileName + "' is missing. Run Tools > Cake Dog > Build All.");
            return tile;
        }

        static Tilemap CreateTilemap(Transform parent, string objectName, string layerName, int sortingOrder, bool collide)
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
        /// Thickness of a one-way platform's collider: the top 3 pixels of the tile, matching the
        /// drawn strip. A full-tile collider let Brownie end up inside the platform.
        /// </summary>
        public const float OneWayThickness = 3f / 16f;

        /// <summary>Width of a ladder's climb zone: its rails span 10 of the tile's 16 pixels.</summary>
        public const float LadderWidth = 10f / 16f;

        /// <summary>
        /// One thin trigger box per horizontal run of '=' tiles, flush with the top of the tiles.
        /// Physics never collides with them; PlayerController decides standing, landing and dropping
        /// through in code, which is what makes them one-way.
        /// </summary>
        static void BuildOneWayColliders(Transform parent, bool[,] cells, int width, int height)
        {
            int layer = LayerMask.NameToLayer(Layers.OneWayName);

            for (int y = 0; y < height; y++)
            {
                int x = 0;
                while (x < width)
                {
                    if (!cells[x, y])
                    {
                        x++;
                        continue;
                    }

                    int start = x;
                    while (x < width && cells[x, y]) x++;
                    int length = x - start;

                    var go = new GameObject("OneWayCollider");
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(start + length / 2f, y + 1f - OneWayThickness / 2f, 0f);
                    if (layer >= 0) go.layer = layer;

                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(length, OneWayThickness);
                    box.isTrigger = true;
                }
            }
        }

        /// <summary>
        /// One trigger box per vertical run of ladder tiles, so the climb code can read the ladder's top
        /// and bottom. A ladder with a one-way platform directly above it reaches up through that
        /// platform, so climbing to the top puts Brownie on the platform's surface; the ladder is also
        /// drawn in that cell (behind the pink strip) so Brownie never seems to climb empty air.
        /// The collider is as wide as the ladder's rails (10 of 16 pixels).
        /// </summary>
        static void BuildLadderColliders(Transform parent, bool[,] cells, bool[,] oneWayCells, int width, int height,
                                         Tilemap ladderMap, TileBase ladderTile)
        {
            int layer = LayerMask.NameToLayer(Layers.ClimbableName);

            for (int x = 0; x < width; x++)
            {
                int y = 0;
                while (y < height)
                {
                    if (!cells[x, y])
                    {
                        y++;
                        continue;
                    }

                    int start = y;
                    while (y < height && cells[x, y]) y++;
                    int length = y - start;
                    if (y < height && oneWayCells[x, y])
                    {
                        ladderMap.SetTile(new Vector3Int(x, y, 0), ladderTile);
                        length++;
                    }

                    var go = new GameObject("LadderCollider");
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(x + 0.5f, start + length / 2f, 0f);
                    if (layer >= 0) go.layer = layer;

                    var box = go.AddComponent<BoxCollider2D>();
                    box.isTrigger = true;
                    box.size = new Vector2(LadderWidth, length);
                }
            }
        }
    }
}
