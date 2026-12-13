using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// The small menu shown while Creampup rests at a campfire: Travel / Stand up. Up/Down choose,
    /// E confirms. Sideways movement or Jump stands up as well (handled by PlayerController).
    /// Travel is a Milestone 6 feature, so it is greyed out until then.
    /// </summary>
    public class RestMenu : MonoBehaviour
    {
        public const int TravelIndex = 0;
        public const int StandIndex = 1;

        Canvas canvas;

        public event Action TravelChosen;
        public event Action StandChosen;

        public static RestMenu Open(string campfireName, bool travelAvailable)
        {
            Canvas canvas = UIFactory.CreateCanvas("RestMenu", 110);
            UIFactory.EnsureEventSystem();
            var menu = canvas.gameObject.AddComponent<RestMenu>();
            menu.canvas = canvas;
            menu.Build(campfireName, travelAvailable);
            return menu;
        }

        void Build(string campfireName, bool travelAvailable)
        {
            Transform root = canvas.transform;

            // A soft panel behind the text.
            Image panel = UIFactory.CreateImage(root, "Panel", new Color(0.08f, 0.05f, 0.07f, 0.8f));
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(260f, 130f));
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            TextMeshProUGUI title = UIFactory.CreateText(root, "Title", campfireName, 22f, new Color(1f, 0.9f, 0.5f), TextAlignmentOptions.Center);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(260f, 28f));
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            TextMeshProUGUI sub = UIFactory.CreateText(root, "Sub", "Rested. Hearts and medicine restored.", 12f, new Color(0.85f, 0.85f, 0.8f), TextAlignmentOptions.Center);
            UIFactory.Anchor(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(260f, 18f));
            sub.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            MenuList list = MenuList.Create(root, new[] { "Travel", "Stand up" }, new Vector2(0f, 26f), 20f, 28f);
            list.SetEnabled(TravelIndex, travelAvailable);
            list.Confirmed += index =>
            {
                if (index == TravelIndex) TravelChosen?.Invoke();
                else StandChosen?.Invoke();
            };
        }

        public void Close()
        {
            if (canvas != null) Destroy(canvas.gameObject);
        }
    }
}
