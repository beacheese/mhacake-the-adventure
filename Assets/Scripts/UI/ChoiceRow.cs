using System;
using TMPro;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A "←  value  →" row (Display Mode, Resolution). A/D or the arrows step through the choices and
    /// wrap around; Enter, E or Space steps forward.
    /// </summary>
    public class ChoiceRow : OptionRow
    {
        public ClickRelay leftArrow;
        public ClickRelay rightArrow;
        public TextMeshProUGUI valueText;

        public event Action<int> Changed;

        string[] choices = new string[0];
        bool wired;

        public int Index { get; private set; }

        void Awake() => Wire();

        void Wire()
        {
            if (wired) return;
            wired = true;
            if (leftArrow != null) leftArrow.Clicked += () => Step(-1);
            if (rightArrow != null) rightArrow.Clicked += () => Step(1);
        }

        /// <summary>Sets the choices and the shown one without reporting a change.</summary>
        public void SetChoices(string[] newChoices, int index)
        {
            Wire();
            choices = newChoices ?? new string[0];
            Index = choices.Length > 0 ? Mathf.Clamp(index, 0, choices.Length - 1) : 0;
            Show();
        }

        public override void Step(int direction)
        {
            if (choices.Length <= 1) return;
            Index = (Index + direction + choices.Length) % choices.Length;
            Show();
            MenuKeys.Click();
            Changed?.Invoke(Index);
        }

        public override void Confirm() => Step(1);

        void Show()
        {
            if (valueText != null) valueText.text = choices.Length > 0 ? choices[Index] : "";
        }
    }
}
