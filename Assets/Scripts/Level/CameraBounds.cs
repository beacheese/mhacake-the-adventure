using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The rectangle the camera view must stay inside. It only limits the camera, not Creampup.
    /// The baker sets it to the painted level. Without one, LevelRuntime uses the painted tiles.
    /// The view is 20 x 11.25 tiles; on an axis where the rectangle is smaller, the camera stays centred.
    /// </summary>
    public class CameraBounds : RectArea
    {
        public override Color GizmoColor => new Color(0.3f, 0.8f, 1f, 0.9f);
    }
}
