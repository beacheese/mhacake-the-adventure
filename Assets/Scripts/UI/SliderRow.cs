using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// A volume row: a track line with a round knob, 0 to <see cref="steps"/>. A/D move one step; the mouse
    /// clicks or drags anywhere on the track area (<see cref="SliderTrack"/>). Not a uGUI Selectable, so
    /// the EventSystem's own keyboard navigation never moves it.
    /// </summary>
    public class SliderRow : OptionRow
    {
        /// <summary>The clickable area; the knob is a child anchored along its width.</summary>
        public RectTransform trackArea;
        public RectTransform knob;
        public int steps = GameSettings.VolumeSteps;

        public event Action<float> Changed;

        int value;

        public float Value => steps > 0 ? (float)value / steps : 0f;

        /// <summary>Sets the knob without reporting a change (used when the screen opens).</summary>
        public void SetValue(float normalized)
        {
            value = Mathf.Clamp(Mathf.RoundToInt(normalized * steps), 0, steps);
            Layout();
        }

        public override void Step(int direction) => SetSteps(value + direction);

        void SetSteps(int newValue)
        {
            newValue = Mathf.Clamp(newValue, 0, steps);
            if (newValue == value) return;
            value = newValue;
            Layout();
            Changed?.Invoke(Value);
        }

        public void SetFromPointer(PointerEventData eventData)
        {
            if (trackArea == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(trackArea, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            Rect rect = trackArea.rect;
            float t = rect.width > 0f ? Mathf.Clamp01((local.x - rect.xMin) / rect.width) : 0f;
            SetSteps(Mathf.RoundToInt(t * steps));
        }

        void Layout()
        {
            if (knob == null) return;
            var anchor = new Vector2(Value, 0.5f);
            knob.anchorMin = anchor;
            knob.anchorMax = anchor;
            knob.anchoredPosition = Vector2.zero;
        }
    }
}
