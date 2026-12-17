using System;
using System.Collections.Generic;
using Naghsh.Content;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Naghsh.Presentation
{
    // Minimal, reusable front end: main menu, production level selection and settings. The layout is
    // portrait and safe-area aware, built in code from one theme so it can be replaced wholesale when
    // the final art direction arrives. It is a functional shell, not final artwork.
    public sealed class MenuController : MonoBehaviour
    {
        public const string MenuSceneName = "MainMenu";
        public const string GameplaySceneName = "Gameplay";

        [SerializeField] private ProductionCatalogAsset catalog;
        [SerializeField] private string gameplayScene = GameplaySceneName;

        private AppSettings settings;
        private ProductionProgress progress;
        private RectTransform canvasRoot, safeRoot, content;
        private Text versionLabel, statusLabel, titleLabel;
        private Button musicButton, soundButton, playButton, levelsButton, settingsButton, devButton;
        private Text musicLabel, soundLabel, quickMusic, quickSound;
        private RectTransform levelGrid;
        private readonly List<GameObject> screens = new List<GameObject>();
        private Screen current = Screen.Main;

        public enum Screen { Main, Levels, Settings }

        public ProductionCatalogAsset Catalog => catalog;
        public AppSettings Settings => settings;
        public Screen CurrentScreen => current;
        public int LevelButtonCount => levelGrid != null ? levelGrid.childCount : 0;
        public string StatusText => statusLabel != null ? statusLabel.text : string.Empty;
        public string VersionText => versionLabel != null ? versionLabel.text : string.Empty;
        public bool MusicEnabled => settings != null && settings.MusicEnabled;
        public bool SoundEnabled => settings != null && settings.SoundEnabled;

        public void Initialize(ProductionCatalogAsset productionCatalog, AppSettings appSettings, ProductionProgress productionProgress)
        {
            catalog = productionCatalog;
            settings = appSettings ?? new AppSettings();
            progress = productionProgress ?? new ProductionProgress();
            settings.Changed -= RefreshPreferences;
            settings.Changed += RefreshPreferences;
            Build();
            Show(Screen.Main);
        }

        private void Awake()
        {
            if (settings == null) settings = new AppSettings();
            if (progress == null) progress = new ProductionProgress();
            if (catalog == null) catalog = Resources.Load<ProductionCatalogAsset>("ProductionCatalog");
            if (Debug.isDebugBuild && catalog != null)
                Debug.Log($"NAGHSH catalog={catalog.Count} completed={progress.CompletedCount(catalog.Count)} nextIndex={progress.FirstUnfinished(catalog.Count)}");
            Build();
            Show(Screen.Main);
        }

        // ---- construction -------------------------------------------------------------------

        private void Build()
        {
            if (canvasRoot != null) return;
            var canvas = gameObject.GetComponent<Canvas>() ?? gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);
            scaler.matchWidthOrHeight = 0f;
            if (gameObject.GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Event System", typeof(EventSystem));
                events.transform.SetParent(transform.parent, false);
            }

            canvasRoot = (RectTransform)transform;
            canvasRoot.anchorMin = Vector2.zero; canvasRoot.anchorMax = Vector2.one;
            canvasRoot.offsetMin = canvasRoot.offsetMax = Vector2.zero;

            // Warm ivory page.
            var page = ProductionTheme.Plate(canvasRoot, "Page", ProductionTheme.Ivory, 2, true);
            var pageRect = (RectTransform)page.transform;
            pageRect.anchorMin = Vector2.zero; pageRect.anchorMax = Vector2.one;
            pageRect.offsetMin = pageRect.offsetMax = Vector2.zero;

            safeRoot = ProductionTheme.Anchor("Safe Area", canvasRoot, 0f, 0f, 1f, 1f);
            safeRoot.gameObject.AddComponent<SafeAreaRoot>();

            BuildOrnament(safeRoot);

            content = ProductionTheme.Anchor("Content", safeRoot, 0.08f, 0.06f, 0.92f, 0.94f);

            BuildMainScreen();
            BuildLevelsScreen();
            BuildSettingsScreen();

            versionLabel = ProductionTheme.Label(safeRoot, "Version", "v" + Application.version, 18,
                new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.55f), TextAnchor.LowerRight);
            var versionRect = (RectTransform)versionLabel.transform;
            versionRect.anchorMin = new Vector2(0.55f, 0.008f); versionRect.anchorMax = new Vector2(0.96f, 0.038f);
            versionRect.offsetMin = versionRect.offsetMax = Vector2.zero;

            statusLabel = ProductionTheme.Label(safeRoot, "Status", string.Empty, 19, ProductionTheme.Turquoise, TextAnchor.LowerLeft, true);
            var statusRect = (RectTransform)statusLabel.transform;
            statusRect.anchorMin = new Vector2(0.04f, 0.008f); statusRect.anchorMax = new Vector2(0.54f, 0.038f);
            statusRect.offsetMin = statusRect.offsetMax = Vector2.zero;
        }

        // Restrained Persian ornament: a thin double rule, two eight-point stars and a small arch.
        private void BuildOrnament(RectTransform parent)
        {
            var gold = new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.55f);
            var top = ProductionTheme.Plate(parent, "Top Rule", gold, 2, false);
            var topRect = (RectTransform)top.transform;
            topRect.anchorMin = new Vector2(0.06f, 0.955f); topRect.anchorMax = new Vector2(0.94f, 0.9585f);
            topRect.offsetMin = topRect.offsetMax = Vector2.zero;

            var bottom = ProductionTheme.Plate(parent, "Bottom Rule", gold, 2, false);
            var bottomRect = (RectTransform)bottom.transform;
            bottomRect.anchorMin = new Vector2(0.06f, 0.052f); bottomRect.anchorMax = new Vector2(0.94f, 0.0555f);
            bottomRect.offsetMin = bottomRect.offsetMax = Vector2.zero;

            foreach (var side in new[] { 0.06f, 0.94f })
            {
                var star = new GameObject("Ornament", typeof(RectTransform), typeof(CanvasRenderer), typeof(StarGraphic));
                var rect = (RectTransform)star.transform;
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(side, 0.9567f);
                rect.sizeDelta = new Vector2(26, 26);
                var graphic = star.GetComponent<StarGraphic>();
                graphic.color = gold; graphic.raycastTarget = false;
            }
        }

        private void BuildMainScreen()
        {
            var screen = ProductionTheme.Anchor("Main Screen", content, 0f, 0f, 1f, 1f);
            screens.Add(screen.gameObject);

            titleLabel = ProductionTheme.Label(screen, "Title", "NAGHSH", 92,
                new Color(ProductionTheme.Turquoise.r * 0.72f, ProductionTheme.Turquoise.g * 0.72f, ProductionTheme.Turquoise.b * 0.72f), TextAnchor.MiddleCenter);
            var titleRect = (RectTransform)titleLabel.transform;
            titleRect.anchorMin = new Vector2(0f, 0.74f); titleRect.anchorMax = new Vector2(1f, 0.86f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;

            var subtitle = ProductionTheme.Label(screen, "Subtitle", "ECHOES OF PERSIA", 20,
                new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.95f), TextAnchor.MiddleCenter);
            var subtitleRect = (RectTransform)subtitle.transform;
            subtitleRect.anchorMin = new Vector2(0f, 0.705f); subtitleRect.anchorMax = new Vector2(1f, 0.735f);
            subtitleRect.offsetMin = subtitleRect.offsetMax = Vector2.zero;

            var ornament = new GameObject("Title Ornament", typeof(RectTransform), typeof(CanvasRenderer), typeof(StarGraphic));
            var ornamentRect = (RectTransform)ornament.transform;
            ornamentRect.SetParent(screen, false);
            ornamentRect.anchorMin = ornamentRect.anchorMax = new Vector2(0.5f, 0.678f);
            ornamentRect.sizeDelta = new Vector2(40, 40);
            var star = ornament.GetComponent<StarGraphic>();
            star.color = new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.8f);
            star.raycastTarget = false;

            playButton = MenuButton(screen, "Play", "Play", 0.50f, 0.575f, 0.72f, 0.645f);
            levelsButton = MenuButton(screen, "Levels", "Levels", 0.50f, 0.49f, 0.72f, 0.56f);
            settingsButton = MenuButton(screen, "Settings", "Settings", 0.50f, 0.405f, 0.72f, 0.475f);
            playButton.onClick.AddListener(OnPlay);
            levelsButton.onClick.AddListener(OpenLevels);
            settingsButton.onClick.AddListener(OpenSettings);

            // Quick toggles keep the two preferences one tap away from the menu.
            var toggles = ProductionTheme.Anchor("Quick Toggles", screen, 0.14f, 0.325f, 0.86f, 0.385f);
            musicButton = ProductionTheme.Button(toggles, "Music Toggle", "Music", new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.10f), ProductionTheme.Charcoal, 22);
            var musicRect = (RectTransform)musicButton.transform;
            musicRect.anchorMin = new Vector2(0f, 0f); musicRect.anchorMax = new Vector2(0.47f, 1f);
            musicRect.offsetMin = musicRect.offsetMax = Vector2.zero;
            quickMusic = musicButton.GetComponentInChildren<Text>();
            musicButton.onClick.AddListener(OnToggleMusic);

            soundButton = ProductionTheme.Button(toggles, "Sound Toggle", "Sound", new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.10f), ProductionTheme.Charcoal, 22);
            var soundRect = (RectTransform)soundButton.transform;
            soundRect.anchorMin = new Vector2(0.53f, 0f); soundRect.anchorMax = new Vector2(1f, 1f);
            soundRect.offsetMin = soundRect.offsetMax = Vector2.zero;
            quickSound = soundButton.GetComponentInChildren<Text>();
            soundButton.onClick.AddListener(OnToggleSound);

            // Development entry point: only ever created in the editor or a development build.
            if (IsDevelopmentBuild())
            {
                devButton = ProductionTheme.Button(screen, "Development Entry", "Development Fixtures",
                    new Color(ProductionTheme.Terracotta.r, ProductionTheme.Terracotta.g, ProductionTheme.Terracotta.b, 0.16f), ProductionTheme.Terracotta, 18);
                var devRect = (RectTransform)devButton.transform;
                devRect.anchorMin = new Vector2(0.14f, 0.215f); devRect.anchorMax = new Vector2(0.86f, 0.275f);
                devRect.offsetMin = devRect.offsetMax = Vector2.zero;
                devButton.onClick.AddListener(OnDevelopment);
            }
        }

        private void BuildLevelsScreen()
        {
            var screen = ProductionTheme.Anchor("Levels Screen", content, 0f, 0f, 1f, 1f);
            screens.Add(screen.gameObject);

            var title = ProductionTheme.Label(screen, "Levels Title", "LEVELS", 34, ProductionTheme.Charcoal, TextAnchor.MiddleLeft);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 0.905f); titleRect.anchorMax = new Vector2(0.8f, 0.965f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;

            BackButton(screen, CloseToMain);

            levelGrid = ProductionTheme.Anchor("Level Grid", screen, 0f, 0.16f, 1f, 0.88f);
            var grid = levelGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(150, 150);
            grid.spacing = new Vector2(18, 18);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            var empty = ProductionTheme.Label(screen, "Levels Empty", "No levels yet", 24,
                new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.6f), TextAnchor.MiddleCenter, true);
            var emptyRect = (RectTransform)empty.transform;
            emptyRect.anchorMin = new Vector2(0.08f, 0.42f); emptyRect.anchorMax = new Vector2(0.92f, 0.60f);
            emptyRect.offsetMin = emptyRect.offsetMax = Vector2.zero;
            empty.name = "Levels Empty";
            levelGrid.gameObject.AddComponent<EmptyStateBinder>().Bind(empty.gameObject);
        }

        private void BuildSettingsScreen()
        {
            var screen = ProductionTheme.Anchor("Settings Screen", content, 0f, 0f, 1f, 1f);
            screens.Add(screen.gameObject);

            var title = ProductionTheme.Label(screen, "Settings Title", "SETTINGS", 34, ProductionTheme.Charcoal, TextAnchor.MiddleLeft);
            var titleRect = (RectTransform)title.transform;
            titleRect.anchorMin = new Vector2(0f, 0.905f); titleRect.anchorMax = new Vector2(0.8f, 0.965f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;

            BackButton(screen, CloseToMain);

            var rows = ProductionTheme.Anchor("Settings Rows", screen, 0f, 0.55f, 1f, 0.86f);
            var stack = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = 18; stack.childAlignment = TextAnchor.UpperCenter;
            stack.childControlHeight = false; stack.childControlWidth = true; stack.childForceExpandHeight = false;

            var music = ProductionTheme.Button(rows, "Music Row", "Music: on", new Color(ProductionTheme.Ivory.r, ProductionTheme.Ivory.g, ProductionTheme.Ivory.b, 0.95f), ProductionTheme.Charcoal, 24);
            var musicRow = (RectTransform)music.transform; musicRow.sizeDelta = new Vector2(0, 84);
            var musicOutline = music.gameObject.AddComponent<Outline>();
            musicOutline.effectColor = new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.5f);
            musicOutline.effectDistance = new Vector2(2, -2);
            musicLabel = music.GetComponentInChildren<Text>();
            musicButton = music;
            music.onClick.AddListener(OnToggleMusic);

            var sound = ProductionTheme.Button(rows, "Sound Row", "Sound effects: on", new Color(ProductionTheme.Ivory.r, ProductionTheme.Ivory.g, ProductionTheme.Ivory.b, 0.95f), ProductionTheme.Charcoal, 24);
            var soundRow = (RectTransform)sound.transform; soundRow.sizeDelta = new Vector2(0, 84);
            var soundOutline = sound.gameObject.AddComponent<Outline>();
            soundOutline.effectColor = new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.5f);
            soundOutline.effectDistance = new Vector2(2, -2);
            soundLabel = sound.GetComponentInChildren<Text>();
            soundButton = sound;
            sound.onClick.AddListener(OnToggleSound);
        }

        private Button MenuButton(Transform parent, string name, string caption, float centreX, float y0, float width, float y1)
        {
            var button = ProductionTheme.Button(parent, name, caption, ProductionTheme.Turquoise, ProductionTheme.Ivory, 30);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(centreX - width / 2f, y0);
            rect.anchorMax = new Vector2(centreX + width / 2f, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return button;
        }

        private void BackButton(Transform parent, UnityEngine.Events.UnityAction action)
        {
            var back = ProductionTheme.Button(parent, "Back", "\u2039", new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.12f), ProductionTheme.Charcoal, 38);
            var rect = (RectTransform)back.transform;
            rect.anchorMin = new Vector2(0.86f, 0.905f); rect.anchorMax = new Vector2(1f, 0.965f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            back.onClick.AddListener(action);
        }

        // ---- navigation ---------------------------------------------------------------------

        public void Show(Screen screen)
        {
            current = screen;
            for (var i = 0; i < screens.Count; i++) screens[i].SetActive(i == (int)screen);
            if (screen == Screen.Levels) RefreshLevels();
            if (screen == Screen.Main || screen == Screen.Settings) RefreshPreferences();
            SetStatus(string.Empty);
        }

        public void OpenLevels() => Show(Screen.Levels);
        public void OpenSettings() => Show(Screen.Settings);
        public void CloseToMain() => Show(Screen.Main);

        // Play continues from the first unfinished level, or explains that there is nothing to play.
        public void OnPlay()
        {
            var count = catalog != null ? catalog.Count : 0;
            if (count == 0) { SetStatus("No levels are available yet."); return; }
            var index = progress.FirstUnfinished(count);
            LaunchLevel(index);
        }

        public void LaunchLevel(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.Count) { SetStatus("No levels are available yet."); return; }
            if (!progress.IsUnlocked(index)) { SetStatus("Finish the previous level first."); return; }
            ProductionLaunch.RequestLevel(index);
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameplayScene);
        }

        // Editor-only and development-build-only. Compiled out of release players entirely.
        public void OnDevelopment()
        {
            if (!IsDevelopmentBuild()) return;
            ProductionLaunch.RequestDevelopment(0);
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameplayScene);
        }

        public static bool IsDevelopmentBuild()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return false;
