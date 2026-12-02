using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CakeDog
{
    /// <summary>
    /// A vertical list of text choices. Up/Down (W/S, arrows) move the selection, E or Enter confirms
    /// (Space too, if <see cref="AcceptSpace"/>), and the mouse can hover and click. Items can be disabled.
    /// </summary>
    public class MenuList : MonoBehaviour
    {
        static readonly Color Normal = new Color(1f, 0.97f, 0.9f);
        static readonly Color Selected = new Color(1f, 0.86f, 0.35f);
        static readonly Color Disabled = new Color(0.55f, 0.5f, 0.5f);

        public event Action<int> Confirmed;

        /// <summary>Let Space confirm as well (off for the rest menu, where Space stands up).</summary>
        public bool AcceptSpace;

        readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>();
        readonly List<string> texts = new List<string>();
        readonly List<bool> enabledFlags = new List<bool>();
        int selected;
        float lastY;
        float openedAt;

        public int SelectedIndex => selected;

        /// <summary>Builds the list under <paramref name="parent"/>, centered at <paramref name="anchoredPosition"/>.</summary>
        public static MenuList Create(Transform parent, string[] items, Vector2 anchoredPosition, float fontSize = 22f, float spacing = 30f)
        {
            RectTransform root = UIFactory.CreateRect("Menu", parent);
            UIFactory.Anchor(root, new Vector2(0.5f, 0.5f), anchoredPosition, new Vector2(300f, spacing * items.Length));
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = anchoredPosition;

            var menu = root.gameObject.AddComponent<MenuList>();
            menu.openedAt = Time.unscaledTime;

            for (int i = 0; i < items.Length; i++)
            {
                TextMeshProUGUI label = UIFactory.CreateText(root, "Item" + i, items[i], fontSize, Normal, TextAlignmentOptions.Center);
                label.raycastTarget = true;
                RectTransform rect = label.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -i * spacing);
                rect.sizeDelta = new Vector2(0f, spacing);

                var view = label.gameObject.AddComponent<MenuItemView>();
                view.owner = menu;
                view.index = i;

                menu.labels.Add(label);
                menu.texts.Add(items[i]);
                menu.enabledFlags.Add(true);
            }

            menu.selected = menu.FirstEnabled();
            menu.Refresh();
            return menu;
        }

        public void SetEnabled(int index, bool enabled)
        {
            enabledFlags[index] = enabled;
            if (!enabled && selected == index) selected = FirstEnabled();
            Refresh();
        }

        public void SetText(int index, string text)
        {
            texts[index] = text;
            Refresh();
        }

        int FirstEnabled()
        {
            for (int i = 0; i < enabledFlags.Count; i++)
            {
                if (enabledFlags[i]) return i;
            }
            return 0;
        }

        void Update()
        {
            if (Time.unscaledTime - openedAt < 0.15f) return;

            float y = GameInput.Move.ReadValue<Vector2>().y;
            if (y > 0.5f && lastY <= 0.5f) Step(-1);
            else if (y < -0.5f && lastY >= -0.5f) Step(1);
            lastY = y;

            Keyboard keyboard = Keyboard.current;
            bool confirm = GameInput.Interact.WasPressedThisFrame()
                           || (keyboard != null && keyboard.enterKey.wasPressedThisFrame)
                           || (AcceptSpace && GameInput.Jump.WasPressedThisFrame());
            if (confirm) Confirm(selected);
        }

        void Step(int direction)
        {
            for (int tries = 0; tries < labels.Count; tries++)
            {
                selected = (selected + direction + labels.Count) % labels.Count;
                if (enabledFlags[selected]) break;
            }
            Refresh();
            AudioManager.Instance?.PlaySfx("ui_click");
        }

        public void Hover(int index)
        {
            if (!enabledFlags[index] || selected == index) return;
            selected = index;
            Refresh();
        }

        public void Confirm(int index)
        {
            if (index < 0 || index >= labels.Count || !enabledFlags[index]) return;
            AudioManager.Instance?.PlaySfx("ui_confirm");
            Confirmed?.Invoke(index);
        }

        void Refresh()
        {
            for (int i = 0; i < labels.Count; i++)
            {
                bool isSelected = i == selected && enabledFlags[i];
                labels[i].text = isSelected ? "> " + texts[i] + " <" : texts[i];
                labels[i].color = !enabledFlags[i] ? Disabled : (isSelected ? Selected : Normal);
            }
        }
    }
}
