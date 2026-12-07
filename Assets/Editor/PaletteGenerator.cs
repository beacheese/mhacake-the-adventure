using System.IO;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds the Tile Palette "CakeDog Tiles" (Window > 2D > Tile Palette) with every generated tile:
    /// one row per zone (ground, slopes, feet, wafer platform) and a row of common tiles (ladder, rope,
    /// spikes, river). The palette is refilled on every run, so it always matches the tile assets.
    /// </summary>
    public static class PaletteGenerator
    {
        const string PaletteFolder = TileGenerator.TilesRoot + "/Palette";
        const string PaletteName = "CakeDog Tiles";

        static readonly string[] ZonePieces =
        {
            "ground", null, "s45_r", "s45_l", "s22_r_low", "s22_r_high", "s22_l_high", "s22_l_low",
            null, "foot45_r", "foot45_l", "foot22_r", "foot22_l", null, "oneway",
        };

        static readonly string[] CommonPieces = { "ladder", null, "rope", null, "spikes", null, "river_surface", "river" };

        public static void Run()
        {
            EditorUtil.EnsureFolder(PaletteFolder);
            string path = PaletteFolder + "/" + PaletteName + ".prefab";

            if (!File.Exists(EditorUtil.FullPath(path)))
            {
                GridPaletteUtility.CreateNewPalette(PaletteFolder, PaletteName, GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Automatic, Vector3.one, GridLayout.CellSwizzle.XYZ);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Tilemap tilemap = root.GetComponentInChildren<Tilemap>();
                if (tilemap == null)
                {
                    Debug.LogWarning("PaletteGenerator: " + path + " has no tilemap. Delete it and run Build All again.");
                    return;
                }

                tilemap.ClearAllTiles();
                int placed = 0;
                int row = 0;
                foreach (string zone in ArtSpecs.TileZones)
                {
                    for (int column = 0; column < ZonePieces.Length; column++)
                    {
                        if (ZonePieces[column] != null && Place(tilemap, zone + "_" + ZonePieces[column], column, row)) placed++;
                    }
                    row -= 2;
                }
                for (int column = 0; column < CommonPieces.Length; column++)
                {
                    if (CommonPieces[column] != null && Place(tilemap, CommonPieces[column], column, row)) placed++;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log("PaletteGenerator: " + placed + " tile(s) in the '" + PaletteName + "' palette.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool Place(Tilemap tilemap, string tileName, int x, int y)
        {
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(TileGenerator.GeneratedFolder + "/" + tileName + ".asset");
            if (tile == null) return false;
            tilemap.SetTile(new Vector3Int(x, y, 0), tile);
            return true;
        }
    }
}