#endif
        }

        public void OnToggleMusic()
        {
            settings.ToggleMusic();
            RefreshPreferences();
        }

        public void OnToggleSound()
        {
            settings.ToggleSound();
            RefreshPreferences();
        }

        public void SetStatus(string text) { if (statusLabel != null) statusLabel.text = text ?? string.Empty; }

        // ---- refresh ------------------------------------------------------------------------

        private void RefreshPreferences()
        {
            if (settings == null) return;
            if (quickMusic != null) quickMusic.text = settings.MusicEnabled ? "Music on" : "Music off";
            if (quickSound != null) quickSound.text = settings.SoundEnabled ? "Sound on" : "Sound off";
            if (musicLabel != null) musicLabel.text = current == Screen.Settings ? "Music: " + (settings.MusicEnabled ? "on" : "off") : "Music " + (settings.MusicEnabled ? "on" : "off");
            if (soundLabel != null) soundLabel.text = current == Screen.Settings ? "Sound effects: " + (settings.SoundEnabled ? "on" : "off") : "Sound " + (settings.SoundEnabled ? "on" : "off");
            if (musicButton != null) musicButton.GetComponent<Image>().color = settings.MusicEnabled
                ? new Color(ProductionTheme.Turquoise.r, ProductionTheme.Turquoise.g, ProductionTheme.Turquoise.b, 0.14f)
                : new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.10f);
            if (soundButton != null) soundButton.GetComponent<Image>().color = settings.SoundEnabled
                ? new Color(ProductionTheme.Turquoise.r, ProductionTheme.Turquoise.g, ProductionTheme.Turquoise.b, 0.14f)
                : new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.10f);
        }

        // The grid is populated from the real catalog; an empty catalog shows its empty state.
        public void RefreshLevels()
        {
            if (levelGrid == null) return;
            for (var i = levelGrid.childCount - 1; i >= 0; i--)
            {
                var child = levelGrid.GetChild(i).gameObject;
                if (child.GetComponent<Button>() == null) continue;
                child.SetActive(false); child.transform.SetParent(null); Destroy(child);
            }
            var count = catalog != null ? catalog.Count : 0;
            for (var i = 0; i < count; i++)
            {

                var done = progress.IsCompleted(i);
                var button = ProductionTheme.Button(levelGrid, "Level " + (i + 1), (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    done ? ProductionTheme.Turquoise : ProductionTheme.Parchment, done ? ProductionTheme.Ivory : ProductionTheme.Charcoal, 30);
                button.interactable = progress.IsUnlocked(i);
                var index = i;
                button.onClick.AddListener(() => LaunchLevel(index));
            }
            var empty = levelGrid.GetComponentInChildren<EmptyStateBinder>(true);
            if (empty != null) empty.SetEmpty(count == 0);
        }
    }

    // Keeps an empty-state label visible only while the grid holds no level cards.
    public sealed class EmptyStateBinder : MonoBehaviour
    {
        private GameObject label;
        public void Bind(GameObject emptyLabel) { label = emptyLabel; }
        public void SetEmpty(bool empty) { if (label != null) label.SetActive(empty); }
    }

    // Small eight-point Persian star drawn as a UI mesh, so the menu needs no imported ornament art.
    public sealed class StarGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var centre = rect.center;
            var outer = Mathf.Min(rect.width, rect.height) * 0.5f;
            var inner = outer * 0.42f;
            vh.AddVert(centre, color, Vector2.zero);
            const int points = 8;
            for (var i = 0; i < points * 2; i++)
            {
                var radius = i % 2 == 0 ? outer : inner;
                var angle = Mathf.PI / 2f + i * Mathf.PI / points;
                vh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
            }
            for (var i = 0; i < points * 2; i++)
                vh.AddTriangle(0, 1 + i, 1 + (i + 1) % (points * 2));
        }
    }
}
