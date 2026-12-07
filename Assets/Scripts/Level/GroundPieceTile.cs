using UnityEngine;
using UnityEngine.Tilemaps;

namespace CakeDog
{
    /// <summary>
    /// A slope or slope-foot tile. A plain tile, but it counts as ground for <see cref="GroundRuleTile"/>,
    /// and placing or removing it refreshes the four neighbours so their frosting updates.
    /// </summary>
    [CreateAssetMenu(menuName = "Cake Dog/Ground Piece Tile")]
    public class GroundPieceTile : Tile
    {
        public override void RefreshTile(Vector3Int position, ITilemap tilemap)
        {
            base.RefreshTile(position, tilemap);
            tilemap.RefreshTile(position + Vector3Int.up);
            tilemap.RefreshTile(position + Vector3Int.right);
            tilemap.RefreshTile(position + Vector3Int.down);
            tilemap.RefreshTile(position + Vector3Int.left);
        }
    }
}
