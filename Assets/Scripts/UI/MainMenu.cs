using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The MainMenu scene (a real Canvas saved in the scene; this script only fills and drives it).
    /// New Game, Continue (greyed when there's no save), Options, Quit Game. New Game asks before it
    /// overwrites a save. The title and button texts come from menu.json.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public const string SceneName = "MainMenu";

        public const int NewGameIndex = 0;
        public const int ContinueIndex = 1;
        public const int OptionsIndex = 2;
        public const int QuitIndex = 3;

        public TextMeshProUGUI title;
        public MenuButtonList buttons;
        public OptionsScreen options;
        public ConfirmDialog confirm;

        [Tooltip("The first level a new game loads (the Intro cutscene goes in front of it in Milestone 6).")]
        public string firstLevelScene = "Outdoor";

        bool hasSave;

        void Start()
        {
            // Coming back from a level or the Defeat Screen: make sure nothing is left paused or switched off.
            Time.timeScale = 1f;
            GameTimer.ControlActive = false;
            GameTimer.Paused = false;
            GameInput.SetGameplayEnabled(true);

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.SetFightMode(false);
                audio.SetBossMusic(false);
                audio.SetAmbient("ambient_menu");
                audio.PlayMusic("music_menu");
            }

            MenuText text = MenuText.Get();
            if (title != null) title.text = text.title;

            if (options != null) options.gameObject.SetActive(false);
            if (confirm != null) confirm.gameObject.SetActive(false);

            // The save to disk (spec §15) is step 2 of the UI pass; until then there is never a save.
            hasSave = false;

            if (buttons != null)
            {
                buttons.SetText(NewGameIndex, text.newGame);
                buttons.SetText(ContinueIndex, text.continueGame);
                buttons.SetText(OptionsIndex, text.options);
                buttons.SetText(QuitIndex, text.quitGame);
                buttons.SetInteractable(ContinueIndex, hasSave);
                buttons.Select(hasSave ? ContinueIndex : NewGameIndex);
                buttons.acceptKeys = true;
                buttons.Chosen += OnChosen;
            }
        }

        void OnChosen(int index)
        {
            if (SceneFlow.IsTransitioning) return;
            switch (index)
            {
                case NewGameIndex:
                    if (hasSave && confirm != null) Ask(MenuText.Get().confirmNewGame, yes => { if (yes) StartNewGame(); });
                    else StartNewGame();
                    break;
                case ContinueIndex:
                    // Step 2 (save to disk) loads the save here.
                    break;
                case OptionsIndex:
                    if (options == null) break;
                    buttons.acceptKeys = false;
                    options.Open(() => buttons.acceptKeys = true);
                    break;
                case QuitIndex:
                    Quit();
                    break;
            }
        }

        void Ask(string question, System.Action<bool> onAnswer)
        {
            buttons.acceptKeys = false;
            confirm.Ask(question, yes =>
            {
                buttons.acceptKeys = true;
                onAnswer(yes);
            });
        }

        void StartNewGame()
        {
            if (SceneFlow.Instance == null) return;
            buttons.acceptKeys = false;
            GameState.Instance?.NewGame();
            SceneFlow.Instance.LoadScene(firstLevelScene);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
