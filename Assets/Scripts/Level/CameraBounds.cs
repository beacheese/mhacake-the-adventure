using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The rectangle the camera view must stay inside (world units = tiles): centred on this object,
    /// <see cref="size"/> wide and high. Move the object to move it; drag the blue handles in the Scene
    /// view (or type a size in the Inspector) to resize it. It only limits the camera, not Brownie.
    /// The baker sets it to the painted level. Without one, LevelRuntime uses the painted tiles.
    /// The view is 20 x 11.25 tiles; on an axis where the rectangle is smaller, the camera stays centred.
    /// </summary>
    public class CameraBounds : MonoBehaviour
    {
        [SerializeField] Vector2 size = new Vector2(20f, 11.25f);

        public Rect Bounds
        {
            get
            {
                Vector2 center = transform.position;
                return new Rect(center - size / 2f, size);
            }
            set
            {
                transform.position = new Vector3(value.center.x, value.center.y, 0f);
                size = value.size;
            }
        }

        void OnValidate()
        {
            size = new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireCube(Bounds.center, new Vector3(size.x, size.y, 0f));
        }
    }
}
