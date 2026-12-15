using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Tools > Cake Dog > Move Misplaced Ladder Tiles: ladder and rope tiles painted on the wrong tilemap
    /// (Hazard, Solid or OneWay, easy to do when the Tile Palette's Active Tilemap is still set to
    /// another one) are moved to the Ladder tilemap of the same level, so they can be climbed. A cell
    /// that already has a ladder tile there is just erased from the wrong map. Works on the open
    /// scene, asks first, undoable as one step, and doesn't save.
    /// </summary>
    public static class MisplacedTileTool
    {
        [MenuItem("Tools/Cake Dog/Move Misplaced Ladder Tiles", false, 12)]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            var moves = new List<(Tilemap from, Tilemap to, Vector3Int cell)>();
            int noLadderMap = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Tilemap[] maps = root.GetComponentsInChildren<Tilemap>(true);
                Tilemap ladder = maps.FirstOrDefault(m => m.gameObject.layer == Layers.Climbable);
                foreach (Tilemap map in maps)
                {
                    if (map.gameObject.layer == Layers.Climbable) continue;
                    map.CompressBounds();
                    foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
                    {
                        if (!LevelRuntime.IsClimbableTile(map.GetTile(cell))) continue;
                        if (ladder == null) noLadderMap++;
                        else moves.Add((map, ladder, cell));
                    }
                }
            }

            if (noLadderMap > 0)
                Debug.LogWarning("MisplacedTileTool: " + noLadderMap + " ladder/rope tile(s) are in a level with no Ladder tilemap; left alone.");
            if (moves.Count == 0)
            {
                EditorUtility.DisplayDialog("Move Misplaced Ladder Tiles", "No ladder or rope tiles on the wrong tilemap in " + scene.name + ".", "OK");
                return;
            }

            string summary = string.Join("\n", moves.GroupBy(m => m.from.name)
                .Select(g => "  " + g.Key + ": " + g.Count() + " cell(s), first at " + g.First().cell.x + "," + g.First().cell.y));
            if (!EditorUtility.DisplayDialog("Move Misplaced Ladder Tiles",
                    "Ladder/rope tiles found on the wrong tilemap in " + scene.name + ":\n" + summary +
                    "\n\nMove them to the Ladder tilemap? (Undoable; the scene is not saved.)", "Move", "Cancel"))
                return;

            Undo.SetCurrentGroupName("Move Misplaced Ladder Tiles");
            int group = Undo.GetCurrentGroup();
            foreach (Tilemap map in moves.SelectMany(m => new[] { m.from, m.to }).Distinct())
                Undo.RegisterCompleteObjectUndo(map, "Move Misplaced Ladder Tiles");

            int moved = 0, erased = 0;
            foreach (var (from, to, cell) in moves)
            {
                TileBase tile = from.GetTile(cell);
                Matrix4x4 turn = from.GetTransformMatrix(cell);
                if (!to.HasTile(cell))
                {
                    to.SetTile(cell, tile);
                    if (turn != Matrix4x4.identity)
                    {
                        to.SetTileFlags(cell, TileFlags.None);
                        to.SetTransformMatrix(cell, turn);
                    }
                    moved++;
                }
                else erased++;
                from.SetTile(cell, null);
            }

            foreach (Tilemap map in moves.Select(m => m.from).Distinct())
            {
                map.CompressBounds();
                if (map.GetComponent<CompositeCollider2D>() != null) LevelRuntime.RebuildGroundCollider(map);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("MisplacedTileTool: " + moved + " tile(s) moved to the Ladder tilemap, " + erased +
                      " erased (the Ladder tilemap already had one there). Save the scene to keep it.");
        }
    }
}
