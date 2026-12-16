using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The Win / End screen (spec §9), after King Cheddar is defeated: Creampup's yay beside Princess Cudding, "Thanks for playing!",
    /// the final score, the total play time (proof of the >15 minute requirement) and a Main Menu button.
    /// The scene only needs this one component; everything is built from code, like the Defeat Screen.
    /// </summary>
    public class WinScreen : MonoBehaviour
    {
        void Start()
        {
            GameTimer.ControlActive = false;
            GameTimer.Paused = false;
            GameInput.SetGameplayEnabled(true);
            Time.timeScale = 1f;

            var catalog = Resources.Load<AssetCatalog>("AssetCatalog");
            GameCamera.Create(MenuStyle.Text); // dark cherry, so the cream menu text reads

            GameObject creampup = SpriteFactory.CreateAnimated("creampup", "HappyCreampup", catalog, 0, "yay");
            creampup.transform.position = new Vector3(-1.5f, -2.7f, 0f);
            creampup.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

            // Princess Cudding beside him, facing him (her drawn idle frame).
            GameObject cudding = SpriteFactory.CreateAnimated("cudding", "Cudding", catalog, 0, "idle");
            cudding.transform.position = new Vector3(1.5f, -2.7f, 0f);
            cudding.transform.localScale = new Vector3(2.5f, 2.5f, 1f);

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.SetAmbient(null);
                audio.SetFightMode(false);
                audio.SetBossMusic(false);
                audio.PlayMusic("music_win", 0.3f, false);
            }

            UIFactory.EnsureEventSystem();
            Canvas canvas = UIFactory.CreateCanvas("WinCanvas", 10);

            GameState state = GameState.Instance;
            int score = state != null ? state.score : 0;
            float seconds = GameTimer.Instance != null ? GameTimer.Instance.Elapsed : 0f;

            Line(canvas, "Title", "Thanks for playing!", 40f, 130f);
            Line(canvas, "Score", HUD.ScoreLabel(score), 22f, 84f);
            Line(canvas, "Time", "PLAY TIME " + GameTimer.Format(seconds), 18f, 58f);

            MenuList menu = MenuList.Create(canvas.transform, new[] { "Main Menu" }, new Vector2(0f, -120f), 26f, 36f);
            menu.AcceptSpace = true;
            menu.Confirmed += _ =>
            {
                if (SceneFlow.Instance != null && !SceneFlow.IsTransitioning) SceneFlow.Instance.LoadScene(MainMenu.SceneName);
            };
        }

        static void Line(Canvas canvas, string name, string text, float size, float y)
        {
            TextMeshProUGUI label = UIFactory.CreateText(canvas.transform, name, text, size, MenuStyle.Background, TextAlignmentOptions.Center);
            UIFactory.Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(620f, size + 12f));
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}
