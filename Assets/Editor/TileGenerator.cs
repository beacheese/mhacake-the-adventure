using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds the tile assets from the HD tile sheets in Assets/Art/Tiles (Docs/Art/TILESET.md) into
    /// Assets/Art/Tiles/Generated. Run the sprite import step first (it slices the sheets).
    ///
    /// Per zone (meadow, cave, approach, castle):
    ///   &lt;zone&gt;_ground          GroundRuleTile: 16 sprites from the 4-neighbour mask, random fill/top variants
    ///   &lt;zone&gt;_s45_r / _s45_l  45° slopes (/ and \), collider from the sprite's physics shape
    ///   &lt;zone&gt;_s22_r_low, _s22_r_high, _s22_l_high, _s22_l_low   22.5° slopes ([[ and ]])
    ///   &lt;zone&gt;_foot45_r, _foot45_l, _foot22_r, _foot22_l       feet under the low end of each slope
    ///   &lt;zone&gt;_oneway          left / middle / right / single wafer, picked from its neighbours
    /// Common: ladder (ladder_top where nothing climbable is above), rope (top / middle / end),
    /// spikes, river (body) and river_surface (animated, 8 fps).
    ///
    /// Slope physics shapes are set here from the TILESET.md table, not traced from the art.
    /// Safe to re-run: existing assets are updated in place, so painted tilemaps keep working.
    /// </summary>
    public static class TileGenerator
    {
        public const string TilesRoot = ArtSpecs.TilesFolder;
        public const string GeneratedFolder = TilesRoot + "/Generated";

        const int Up = 1, Right = 2, Down = 4, Left = 8;

        public static void Run()
        {
            EditorUtil.EnsureFolder(GeneratedFolder);
            int built = 0;

            foreach (string zone in ArtSpecs.TileZones)
            {
                Dictionary<int, Sprite> main = LoadSlices(TilesRoot + "/tiles_hd_" + zone + ".png");
                string slopesPath = TilesRoot + "/tiles_hd_" + zone + "_slopes.png";
                ApplySlopeShapes(slopesPath);
                Dictionary<int, Sprite> slopes = LoadSlices(slopesPath);
                if (main.Count < 24 || slopes.Count < 10)
                {
                    Debug.LogWarning("TileGenerator: the " + zone + " tile sheets are missing or not sliced yet (run the sprite import step).");
                    continue;
                }

                BuildGround(zone, main);
                BuildPiece(zone + "_s45_r", slopes[0], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_s45_l", slopes[1], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_s22_r_low", slopes[2], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_s22_r_high", slopes[3], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_s22_l_high", slopes[4], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_s22_l_low", slopes[5], Tile.ColliderType.Sprite);
                BuildPiece(zone + "_foot45_r", slopes[6], Tile.ColliderType.Grid);
                BuildPiece(zone + "_foot45_l", slopes[7], Tile.ColliderType.Grid);
                BuildPiece(zone + "_foot22_r", slopes[8], Tile.ColliderType.Grid);
                BuildPiece(zone + "_foot22_l", slopes[9], Tile.ColliderType.Grid);
                BuildOneWay(zone + "_oneway", main[20], main[21], main[22], main[23]);
                built += 12;
            }

            Dictionary<int, Sprite> common = LoadSlices(TilesRoot + "/tiles_hd_common.png");
            if (common.Count >= 7)
            {
                // The drawn ladder (spec §6) when it is sliced: its body, and in the top cell behind the
                // wafer only the part below the wafer. Otherwise the candy-cane ladder from the common sheet.
                Dictionary<int, Sprite> drawn = LoadSlices(TilesRoot + "/" + ArtSpecs.LadderFile + ".png");
                if (drawn.ContainsKey(0) && drawn.ContainsKey(1))
                    BuildVertical("ladder", drawn[0], drawn[1], null);
                else
                    BuildVertical("ladder", common[1], common[0], null);
                BuildVertical("rope", common[3], common[2], common[4]);
                BuildPlain("spikes", common[5]);
                BuildPlain("river", common[6]);
                built += 4;
            }
            else Debug.LogWarning("TileGenerator: tiles_hd_common.png is missing or not sliced yet.");

            Dictionary<int, Sprite> river = LoadSlices(TilesRoot + "/river_hd_surface.png");
            if (river.Count > 0)
            {
                BuildAnimated("river_surface", river.OrderBy(p => p.Key).Select(p => p.Value).ToArray(), 8f);
                built++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("TileGenerator: " + built + " tile asset(s) up to date in " + GeneratedFolder + ".");
        }

        // --- Sprites ---

        /// <summary>The slices of a sheet by index (slice "&lt;file&gt;_7" is index 7).</summary>
        static Dictionary<int, Sprite> LoadSlices(string path)
        {
            var slices = new Dictionary<int, Sprite>();
            foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
            {
                int underscore = sprite.name.LastIndexOf('_');
                if (underscore >= 0 && int.TryParse(sprite.name.Substring(underscore + 1), out int index))
                    slices[index] = sprite;
            }
            return slices;
        }

        /// <summary>
        /// Sets the physics shapes of slope slices 0-5 from the TILESET.md table. The Sprite Editor
        /// stores outline points in pixels from the centre of the slice. Does nothing when they are
        /// already right, so re-running Build All costs no reimport.
        /// </summary>
        static void ApplySlopeShapes(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) return;
            provider.InitSpriteEditorDataProvider();

            SpriteRect[] rects = provider.GetSpriteRects();
            var outlines = provider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            if (rects == null || outlines == null) return;

            bool changed = false;
            for (int i = 0; i < ArtSpecs.SlopeShapes.Length; i++)
            {
                SpriteRect rect = rects.FirstOrDefault(r => r.name.EndsWith("_" + i));
                if (rect == null) continue;

                // Table: tile pixels, origin top-left, y down. Outline: pixels from the centre, y up.
                Vector2[] shape = ArtSpecs.SlopeShapes[i].Select(p => new Vector2(p.x - 64f, 64f - p.y)).ToArray();
                List<Vector2[]> current = outlines.GetOutlines(rect.spriteID);
                if (current != null && current.Count == 1 && SameShape(current[0], shape)) continue;

                outlines.SetOutlines(rect.spriteID, new List<Vector2[]> { shape });
                changed = true;
            }

            if (!changed) return;
            provider.Apply();
            importer.SaveAndReimport();
        }

        static bool SameShape(Vector2[] a, Vector2[] b)
        {
            if (a == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if ((a[i] - b[i]).sqrMagnitude > 0.0001f) return false;
            }
            return true;
        }

        // --- Tile assets ---

        /// <summary>Loads the asset of type T at the path, or creates it (replacing an asset of another type).</summary>
        static T LoadOrCreate<T>(string tileName) where T : TileBase
        {
            string path = GeneratedFolder + "/" + tileName + ".asset";
            Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing is T typed) return typed;
            if (existing != null) AssetDatabase.DeleteAsset(path);

            T tile = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        static void BuildPiece(string tileName, Sprite sprite, Tile.ColliderType collider)
        {
            var tile = LoadOrCreate<GroundPieceTile>(tileName);
            tile.sprite = sprite;
            tile.colliderType = collider;
            EditorUtility.SetDirty(tile);
        }

        static void BuildPlain(string tileName, Sprite sprite)
        {
            var tile = LoadOrCreate<Tile>(tileName);
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None; // hazards get their trigger zones in code
            tile.flags = TileFlags.LockColor;           // not the transform: spikes are turned for walls and ceilings
            EditorUtility.SetDirty(tile);
        }

        static void BuildAnimated(string tileName, Sprite[] frames, float fps)
        {
            var tile = LoadOrCreate<AnimatedTile>(tileName);
            tile.m_AnimatedSprites = frames;
            tile.m_MinSpeed = fps;
            tile.m_MaxSpeed = fps;
            tile.m_TileColliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }

        /// <summary>The zone's ground: one rule per 4-neighbour mask, random variants for 15 and 14.</summary>
        static void BuildGround(string zone, Dictionary<int, Sprite> sheet)
        {
            var tile = LoadOrCreate<GroundRuleTile>(zone + "_ground");
            tile.m_DefaultSprite = sheet[15];
            tile.m_DefaultColliderType = Tile.ColliderType.Grid;
            tile.m_TilingRules = new List<RuleTile.TilingRule>();

            // Most specific first does not matter here: every rule sets all four neighbours.
            for (int mask = 0; mask < 16; mask++)
            {
                RuleTile.TilingRule rule = NewRule(Tile.ColliderType.Grid);
                SetNeighbours(rule,
                    (Vector3Int.up, (mask & Up) != 0),
                    (Vector3Int.right, (mask & Right) != 0),
                    (Vector3Int.down, (mask & Down) != 0),
                    (Vector3Int.left, (mask & Left) != 0));

                if (mask == 15) SetRandom(rule, sheet[15], sheet[16], sheet[17]);
                else if (mask == 14) SetRandom(rule, sheet[14], sheet[18], sheet[19]);
                else rule.m_Sprites = new[] { sheet[mask] };
                tile.m_TilingRules.Add(rule);
            }
            EditorUtility.SetDirty(tile);
        }

        /// <summary>A wafer platform: ends and middle picked from the left and right neighbours. No collider.</summary>
        static void BuildOneWay(string tileName, Sprite left, Sprite middle, Sprite right, Sprite single)
        {
            var tile = LoadOrCreate<RuleTile>(tileName);
            tile.m_DefaultSprite = single;
            tile.m_DefaultColliderType = Tile.ColliderType.None;
            tile.m_TilingRules = new List<RuleTile.TilingRule>
            {
                SideRule(middle, true, true),
                SideRule(left, false, true),
                SideRule(right, true, false),
            };
            EditorUtility.SetDirty(tile);
        }

        static RuleTile.TilingRule SideRule(Sprite sprite, bool leftThis, bool rightThis)
        {
            RuleTile.TilingRule rule = NewRule(Tile.ColliderType.None);
            SetNeighbours(rule, (Vector3Int.left, leftThis), (Vector3Int.right, rightThis));
            rule.m_Sprites = new[] { sprite };
            return rule;
        }

        /// <summary>Ladder or rope: a top piece where nothing of the same kind is above, an end piece where nothing is below.</summary>
        static void BuildVertical(string tileName, Sprite middle, Sprite top, Sprite bottom)
        {
            var tile = LoadOrCreate<RuleTile>(tileName);
            tile.m_DefaultSprite = middle;
            tile.m_DefaultColliderType = Tile.ColliderType.None;
            tile.m_TilingRules = new List<RuleTile.TilingRule>();

            RuleTile.TilingRule topRule = NewRule(Tile.ColliderType.None);
            SetNeighbours(topRule, (Vector3Int.up, false));
            topRule.m_Sprites = new[] { top };
            tile.m_TilingRules.Add(topRule);

            if (bottom != null)
            {
                RuleTile.TilingRule bottomRule = NewRule(Tile.ColliderType.None);
                SetNeighbours(bottomRule, (Vector3Int.down, false));
                bottomRule.m_Sprites = new[] { bottom };
                tile.m_TilingRules.Add(bottomRule);
            }
            EditorUtility.SetDirty(tile);
        }

        static RuleTile.TilingRule NewRule(Tile.ColliderType collider)
        {
            return new RuleTile.TilingRule
            {
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single,
                m_ColliderType = collider,
                m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
                m_Neighbors = new List<int>(),
                m_NeighborPositions = new List<Vector3Int>(),
            };
        }

        /// <summary>Each entry: neighbour offset and whether it must be "this" (true) or "not this" (false).</summary>
        static void SetNeighbours(RuleTile.TilingRule rule, params (Vector3Int offset, bool isThis)[] neighbours)
        {
            foreach (var (offset, isThis) in neighbours)
            {
                rule.m_NeighborPositions.Add(offset);
                rule.m_Neighbors.Add(isThis ? RuleTile.TilingRuleOutput.Neighbor.This : RuleTile.TilingRuleOutput.Neighbor.NotThis);
            }
        }

        static void SetRandom(RuleTile.TilingRule rule, params Sprite[] sprites)
        {
            rule.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random;
            rule.m_Sprites = sprites;
            rule.m_PerlinScale = 0.9f;
        }
    }
}
