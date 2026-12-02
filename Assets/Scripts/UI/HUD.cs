using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// The in-game overlay, built from code: hearts, sugar segments, medicine flasks (top-left),
    /// crumbs and golden cherries (top-right), plus the message line, interact hint, the
    /// "CANDLE LIT" banner, floating "+N" popups and the dim used while resting.
    /// Other scripts use the static helpers (<see cref="Say"/>, <see cref="Banner"/>, ...), which
    /// do nothing when no HUD exists.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        static readonly Color SugarFull = new Color(1f, 0.62f, 0.8f);
        static readonly Color SugarEmpty = new Color(0.25f, 0.18f, 0.24f);
        static readonly Color Cream = new Color(1f, 0.97f, 0.9f);

        Canvas canvas;
        RectTransform canvasRect;

        RectTransform heartRow;
        readonly List<Image> hearts = new List<Image>();
        RectTransform sugarRow;
        readonly List<Image> sugarCells = new List<Image>();
        int builtMaxHearts = -1;
        int builtMaxSugar = -1;

        TextMeshProUGUI medicineText;
        TextMeshProUGUI crumbText;
        TextMeshProUGUI cherryText;
        TextMeshProUGUI messageText;
        TextMeshProUGUI hintText;
        TextMeshProUGUI bannerText;
        Image dim;

        float messageUntil;
        int hintFrame = -10;
        float sugarFlashUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public static HUD Create()
        {
            if (Instance != null) Destroy(Instance.gameObject);
            Canvas canvas = UIFactory.CreateCanvas("HUD", 100);
            var hud = canvas.gameObject.AddComponent<HUD>();
            hud.Build(canvas);
            return hud;
        }

        // --- Static helpers (safe to call without a HUD) ---

        /// <summary>Shows a message in the middle of the screen for a moment.</summary>
        public static void Say(string text, float seconds = 1.8f) => Instance?.ShowMessage(text, seconds);

        /// <summary>Shows a hint such as "[E] Rest". Call it every frame it should stay visible.</summary>
        public static void Hint(string text) => Instance?.ShowHint(text);

        /// <summary>The big banner, for example "CANDLE LIT".</summary>
        public static void Banner(string text, float seconds = 2f) => Instance?.StartCoroutine(Instance.BannerRoutine(text, seconds));

        /// <summary>A small number or word that floats up from a point in the world.</summary>
        public static void Popup(Vector2 worldPosition, string text, Color? color = null)
        {
            Instance?.SpawnPopup(worldPosition, text, color ?? Cream);
        }

        /// <summary>Makes the sugar bar blink: not enough sugar.</summary>
        public static void FlashSugar()
        {
            if (Instance != null) Instance.sugarFlashUntil = Time.unscaledTime + 0.4f;
        }

        /// <summary>Fades the dim overlay to <paramref name="alpha"/>. Completes at once without a HUD.</summary>
        public static IEnumerator DimTo(float alpha, float seconds)
        {
            return Instance != null ? Instance.DimRoutine(alpha, seconds) : Nothing();
        }

        static IEnumerator Nothing()
        {
            yield break;
        }

        // --- Build ---

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameState.Instance != null) GameState.Instance.Changed -= Refresh;
        }

        void Build(Canvas ownCanvas)
        {
            Instance = this;
            canvas = ownCanvas;
            canvasRect = (RectTransform)canvas.transform;

            // Top-left: hearts, sugar, medicine.
            heartRow = UIFactory.CreateRect("Hearts", canvasRect);
            UIFactory.Anchor(heartRow, new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(200f, 14f));

            sugarRow = UIFactory.CreateRect("Sugar", canvasRect);
            UIFactory.Anchor(sugarRow, new Vector2(0f, 1f), new Vector2(10f, -30f), new Vector2(200f, 8f));

            medicineText = UIFactory.CreateText(canvasRect, "Medicine", "", 13f, Cream);
            UIFactory.Anchor(medicineText.rectTransform, new Vector2(0f, 1f), new Vector2(10f, -42f), new Vector2(200f, 18f));

            // Top-right: currency.
            crumbText = UIFactory.CreateText(canvasRect, "Crumbs", "", 13f, new Color(1f, 0.88f, 0.6f), TMPro.TextAlignmentOptions.Right);
            UIFactory.Anchor(crumbText.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(200f, 18f));
            cherryText = UIFactory.CreateText(canvasRect, "Cherries", "", 13f, new Color(1f, 0.82f, 0.25f), TMPro.TextAlignmentOptions.Right);
            UIFactory.Anchor(cherryText.rectTransform, new Vector2(1f, 1f), new Vector2(-10f, -26f), new Vector2(200f, 18f));

            // Centre: message line, hint, banner.
            messageText = UIFactory.CreateText(canvasRect, "Message", "", 16f, Cream, TMPro.TextAlignmentOptions.Center);
            UIFactory.Anchor(messageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(560f, 24f));
            messageText.enabled = false;

            hintText = UIFactory.CreateText(canvasRect, "Hint", "", 14f, new Color(1f, 0.92f, 0.55f), TMPro.TextAlignmentOptions.Center);
            UIFactory.Anchor(hintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 22f));
            hintText.enabled = false;

            bannerText = UIFactory.CreateText(canvasRect, "Banner", "", 36f, new Color(1f, 0.9f, 0.5f), TMPro.TextAlignmentOptions.Center);
            UIFactory.Anchor(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(600f, 50f));
            bannerText.enabled = false;

            // Full-screen dim, above everything else in the HUD.
            dim = UIFactory.CreateImage(canvasRect, "Dim", new Color(0f, 0f, 0f, 0f));
            UIFactory.Stretch(dim.rectTransform);
            dim.enabled = false;

            if (GameState.Instance != null) GameState.Instance.Changed += Refresh;
            Refresh();
        }

        // --- Refresh ---

        void Refresh()
        {
            GameState state = GameState.Instance;
            if (state == null) return;

            if (builtMaxHearts != state.maxHearts) BuildHearts(state.maxHearts);
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].sprite = UIFactory.HeartSprite(i < state.hearts);

            if (builtMaxSugar != state.maxSugar) BuildSugar(state.maxSugar);
            UpdateSugarColors(state);

            medicineText.text = "Medicine  " + state.medicine + " / " + state.medicineCapacity;
            crumbText.text = "Crumbs  " + state.crumbs;
            cherryText.text = "Golden cherries  " + state.goldenCherries;
        }

        void BuildHearts(int count)
        {
            foreach (Image heart in hearts) Destroy(heart.gameObject);
            hearts.Clear();
            for (int i = 0; i < count; i++)
            {
                Image heart = UIFactory.CreateImage(heartRow, "Heart" + i, Color.white, UIFactory.HeartSprite(true));
                UIFactory.Anchor(heart.rectTransform, new Vector2(0f, 1f), new Vector2(i * 17f, 0f), new Vector2(14f, 12f));
                heart.preserveAspect = false;
                hearts.Add(heart);
            }
            builtMaxHearts = count;
        }

        void BuildSugar(int count)
        {
            foreach (Image cell in sugarCells) Destroy(cell.gameObject);
            sugarCells.Clear();

            // Cells are grouped in threes: one group is one bark.
            for (int i = 0; i < count; i++)
            {
                Image cell = UIFactory.CreateImage(sugarRow, "Sugar" + i, SugarEmpty);
                float x = i * 9f + (i / 3) * 5f;
                UIFactory.Anchor(cell.rectTransform, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(8f, 7f));
                sugarCells.Add(cell);
            }
            builtMaxSugar = count;
        }

        void UpdateSugarColors(GameState state)
        {
            bool flashing = Time.unscaledTime < sugarFlashUntil && ((int)(Time.unscaledTime * 16f) % 2 == 0);
            for (int i = 0; i < sugarCells.Count; i++)
            {
                bool filled = i < state.sugar;
                Color color = filled ? SugarFull : SugarEmpty;
                if (flashing && !filled) color = new Color(0.9f, 0.3f, 0.3f);
                sugarCells[i].color = color;
            }
        }

        void Update()
        {
            GameState state = GameState.Instance;
            if (state != null && Time.unscaledTime < sugarFlashUntil + 0.05f) UpdateSugarColors(state);

            if (messageText.enabled && Time.unscaledTime >= messageUntil) messageText.enabled = false;
            hintText.enabled = Time.frameCount - hintFrame <= 1;
        }

        // --- Message, hint, banner ---

        void ShowMessage(string text, float seconds)
        {
            messageText.text = text;
            messageText.enabled = true;
            messageUntil = Time.unscaledTime + seconds;
        }

        void ShowHint(string text)
        {
            hintText.text = text;
            hintFrame = Time.frameCount;
        }

        IEnumerator BannerRoutine(string text, float seconds)
        {
            bannerText.text = text;
            bannerText.enabled = true;

            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float fadeIn = Mathf.Clamp01(t / 0.2f);
                float fadeOut = Mathf.Clamp01((seconds - t) / 0.4f);
                Color c = bannerText.color;
                c.a = Mathf.Min(fadeIn, fadeOut);
                bannerText.color = c;
                bannerText.rectTransform.anchoredPosition = new Vector2(0f, 40f + Mathf.Min(t, 1f) * 6f);
                yield return null;
            }
            bannerText.enabled = false;
        }

        // --- Popups ---

        void SpawnPopup(Vector2 worldPosition, string text, Color color)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screen = cam.WorldToScreenPoint(worldPosition);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) return;

            TextMeshProUGUI label = UIFactory.CreateText(canvasRect, "Popup", text, 14f, color, TMPro.TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = new Vector2(200f, 20f);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.anchoredPosition = local;
            StartCoroutine(PopupRoutine(label, local));
        }

        IEnumerator PopupRoutine(TextMeshProUGUI label, Vector2 start)
        {
            const float duration = 0.8f;
            float t = 0f;
            while (t < duration && label != null)
            {
                t += Time.unscaledDeltaTime;
                float k = t / duration;
                label.rectTransform.anchoredPosition = start + new Vector2(0f, 6f + 22f * k);
                Color c = label.color;
                c.a = 1f - k * k;
                label.color = c;
                yield return null;
            }
            if (label != null) Destroy(label.gameObject);
        }

        // --- Dim ---

        IEnumerator DimRoutine(float alpha, float seconds)
        {
            dim.enabled = true;
            float start = dim.color.a;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                SetDim(Mathf.Lerp(start, alpha, Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            SetDim(alpha);
            dim.enabled = alpha > 0.001f;
        }

        void SetDim(float alpha)
        {
            Color c = dim.color;
            c.a = alpha;
            dim.color = c;
        }
    }
}
