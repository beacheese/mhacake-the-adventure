using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// F3 toggles a small overlay with the gameplay timer, its state, FPS, the scene name, the zone and
    /// the difficulty values of the enemies near Creampup.
    /// </summary>
    public class DebugOverlay : MonoBehaviour
    {
        const float NearbyRange = 20f; // tiles
        const int MaxListed = 6;
        const float RefreshSeconds = 0.2f;

        bool visible;
        float fps = 60f;
        float nextRefresh;
        string enemyText = "";
        GUIStyle style;

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                visible = !visible;
                nextRefresh = 0f;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) fps = Mathf.Lerp(fps, 1f / dt, 0.1f);

            // Searching the scene is too slow for OnGUI, which runs several times a frame.
            if (visible && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + RefreshSeconds;
                enemyText = DescribeEnemies();
            }
        }

        /// <summary>One line per living enemy near Creampup, nearest first, with the values it is really using.</summary>
        static string DescribeEnemies()
        {
            PlayerController player = PlayerController.Current;
            if (player == null) return "";
            Vector2 from = player.FeetPosition;

            var near = new List<EnemyBase>();
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
            {
                if (enemy.IsAlive && Vector2.Distance(from, enemy.Position) <= NearbyRange) near.Add(enemy);
            }
            near.Sort((a, b) => Vector2.Distance(from, a.Position).CompareTo(Vector2.Distance(from, b.Position)));

            var text = new StringBuilder("\n\nEnemies within " + NearbyRange + " tiles: " + near.Count);
            for (int i = 0; i < near.Count && i < MaxListed; i++)
            {
                EnemyBase enemy = near[i];
                DifficultyValues values = enemy.Difficulty;
                float offset = enemy.Position.x - from.x;
                string key = string.IsNullOrEmpty(enemy.DifficultyKey) ? "no zone, default " + values.key : values.key;

                text.Append('\n').Append(enemy.GetType().Name)
                    .Append("  ").Append(Mathf.RoundToInt(Mathf.Abs(offset))).Append(offset < 0f ? " left" : " right")
                    .Append("  [").Append(key).Append(']')
                    .Append("  speed x").Append(values.speed.ToString("0.00"))
                    .Append("  telegraph ").Append(enemy.Telegraphs ? values.telegraph.ToString("0.00") + " s" : "none");
            }
            return text.ToString();
        }

        void OnGUI()
        {
            if (!visible) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 40), wordWrap = false };
            }

            float elapsed = GameTimer.Instance != null ? GameTimer.Instance.Elapsed : 0f;
            bool counting = GameTimer.Instance != null && GameTimer.Instance.Counting;
            string text = "Play time " + GameTimer.Format(elapsed) + (counting ? "  (counting)" : "  (stopped)")
                          + "\nFPS " + Mathf.RoundToInt(fps)
                          + "\nScene " + SceneManager.GetActiveScene().name;

            ZoneTrigger zone = ZoneTrigger.Current;
            text += zone != null
                ? "\nZone " + zone.Title + "  (difficulty " + zone.DifficultyKey + ", " + zone.Ambient + ")"
                : "\nZone none";
            text += enemyText;

            var content = new GUIContent(text);
            Vector2 size = style.CalcSize(content);
            var rect = new Rect(10f, 10f, size.x + 4f, size.y + 4f);
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(rect.x - 4f, rect.y - 2f, rect.width + 8f, rect.height + 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, content, style);
            GUI.color = previous;
        }
    }
}
