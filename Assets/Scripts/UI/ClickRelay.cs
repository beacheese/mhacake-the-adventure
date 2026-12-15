using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CakeDog
{
    /// <summary>Reports a left click on this UI object (the ← and → arrows of a <see cref="ChoiceRow"/>).</summary>
    public class ClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
        }
    }
}
