using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// One clickable menu entry: a rounded background (clear until selected) and a label.
    /// Hovering reports <see cref="Hovered"/>, clicking reports <see cref="Clicked"/>; the owner
    /// (a <see cref="MenuButtonList"/> or the Options screen) decides what that means.
    /// Colours are Inspector fields, starting from <see cref="MenuStyle"/>.
    /// </summary>
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public enum Look { Normal, Highlighted, Active }

        public Image background;
        public TextMeshProUGUI label;

        public Color idleColor = MenuStyle.Clear;
        public Color selectedColor = MenuStyle.Selected;
        public Color activeColor = MenuStyle.ActiveTab;
        public Color textColor = MenuStyle.Text;
        public Color selectedTextColor = MenuStyle.SelectedText;
        public Color disabledTextColor = MenuStyle.Disabled;

        [SerializeField] bool interactable = true;

        public event Action<MenuButton> Hovered;
        public event Action<MenuButton> Clicked;

        Look look;

        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                SetLook(look);
            }
        }

        public void SetText(string text)
        {
            if (label != null) label.text = text;
        }

        public void SetLook(Look newLook)
        {
            look = newLook;
            bool on = interactable && look == Look.Highlighted;
            if (background != null)
                background.color = on ? selectedColor : (look == Look.Active ? activeColor : idleColor);
            if (label != null)
                label.color = !interactable ? disabledTextColor : (on ? selectedTextColor : textColor);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (interactable) Hovered?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (interactable && eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
        }
    }
}
