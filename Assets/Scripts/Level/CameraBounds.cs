using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The rectangle the camera view must stay inside (world units = tiles). The baker sets it to the
    /// painted level; move or resize it in the Inspector to lock the camera to a room. Without one,
    /// LevelRuntime uses the bounds of the painted tiles.
    /// </summary>
    public class CameraBounds : MonoBehaviour
    {
        [SerializeField] Rect bounds = new Rect(0f, 0f, 20f, 12f);

        public Rect Bounds
        {
            get => bounds;
            set => bounds = value;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireCube(bounds.center, new Vector3(bounds.width, bounds.height, 0f));
        }
    }
}
