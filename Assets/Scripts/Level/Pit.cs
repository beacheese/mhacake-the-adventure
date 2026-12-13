using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The bottom of a pit. When Creampup's feet are inside the rectangle he loses a heart and is put
    /// back on the last safe ground he stood on. Move it like any prefab and drag the red handles to
    /// resize it; it should cover the bottom of the hole, well below the floor beside it.
    /// </summary>
    public class Pit : RectArea
    {
        [SerializeField] int damage = 1;

        public override Color GizmoColor => new Color(1f, 0.3f, 0.3f, 0.9f);

        void Update()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || player.State == PlayerState.Dead) return;
            if (!Bounds.Contains(player.FeetPosition)) return;

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null) health.FallIntoHazard(damage);
        }
    }
}
