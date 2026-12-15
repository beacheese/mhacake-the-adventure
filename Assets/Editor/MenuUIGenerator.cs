using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds the menu UI once as real, editable objects (spec §2 workflow rule 1, PLAN "Editable UI"):
    /// the prefabs <c>Prefabs/UI/ConfirmDialog</c>, <c>OptionsScreen</c> and <c>PauseMenu</c> (which holds
    /// the other two as nested prefabs), and the <c>MainMenu</c> scene (a Canvas with the title, Creampup on
    /// his plate, the buttons, and the two nested prefabs). Build All only creates what is missing and never
    /// overwrites them; <b>Tools > Cake Dog > Regenerate Menu UI...</b> rebuilds all four after asking.
    ///
    /// Layout follows the team's 1920x1080 wireframes (canvas reference 1920x1080); colours from
    /// <see cref="MenuStyle"/>. Rounded corners come from one generated 9-sliced sprite.
    /// </summary>
    public static class MenuUIGenerator
    {
        public const string Folder = "Assets/Prefabs/UI";
        public const string SpriteFolder = Folder + "/Sprites";
        public const string RoundSpritePath = SpriteFolder + "/ui_round.png";
        public const string ConfirmPath = Folder + "/ConfirmDialog.prefab";
        public const string OptionsPath = Folder + "/OptionsScreen.prefab";
        public const string PausePath = Folder + "/PauseMenu.prefab";
        public const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        const string CreampupController = "Assets/Art/Animations/Creampup/creampup.controller";
        const string CreampupIdleStrip = "Assets/Art/Sprites/Creampup/creampup_idle.png";

        static readonly Vector2 Reference = new Vector2(1920f, 1080f);

        // The rounded sprite: 128 px, corner radius 60, 9-slice border 62.
        const int RoundSize = 128;
        const float RoundRadius = 60f;
        const int RoundBorder = 62;

        static Sprite round;

        // --- Entry points ---

        /// <summary>Build All step "Menu UI": creates the sprite and any missing prefab. Never overwrites.</summary>
        public static void Run()
        {
            EditorUtil.EnsureFolder(SpriteFolder);
            round = EnsureRoundSprite();
            if (!File.Exists(EditorUtil.FullPath(ConfirmPath))) BuildConfirmPrefab();
            if (!File.Exists(EditorUtil.FullPath(OptionsPath))) BuildOptionsPrefab();
            if (!File.Exists(EditorUtil.FullPath(PausePath))) BuildPausePrefab();
        }

        [MenuItem("Tools/Cake Dog/Regenerate Menu UI...", false, 40)]
        static void Regenerate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("MenuUIGenerator: stop Play mode first.");
                return;
            }
            bool yes = EditorUtility.DisplayDialog("Regenerate Menu UI",
                "Rebuild the ConfirmDialog, OptionsScreen and PauseMenu prefabs and the MainMenu scene from the generator?\n\n" +
                "Every hand edit in them (layout, colours, fonts) is lost.", "Rebuild", "Cancel");
            if (!yes) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string previous = SceneManager.GetActiveScene().path;
            EditorUtil.EnsureFolder(SpriteFolder);
            round = EnsureRoundSprite();
            BuildConfirmPrefab();
            BuildOptionsPrefab();
            BuildPausePrefab();
            AssetDatabase.SaveAssets();
            CreateMainMenuScene();
            SceneGenerator.SyncBuildSettings();
            if (!string.IsNullOrEmpty(previous) && previous != MainMenuScenePath && File.Exists(EditorUtil.FullPath(previous)))
                EditorSceneManager.OpenScene(previous);
            Debug.Log("MenuUIGenerator: menu prefabs and the MainMenu scene rebuilt.");
        }

        /// <summary>Called by the scenes step when MainMenu.unity doesn't exist yet. Opens a new scene.</summary>
        public static void CreateMainMenuScene()
        {
            if (round == null) round = EnsureRoundSprite();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildMainMenu(scene);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // --- The rounded sprite ---

        static Sprite EnsureRoundSprite()
        {
            if (!File.Exists(EditorUtil.FullPath(RoundSpritePath)))
            {
                var texture = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false);
                var pixels = new Color32[RoundSize * RoundSize];
                float inner = RoundSize - 1 - RoundRadius;
                for (int y = 0; y < RoundSize; y++)
                {
                    for (int x = 0; x < RoundSize; x++)
                    {
                        // Distance outside the rounded square, measured from the nearest corner centre.
                        float cx = Mathf.Clamp(x, RoundRadius, inner);
                        float cy = Mathf.Clamp(y, RoundRadius, inner);
                        float distance = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        float alpha = Mathf.Clamp01(RoundRadius - distance + 0.5f);
                        pixels[y * RoundSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(EditorUtil.FullPath(RoundSpritePath), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(RoundSpritePath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(RoundSpritePath);
            if (importer != null)
            {
                bool changed = importer.textureType != TextureImporterType.Sprite
                               || importer.spriteBorder != new Vector4(RoundBorder, RoundBorder, RoundBorder, RoundBorder)
                               || importer.mipmapEnabled;
                if (changed)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    importer.spriteBorder = new Vector4(RoundBorder, RoundBorder, RoundBorder, RoundBorder);
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(RoundSpritePath);
        }

        // --- Small builders ---

        static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            if (parent != null) go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Centre-anchored at <paramref name="position"/> from the parent's centre.</summary>
        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>An Image; a radius above 0 makes it the rounded sprite with that corner radius.</summary>
        static Image Img(Transform parent, string name, Color color, float radius = 0f, bool raycast = false)
        {
            RectTransform rect = Rect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            if (radius > 0f && round != null)
            {
                image.sprite = round;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = RoundRadius / radius;
            }
            return image;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
                                    TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool bold = false)
        {
            RectTransform rect = Rect(parent, name);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (label.font == null) label.font = TMP_Settings.defaultFontAsset;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        static MenuButton Button(Transform parent, string name, string text, Vector2 position, Vector2 size, float fontSize,
                                 TextAlignmentOptions alignment = TextAlignmentOptions.Center, float textPadding = 0f)
        {
            Image background = Img(parent, name, MenuStyle.Clear, size.y * 0.5f, true);
            Place(background.rectTransform, position, size);
            TextMeshProUGUI label = Text(background.transform, "Label", text, fontSize, MenuStyle.Text, alignment);
            Stretch(label.rectTransform, textPadding, textPadding);

            var button = background.gameObject.AddComponent<MenuButton>();
            button.background = background;
            button.label = label;
            return button;
        }

        static Canvas MakeCanvas(Transform root, int sortingOrder)
        {
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Builds <paramref name="build"/>'s object in a preview scene and saves it as a prefab.</summary>
        static void SavePrefab(string path, System.Func<Scene, GameObject> build)
        {
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = build(preview);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
            AssetDatabase.ImportAsset(path);
        }

        static RectTransform RootIn(Scene scene, string name)
        {
            RectTransform root = Rect(null, name);
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            return root;
        }

        static T Nested<T>(string prefabPath, Transform parent, Scene scene) where T : Component
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            instance.transform.SetParent(parent, false);
            Stretch((RectTransform)instance.transform);
            instance.SetActive(false);
            return instance.GetComponent<T>();
        }

        // --- Confirm dialog ---

        static void BuildConfirmPrefab() => SavePrefab(ConfirmPath, scene =>
        {
            RectTransform root = RootIn(scene, "ConfirmDialog");
            Stretch(root);
            var dialog = root.gameObject.AddComponent<ConfirmDialog>();

            Image blocker = Img(root, "Blocker", MenuStyle.Dim, 0f, true);
            Stretch(blocker.rectTransform);

            Image panel = Img(root, "Panel", MenuStyle.Panel, 28f);
            Place(panel.rectTransform, Vector2.zero, new Vector2(820f, 340f));

            TextMeshProUGUI message = Text(panel.transform, "Message", "Overwrite your saved game?", 38f, MenuStyle.Text);
            message.textWrappingMode = TextWrappingModes.Normal;
            Place(message.rectTransform, new Vector2(0f, 55f), new Vector2(740f, 170f));

            RectTransform listRect = Rect(panel.transform, "Buttons");
            Place(listRect, new Vector2(0f, -95f), new Vector2(600f, 80f));
            var list = listRect.gameObject.AddComponent<MenuButtonList>();
            list.horizontal = true;
            list.buttons = new[]
            {
                Button(listRect, "Yes", "Yes", new Vector2(-140f, 0f), new Vector2(220f, 72f), 40f),
                Button(listRect, "No", "No", new Vector2(140f, 0f), new Vector2(220f, 72f), 40f),
            };

            dialog.message = message;
            dialog.buttons = list;
            return root.gameObject;
        });

        // --- Options screen ---

        static void BuildOptionsPrefab() => SavePrefab(OptionsPath, scene =>
        {
            RectTransform root = RootIn(scene, "OptionsScreen");
            Stretch(root);
            var options = root.gameObject.AddComponent<OptionsScreen>();

            Image background = Img(root, "Background", MenuStyle.Background, 0f, true);
            Stretch(background.rectTransform);

            TextMeshProUGUI title = Text(root, "Title", "Options", 110f, MenuStyle.Text);
            Place(title.rectTransform, new Vector2(0f, 300f), new Vector2(900f, 140f));

            // Tab column (wireframe x 212-537, y 314-765).
            Image column = Img(root, "TabColumn", MenuStyle.TabColumn, 24f);
            Place(column.rectTransform, new Vector2(-585f, 0f), new Vector2(325f, 451f));
            string[] tabNames = { "Control", "Audio", "Video" };
            var tabs = new MenuButton[tabNames.Length];
            for (int i = 0; i < tabNames.Length; i++)
            {
                MenuButton tab = Button(column.transform, "Tab_" + tabNames[i], tabNames[i], Vector2.zero, new Vector2(305f, 75f), 44f,
                                        TextAlignmentOptions.MidlineLeft, 60f);
                Place((RectTransform)tab.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f - i * 78f), new Vector2(305f, 75f));
                tab.background.pixelsPerUnitMultiplier = RoundRadius / 18f;
                tabs[i] = tab;
            }

            // Content panel (wireframe x 557-1708, y 314-765).
            Image content = Img(root, "ContentPanel", MenuStyle.Panel, 24f);
            Place(content.rectTransform, new Vector2(172f, 0f), new Vector2(1151f, 451f));

            RectTransform controlPanel = Rect(content.transform, "ControlPanel");
            Stretch(controlPanel);
            ControlsList controls = BuildControls(controlPanel);

            RectTransform audioPanel = Rect(content.transform, "AudioPanel");
            Stretch(audioPanel);
            SliderRow master = SliderRowAt(audioPanel, 0, "Master Volume");
            SliderRow music = SliderRowAt(audioPanel, 1, "Music Volume");
            SliderRow sfx = SliderRowAt(audioPanel, 2, "SFX Volume");
            SliderRow ambient = SliderRowAt(audioPanel, 3, "Background Volume");
            audioPanel.gameObject.SetActive(false);

            RectTransform videoPanel = Rect(content.transform, "VideoPanel");
            Stretch(videoPanel);
            ChoiceRow display = ChoiceRowAt(videoPanel, 0, "Display Mode", "Full Screen");
            ChoiceRow resolution = ChoiceRowAt(videoPanel, 1, "Resolution", "1920 × 1080");
            videoPanel.gameObject.SetActive(false);

            MenuButton back = Button(root, "Back", "Back", new Vector2(0f, -325f), new Vector2(240f, 80f), 44f);

            options.title = title;
            options.tabs = tabs;
            options.panels = new[] { controlPanel.gameObject, audioPanel.gameObject, videoPanel.gameObject };
            options.back = back;
            options.controls = controls;
            options.masterRow = master;
            options.musicRow = music;
            options.sfxRow = sfx;
            options.backgroundRow = ambient;
            options.displayModeRow = display;
            options.resolutionRow = resolution;

            // Shown as on the Control tab, so the prefab reads like the wireframe in the editor.
            tabs[0].SetLook(MenuButton.Look.Highlighted);
            tabs[1].SetLook(MenuButton.Look.Normal);
            tabs[2].SetLook(MenuButton.Look.Normal);
            back.SetLook(MenuButton.Look.Normal);
            return root.gameObject;
        });

        /// <summary>A row of the content panel: highlight pill and label on the left.</summary>
        static RectTransform RowBase(RectTransform panel, int index, string labelText, out Image highlight, out TextMeshProUGUI label)
        {
            RectTransform row = Rect(panel, "Row_" + labelText.Replace(" ", ""));
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -20f - index * 80f);
            row.sizeDelta = new Vector2(-40f, 72f);

            // Clear raycast area so hovering anywhere on the row selects it.
            var hover = row.gameObject.AddComponent<Image>();
            hover.color = MenuStyle.Clear;
            hover.raycastTarget = true;

            highlight = Img(row, "Highlight", MenuStyle.Clear, 30f);
            Place(highlight.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(480f, 60f));

            label = Text(row, "Label", labelText, 34f, MenuStyle.Text, TextAlignmentOptions.MidlineLeft);
            Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(440f, 60f));
            return row;
        }

        static SliderRow SliderRowAt(RectTransform panel, int index, string labelText)
        {
            RectTransform row = RowBase(panel, index, labelText, out Image highlight, out TextMeshProUGUI label);

            Image area = Img(row, "TrackArea", MenuStyle.Clear, 0f, true);
            Place(area.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(330f, 48f));

            Image line = Img(area.transform, "Line", MenuStyle.Track, 4f);
            RectTransform lineRect = line.rectTransform;
            lineRect.anchorMin = new Vector2(0f, 0.5f);
            lineRect.anchorMax = new Vector2(1f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.offsetMin = new Vector2(18f, -4f);
            lineRect.offsetMax = new Vector2(-18f, 4f);

            Image knob = Img(lineRect, "Knob", MenuStyle.Knob, 18f);
            Place(knob.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            var slider = row.gameObject.AddComponent<SliderRow>();
            slider.highlight = highlight;
            slider.label = label;
            slider.trackArea = lineRect;
            slider.knob = knob.rectTransform;

            var track = area.gameObject.AddComponent<SliderTrack>();
            track.row = slider;
            return slider;
        }

        static ChoiceRow ChoiceRowAt(RectTransform panel, int index, string labelText, string valueText)
        {
            RectTransform row = RowBase(panel, index, labelText, out Image highlight, out TextMeshProUGUI label);

            Image box = Img(row, "Box", MenuStyle.TabColumn, 14f);
            Place(box.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(330f, 56f));

            TextMeshProUGUI left = Text(box.transform, "Left", "←", 36f, MenuStyle.Text);
            left.raycastTarget = true;
            Place(left.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(58f, 56f));

            TextMeshProUGUI right = Text(box.transform, "Right", "→", 36f, MenuStyle.Text);
            right.raycastTarget = true;
            Place(right.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(58f, 56f));

            Image valueBox = Img(box.transform, "ValueBox", MenuStyle.Background, 10f);
            Place(valueBox.rectTransform, Vector2.zero, new Vector2(200f, 42f));
            TextMeshProUGUI value = Text(valueBox.transform, "Value", valueText, 28f, MenuStyle.Text);
            Stretch(value.rectTransform);

            var choice = row.gameObject.AddComponent<ChoiceRow>();
            choice.highlight = highlight;
            choice.label = label;
            choice.valueText = value;
            choice.leftArrow = left.gameObject.AddComponent<ClickRelay>();
            choice.rightArrow = right.gameObject.AddComponent<ClickRelay>();
            return choice;
        }

        static ControlsList BuildControls(RectTransform panel)
        {
            RectTransform scrollRect = Rect(panel, "Scroll");
            Stretch(scrollRect, 20f, 56f, 14f, 14f);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 40f;

            Image viewport = Img(scrollRect, "Viewport", MenuStyle.Clear, 0f, true);
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = Rect(viewport.transform, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform template = Rect(content, "RowTemplate");
            var element = template.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 70f;
            element.minHeight = 70f;
            TextMeshProUGUI label = Text(template, "Label", "Action", 34f, MenuStyle.Text, TextAlignmentOptions.MidlineLeft);
            Stretch(label.rectTransform, 20f, 440f);
            TextMeshProUGUI keys = Text(template, "Keys", "Key", 34f, MenuStyle.Text, TextAlignmentOptions.MidlineRight);
            keys.rectTransform.anchorMin = new Vector2(1f, 0f);
            keys.rectTransform.anchorMax = new Vector2(1f, 1f);
            keys.rectTransform.pivot = new Vector2(1f, 0.5f);
            keys.rectTransform.anchoredPosition = new Vector2(-16f, 0f);
            keys.rectTransform.sizeDelta = new Vector2(420f, 0f);
            template.gameObject.SetActive(false);

            scroll.viewport = viewport.rectTransform;
            scroll.content = content;

            // Scrollbar along the panel's right edge (wireframe x 1676-1684).
            Image track = Img(panel, "ScrollTrack", new Color(MenuStyle.Track.r, MenuStyle.Track.g, MenuStyle.Track.b, 0.45f), 5f, true);
            RectTransform trackRect = track.rectTransform;
            trackRect.anchorMin = new Vector2(1f, 0f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(1f, 0.5f);
            trackRect.anchoredPosition = new Vector2(-24f, 0f);
            trackRect.sizeDelta = new Vector2(10f, -60f);
            Image thumb = Img(trackRect, "Thumb", MenuStyle.Text, 5f);
            Stretch(thumb.rectTransform);
            var scrollThumb = track.gameObject.AddComponent<ScrollThumb>();
            scrollThumb.scroll = scroll;
            scrollThumb.track = trackRect;
            scrollThumb.thumb = thumb.rectTransform;

            var controls = panel.gameObject.AddComponent<ControlsList>();
            controls.scroll = scroll;
            controls.content = content;
            controls.rowTemplate = template.gameObject;
            controls.Rebuild(); // rows from controls.json, so the prefab shows them in the editor
            return controls;
        }

        // --- Pause menu ---

        static void BuildPausePrefab() => SavePrefab(PausePath, scene =>
        {
            RectTransform root = RootIn(scene, "PauseMenu");
            MakeCanvas(root, 200);
            var pause = root.gameObject.AddComponent<PauseMenu>();

            RectTransform visible = Rect(root, "Root");
            Stretch(visible);
            Image dim = Img(visible, "Dim", MenuStyle.Dim, 0f, true);
            Stretch(dim.rectTransform);

            // Wireframe panel 807 x 560.
            Image panel = Img(visible, "Panel", MenuStyle.Panel, 28f);
            Place(panel.rectTransform, Vector2.zero, new Vector2(807f, 560f));
            TextMeshProUGUI title = Text(panel.transform, "Title", "Game Paused!", 56f, MenuStyle.Text, TextAlignmentOptions.Center, true);
            Place(title.rectTransform, new Vector2(0f, 150f), new Vector2(760f, 90f));

            RectTransform listRect = Rect(panel.transform, "Buttons");
            Place(listRect, new Vector2(0f, -40f), new Vector2(420f, 260f));
            var list = listRect.gameObject.AddComponent<MenuButtonList>();
            list.buttons = new[]
            {
                Button(listRect, "Resume", "Resume", new Vector2(0f, 80f), new Vector2(380f, 70f), 42f),
                Button(listRect, "Options", "Options", new Vector2(0f, 0f), new Vector2(380f, 70f), 42f),
                Button(listRect, "QuitToMenu", "Quit To Menu", new Vector2(0f, -80f), new Vector2(380f, 70f), 42f),
            };
            list.Refresh();

            OptionsScreen options = Nested<OptionsScreen>(OptionsPath, root, scene);
            ConfirmDialog confirm = Nested<ConfirmDialog>(ConfirmPath, root, scene);

            pause.root = visible.gameObject;
            pause.title = title;
            pause.buttons = list;
            pause.options = options;
            pause.confirm = confirm;
            return root.gameObject;
        });

        // --- Main menu scene ---

        static void BuildMainMenu(Scene scene)
        {
            // Camera: the menu colour behind everything, and the audio listener for menu music.
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = MenuStyle.Background;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.AddComponent<AudioListener>();

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            RectTransform canvasRoot = Rect(null, "MainMenuCanvas");
            SceneManager.MoveGameObjectToScene(canvasRoot.gameObject, scene);
            MakeCanvas(canvasRoot, 0);

            Image background = Img(canvasRoot, "Background", MenuStyle.Background);
            Stretch(background.rectTransform);

            TextMeshProUGUI title = Text(canvasRoot, "Title", "MhaCake The Adventure", 120f, MenuStyle.Text, TextAlignmentOptions.Center, true);
            Place(title.rectTransform, new Vector2(0f, 330f), new Vector2(1700f, 170f));

            // Creampup idling on a plate (plain shapes until a plate is drawn).
            RectTransform hero = Rect(canvasRoot, "CreampupOnPlate");
            Place(hero, new Vector2(0f, 120f), new Vector2(420f, 280f));
            Image rim = Img(hero, "PlateRim", MenuStyle.Hex("E8D0B0"), 30f);
            Place(rim.rectTransform, new Vector2(0f, -80f), new Vector2(380f, 60f));
            Image plate = Img(hero, "Plate", MenuStyle.Hex("FFFDF8"), 22f);
            Place(plate.rectTransform, new Vector2(0f, -70f), new Vector2(346f, 44f));
            Image creampup = Img(hero, "Creampup", Color.white);
            Place(creampup.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, -66f), new Vector2(230f, 230f));
            creampup.preserveAspect = true;
            Sprite firstIdle = AssetDatabase.LoadAllAssetsAtPath(CreampupIdleStrip).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
            if (firstIdle != null) creampup.sprite = firstIdle;
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CreampupController);
            if (controller != null)
            {
                var hiddenRenderer = creampup.gameObject.AddComponent<SpriteRenderer>();
                hiddenRenderer.enabled = false;
                var animator = creampup.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                creampup.gameObject.AddComponent<UIAnimatorImage>();
            }
            else
            {
                Debug.LogWarning("MenuUIGenerator: " + CreampupController + " not found; Creampup on the main menu won't animate. Run Build All.");
            }

            RectTransform listRect = Rect(canvasRoot, "Buttons");
            Place(listRect, new Vector2(0f, -200f), new Vector2(460f, 330f));
            var list = listRect.gameObject.AddComponent<MenuButtonList>();
            list.buttons = new[]
            {
                Button(listRect, "NewGame", "New Game", new Vector2(0f, 120f), new Vector2(420f, 72f), 44f),
                Button(listRect, "Continue", "Continue", new Vector2(0f, 40f), new Vector2(420f, 72f), 44f),
                Button(listRect, "Options", "Options", new Vector2(0f, -40f), new Vector2(420f, 72f), 44f),
                Button(listRect, "QuitGame", "Quit Game", new Vector2(0f, -120f), new Vector2(420f, 72f), 44f),
            };
            list.Refresh();

            OptionsScreen options = Nested<OptionsScreen>(OptionsPath, canvasRoot, scene);
            ConfirmDialog confirm = Nested<ConfirmDialog>(ConfirmPath, canvasRoot, scene);

            var menuObject = new GameObject("MainMenu");
            var menu = menuObject.AddComponent<MainMenu>();
            menu.title = title;
            menu.buttons = list;
            menu.options = options;
            menu.confirm = confirm;
        }
    }
}
