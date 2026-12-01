using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>F3 toggles a small overlay with the gameplay timer, its state, FPS and the scene name.</summary>
    public class DebugOverlay : MonoBehaviour
    {
        bool visible;
        float fps = 60f;
        GUIStyle style;

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) visible = !visible;

            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) fps = Mathf.Lerp(fps, 1f / dt, 0.1f);
        }

        void OnGUI()
        {
            if (!visible) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 40) };
            }

            float elapsed = GameTimer.Instance != null ? GameTimer.Instance.Elapsed : 0f;
            bool counting = GameTimer.Instance != null && GameTimer.Instance.Counting;
            string text = "Play time " + GameTimer.Format(elapsed) + (counting ? "  (counting)" : "  (stopped)")
                          + "\nFPS " + Mathf.RoundToInt(fps)
                          + "\nScene " + SceneManager.GetActiveScene().name;

            var rect = new Rect(10f, 10f, Screen.width * 0.6f, style.fontSize * 5f);
            Color previous = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = Color.white;
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }
    }
}
