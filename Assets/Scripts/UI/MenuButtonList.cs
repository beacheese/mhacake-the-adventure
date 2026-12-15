using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A list of <see cref="MenuButton"/>s: W/S (or A/D when <see cref="horizontal"/>) move the selection,
    /// skipping greyed entries; Enter, E or Space chooses; the mouse hovers to select and clicks to choose.
    /// Esc is left to the owner. <see cref="acceptKeys"/> is turned off while a sub-menu is open.
    /// </summary>
    public class MenuButtonList : MonoBehaviour
    {
        public MenuButton[] buttons = new MenuButton[0];
        public bool horizontal;
        public bool acceptKeys = true;

        public event Action<int> Chosen;

        public int Selected { get; private set; }

        bool wired;

        void Awake() => Wire();

        void Wire()
        {
            if (wired) return;
            wired = true;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                if (buttons[i] == null) continue;
                buttons[i].Hovered += _ =>
                {
                    if (!acceptKeys) return;
                    if (Selected != index) MenuKeys.Click();
                    Select(index);
                };
                buttons[i].Clicked += _ =>
                {
                    if (acceptKeys) Choose(index);
                };
            }
        }

        void OnEnable() => Refresh();

        public void SetInteractable(int index, bool on)
        {
            buttons[index].Interactable = on;
            if (!on && Selected == index) Selected = NextEnabled(index, 1);
            Refresh();
        }

        public void SetText(int index, string text) => buttons[index].SetText(text);

        public void Select(int index)
        {
            if (index < 0 || index >= buttons.Length || !buttons[index].Interactable) return;
            Selected = index;
            Refresh();
        }

        void Update()
        {
            if (!acceptKeys) return;

            bool back = horizontal ? MenuKeys.Left : MenuKeys.Up;
            bool forward = horizontal ? MenuKeys.Right : MenuKeys.Down;
            if (back || forward)
            {
                int next = NextEnabled(Selected, back ? -1 : 1);
                if (next != Selected)
                {
                    Selected = next;
                    MenuKeys.Click();
                    Refresh();
                }
                MenuKeys.Consume();
                return;
            }
            if (MenuKeys.Confirm) Choose(Selected);
        }

        void Choose(int index)
        {
            if (index < 0 || index >= buttons.Length || !buttons[index].Interactable) return;
            Selected = index;
            Refresh();
            MenuKeys.Consume();
            MenuKeys.ConfirmSound();
            Chosen?.Invoke(index);
        }

        /// <summary>The next interactable entry from <paramref name="from"/> (no wrap); stays put at the ends.</summary>
        int NextEnabled(int from, int direction)
        {
            for (int i = from + direction; i >= 0 && i < buttons.Length; i += direction)
            {
                if (buttons[i] != null && buttons[i].Interactable) return i;
            }
            if (from >= 0 && from < buttons.Length && buttons[from] != null && buttons[from].Interactable) return from;
            // The current one is greyed: take any interactable entry.
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].Interactable) return i;
            }
            return 0;
        }

        public void Refresh()
        {
            Wire();
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                buttons[i].SetLook(i == Selected ? MenuButton.Look.Highlighted : MenuButton.Look.Normal);
            }
        }
    }
}
