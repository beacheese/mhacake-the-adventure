using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The Defeat Screen scene: the squished Creampup, "Creampup got squished!", and two choices.
    /// Retry restores the last campfire's snapshot and reloads its level with Creampup resting there.
    /// The scene only needs this one component; everything is built from code.
    /// </summary>
    public class DefeatScreen : MonoBehaviour
    {
        const string MainMenuScene = MainMenu.SceneName;

        void Start()
        {
            GameTimer.ControlActive = false;
            GameTimer.Paused = false;
            GameInput.SetGameplayEnabled(true);
            Time.timeScale = 1f;

            var catalog = Resources.Load<AssetCatalog>("AssetCatalog");
            GameCamera.Create(new Color(0.13f, 0.09f, 0.12f));

            // The last frame of the die animation, held, blown up 4x.
            GameObject creampup = SpriteFactory.CreateAnimated("creampup", "SquishedCreampup", catalog, 0, "die");
            creampup.transform.position = new Vector3(0f, -2.2f, 0f);
            creampup.transform.localScale = new Vector3(4f, 4f, 1f);

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.SetAmbient(null);
                audio.SetFightMode(false);
                audio.SetBossMusic(false);
                audio.PlayMusic("music_defeat", 0.2f, false);
            }

            UIFactory.EnsureEventSystem();
            Canvas canvas = UIFactory.CreateCanvas("DefeatCanvas", 10);

            TextMeshProUGUI title = UIFactory.CreateText(canvas.transform, "Title", "Creampup got squished!", 40f,
                                                         new Color(1f, 0.85f, 0.7f), TextAlignmentOptions.Center);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(620f, 56f));
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // The score so far (the Win screen shows the final one in Milestone 6).
            int score = GameState.Instance != null ? GameState.Instance.score : 0;
            TextMeshProUGUI scoreText = UIFactory.CreateText(canvas.transform, "Score", HUD.ScoreLabel(score), 22f,
                                                             new Color(1f, 0.97f, 0.9f), TextAlignmentOptions.Center);
            UIFactory.Anchor(scoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(620f, 30f));
            scoreText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            scoreText.characterSpacing = 3f;

            bool hasMainMenu = Application.CanStreamedLevelBeLoaded(MainMenuScene);
            MenuList menu = MenuList.Create(canvas.transform,
                new[] { "Retry", hasMainMenu ? "Main Menu" : "Main Menu (not built yet)" },
                new Vector2(0f, -60f), 26f, 36f);
            menu.AcceptSpace = true;
            menu.SetEnabled(1, hasMainMenu);
            menu.Confirmed += OnChoice;
        }

        void OnChoice(int index)
        {
            if (SceneFlow.Instance == null || SceneFlow.IsTransitioning) return;

            if (index == 0)
            {
                string scene = GameState.Instance != null ? GameState.Instance.PrepareRetry() : null;
                if (string.IsNullOrEmpty(scene))
                {
                    Debug.LogError("DefeatScreen: no level to retry. Start the game from a level scene.");
                    return;
                }
                SceneFlow.Instance.LoadScene(scene);
            }
            else
            {
                SceneFlow.Instance.LoadScene(MainMenuScene);
            }
        }
    }
}
