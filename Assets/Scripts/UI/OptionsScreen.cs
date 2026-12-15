using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The Options screen, shared by the main menu and the pause menu (one prefab). Tabs on the left
    /// (Control, Audio, Video), the content panel on the right, Back below.
    ///
    /// Keyboard: in the tab column W/S pick the tab (the content follows) and S past the last tab reaches
    /// Back; D or Enter moves into the panel. In the panel W/S move between rows (on Control they scroll),
    /// A/D change the value. Esc steps back one level: panel → tabs → close.
    /// Mouse: hover a tab to show it, hover a row to select it, click arrows and Back, drag sliders,
    /// wheel or scrollbar on the Control list.
    ///
    /// Changes apply at once (<see cref="GameSettings"/>) and are written to settings.json when the
    /// screen closes (display changes are written at once).
    /// </summary>
    public class OptionsScreen : MonoBehaviour
    {
        public const int ControlTab = 0;
        public const int AudioTab = 1;
        public const int VideoTab = 2;

        public TextMeshProUGUI title;
        public MenuButton[] tabs = new MenuButton[3];
        public GameObject[] panels = new GameObject[3];
        public MenuButton back;
        public ControlsList controls;

        public SliderRow masterRow;
        public SliderRow musicRow;
        public SliderRow sfxRow;
        public SliderRow backgroundRow;
        public ChoiceRow displayModeRow;
        public ChoiceRow resolutionRow;

        enum Focus { Tabs, Panel }

        Focus focus;
        int tab;
        bool backSelected;
        int row;
        bool dirty;
        bool wired;
        Action closed;
        OptionRow[][] rowsByTab;
        List<Vector2Int> resolutions = new List<Vector2Int>();

        public bool IsOpen => gameObject.activeSelf;

        void Wire()
        {
            if (wired) return;
            wired = true;

            rowsByTab = new[]
            {
                new OptionRow[0],
                new OptionRow[] { masterRow, musicRow, sfxRow, backgroundRow },
                new OptionRow[] { displayModeRow, resolutionRow },
            };

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                if (tabs[i] == null) continue;
                tabs[i].Hovered += _ => PointTab(index);
                tabs[i].Clicked += _ => PointTab(index);
            }
            if (back != null)
            {
                back.Hovered += _ =>
                {
                    if (focus == Focus.Tabs && backSelected) return;
                    focus = Focus.Tabs;
                    backSelected = true;
                    MenuKeys.Click();
                    Refresh();
                };
                back.Clicked += _ => Close();
            }

            for (int t = 0; t < rowsByTab.Length; t++)
            {
                for (int r = 0; r < rowsByTab[t].Length; r++)
                {
                    int rowIndex = r;
                    OptionRow optionRow = rowsByTab[t][r];
                    if (optionRow == null) continue;
                    optionRow.Hovered += _ =>
                    {
                        focus = Focus.Panel;
                        row = rowIndex;
                        Refresh();
                    };
                }
            }

            HookVolume(masterRow, v => GameSettings.Current.master = v);
            HookVolume(musicRow, v => GameSettings.Current.music = v);
            HookVolume(sfxRow, v => GameSettings.Current.sfx = v);
            HookVolume(backgroundRow, v => GameSettings.Current.ambient = v);

            if (displayModeRow != null)
            {
                displayModeRow.Changed += index =>
                {
                    GameSettings settings = GameSettings.Current;
                    settings.fullScreen = index == 0;
                    // A window as big as the monitor would hide its title bar: take the next smaller size.
                    Vector2Int native = GameSettings.NativeResolution();
                    if (!settings.fullScreen && settings.width >= native.x && settings.height >= native.y)
                    {
                        for (int i = resolutions.Count - 1; i >= 0; i--)
                        {
                            if (resolutions[i].x >= native.x || resolutions[i].y >= native.y) continue;
                            settings.width = resolutions[i].x;
                            settings.height = resolutions[i].y;
                            resolutionRow?.SetChoices(ResolutionNames(), i);
                            break;
                        }
                    }
                    ApplyDisplay();
                };
            }
            if (resolutionRow != null)
            {
                resolutionRow.Changed += index =>
                {
                    if (index < 0 || index >= resolutions.Count) return;
                    GameSettings.Current.width = resolutions[index].x;
                    GameSettings.Current.height = resolutions[index].y;
                    ApplyDisplay();
                };
            }
        }

        void HookVolume(SliderRow slider, Action<float> store)
        {
            if (slider == null) return;
            slider.Changed += value =>
            {
                if (GameSettings.Current == null) return;
                store(value);
                GameSettings.Current.ApplyAudio();
                dirty = true;
                MenuKeys.Click(); // heard at the new SFX volume
            };
        }

        void ApplyDisplay()
        {
            if (GameSettings.Current == null) return;
            GameSettings.Current.ApplyDisplay();
            GameSettings.Current.Save();
        }

        /// <summary>Shows the screen; <paramref name="onClosed"/> runs when it closes (Back or Esc).</summary>
        public void Open(Action onClosed)
        {
            Wire();
            closed = onClosed;
            gameObject.SetActive(true);
            if (GameSettings.Current == null) GameSettings.LoadAndApply();

            FillTexts();
            LoadValues();
            focus = Focus.Tabs;
            backSelected = false;
            row = 0;
            ShowTab(ControlTab);
            if (controls != null) controls.ResetScroll();
            MenuKeys.Consume();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            SaveIfDirty();
            gameObject.SetActive(false);
            MenuKeys.Consume();
            MenuKeys.ConfirmSound();
            Action callback = closed;
            closed = null;
            callback?.Invoke();
        }

        void OnApplicationQuit() => SaveIfDirty();

        void SaveIfDirty()
        {
            if (!dirty || GameSettings.Current == null) return;
            GameSettings.Current.Save();
            dirty = false;
        }

        void FillTexts()
        {
            MenuText text = MenuText.Get();
            if (title != null) title.text = text.optionsTitle;
            string[] tabNames = { text.tabControl, text.tabAudio, text.tabVideo };
            for (int i = 0; i < tabs.Length && i < tabNames.Length; i++)
            {
                if (tabs[i] != null) tabs[i].SetText(tabNames[i]);
            }
            if (back != null) back.SetText(text.back);
            masterRow?.SetText(text.masterVolume);
            musicRow?.SetText(text.musicVolume);
            sfxRow?.SetText(text.sfxVolume);
            backgroundRow?.SetText(text.backgroundVolume);
            displayModeRow?.SetText(text.displayMode);
            resolutionRow?.SetText(text.resolution);
        }

        void LoadValues()
        {
            GameSettings settings = GameSettings.Current;
            masterRow?.SetValue(settings.master);
            musicRow?.SetValue(settings.music);
            sfxRow?.SetValue(settings.sfx);
            backgroundRow?.SetValue(settings.ambient);

            MenuText text = MenuText.Get();
            displayModeRow?.SetChoices(new[] { text.fullScreen, text.windowed }, settings.fullScreen ? 0 : 1);

            resolutions = settings.ResolutionChoices();
            int current = 0;
            for (int i = 0; i < resolutions.Count; i++)
            {
                if (resolutions[i].x == settings.width && resolutions[i].y == settings.height) current = i;
            }
            resolutionRow?.SetChoices(ResolutionNames(), current);
        }

        string[] ResolutionNames()
        {
            var names = new string[resolutions.Count];
            for (int i = 0; i < resolutions.Count; i++) names[i] = resolutions[i].x + " × " + resolutions[i].y;
            return names;
        }

        void PointTab(int index)
        {
            bool changed = focus != Focus.Tabs || backSelected || tab != index;
            focus = Focus.Tabs;
            backSelected = false;
            if (changed) MenuKeys.Click();
            ShowTab(index);
            Refresh();
        }

        void ShowTab(int index)
        {
            tab = Mathf.Clamp(index, 0, panels.Length - 1);
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] != null) panels[i].SetActive(i == tab);
            }
            row = 0;
        }

        void Update()
        {
            if (MenuKeys.Back)
            {
                MenuKeys.Consume();
                if (focus == Focus.Panel)
                {
                    focus = Focus.Tabs;
                    MenuKeys.Click();
                    Refresh();
                }
                else
                {
                    Close();
                }
                return;
            }

            if (focus == Focus.Tabs) UpdateTabs();
            else UpdatePanel();
        }

        void UpdateTabs()
        {
            if (MenuKeys.Up)
            {
                MenuKeys.Consume();
                if (backSelected) backSelected = false;
                else if (tab > 0) ShowTab(tab - 1);
                else return;
                MenuKeys.Click();
                Refresh();
            }
            else if (MenuKeys.Down)
            {
                MenuKeys.Consume();
                if (backSelected) return;
                if (tab < panels.Length - 1) ShowTab(tab + 1);
                else backSelected = true;
                MenuKeys.Click();
                Refresh();
            }
            else if (MenuKeys.Confirm)
            {
                MenuKeys.Consume();
                if (backSelected) Close();
                else EnterPanel();
            }
            else if (MenuKeys.Right && !backSelected)
            {
                MenuKeys.Consume();
                EnterPanel();
            }
        }

        void EnterPanel()
        {
            focus = Focus.Panel;
            row = 0;
            MenuKeys.Click();
            Refresh();
        }

        void UpdatePanel()
        {
            OptionRow[] rows = rowsByTab[tab];

            if (rows.Length == 0)
            {
                // Control: nothing to change, W/S scroll and A goes back to the tabs.
                if (MenuKeys.Up) { MenuKeys.Consume(); controls?.ScrollRows(-1); }
                else if (MenuKeys.Down) { MenuKeys.Consume(); controls?.ScrollRows(1); }
                else if (MenuKeys.Left) { MenuKeys.Consume(); focus = Focus.Tabs; MenuKeys.Click(); Refresh(); }
                return;
            }

            if (MenuKeys.Up)
            {
                MenuKeys.Consume();
                if (row > 0) { row--; MenuKeys.Click(); Refresh(); }
            }
            else if (MenuKeys.Down)
            {
                MenuKeys.Consume();
                if (row < rows.Length - 1) { row++; MenuKeys.Click(); Refresh(); }
            }
            else if (MenuKeys.Left)
            {
                MenuKeys.Consume();
                rows[row]?.Step(-1);
            }
            else if (MenuKeys.Right)
            {
                MenuKeys.Consume();
                rows[row]?.Step(1);
            }
            else if (MenuKeys.Confirm)
            {
                MenuKeys.Consume();
                rows[row]?.Confirm();
            }
        }

        void Refresh()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                MenuButton.Look look = MenuButton.Look.Normal;
                if (i == tab) look = focus == Focus.Tabs && !backSelected ? MenuButton.Look.Highlighted : MenuButton.Look.Active;
                tabs[i].SetLook(look);
            }
            if (back != null)
                back.SetLook(focus == Focus.Tabs && backSelected ? MenuButton.Look.Highlighted : MenuButton.Look.Normal);

            for (int t = 0; t < rowsByTab.Length; t++)
            {
                for (int r = 0; r < rowsByTab[t].Length; r++)
                {
                    rowsByTab[t][r]?.SetHighlighted(focus == Focus.Panel && t == tab && r == row);
                }
            }
        }
    }
}
