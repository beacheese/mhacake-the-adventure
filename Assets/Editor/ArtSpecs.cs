using System.Collections.Generic;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>One strip of frames in a sheet with the 4 px extruded gutter (Docs/Art/OBJECTS.md, TILESET.md).</summary>
    public class StripSpec
    {
        public int cellWidth;
        public int cellHeight;
        public Vector2 pivot;
    }

    /// <summary>
    /// One deco piece (Docs/Art/DECO.md). <see cref="file"/> is relative to Art/Deco, without ".png"
    /// ("deco_meadow_flower_pink", "Town/deco_town_lamp"); the prefab is Deco_ + the name after "deco_".
    /// </summary>
    public class DecoSpec
    {
        public string file;
        public int sortingOrder;
        public float swayDegrees;   // 0 = no sway
        public float swayPeriod;
        /// <summary>Drawn in Tiled mode, so its width can be stretched (Sprite Renderer Size, or the Rect tool).</summary>
        public bool tiled;
        /// <summary>A pulsing glow behind it (the campfire glow sprite): size in tiles (0 = none), centre and colour.</summary>
        public float glowSize;
        public Vector2 glowOffset;
        public Color glowColor = Color.white;
    }

    /// <summary>
    /// One parallax layer (Docs/Art/BACKGROUNDS.md for the generated _hd files, spec §6 for the hand-drawn
    /// sets). <see cref="file"/> is relative to Art/Backgrounds, without ".png" (for example
    /// "DessertForest/bg04" or "bg_meadow_0_sky_hd").
    /// </summary>
    public class LayerSpec
    {
        public string file;
        public string alternate;    // drawn on every other side-by-side copy (null = none)
        public float speed;
        public bool wrapX;
        public bool wrapY;
        public bool extendBottom;
        public int order;
        public Vector2 screenOffset;
        public Color tint = Color.white;
    }

    /// <summary>
    /// Where the real art lives and the per-file numbers from the team's art docs (Docs/Art/).
    /// The import step, the tile generator and the prefab generator all read from here.
    /// </summary>
    public static class ArtSpecs
    {
        public const string ArtRoot = "Assets/Art";
        public const string TilesFolder = ArtRoot + "/Tiles";
        public const string ObjectsFolder = ArtRoot + "/Objects";
        public const string ItemsFolder = ArtRoot + "/Items";
        public const string DecoFolder = ArtRoot + "/Deco";
        public const string BackgroundsFolder = ArtRoot + "/Backgrounds";
        public const string UIFolder = ArtRoot + "/UI";

        /// <summary>Extruded gutter around every cell of a sliced sheet: Offset 4, Padding 8.</summary>
        public const int Gutter = 4;

        /// <summary>HD art: 128 px = 1 tile. Backgrounds use 64 (their maths is in game pixels).</summary>
        public const float SpritePpu = 128f;
        public const float BackgroundPpu = 64f;

        /// <summary>
        /// The team's hand-drawn backgrounds (subfolders of Art/Backgrounds: DessertForest, Town, Castle):
        /// 2304 x 1296 layers, one picture = one screen (20 x 11.25 tiles), spec §2a.
        /// </summary>
        public const float HandDrawnBackgroundPpu = 115.2f;

        /// <summary>
        /// The drawn ladder (Art/Tiles/ladder.png, one 128 px cell that tiles vertically). Slice 0 is the
        /// whole cell (the ladder's body). Slice 1 is the part below the one-way wafer (the wafer art is the
        /// top 56 px of its cell), used in the cell behind a wafer at the ladder's top, so the rails stop
        /// under the platform instead of drawing over it. Its pivot keeps it at the bottom of the cell.
        /// </summary>
        public const string LadderFile = "ladder";
        public static readonly (Rect rect, Vector2 pivot)[] LadderSlices =
        {
            (new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f)),
            (new Rect(0f, 0f, 128f, 72f), new Vector2(0.5f, 64f / 72f)),
        };

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        /// <summary>Strips in Art/Objects (frames &gt; 1). Everything else there is a single image.</summary>
        public static readonly Dictionary<string, StripSpec> ObjectStrips = new Dictionary<string, StripSpec>
        {
            { "obj_campfire_ignite", new StripSpec { cellWidth = 192, cellHeight = 320, pivot = Bottom } },
            { "obj_campfire_lit", new StripSpec { cellWidth = 192, cellHeight = 320, pivot = Bottom } },
            { "obj_gate", new StripSpec { cellWidth = 128, cellHeight = 384, pivot = Bottom } },
            { "fx_sparkle_strip", new StripSpec { cellWidth = 64, cellHeight = 64, pivot = Center } },
        };

        /// <summary>Single images in Art/Objects with a centre pivot (the rest are bottom pivot).</summary>
        public static readonly HashSet<string> CenterPivotObjects = new HashSet<string> { "obj_campfire_glow" };

        /// <summary>Zones that have a tile sheet: tiles_hd_&lt;zone&gt;.png and tiles_hd_&lt;zone&gt;_slopes.png.</summary>
        public static readonly string[] TileZones = { "meadow", "cave", "approach", "castle" };

        public static readonly DecoSpec[] MeadowDeco =
        {
            new DecoSpec { file = "deco_meadow_lollipop_tree_big", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_lollipop_tree_small", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_cotton_candy_bush", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_gumdrop_cluster", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_macaron_mushroom", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_flower_pink", sortingOrder = SortOrder.BackDeco, swayDegrees = 4f, swayPeriod = 2.4f },
            new DecoSpec { file = "deco_meadow_flower_blue", sortingOrder = SortOrder.BackDeco, swayDegrees = 4f, swayPeriod = 2.4f },
            new DecoSpec { file = "deco_meadow_grass_tuft_a", sortingOrder = SortOrder.ForegroundGrass, swayDegrees = 2.5f, swayPeriod = 2.0f },
            new DecoSpec { file = "deco_meadow_grass_tuft_b", sortingOrder = SortOrder.ForegroundGrass, swayDegrees = 2.5f, swayPeriod = 2.0f },
            new DecoSpec { file = "deco_meadow_wafer_leaves", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_pretzel_fence", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_pretzel_fence_end_l", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_pretzel_fence_end_r", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "deco_meadow_picnic_set", sortingOrder = SortOrder.BackDeco },
        };

        /// <summary>
        /// Town deco (Art/Deco/Town, final size, PPU 128, bottom-centre pivot). Back pieces at -10;
        /// bush and gumdrops in front of Creampup (+5) and swaying like the Meadow grass. The fence is
        /// tiled sideways. The crate is not deco: it is the Crate one-way platform prefab.
        /// </summary>
        public static readonly DecoSpec[] TownDeco =
        {
            new DecoSpec
            {
                file = "Town/deco_town_lamp", sortingOrder = SortOrder.BackDeco,
                // The pink bulb's centre is about 54 px below the top of the 384 px picture.
                glowSize = 1.6f, glowOffset = new Vector2(0f, 2.58f), glowColor = new Color(1f, 0.56f, 0.8f, 0.5f)
            },
            new DecoSpec { file = "Town/deco_town_banner", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "Town/deco_town_barrel", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "Town/deco_town_bench", sortingOrder = SortOrder.BackDeco },
            new DecoSpec { file = "Town/deco_town_fence", sortingOrder = SortOrder.BackDeco, tiled = true },
            new DecoSpec { file = "Town/deco_town_bush", sortingOrder = SortOrder.ForegroundGrass, swayDegrees = 2.5f, swayPeriod = 2.0f },
            new DecoSpec { file = "Town/deco_town_gumdrops", sortingOrder = SortOrder.ForegroundGrass, swayDegrees = 2.5f, swayPeriod = 2.0f },
        };

        /// <summary>Deco files drawn in Tiled mode (imported with a Full Rect mesh, which tiling needs).</summary>
        public static readonly HashSet<string> TiledDecoFiles = new HashSet<string> { "deco_town_fence" };

        /// <summary>The crate, a one-way platform prefab (Level/Crate), not deco.</summary>
        public const string CrateFile = "Town/deco_town_crate";

        static LayerSpec L(string file, float speed, bool wrapX, bool extendBottom, int order, float ox = 0f, float oy = 0f,
                           bool wrapY = false, string alternate = null, Color? tint = null)
        {
            return new LayerSpec
            {
                file = file, alternate = alternate, speed = speed, wrapX = wrapX, wrapY = wrapY, extendBottom = extendBottom,
                order = order, screenOffset = new Vector2(ox, oy), tint = tint ?? Color.white
            };
        }

        /// <summary>
        /// The Town sky (town01, peach to yellow) is close to Creampup's cream, so it is multiplied by
        /// a cool lilac-blue (spec §2a "open art issues": ~25% cooler). Peach becomes a dusty rose and
        /// the yellow a softer green; Creampup's cream and sponge stay well apart from both.
        /// </summary>
        public static readonly Color TownSkyTint = new Color(0.82f, 0.88f, 1f);

        /// <summary>
        /// King Cheddar's frames: <c>KingCheddar/&lt;anim&gt;/</c> (phase 1) and <c>KingCheddar_p2/&lt;anim&gt;/</c>
        /// (phase 2) under this folder. Single pictures, imported as they are; the placeholder generator,
        /// the frame importer and the animator generator leave these subfolders alone.
        /// </summary>
        public const string BossFramesRoot = "Assets/Art/Sprites/KingCheddar/KingCheddar";

        public static bool IsBossFrame(string path)
        {
            path = path.Replace('\\', '/');
            return path.StartsWith(BossFramesRoot + "/") || path.StartsWith(BossFramesRoot + "_p2/");
        }

        /// <summary>
        /// Background groups: prefab name, whether it starts visible, and its layers.
        /// BG_Meadow is the <b>Dessert Forest</b> (spec §6; the zone id stays "meadow", so the instance
        /// already baked into Outdoor.unity picks the new layers up). The other groups still use the
        /// generated _hd sets until their hand-drawn ones are hooked up (Town in 4b part 2, Castle in 4c).
        /// </summary>
        public static readonly (string name, bool startVisible, LayerSpec[] layers)[] BackgroundGroups =
        {
            ("BG_Meadow", true, new[]
            {
                L("DessertForest/bg01", 0f, false, false, -100),                      // sky, locked to the camera
                // Kept until a drawn castle exists, so the castle shows at the top from the start (spec §6).
                L("bg_meadow_1_castle_far_hd", 0.05f, false, false, -92, 60f, 20f),
                L("DessertForest/bg02", 0.05f, true, false, -90),                     // clouds (top edge only)
                L("DessertForest/bg03", 0.15f, true, true, -80),                      // caramel cliffs
                L("DessertForest/bg04", 0.30f, true, true, -70, alternate: "DessertForest/bg05"), // trees, with and without the waterfall
                L("DessertForest/bg06", 0.50f, true, true, -60),                      // pink cream, nearest
            }),
            // The Town (spec §6): its own hand-drawn set; shown when Creampup enters the Town zone.
            ("BG_Town", false, new[]
            {
                L("Town/town01", 0f, false, false, -100, tint: TownSkyTint),         // sky, locked to the camera
                L("Town/town02", 0.05f, true, false, -90),                            // clouds (top edge only)
                L("Town/town03", 0.15f, true, true, -80),                             // castle wall
                L("Town/town04", 0.30f, true, true, -70, alternate: "Town/town05"),   // houses, with and without the fountain
            }),
            // The Castle and the Boss Room (spec §6): castle01 wooden wall locked to the camera, castle02
            // curtains, pillars and fork statues in front.
            ("BG_Castle", true, new[]
            {
                L("Castle/castle01", 0f, false, false, -100),
                L("Castle/castle02", 0.15f, true, true, -80),
            }),
            ("BG_Cave", false, new[]
            {
                L("bg_cave_0_back_hd", 0f, false, false, -100),
                L("bg_cave_1_far_hd", 0.10f, true, false, -90, wrapY: true),
                L("bg_cave_2_columns_hd", 0.25f, true, false, -80, wrapY: true),
                L("bg_cave_3_near_hd", 0.45f, true, false, -70, wrapY: true),
            }),
            ("BG_Approach", false, new[]
            {
                L("bg_approach_0_sky_hd", 0f, false, false, -100),
                L("bg_approach_1_far_hd", 0.04f, true, true, -90),
                L("bg_approach_2_castle_near_hd", 0.12f, false, false, -81, 20f, -7f),
                L("bg_approach_2_spires_hd", 0.12f, true, true, -80),
                L("bg_approach_3_clouds_hd", 0.28f, true, true, -70),
                L("bg_approach_4_near_hd", 0.50f, true, true, -60),
            }),
            ("BG_Hall", true, new[]
            {
                L("bg_hall_0_back_hd", 0f, false, false, -100),
                L("bg_hall_1_windows_hd", 0.20f, false, false, -90),
                L("bg_hall_2_pillars_hd", 0.45f, false, false, -80),
            }),
            ("BG_Boss", true, new[]
            {
                L("bg_boss_0_back_hd", 0f, false, false, -100),
                L("bg_boss_1_windows_hd", 0.20f, false, false, -90),
                L("bg_boss_2_pillars_hd", 0.45f, false, false, -80),
            }),
        };

        /// <summary>
        /// Slope physics shapes from TILESET.md, in tile pixels with the origin at the top-left and
        /// y down. Index = slice number in tiles_hd_&lt;zone&gt;_slopes.png.
        /// </summary>
        public static readonly Vector2[][] SlopeShapes =
        {
            new[] { new Vector2(0, 128), new Vector2(128, 0), new Vector2(128, 128) },                         // 0 s45_up_right
            new[] { new Vector2(0, 0), new Vector2(128, 128), new Vector2(0, 128) },                           // 1 s45_up_left
            new[] { new Vector2(0, 128), new Vector2(128, 64), new Vector2(128, 128) },                        // 2 s22_up_right_low
            new[] { new Vector2(0, 64), new Vector2(128, 0), new Vector2(128, 128), new Vector2(0, 128) },     // 3 s22_up_right_high
            new[] { new Vector2(0, 0), new Vector2(128, 64), new Vector2(128, 128), new Vector2(0, 128) },     // 4 s22_up_left_high
            new[] { new Vector2(0, 64), new Vector2(128, 128), new Vector2(0, 128) },                          // 5 s22_up_left_low
        };
    }
}
