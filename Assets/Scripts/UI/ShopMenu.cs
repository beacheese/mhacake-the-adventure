using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CakeDog
{
    [Serializable]
    public class ShopItem
    {
        public string id;
        public string name;
        public string description;
        public int price;
    }

    [Serializable]
    public class ShopData
    {
        public string title = "Mr. Maneki's Lucky Shop";
        public List<ShopItem> items = new List<ShopItem>();
    }

    /// <summary>
    /// Mr. Maneki's shop (spec §8, minimal): Bigger Pouch, Heart Macaron and Sugar Jar from
    /// Resources/Data/shop.json, each bought once. Shows the crumbs owned, each price or SOLD, and greys out
    /// what Creampup can't afford. W/S choose, E/Enter/Space buy, Esc closes. The game is paused while it's open.
    ///
    /// Bought effects apply at once and are kept in the upgrades list. Closing the shop after a purchase
    /// re-saves the campfire snapshot (same campfire), so a death and retry keep the items and the crumbs
    /// stay spent (spec §8 "Closing the shop saves").
    /// </summary>
    public class ShopMenu : MonoBehaviour
    {
        public const string BiggerPouch = "bigger_pouch";
        public const string HeartMacaron = "heart_macaron";
        public const string SugarJar = "sugar_jar";

        public static bool IsOpen { get; private set; }

        ShopData data;
        readonly List<Image> rowBacks = new List<Image>();
        readonly List<TextMeshProUGUI> rowNames = new List<TextMeshProUGUI>();
        readonly List<TextMeshProUGUI> rowPrices = new List<TextMeshProUGUI>();
        TextMeshProUGUI crumbsText;
        TextMeshProUGUI messageText;
        int selected;
        bool boughtSomething;
        Action closed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsOpen = false;

        /// <summary>Opens the shop with Mr. Maneki's <paramref name="greeting"/> under the title.</summary>
        public static ShopMenu Open(string greeting, Action onClosed = null)
        {
            if (IsOpen) return null;
            UIFactory.EnsureEventSystem();
            var go = new GameObject("ShopMenu", typeof(RectTransform));
            var shop = go.AddComponent<ShopMenu>();
            shop.closed = onClosed;
            shop.Build(greeting);
            shop.Pause(true);
            MenuKeys.Consume(); // the E that opened it doesn't also buy
            return shop;
        }

        void Pause(bool on)
        {
            IsOpen = on;
            Time.timeScale = on ? 0f : 1f;
            GameTimer.Paused = on;
            GameInput.SetGameplayEnabled(!on);
        }

        // --- Build ---

        void Build(string greeting)
        {
            data = DataLoader.Load<ShopData>("shop") ?? new ShopData();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            RectTransform root = (RectTransform)transform;

            Image dim = UIFactory.CreateImage(root, "Dim", MenuStyle.Dim);
            UIFactory.Stretch(dim.rectTransform);

            float height = 330f + data.items.Count * 96f;
            Image panel = UIFactory.CreateImage(root, "Panel", MenuStyle.Panel);
            Centre(panel.rectTransform, Vector2.zero, new Vector2(1000f, height));

            float top = height * 0.5f;
            Text(panel.transform, "Title", data.title, 56f, new Vector2(0f, top - 60f), new Vector2(940f, 70f), true);
            TextMeshProUGUI hello = Text(panel.transform, "Greeting", greeting, 26f, new Vector2(0f, top - 120f), new Vector2(900f, 40f), false);
            hello.fontStyle = FontStyles.Italic;
            crumbsText = Text(panel.transform, "Crumbs", "", 34f, new Vector2(0f, top - 175f), new Vector2(900f, 44f), true);

            for (int i = 0; i < data.items.Count; i++)
            {
                float y = top - 250f - i * 96f;
                Image back = UIFactory.CreateImage(panel.transform, "Row" + i, MenuStyle.Clear);
                Centre(back.rectTransform, new Vector2(0f, y), new Vector2(900f, 84f));
                TextMeshProUGUI name = Text(back.transform, "Name", "", 34f, new Vector2(-130f, 0f), new Vector2(600f, 80f), true);
                name.alignment = TextAlignmentOptions.MidlineLeft;
                TextMeshProUGUI price = Text(back.transform, "Price", "", 34f, new Vector2(300f, 0f), new Vector2(260f, 80f), true);
                price.alignment = TextAlignmentOptions.MidlineRight;
                rowBacks.Add(back);
                rowNames.Add(name);
                rowPrices.Add(price);
            }

            float bottom = -height * 0.5f;
            messageText = Text(panel.transform, "Message", "", 28f, new Vector2(0f, bottom + 85f), new Vector2(900f, 40f), false);
            Text(panel.transform, "Help", "W/S choose     E / Enter buy     Esc close", 24f, new Vector2(0f, bottom + 40f), new Vector2(900f, 36f), false);

            selected = 0;
            Refresh();
        }

        static void Centre(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Vector2 position, Vector2 box, bool bold)
        {
            TextMeshProUGUI label = UIFactory.CreateText(parent, name, text, size, MenuStyle.Text, TextAlignmentOptions.Center);
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            Centre(label.rectTransform, position, box);
            return label;
        }

        // --- State ---

        static bool Owned(ShopItem item) => GameState.Instance != null && GameState.Instance.HasUpgrade(item.id);

        static bool Affordable(ShopItem item) => GameState.Instance != null && GameState.Instance.crumbs >= item.price;

        void Refresh()
        {
            GameState state = GameState.Instance;
            crumbsText.text = "Your crumbs: " + (state != null ? state.crumbs : 0);
            for (int i = 0; i < data.items.Count; i++)
            {
                ShopItem item = data.items[i];
                bool owned = Owned(item);
                bool canBuy = !owned && Affordable(item);
                bool isSelected = i == selected;

                rowNames[i].text = item.name + "  <size=70%>" + item.description + "</size>";
                rowPrices[i].text = owned ? "SOLD" : item.price + " crumbs";
                rowBacks[i].color = isSelected ? MenuStyle.Selected : MenuStyle.Clear;
                Color text = isSelected ? MenuStyle.SelectedText : MenuStyle.Text;
                if (!canBuy && !isSelected) text = MenuStyle.Disabled;
                if (!canBuy && isSelected) text = new Color(1f, 1f, 1f, 0.6f);
                rowNames[i].color = text;
                rowPrices[i].color = text;
            }
        }

        // --- Input ---

        void Update()
        {
            if (MenuKeys.Back)
            {
                MenuKeys.Consume();
                Close();
                return;
            }
            if (data.items.Count == 0) return;

            if (MenuKeys.Up || MenuKeys.Down)
            {
                int step = MenuKeys.Up ? -1 : 1;
                MenuKeys.Consume();
                selected = (selected + step + data.items.Count) % data.items.Count;
                messageText.text = "";
                MenuKeys.Click();
                Refresh();
            }
            else if (MenuKeys.Confirm)
            {
                MenuKeys.Consume();
                Buy(data.items[selected]);
            }
        }

        void Buy(ShopItem item)
        {
            GameState state = GameState.Instance;
            if (state == null) return;
            if (Owned(item))
            {
                messageText.text = "You already have it.";
                return;
            }
            if (!state.TrySpendCrumbs(item.price))
            {
                messageText.text = "Not enough crumbs.";
                AudioManager.Instance?.PlaySfx("ui_deny");
                return;
            }

            switch (item.id)
            {
                case BiggerPouch:
                    state.medicineCapacity += 1;
                    state.medicine += 1; // the new flask arrives filled
                    break;
                case HeartMacaron:
                    state.maxHearts = Mathf.Min(GameState.HeartCap, state.maxHearts + 1);
                    state.hearts = Mathf.Min(state.maxHearts, state.hearts + 1);
                    break;
                case SugarJar:
                    state.maxSugar += 3;
                    break;
            }
            state.AddUpgrade(item.id);
            state.NotifyChanged();
            boughtSomething = true;
            messageText.text = "Thank you! " + item.name + " is yours.";
            AudioManager.Instance?.PlaySfx("shop_buy");
            Refresh();
        }

        void Close()
        {
            GameState state = GameState.Instance;
            // Closing the shop saves: the snapshot keeps its campfire, but now has the purchases and the spent crumbs.
            if (boughtSomething && state != null && state.Snapshot != null)
                state.SaveSnapshot(state.Snapshot.sceneName, state.Snapshot.campfireId);

            Pause(false);
            Action callback = closed;
            Destroy(gameObject);
            callback?.Invoke();
        }

        void OnDestroy()
        {
            if (IsOpen) Pause(false);
        }
    }
}
