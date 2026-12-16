using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The pause menu (prefab Prefabs/UI/PauseMenu, one per gameplay scene; LevelBootstrap adds it when a
    /// scene has none). Esc in a level opens it: the game freezes (time scale 0), the play timer stops and
    /// every gameplay action is switched off. Resume, Options (the shared Options screen), Quit To Menu
    /// (asks first). Esc on the menu resumes.
    ///
    /// Not available during fades, after Creampup dies, or while he rests at a campfire.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const int ResumeIndex = 0;
        public const int OptionsIndex = 1;
        public const int QuitIndex = 2;

        public static PauseMenu Instance { get; private set; }

        /// <summary>True while the game is paused by this menu (HitStop leaves the time scale alone then).</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>The visible part (dim and panel); hidden while the game runs.</summary>
        public GameObject root;
        public TextMeshProUGUI title;
        public MenuButtonList buttons;
        public OptionsScreen options;
        public ConfirmDialog confirm;

        public string mainMenuScene = MainMenu.SceneName;

        bool quitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            IsOpen = false;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("PauseMenu: a second pause menu ('" + name + "') was found; only the first one is used.");
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsOpen = false;

            if (root != null) root.SetActive(false);
            if (options != null) options.gameObject.SetActive(false);
            if (confirm != null) confirm.gameObject.SetActive(false);
            if (buttons != null) buttons.Chosen += OnChosen;
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            IsOpen = false;
        }

        void Update()
        {
            if (quitting) return;
            if (!IsOpen)
            {
                if (GameInput.IsReady && !ShopMenu.IsOpen && GameInput.Pause.WasPressedThisFrame() && CanPause()) Open();
                return;
            }

            if ((options != null && options.IsOpen) || (confirm != null && confirm.IsOpen)) return;
            if (MenuKeys.Back)
            {
                MenuKeys.Consume();
                Resume();
            }
        }

        static bool CanPause()
        {
            if (SceneFlow.IsTransitioning) return false;
            PlayerController player = PlayerController.Current;
            if (player == null) return false;
            return player.State != PlayerState.Dead && player.State != PlayerState.Rest;
        }

        void Open()
        {
            IsOpen = true;
            Time.timeScale = 0f;
            GameTimer.Paused = true;
            GameInput.SetGameplayEnabled(false);

            MenuText text = MenuText.Get();
            if (title != null) title.text = text.pauseTitle;
            if (root != null) root.SetActive(true);
            if (buttons != null)
            {
                buttons.SetText(ResumeIndex, text.resume);
                buttons.SetText(OptionsIndex, text.options);
                buttons.SetText(QuitIndex, text.quitToMenu);
                buttons.acceptKeys = true;
                buttons.Select(ResumeIndex);
            }
            MenuKeys.Consume(); // the Esc that opened it doesn't also close it
        }

        public void Resume()
        {
            if (!IsOpen) return;
            if (options != null && options.IsOpen) options.Close();
            if (root != null) root.SetActive(false);
            IsOpen = false;
            Time.timeScale = 1f;
            GameTimer.Paused = false;
            GameInput.SetGameplayEnabled(true);
            MenuKeys.Consume();
        }

        void OnChosen(int index)
        {
            switch (index)
            {
                case ResumeIndex:
                    Resume();
                    break;
                case OptionsIndex:
                    if (options == null) break;
                    buttons.acceptKeys = false;
                    if (root != null) root.SetActive(false);
                    options.Open(() =>
                    {
                        if (root != null) root.SetActive(true);
                        buttons.acceptKeys = true;
                    });
                    break;
                case QuitIndex:
                    if (confirm == null)
                    {
                        QuitToMenu();
                        break;
                    }
                    buttons.acceptKeys = false;
                    confirm.Ask(MenuText.Get().confirmQuitToMenu, yes =>
                    {
                        buttons.acceptKeys = true;
                        if (yes) QuitToMenu();
                    });
                    break;
            }
        }

        void QuitToMenu()
        {
            if (SceneFlow.Instance == null || SceneFlow.IsTransitioning) return;
            if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
            {
                Debug.LogError("PauseMenu: the MainMenu scene is not in Build Settings. Run Tools > Cake Dog > Build All.");
                return;
            }
            // Stay frozen with the gameplay actions off during the fade; the main menu switches them back.
            quitting = true;
            buttons.acceptKeys = false;
            if (root != null) root.SetActive(false);
            SceneFlow.Instance.LoadScene(mainMenuScene);
        }
    }
}
