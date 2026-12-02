using UnityEngine;
using UnityEngine.EventSystems;

namespace CakeDog
{
    /// <summary>Mouse support for one entry of a <see cref="MenuList"/>: hover selects, click confirms.</summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public MenuList owner;
        public int index;

        public void OnPointerEnter(PointerEventData eventData) => owner.Hover(index);

        public void OnPointerClick(PointerEventData eventData) => owner.Confirm(index);
    }
}
