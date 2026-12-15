using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Collider types for the team's hand-made tiles (plain Tile assets made in the Tile Palette from
    /// the drawn sheets in Assets/ArtSource/Tiles, for example df_tile01 and town_slope_left).
    /// Unity makes new tiles with Collider Type "Sprite", which follows each picture's outline. The drawn
    /// flat tiles don't all reach the top of their cell (the Dessert Forest's jagged mint top sits a
    /// few pixels lower than the Town's flat top), so where two sets meet there was a small step that
    /// stopped Creampup. So, by name:
    /// <list type="bullet">
    /// <item>a name with "slope" in it (slopes and slope feet): Sprite, the drawn shape;</item>
    /// <item>everything else (top and fill tiles): Grid, the full cell, so every flat top is level and
    /// the Solid tilemap's composite collider merges them into one smooth line.</item>
    /// </list>
    /// Idempotent; runs in Build All after the generated tiles, and from Tools > Cake Dog > Steps.
    /// </summary>
    public static class HandTileSetup
    {
        public const string Folder = "Assets/ArtSource/Tiles";

        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) return;

            int changed = 0, total = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Tile", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (tile == null || tile.GetType() != typeof(Tile)) continue; // plain tiles only, not rule tiles
                total++;

                Tile.ColliderType wanted = ColliderFor(tile.name);
                if (tile.colliderType == wanted) continue;
                tile.colliderType = wanted;
                EditorUtility.SetDirty(tile);
                changed++;
            }

            if (changed > 0) AssetDatabase.SaveAssets();
            Debug.Log("HandTileSetup: " + changed + " of " + total + " hand-made tile(s) in " + Folder +
                      " changed (slopes and slope feet: Sprite; flat tiles: Grid).");
        }

        public static Tile.ColliderType ColliderFor(string tileName) =>
            tileName.ToLowerInvariant().Contains("slope") ? Tile.ColliderType.Sprite : Tile.ColliderType.Grid;
    }
}
