using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// What an enemy leaves behind. Crumbs pop out, then fly to Creampup on their own (no hunting for
    /// them), and each one adds to the crumb count when it reaches him.
    /// </summary>
    public static class DropTable
    {
        public static void DropCrumbs(Vector2 position, int count, AssetCatalog catalog)
        {
            if (count <= 0) return;
            HUD.Popup(position + Vector2.up * 0.8f, "+" + count, new Color(1f, 0.88f, 0.6f));
            for (int i = 0; i < count; i++) CrumbDrop.Spawn(position, i, count, catalog);
        }

        /// <summary>A short puff where an enemy disappears.</summary>
        public static void Puff(Vector2 position, AssetCatalog catalog)
        {
            GameObject puff = SpriteFactory.CreateAnimated("fx", "Puff", catalog, SortOrder.Fx, "dust");
            puff.transform.position = position;
            Object.Destroy(puff, 0.4f);
        }
    }
}
