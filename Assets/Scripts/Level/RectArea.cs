using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A rectangle in the level (world units = tiles), centred on its object. Move the object to move
    /// it; drag the handles in the Scene view (or type a size in the Inspector) to resize it.
    /// </summary>
    public abstract class RectArea : MonoBehaviour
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

        /// <summary>Colour of the outline and drag handles in the Scene view.</summary>
        public abstract Color GizmoColor { get; }

        protected virtual void OnValidate()
        {
            size = new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
        }

        protected virtual void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Gizmos.DrawWireCube(Bounds.center, new Vector3(size.x, size.y, 0f));
        }
    }
}
