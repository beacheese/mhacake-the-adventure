using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Colours of the menus (main menu, Options, pause, confirm dialog), taken from Creampup.
    /// The generated UI starts with these; components keep their own copies as Inspector fields.
    /// </summary>
    public static class MenuStyle
    {
        public static readonly Color Background = Hex("FFF6DC");
        public static readonly Color Panel = Hex("EBAD5F");
        public static readonly Color TabColumn = Hex("E39A53");
        public static readonly Color Text = Hex("611616");
        public static readonly Color Selected = Hex("C24343");
        public static readonly Color SelectedText = Color.white;
        public static readonly Color Track = Hex("CF7A45");
        public static readonly Color Knob = Hex("C24343");

        /// <summary>The shown tab while the keyboard is in the content panel.</summary>
        public static readonly Color ActiveTab = new Color(Selected.r, Selected.g, Selected.b, 0.4f);
        /// <summary>Greyed items (Continue with no save): the text colour at 40%.</summary>
        public static readonly Color Disabled = new Color(Text.r, Text.g, Text.b, 0.4f);
        /// <summary>Over the game behind the pause menu and behind the confirm dialog.</summary>
        public static readonly Color Dim = new Color(0.22f, 0.06f, 0.06f, 0.55f);
        public static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

        /// <summary>"RRGGBB" to a colour. Plain C# (no engine call), so it is safe in field initializers.</summary>
        public static Color Hex(string rgb)
        {
            int value = Convert.ToInt32(rgb, 16);
            return new Color(((value >> 16) & 0xFF) / 255f, ((value >> 8) & 0xFF) / 255f, (value & 0xFF) / 255f, 1f);
        }
    }

    /// <summary>
    /// Menu texts from Resources/Data/menu.json (spec §2: display text lives in data files).
    /// The defaults below are used for any field the file leaves out.
    /// </summary>
    [Serializable]
    public class MenuText
    {
        public string title = "MhaCake The Adventure";
        public string newGame = "New Game";
        public string continueGame = "Continue";
        public string options = "Options";
        public string quitGame = "Quit Game";

        public string pauseTitle = "Game Paused!";
        public string resume = "Resume";
        public string quitToMenu = "Quit To Menu";

        public string optionsTitle = "Options";
        public string tabControl = "Control";
        public string tabAudio = "Audio";
        public string tabVideo = "Video";
        public string back = "Back";

        public string masterVolume = "Master Volume";
        public string musicVolume = "Music Volume";
        public string sfxVolume = "SFX Volume";
        public string backgroundVolume = "Background Volume";
        public string displayMode = "Display Mode";
        public string resolution = "Resolution";
        public string fullScreen = "Full Screen";
        public string windowed = "Windowed";

        public string confirmNewGame = "Overwrite your saved game?";
        public string confirmQuitToMenu = "Quit to the main menu?\nProgress since your last rest will be lost.";
        public string manekiGreeting = "Psst! The rats think I'm a statue. Buy something lucky before the feast?";

        public string yes = "Yes";
        public string no = "No";

        static MenuText loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => loaded = null;

        public static MenuText Get()
        {
            if (loaded == null) loaded = DataLoader.Load<MenuText>("menu") ?? new MenuText();
            return loaded;
        }
    }
}
