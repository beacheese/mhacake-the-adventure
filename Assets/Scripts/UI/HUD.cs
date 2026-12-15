using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// The in-game overlay, built from code: hearts, sugar cubes in groups of three, medicine flasks
    /// (top-left), the score above the crumbs and golden cherries with their icons (top-right), plus the message line,
    /// interact hint, tutorial sign box, the "CANDLE LIT" banner, floating "+N" popups and the dim
    /// used while resting. Icons are the HD art in Art/UI and Art/Items (ITEMS.md); the canvas is
    /// 640x360, so the doc's 48 / 32 px sizes at 1280x720 are 24 / 16 here.
    /// Other scripts use the static helpers (<see cref="Say"/>, <see cref="Banner"/>, ...), which
    /// do nothing when no HUD exists.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        static readonly Color Cream = new Color(1f, 0.97f, 0.9f);
        static readonly Color SugarWarning = new Color(1f, 0.45f, 0.45f);
        // An empty flask is the medicine bottle darkened, in the empty-heart plum (#4B3F66).
        static readonly Color FlaskEmptyTint = new Color(0.42f, 0.36f, 0.56f, 0.8f);

        const float IconSize = 24f;
        const float IconStep = 26f;
        const float SugarSize = 16f;
        const float SugarStep = 15f;
        const float SugarGroupGap = 6f;

        Sprite heartFull, heartEmpty, flaskFull, sugarFull, sugarEmpty;

        Canvas canvas;
        RectTransform canvasRect;

        RectTransform heartRow;
        readonly List<Image> hearts = new List<Image>();
        RectTransform sugarRow;
        readonly List<Image> sugarCells = new List<Image>();
        RectTransform flaskRow;
        readonly List<Image> flasks = new List<Image>();
        int builtMaxHearts = -1;
        int builtMaxSugar = -1;
        int builtFlasks = -1;

        TextMeshProUGUI signText;
        Image signPanel;
        int signFrame = -10;
        TextMeshProUGUI scoreText;
        TextMeshProUGUI crumbText;
        TextMeshProUGUI cherryText;
        TextMeshProUGUI messageText;
        TextMeshProUGUI hintText;
        TextMeshProUGUI bannerText;
        TextMeshProUGUI titleText;
        Coroutine titleRoutine;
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

        /// <summary>Shows a tutorial sign's text. Call it every frame it should stay visible.</summary>
        public static void Sign(string text) => Instance?.ShowSign(text);

        /// <summary>The big banner, for example "CANDLE LIT".</summary>
        public static void Banner(string text, float seconds = 2f) => Instance?.StartCoroutine(Instance.BannerRoutine(text, seconds));

        /// <summary>A zone name across the upper part of the screen for about two seconds.</summary>
        public static void TitleCard(string text, float seconds = 2.4f) => Instance?.ShowTitle(text, seconds);

        /// <summary>A small number or word that floats up from a point in the world.</summary>
        public static void Popup(Vector2 worldPosition, string text, Color? color = null)
        {
            Instance?.SpawnPopup(worldPosition, text, color ?? Cream);
        }

        /// <summary>A small "+100" for points, a little above <paramref name="worldPosition"/> so it doesn't sit on a crumb "+2".</summary>
        public static void ScorePopup(Vector2 worldPosition, int points)
        {
            Instance?.SpawnPopup(worldPosition + Vector2.up * 0.45f, "+" + points, ScorePopupColor, 11f);
        }

        /// <summary>"SCORE 001250": the score with six digits. Also used by the Defeat (and later Win) screen.</summary>
        public static string ScoreLabel(int score) => "SCORE " + Mathf.Clamp(score, 0, GameState.MaxScore).ToString("D6");

        static readonly Color ScorePopupColor = new Color(1f, 0.8f, 0.86f);

        /// <summary>The boss HP bar at the bottom of the screen (shown on the first call).</summary>
        public static void BossBar(string bossName, float fraction) => Instance?.ShowBossBar(bossName, fraction);

        public static void HideBossBar()
        {
            if (Instance != null && Instance.bossBarRoot != null) Instance.bossBarRoot.gameObject.SetActive(false);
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

            LoadIcons();

            // Top-left: hearts, sugar, medicine flasks.
            heartRow = UIFactory.CreateRect("Hearts", canvasRect);
            UIFactory.Anchor(heartRow, new Vector2(0f, 1f), new Vector2(8f, -6f), new Vector2(200f, IconSize));

            sugarRow = UIFactory.CreateRect("Sugar", canvasRect);
            UIFactory.Anchor(sugarRow, new Vector2(0f, 1f), new Vector2(10f, -32f), new Vector2(220f, SugarSize));

            flaskRow = UIFactory.CreateRect("Medicine", canvasRect);
            UIFactory.Anchor(flaskRow, new Vector2(0f, 1f), new Vector2(8f, -50f), new Vector2(200f, IconSize));

            // Top-right: the score, then the currency below it (number left of its icon).
            scoreText = UIFactory.CreateText(canvasRect, "Score", "", 15f, Cream, TMPro.TextAlignmentOptions.Right);
            UIFactory.Anchor(scoreText.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -6f), new Vector2(200f, 20f));
            scoreText.characterSpacing = 2f;

            AssetCatalog catalog = AssetCatalog.Load();
            Image crumbIcon = UIFactory.CreateImage(canvasRect, "CrumbIcon", Color.white, catalog != null ? catalog.FindSprite("icon_crumbs") : null);
            UIFactory.Anchor(crumbIcon.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -28f), new Vector2(IconSize, IconSize));
            crumbText = UIFactory.CreateText(canvasRect, "Crumbs", "", 14f, new Color(1f, 0.88f, 0.6f), TMPro.TextAlignmentOptions.Right);
            UIFactory.Anchor(crumbText.rectTransform, new Vector2(1f, 1f), new Vector2(-36f, -31f), new Vector2(160f, 18f));

            Image cherryIcon = UIFactory.CreateImage(canvasRect, "CherryIcon", Color.white, catalog != null ? catalog.FindSprite("item_golden_cherry") : null);
            UIFactory.Anchor(cherryIcon.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -54f), new Vector2(IconSize, IconSize));
            cherryText = UIFactory.CreateText(canvasRect, "Cherries", "", 14f, new Color(1f, 0.85f, 0.3f), TMPro.TextAlignmentOptions.Right);
            UIFactory.Anchor(cherryText.rectTransform, new Vector2(1f, 1f), new Vector2(-36f, -57f), new Vector2(160f, 18f));

            // Bottom: tutorial sign box.
            signPanel = UIFactory.CreateImage(canvasRect, "SignPanel", new Color(0.16f, 0.1f, 0.2f, 0.78f));
            UIFactory.Anchor(signPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(420f, 52f));
            signText = UIFactory.CreateText(signPanel.rectTransform, "SignText", "", 13f, Cream, TMPro.TextAlignmentOptions.Center);
            UIFactory.Stretch(signText.rectTransform);
            signText.textWrappingMode = TextWrappingModes.Normal;
            signText.margin = new Vector4(10f, 4f, 10f, 4f);
            signPanel.enabled = false;
            signText.enabled = false;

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

            titleText = UIFactory.CreateText(canvasRect, "ZoneTitle", "", 28f, Cream, TMPro.TextAlignmentOptions.Center);
            UIFactory.Anchor(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(600f, 40f));
            titleText.characterSpacing = 8f;
            titleText.enabled = false;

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

            if (builtMaxHearts != state.maxHearts) BuildRow(hearts, heartRow, "Heart", state.maxHearts, IconSize, IconStep, 0f, ref builtMaxHearts);
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].sprite = i < state.hearts ? heartFull : heartEmpty;

            // Sugar cubes are grouped in threes: one group is one bark.
            if (builtMaxSugar != state.maxSugar) BuildRow(sugarCells, sugarRow, "Sugar", state.maxSugar, SugarSize, SugarStep, SugarGroupGap, ref builtMaxSugar);
            UpdateSugarCells(state);

            if (builtFlasks != state.medicineCapacity) BuildRow(flasks, flaskRow, "Flask", state.medicineCapacity, IconSize, IconStep, 0f, ref builtFlasks);
            for (int i = 0; i < flasks.Count; i++)
            {
                flasks[i].sprite = flaskFull;
                flasks[i].color = i < state.medicine ? Color.white : FlaskEmptyTint;
            }

            scoreText.text = ScoreLabel(state.score);
            crumbText.text = state.crumbs.ToString();
            cherryText.text = state.goldenCherries.ToString();
        }

        void LoadIcons()
        {
            AssetCatalog catalog = AssetCatalog.Load();
            if (catalog == null) return;
            heartFull = catalog.FindSprite("hud_heart_full");
            heartEmpty = catalog.FindSprite("hud_heart_empty");
            flaskFull = catalog.FindSprite("medicine"); // the same bottle as the pickup (Art/Items/medicine.png)
            sugarFull = catalog.FindSprite("hud_sugar_full");
            sugarEmpty = catalog.FindSprite("hud_sugar_empty");
            if (heartFull == null || sugarFull == null || flaskFull == null)
                Debug.LogWarning("HUD: HUD icons are missing from the catalog. Run Tools > Cake Dog > Build All.");
        }

        /// <summary>(Re)builds a row of icons; <paramref name="groupGap"/> adds space after every third icon.</summary>
        void BuildRow(List<Image> images, RectTransform row, string name, int count, float size, float step, float groupGap, ref int built)
        {
            foreach (Image image in images) Destroy(image.gameObject);
            images.Clear();
            for (int i = 0; i < count; i++)
            {
                Image image = UIFactory.CreateImage(row, name + i, Color.white);
                image.preserveAspect = true;
                float x = i * step + (i / 3) * groupGap;
                UIFactory.Anchor(image.rectTransform, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(size, size));
                images.Add(image);
            }
            built = count;
        }

        void UpdateSugarCells(GameState state)
        {
            bool flashing = Time.unscaledTime < sugarFlashUntil && ((int)(Time.unscaledTime * 16f) % 2 == 0);
            for (int i = 0; i < sugarCells.Count; i++)
            {
                bool filled = i < state.sugar;
                sugarCells[i].sprite = filled ? sugarFull : sugarEmpty;
                sugarCells[i].color = flashing && !filled ? SugarWarning : Color.white;
            }
        }

        void Update()
        {
            GameState state = GameState.Instance;
            if (state != null && Time.unscaledTime < sugarFlashUntil + 0.05f) UpdateSugarCells(state);

            bool signVisible = Time.frameCount - signFrame <= 1;
            signPanel.enabled = signVisible;
            signText.enabled = signVisible;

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

        void ShowSign(string text)
        {
            signText.text = text;
            signFrame = Time.frameCount;
        }

        void ShowTitle(string text, float seconds)
        {
            if (titleRoutine != null) StopCoroutine(titleRoutine);
            titleRoutine = StartCoroutine(TitleCardRoutine(text, seconds));
        }

        IEnumerator TitleCardRoutine(string text, float seconds)
        {
            titleText.text = text;
            titleText.enabled = true;

            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Color c = titleText.color;
                c.a = Mathf.Min(Mathf.Clamp01(t / 0.5f), Mathf.Clamp01((seconds - t) / 0.6f));
                titleText.color = c;
                yield return null;
            }
            titleText.enabled = false;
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

        void SpawnPopup(Vector2 worldPosition, string text, Color color, float fontSize = 14f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screen = cam.WorldToScreenPoint(worldPosition);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local)) return;

            TextMeshProUGUI label = UIFactory.CreateText(canvasRect, "Popup", text, fontSize, color, TMPro.TextAlignmentOptions.Center);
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

        // --- Boss bar ---

        RectTransform bossBarRoot;
        RectTransform bossBarFill;
        TextMeshProUGUI bossBarName;

        void ShowBossBar(string bossName, float fraction)
        {
            if (bossBarRoot == null)
            {
                bossBarRoot = UIFactory.CreateRect("BossBar", canvasRect);
                UIFactory.Anchor(bossBarRoot, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(360f, 30f));

                bossBarName = UIFactory.CreateText(bossBarRoot, "Name", bossName, 12f, Cream, TMPro.TextAlignmentOptions.Center);
                UIFactory.Anchor(bossBarName.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(360f, 16f));
                bossBarName.characterSpacing = 4f;

                Image back = UIFactory.CreateImage(bossBarRoot, "Back", new Color(0.15f, 0.05f, 0.08f, 0.85f));
                UIFactory.Anchor(back.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(360f, 10f));

                Image fill = UIFactory.CreateImage(back.rectTransform, "Fill", MenuStyle.Selected);
                bossBarFill = fill.rectTransform;
                bossBarFill.anchorMin = Vector2.zero;
                bossBarFill.pivot = new Vector2(0f, 0.5f);
                bossBarFill.offsetMin = new Vector2(1f, 1f);
                bossBarFill.offsetMax = new Vector2(-1f, -1f);
            }
            bossBarRoot.gameObject.SetActive(true);
            bossBarName.text = bossName;
            bossBarFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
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
