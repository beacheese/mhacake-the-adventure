using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CakeDog
{
    /// <summary>
    /// Builds the game camera at runtime: a plain orthographic camera for the HD art (spec §2).
    /// No Pixel Perfect Camera: it would render at 320x180 and blur the art. Size 5.625 shows
    /// 20 x 11.25 tiles, so at 1280x720 one tile is 64 screen pixels.
    /// </summary>
    public static class GameCamera
    {
        /// <summary>Half the view height in tiles.</summary>
        public const float OrthographicSize = 5.625f;

        public static Camera Create(Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);

            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = OrthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;

            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>();
            return camera;
        }
    }
}
