using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// A plain scrollbar for a ScrollRect: a thin track with a thumb whose size and place follow the
    /// scroll position. Press or drag on the track to scroll. Hidden when everything fits. It is not a uGUI
    /// Scrollbar (a Selectable), so the EventSystem's own keyboard navigation never scrolls it.
    /// </summary>
    public class ScrollThumb : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public ScrollRect scroll;
        public RectTransform track;
        public RectTransform thumb;
        public float minThumbFraction = 0.15f;

        void LateUpdate()
        {
            if (scroll == null || scroll.content == null || scroll.viewport == null || track == null || thumb == null) return;

            float contentHeight = scroll.content.rect.height;
            float viewHeight = scroll.viewport.rect.height;
            bool needed = contentHeight > viewHeight + 0.5f;
            if (thumb.gameObject.activeSelf != needed) thumb.gameObject.SetActive(needed);
            if (!needed) return;

            float size = Mathf.Clamp(viewHeight / contentHeight, minThumbFraction, 1f);
            float position = 1f - Mathf.Clamp01(scroll.verticalNormalizedPosition); // 0 = top
            float top = 1f - position * (1f - size);
            thumb.anchorMin = new Vector2(0f, top - size);
            thumb.anchorMax = new Vector2(1f, top);
            thumb.offsetMin = Vector2.zero;
            thumb.offsetMax = Vector2.zero;
        }

        public void OnPointerDown(PointerEventData eventData) => ScrollTo(eventData);

        public void OnDrag(PointerEventData eventData) => ScrollTo(eventData);

        void ScrollTo(PointerEventData eventData)
        {
            if (scroll == null || track == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            Rect rect = track.rect;
            float t = rect.height > 0f ? Mathf.Clamp01((local.y - rect.yMin) / rect.height) : 1f;
            scroll.velocity = Vector2.zero;
            scroll.verticalNormalizedPosition = t;
        }
    }
}
