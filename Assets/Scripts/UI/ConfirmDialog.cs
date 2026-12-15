using System;
using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A Yes / No question over a dimmed screen ("Overwrite your saved game?", "Quit to the main menu?").
    /// A/D or the mouse pick, Enter, E or Space answers, Esc means No. No is selected first.
    /// A full-screen blocker behind it stops clicks reaching the menu underneath.
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        public const int YesIndex = 0;
        public const int NoIndex = 1;

        public TextMeshProUGUI message;
        public MenuButtonList buttons;

        Action<bool> answered;
        bool wired;

        public bool IsOpen => gameObject.activeSelf;

        public void Ask(string question, Action<bool> onAnswer)
        {
            if (!wired && buttons != null)
            {
                wired = true;
                buttons.Chosen += index => Answer(index == YesIndex);
            }

            answered = onAnswer;
            gameObject.SetActive(true);

            MenuText text = MenuText.Get();
            if (message != null) message.text = question;
            if (buttons != null)
            {
                buttons.SetText(YesIndex, text.yes);
                buttons.SetText(NoIndex, text.no);
                buttons.acceptKeys = true;
                buttons.Select(NoIndex);
            }
            MenuKeys.Consume();
        }

        void Update()
        {
            if (MenuKeys.Back) Answer(false);
        }

        void Answer(bool yes)
        {
            if (!IsOpen) return;
            gameObject.SetActive(false);
            MenuKeys.Consume();
            Action<bool> callback = answered;
            answered = null;
            callback?.Invoke(yes);
        }
    }
}
