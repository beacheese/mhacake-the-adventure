using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A small shockwave from King Cheddar's Leap Slam: runs along the floor one way and costs a heart
    /// on touch. Low (about half a tile), so a normal jump clears it. Gone at a wall, after its range,
    /// or after its lifetime at the latest (a timed Destroy set at launch, so it can never stay behind).
    /// </summary>
    public class BossShockwave : MonoBehaviour
    {
        static readonly Vector2 HitSize = new Vector2(0.7f, 0.55f);

        int direction;
        float speed;
        float range;
        float travelled;
        float left;
        float right;
        int playerMask;

        public void Launch(int dir, float tilesPerSecond, float maxRange, float maxLife, float arenaLeft, float arenaRight, AssetCatalog catalog)
        {
            direction = dir >= 0 ? 1 : -1;
            speed = tilesPerSecond;
            range = maxRange;
            left = arenaLeft;
            right = arenaRight;
            playerMask = LayerMask.GetMask(Layers.PlayerName);
            Destroy(gameObject, Mathf.Max(0.1f, maxLife));

            GameObject visual = SpriteFactory.CreateAnimated("shockwave", "Visual", catalog, SortOrder.Fx, "move");
            visual.transform.SetParent(transform, false);
            var renderer = visual.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.flipX = direction < 0;
                visual.transform.localScale = new Vector3(0.8f, 0.55f, 1f);
                if (visual.GetComponent<Animator>() != null)
                    visual.transform.localPosition = new Vector3(0f, 0.28f, 0f); // object strips have a centre pivot
                else
                    renderer.color = new Color(1f, 0.85f, 0.4f, 0.9f); // no shockwave art: a low cheese-yellow box
            }
        }

        void Update()
        {
            float step = speed * Time.deltaTime;
            travelled += step;
            Vector3 p = transform.position;
            p.x += direction * step;
            transform.position = p;

            if (travelled >= range || p.x <= left + 0.3f || p.x >= right - 0.3f)
            {
                Destroy(gameObject);
                return;
            }

            if (Physics2D.OverlapBox((Vector2)p + new Vector2(0f, HitSize.y * 0.5f), HitSize, 0f, playerMask) != null)
            {
                PlayerHealth health = PlayerController.Current != null ? PlayerController.Current.GetComponent<PlayerHealth>() : null;
                if (health != null) health.TakeDamage(1, p);
            }
        }
    }
}
