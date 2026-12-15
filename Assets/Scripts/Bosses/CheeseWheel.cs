using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// King Cheddar's Cheese Wheel: rolls along the floor (jump it), rebounds off the wall once and rolls
    /// back (jump it again). After its rebound it is gone as soon as it leaves the screen or reaches the
    /// other wall, and in any case after its lifetime (a timed Destroy set at launch). Costs a heart on touch.
    /// </summary>
    public class CheeseWheel : MonoBehaviour
    {
        const float Radius = 0.45f;

        int direction;
        float speed;
        float left;
        float right;
        bool rebounded;
        int playerMask;
        SpriteRenderer picture;

        public void Launch(int dir, float tilesPerSecond, float maxLife, float arenaLeft, float arenaRight, AssetCatalog catalog)
        {
            direction = dir >= 0 ? 1 : -1;
            speed = tilesPerSecond;
            left = arenaLeft;
            right = arenaRight;
            playerMask = LayerMask.GetMask(Layers.PlayerName);
            Destroy(gameObject, Mathf.Max(0.1f, maxLife));

            GameObject visual = SpriteFactory.CreateAnimated("wheel", "Visual", catalog, SortOrder.Projectiles, "roll");
            visual.transform.SetParent(transform, false);
            picture = visual.GetComponent<SpriteRenderer>();
            if (picture != null)
            {
                picture.flipX = direction < 0;
                visual.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
                if (visual.GetComponent<Animator>() != null)
                    visual.transform.localPosition = new Vector3(0f, Radius, 0f); // object strips have a centre pivot
                else
                    picture.color = new Color(1f, 0.82f, 0.3f); // no wheel art: a cheese-yellow block a jump can clear
            }
        }

        void Update()
        {
            Vector3 p = transform.position;
            p.x += direction * speed * Time.deltaTime;

            bool atWall = direction < 0 ? p.x <= left + Radius : p.x >= right - Radius;
            if (atWall)
            {
                if (rebounded)
                {
                    Destroy(gameObject);
                    return;
                }
                rebounded = true;
                direction = -direction;
                p.x = direction > 0 ? left + Radius : right - Radius;
                if (picture != null) picture.flipX = direction < 0;
                CameraFollow.Shake(0.05f, 0.1f);
                AudioManager.Instance?.PlaySfx("wheel_bounce");
            }
            transform.position = p;

            // After the rebound: gone once it rolls off the screen.
            if (rebounded && OffScreen(p))
            {
                Destroy(gameObject);
                return;
            }

            if (Physics2D.OverlapCircle((Vector2)p + new Vector2(0f, Radius), Radius, playerMask) != null)
            {
                PlayerHealth health = PlayerController.Current != null ? PlayerController.Current.GetComponent<PlayerHealth>() : null;
                if (health != null) health.TakeDamage(1, p);
            }
        }

        static bool OffScreen(Vector3 position)
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 view = cam.WorldToViewportPoint(position);
            return view.x < -0.05f || view.x > 1.05f;
        }
    }
}
