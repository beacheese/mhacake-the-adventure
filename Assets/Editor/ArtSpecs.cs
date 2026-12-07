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

    /// <summary>One Meadow deco piece (Docs/Art/DECO.md).</summary>
    public class DecoSpec
    {
        public string file;
        public int sortingOrder;
        public float swayDegrees;   // 0 = no sway
        public float swayPeriod;
    }

    /// <summary>One parallax layer (Docs/Art/BACKGROUNDS.md, HD files).</summary>
    public class LayerSpec
    {
        public string file;
        public float speed;
        public bool wrapX;
        public bool wrapY;
        public bool extendBottom;
        public int order;
        public Vector2 screenOffset;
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

        static LayerSpec L(string file, float speed, bool wrapX, bool extendBottom, int order, float ox = 0f, float oy = 0f, bool wrapY = false)
        {
            return new LayerSpec
            {
                file = file, speed = speed, wrapX = wrapX, wrapY = wrapY, extendBottom = extendBottom,
                order = order, screenOffset = new Vector2(ox, oy)
            };
        }

        /// <summary>Background groups: prefab name, whether it starts visible, and its layers.</summary>
        public static readonly (string name, bool startVisible, LayerSpec[] layers)[] BackgroundGroups =
        {
            ("BG_Meadow", true, new[]
            {
                L("bg_meadow_0_sky_hd", 0f, false, false, -100),
                L("bg_meadow_1_castle_far_hd", 0.05f, false, false, -91, 60f, 20f),
                L("bg_meadow_1_far_hd", 0.05f, true, true, -90),
                L("bg_meadow_2_hills_hd", 0.15f, true, true, -80),
                L("bg_meadow_3_grove_hd", 0.30f, true, true, -70),
                L("bg_meadow_4_near_hd", 0.50f, true, true, -60),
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
