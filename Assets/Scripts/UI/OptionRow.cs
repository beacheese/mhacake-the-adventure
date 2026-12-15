using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// One row of the Options content panel (a slider or a ← value → selector). When the keyboard is on
    /// the row, a red pill sits behind its label and the label turns white; A/D call <see cref="Step"/>.
    /// Hovering reports <see cref="Hovered"/> so the Options screen can move its keyboard focus here.
    /// </summary>
    public abstract class OptionRow : MonoBehaviour, IPointerEnterHandler
    {
        public Image highlight;
        public TextMeshProUGUI label;

        public Color highlightColor = MenuStyle.Selected;
        public Color textColor = MenuStyle.Text;
        public Color selectedTextColor = MenuStyle.SelectedText;

        public event Action<OptionRow> Hovered;

        public void SetText(string text)
        {
            if (label != null) label.text = text;
        }

        public virtual void SetHighlighted(bool on)
        {
            if (highlight != null) highlight.color = on ? highlightColor : MenuStyle.Clear;
            if (label != null) label.color = on ? selectedTextColor : textColor;
        }

        /// <summary>A (−1) or D (+1) on this row.</summary>
        public abstract void Step(int direction);

        /// <summary>Enter, E or Space on this row. Does nothing unless a row type wants it.</summary>
        public virtual void Confirm() { }

        public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke(this);
    }
}
