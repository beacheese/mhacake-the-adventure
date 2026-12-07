using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Where Brownie appears when a level starts (its position is his feet). It may carry a sprite of
    /// Brownie so the start is easy to see in the editor; the sprite is hidden on Play.
    /// </summary>
    public class PlayerStart : MonoBehaviour
    {
        void Awake()
        {
            foreach (SpriteRenderer marker in GetComponentsInChildren<SpriteRenderer>(true))
                marker.enabled = false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 0f));
        }
    }
}
