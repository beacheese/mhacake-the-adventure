using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// The Control tab (also the How to Play): a read-only, scrollable list of actions and their keys.
    /// Row labels and order come from Resources/Data/controls.json; the keys are read from the bindings
    /// in <see cref="GameInput"/>, so they always match the game. No rebinding.
    /// The generator fills the rows once so they show in the editor; on Play they are rebuilt.
    /// </summary>
    public class ControlsList : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            /// <summary>Action name in GameInput, for example "Jump".</summary>
            public string action;
            /// <summary>For the Move composite: "up", "down", "left" or "right". Empty for other actions.</summary>
            public string part;
            public string label;
        }

        [Serializable]
        class EntryList
        {
            public List<Entry> rows = new List<Entry>();
        }

        public ScrollRect scroll;
        public RectTransform content;
        /// <summary>An inactive row with two texts, "Label" and "Keys", copied for each entry.</summary>
        public GameObject rowTemplate;

        bool builtThisPlay;

        void OnEnable()
        {
            if (Application.isPlaying && !builtThisPlay)
            {
                Rebuild();
                builtThisPlay = true;
            }
        }

        /// <summary>Clears the rows and makes one per controls.json entry. Also used by the generator.</summary>
        public void Rebuild()
        {
            if (content == null || rowTemplate == null) return;
            GameInput.Init();

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (child == rowTemplate) continue;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            EntryList list = DataLoader.Load<EntryList>("controls");
            if (list == null || list.rows == null) return;

            foreach (Entry entry in list.rows)
            {
                InputAction action = GameInput.Find(entry.action);
                if (action == null)
                {
                    Debug.LogWarning("ControlsList: controls.json names an action '" + entry.action + "' that GameInput doesn't have.");
                    continue;
                }

                GameObject row = Instantiate(rowTemplate, content);
                row.name = "Row_" + entry.action + (string.IsNullOrEmpty(entry.part) ? "" : "_" + entry.part);
                row.SetActive(true);
                SetChildText(row.transform, "Label", entry.label);
                SetChildText(row.transform, "Keys", KeysFor(action, entry.part));
            }
            ResetScroll();
        }

        static void SetChildText(Transform row, string childName, string text)
        {
            Transform child = row.Find(childName);
            var label = child != null ? child.GetComponent<TextMeshProUGUI>() : null;
            if (label != null) label.text = text;
        }

        /// <summary>Back to the top of the list.</summary>
        public void ResetScroll()
        {
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>Scrolls by one row: +1 = down, −1 = up.</summary>
        public void ScrollRows(int direction)
        {
            if (scroll == null || content == null || scroll.viewport == null || rowTemplate == null) return;
            float hidden = content.rect.height - scroll.viewport.rect.height;
            if (hidden <= 0.5f) return;
            float rowHeight = ((RectTransform)rowTemplate.transform).rect.height;
            float step = rowHeight / hidden;
            scroll.velocity = Vector2.zero;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - direction * step);
        }

        /// <summary>"W / Up Arrow", "J / Left Click": every binding of the action (or of one Move direction).</summary>
        public static string KeysFor(InputAction action, string part)
        {
            var names = new List<string>();
            foreach (InputBinding binding in action.bindings)
            {
                if (!string.IsNullOrEmpty(part))
                {
                    if (!binding.isPartOfComposite || !string.Equals(binding.name, part, StringComparison.OrdinalIgnoreCase)) continue;
                }
                else if (binding.isComposite || binding.isPartOfComposite)
                {
                    continue;
                }

                string name = KeyName(binding.effectivePath);
                if (!string.IsNullOrEmpty(name) && !names.Contains(name)) names.Add(name);
            }
            return string.Join(" / ", names);
        }

        static string KeyName(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (path.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase))
            {
                if (path.EndsWith("leftButton", StringComparison.OrdinalIgnoreCase)) return "Left Click";
                if (path.EndsWith("rightButton", StringComparison.OrdinalIgnoreCase)) return "Right Click";
            }
            string name = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            // Both Shift keys read as one.
            if (name == "Left Shift" || name == "Right Shift") return "Shift";
            return name;
        }
    }
}
