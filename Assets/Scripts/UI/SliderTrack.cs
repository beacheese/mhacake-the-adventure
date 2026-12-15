using UnityEngine;
using UnityEngine.EventSystems;

namespace CakeDog
{
    /// <summary>Mouse input for a <see cref="SliderRow"/>'s track area: press or drag sets the value.</summary>
    public class SliderTrack : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public SliderRow row;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (row != null && eventData.button == PointerEventData.InputButton.Left) row.SetFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (row != null && eventData.button == PointerEventData.InputButton.Left) row.SetFromPointer(eventData);
        }
    }
}
