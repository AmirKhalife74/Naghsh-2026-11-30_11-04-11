using System;
using System.Collections.Generic;
using System.Linq;
using Naghsh.Content;
using Naghsh.Engine;
using UnityEngine;
using UnityEngine.UI;

namespace Naghsh.Presentation
{
    // Shared production chrome for the whole chapter: chapter marker, level number, answer entry,
    // symbol bank, hints and local progression. Puzzle outcomes always come from the level's rules
    // and answer definition; nothing here inspects authored positions or animates a solution.
    public sealed class ProductionHud : MonoBehaviour
    {
        private const string ChapterTitle = "ECHOES OF PERSIA";
        private GameplayController controller;
        private ProductionProgress progress;
        private AnswerSession answer;
        private HintSequence hints;
        private RectTransform root, answerRow, bankRow;
        private Text levelNumber, chapterLabel, hintText, message, banner;
        private Image hintPanel, bannerPlate;
        private readonly List<Image> slotPlates = new List<Image>();
        private readonly List<Image> slotArts = new List<Image>();
        private readonly List<Text> slotTexts = new List<Text>();
        private readonly List<Image> bankPlates = new List<Image>();
        private readonly List<Image> bankArts = new List<Image>();
        private readonly List<Text> bankTexts = new List<Text>();
        private readonly List<string> bankSymbols = new List<string>();
        private readonly List<Button> levelButtons = new List<Button>();
        private readonly List<Text> levelLabels = new List<Text>();
        private readonly List<Image> levelPlates = new List<Image>();
        private RectTransform overlay, overlayCard, overlayRow;
        private bool attached;
        private Text overlayTitle;
        private Button backButton, clearButton, resetButton, hintButton, submitButton, closeButton;
        private float messageUntil, shakeUntil, flashUntil, advanceAt;
        private Color flashColor = ProductionTheme.Gold;
        private bool completing, requireAnswerReveal;
        public ProductionProgress Progress => progress;
        public AnswerSession Answer => answer;
        public HintSequence Hints => hints;
        public bool ChapterOpen => overlay != null && overlay.gameObject.activeSelf;
        public bool IsCompleting => completing;
        public string Message => message != null ? message.text : string.Empty;
        public int SlotViewCount => slotPlates.Count;
        public int BankViewCount => bankPlates.Count;

        public void Initialize(GameplayController owner, ProductionProgress store = null)
        {
            controller = owner;
            progress = store ?? new ProductionProgress();
            Build();
            SetVisible(false);
        }

        private void Build()
        {
            var rect = (RectTransform)transform;
            root = rect; ProductionTheme.SetRaycast(gameObject.GetComponent<Image>(), false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;

            // Top bar ------------------------------------------------------------------------
            var top = ProductionTheme.Anchor("Top Bar", root, 0.03f, 0.912f, 0.97f, 0.988f);
            backButton = ProductionTheme.Button(top, "Production Back", "\u2039", new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.16f), ProductionTheme.Charcoal, 40);
            var backRect = (RectTransform)backButton.transform;
            backRect.anchorMin = new Vector2(0f, 0.5f); backRect.anchorMax = new Vector2(0f, 0.5f);
            backRect.pivot = new Vector2(0f, 0.5f); backRect.sizeDelta = new Vector2(76, 76); backRect.anchoredPosition = Vector2.zero;
            backButton.onClick.AddListener(OpenChapter);

            levelNumber = ProductionTheme.Label(top, "Level Number", "I", 40, ProductionTheme.Charcoal, TextAnchor.MiddleCenter);
            var levelRect = (RectTransform)levelNumber.transform;
            levelRect.anchorMin = new Vector2(0.5f, 0f); levelRect.anchorMax = new Vector2(0.5f, 1f);
            levelRect.sizeDelta = new Vector2(140, 0); levelRect.anchoredPosition = Vector2.zero;

            chapterLabel = ProductionTheme.Label(top, "Chapter Marker", ChapterTitle, 19, new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.95f), TextAnchor.MiddleRight);
            var chapterRect = (RectTransform)chapterLabel.transform;
            chapterRect.anchorMin = new Vector2(1f, 0f); chapterRect.anchorMax = new Vector2(1f, 1f);
            chapterRect.pivot = new Vector2(1f, 0.5f); chapterRect.sizeDelta = new Vector2(260, 0); chapterRect.anchoredPosition = Vector2.zero;

            var rule = ProductionTheme.Plate(root, "Top Rule", new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.55f), 2, false);
            var ruleRect = (RectTransform)rule.transform; ruleRect.anchorMin = new Vector2(0.05f, 0.902f); ruleRect.anchorMax = new Vector2(0.95f, 0.906f); ruleRect.offsetMin = ruleRect.offsetMax = Vector2.zero;

            // Hint strip ---------------------------------------------------------------------
            hintPanel = ProductionTheme.Plate(root, "Hint Panel", new Color(ProductionTheme.Ivory.r, ProductionTheme.Ivory.g, ProductionTheme.Ivory.b, 0.72f), 14, false);
            var hintRect = (RectTransform)hintPanel.transform;
            hintRect.anchorMin = new Vector2(0.04f, 0.262f); hintRect.anchorMax = new Vector2(0.96f, 0.308f); hintRect.offsetMin = hintRect.offsetMax = Vector2.zero;
            hintText = ProductionTheme.Label(hintRect, "Hint Text", "Tap the lamp and watch the wall.", 21, new Color(ProductionTheme.Charcoal.r, ProductionTheme.Charcoal.g, ProductionTheme.Charcoal.b, 0.86f), TextAnchor.MiddleCenter, true);
            var hintTextRect = (RectTransform)hintText.transform;
            hintTextRect.offsetMin = new Vector2(14, 2); hintTextRect.offsetMax = new Vector2(-14, -2);

            // Answer row ---------------------------------------------------------------------
            answerRow = ProductionTheme.Anchor("Answer Row", root, 0.04f, 0.196f, 0.96f, 0.256f);

            // Symbol bank --------------------------------------------------------------------
            bankRow = ProductionTheme.Anchor("Symbol Bank Row", root, 0.03f, 0.108f, 0.97f, 0.188f);

            // Action row ---------------------------------------------------------------------
            var actions = ProductionTheme.Anchor("Action Row", root, 0.03f, 0.026f, 0.97f, 0.098f);
            clearButton = ActionButton(actions, "Production Clear", "Clear", 0f);
            resetButton = ActionButton(actions, "Production Reset", "Reset", 1f);
            hintButton = ActionButton(actions, "Production Hint", "Hint", 2f);
            submitButton = ActionButton(actions, "Production Submit", "Submit", 3f);
            clearButton.onClick.AddListener(ClearAnswer);
            resetButton.onClick.AddListener(ResetPuzzle);
            hintButton.onClick.AddListener(NextHint);
            submitButton.GetComponent<Image>().color = ProductionTheme.Turquoise;
            submitButton.onClick.AddListener(Submit);

            message = ProductionTheme.Label(root, "Production Message", string.Empty, 21, ProductionTheme.Terracotta, TextAnchor.MiddleCenter);
            var messageRect = (RectTransform)message.transform;
            messageRect.anchorMin = new Vector2(0.04f, 0.262f); messageRect.anchorMax = new Vector2(0.96f, 0.308f); messageRect.offsetMin = messageRect.offsetMax = Vector2.zero;

            // Completion banner --------------------------------------------------------------
            bannerPlate = ProductionTheme.Plate(root, "Completion Banner", new Color(ProductionTheme.Turquoise.r, ProductionTheme.Turquoise.g, ProductionTheme.Turquoise.b, 0.92f), 18, false);
            var bannerRect = (RectTransform)bannerPlate.transform;
            bannerRect.anchorMin = new Vector2(0.04f, 0.262f); bannerRect.anchorMax = new Vector2(0.96f, 0.308f); bannerRect.offsetMin = bannerRect.offsetMax = Vector2.zero;
            banner = ProductionTheme.Label(bannerRect, "Completion Text", string.Empty, 24, ProductionTheme.Ivory, TextAnchor.MiddleCenter, true);
            bannerPlate.gameObject.SetActive(false);

            BuildChapterOverlay();
        }

        private Button ActionButton(RectTransform row, string name, string caption, float column)
        {
            var button = ProductionTheme.Button(row, name, caption, ProductionTheme.Charcoal, ProductionTheme.Ivory, 25);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(column / 4f + 0.012f, 0f); rect.anchorMax = new Vector2((column + 1f) / 4f - 0.012f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return button;
        }

        private void BuildChapterOverlay()
        {
            overlay = ProductionTheme.Anchor("Chapter Overlay", root, 0f, 0f, 1f, 1f);
            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color(ProductionTheme.Charcoal.r * 0.6f, ProductionTheme.Charcoal.g * 0.6f, ProductionTheme.Charcoal.b * 0.6f, 0.86f);
            dim.raycastTarget = true;
            var card = ProductionTheme.Plate(overlay, "Chapter Card", ProductionTheme.Ivory, 22);
            overlayCard = (RectTransform)card.transform;
            overlayCard.anchorMin = new Vector2(0.07f, 0.30f); overlayCard.anchorMax = new Vector2(0.93f, 0.70f);
            overlayCard.offsetMin = overlayCard.offsetMax = Vector2.zero;
            overlayTitle = ProductionTheme.Label(overlayCard, "Chapter Title", ChapterTitle, 27, ProductionTheme.Charcoal, TextAnchor.MiddleCenter, true);
            var titleRect = (RectTransform)overlayTitle.transform;
            titleRect.anchorMin = new Vector2(0f, 0.78f); titleRect.anchorMax = new Vector2(1f, 0.96f); titleRect.offsetMin = new Vector2(16, 0); titleRect.offsetMax = new Vector2(-16, 0);
            overlayRow = ProductionTheme.Anchor("Level Row", overlayCard, 0.06f, 0.34f, 0.94f, 0.68f);
            var count = controller != null ? controller.ProductionLevelCount : 0;
            var step = count > 0 ? Mathf.Min(108f, 620f / count) : 108f;
            for (var i = 0; i < count; i++)
            {
                var button = ProductionTheme.Button(overlayRow, "Chapter Level " + (i + 1), ProductionTheme.Numeral(i), ProductionTheme.Ivory, ProductionTheme.Charcoal, 30);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(step - 14f, step - 14f);
                rect.anchoredPosition = new Vector2((i - (count - 1) / 2f) * step, 0f);
                var index = i; button.onClick.AddListener(() => { CloseChapter(); controller.LoadProductionLevel(index); });
                levelButtons.Add(button); levelLabels.Add(button.GetComponentInChildren<Text>()); levelPlates.Add(button.GetComponent<Image>());
            }
            closeButton = ProductionTheme.Button(overlayCard, "Chapter Close", "Resume", ProductionTheme.Turquoise, ProductionTheme.Ivory, 24);
            var closeRect = (RectTransform)closeButton.transform;
            closeRect.anchorMin = new Vector2(0.5f, 0.08f); closeRect.anchorMax = new Vector2(0.5f, 0.26f);
            closeRect.pivot = new Vector2(0.5f, 0.5f); closeRect.sizeDelta = new Vector2(220, 0); closeRect.anchoredPosition = Vector2.zero;
            closeButton.onClick.AddListener(CloseChapter);
            overlay.gameObject.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible && overlay != null) overlay.gameObject.SetActive(false);
        }

        // Called by the controller whenever a production level is loaded or reset.
        public void LoadLevel(LevelDefinition definition, bool requireReveal = false)
        {
            requireAnswerReveal = requireReveal;
            if (definition == null) { answer = null; hints = null; return; }
            answer = new AnswerSession(definition);
            hints = new HintSequence(definition);
            completing = false; advanceAt = 0f; shakeUntil = 0f; flashUntil = 0f;
            BuildSlots(definition);
            BuildBank(definition);
            levelNumber.text = definition.DisplayName;
            levelNumber.fontSize = 30;
            levelNumber.resizeTextForBestFit = true;
            levelNumber.resizeTextMaxSize = 30;
            levelNumber.resizeTextMinSize = 16;
            levelNumber.horizontalOverflow = HorizontalWrapMode.Wrap;
            levelNumber.rectTransform.sizeDelta = new Vector2(450, 0);
            chapterLabel.text = ProductionTheme.Numeral(controller != null ? controller.ProductionIndex : 0);
            hintText.text = "Find the marks and enter them below.";
            Announce(string.Empty);
            bannerPlate.gameObject.SetActive(false);
            Refresh();
        }

        private void BuildSlots(LevelDefinition definition)
        {
            foreach (var image in slotPlates) if (image != null) Destroy(image.gameObject);
            slotPlates.Clear(); slotArts.Clear(); slotTexts.Clear();
            var count = Mathf.Max(1, definition.Answer.SymbolIds.Count);
            var step = Mathf.Min(82f, 640f / count);
            for (var i = 0; i < count; i++)
            {
                var plate = ProductionTheme.Plate(answerRow, "Answer Slot " + i, new Color(ProductionTheme.Ivory.r, ProductionTheme.Ivory.g, ProductionTheme.Ivory.b, 0.9f), 16, true);
                var rect = (RectTransform)plate.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(step - 10f, step - 10f);
                rect.anchoredPosition = new Vector2((i - (count - 1) / 2f) * step, 0f);
                var art = ProductionTheme.Art(rect, "Glyph", null, ProductionTheme.Charcoal);
                var artRect = (RectTransform)art.transform;
                artRect.anchorMin = new Vector2(0.16f, 0.16f); artRect.anchorMax = new Vector2(0.84f, 0.84f); artRect.offsetMin = artRect.offsetMax = Vector2.zero;
                var text = ProductionTheme.Label(rect, "Glyph Text", string.Empty, Mathf.RoundToInt(step * 0.46f), ProductionTheme.Charcoal);
                var index = i; plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (answer.RemoveAt(index)) Refresh(); });
                slotPlates.Add(plate); slotArts.Add(art); slotTexts.Add(text);
                art.gameObject.SetActive(false);
            }
        }

        private void BuildBank(LevelDefinition definition)
        {
            foreach (var image in bankPlates) if (image != null) Destroy(image.gameObject);
            bankPlates.Clear(); bankArts.Clear(); bankTexts.Clear(); bankSymbols.Clear();
            var count = Mathf.Max(1, definition.Symbols.Count);
            var step = Mathf.Min(100f, 640f / count);
            for (var i = 0; i < definition.Symbols.Count; i++)
            {
                var symbol = definition.Symbols[i];
                var plate = ProductionTheme.Plate(bankRow, "Bank " + (symbol.Id ?? i.ToString()), new Color(ProductionTheme.Parchment.r, ProductionTheme.Parchment.g, ProductionTheme.Parchment.b, 0.96f), 14, true);
                var rect = (RectTransform)plate.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(step - 10f, step - 10f);
                rect.anchoredPosition = new Vector2((i - (definition.Symbols.Count - 1) / 2f) * step, 0f);
                var art = ProductionTheme.Art(rect, "Glyph", null, ProductionTheme.Charcoal);
                var artRect = (RectTransform)art.transform;
                artRect.anchorMin = new Vector2(0.18f, 0.18f); artRect.anchorMax = new Vector2(0.82f, 0.82f); artRect.offsetMin = artRect.offsetMax = Vector2.zero;
                var text = ProductionTheme.Label(rect, "Glyph Text", symbol.DisplayText, Mathf.RoundToInt(step * 0.46f), ProductionTheme.Charcoal);
                var id = symbol.Id; plate.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (answer.Place(id)) Refresh(); });
                bankPlates.Add(plate); bankArts.Add(art); bankTexts.Add(text); bankSymbols.Add(id);
                art.gameObject.SetActive(false);
            }
        }

        public void Refresh()
        {
            if (answer == null) return;
            var library = controller?.Symbols;
            for (var i = 0; i < slotPlates.Count; i++)
            {
                var filled = i < answer.Selected.Count;
                var symbolId = filled ? answer.Selected[i] : null;
                var sprite = filled ? library?.Find(symbolId) : null;
                slotArts[i].gameObject.SetActive(sprite != null);
                slotArts[i].sprite = sprite;
                slotTexts[i].gameObject.SetActive(sprite == null);
                slotTexts[i].text = filled ? DisplayFor(symbolId) : string.Empty;
                slotPlates[i].color = filled
                    ? new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.92f)
                    : new Color(ProductionTheme.Ivory.r, ProductionTheme.Ivory.g, ProductionTheme.Ivory.b, 0.62f);
            }
            var revealed = controller?.Session?.State?.RevealedSymbols;
            for (var i = 0; i < bankPlates.Count; i++)
            {
                var id = bankSymbols[i];
                var sprite = library?.Find(id);
                bankArts[i].gameObject.SetActive(sprite != null);
                bankArts[i].sprite = sprite;
                bankTexts[i].gameObject.SetActive(sprite == null);
                var isRevealed = revealed != null && revealed.Contains(id);
                bankPlates[i].color = isRevealed
                    ? new Color(ProductionTheme.Gold.r, ProductionTheme.Gold.g, ProductionTheme.Gold.b, 0.95f)
                    : new Color(ProductionTheme.Parchment.r, ProductionTheme.Parchment.g, ProductionTheme.Parchment.b, 0.96f);
            }
            RefreshChapterOverlay();
        }

        private string DisplayFor(string symbolId)
        {
            var symbols = controller?.Session?.Definition?.Symbols;
            if (symbols == null || symbolId == null) return string.Empty;
            foreach (var symbol in symbols) if (symbol.Id == symbolId) return symbol.DisplayText ?? string.Empty;
            return string.Empty;
        }

        public void ClearAnswer()
        {
            if (answer == null || completing) return;
            if (answer.Clear()) { Announce(string.Empty); Refresh(); }
        }

        public void ResetPuzzle()
        {
            if (controller == null) return;
            completing = false; advanceAt = 0f;
            bannerPlate.gameObject.SetActive(false);
            controller.ResetLevel();
            AnswerReset();
            Announce("The room returns to its first stillness.");
        }

        // Called by the controller on the session Reset event so the HUD mirrors engine state.
        public void AnswerReset()
        {
            answer?.Reset(); hints?.Reset();
            hintText.text = "Find the marks and enter them below.";
            Refresh();
        }

        public void NextHint()
        {
            Announce(string.Empty);
            if (hints == null || hints.Count == 0) { hintText.text = "No hints were authored for this level."; return; }
            var hint = hints.Next();
            if (hint == null) { hintText.text = "Those are all the hints for this room."; return; }
            hintText.text = hint.Text;
        }

        public void Submit()
        {
            if (answer == null || controller == null || completing) return;
            if (requireAnswerReveal)
            {
                foreach (var id in controller.Session.Definition.Answer.SymbolIds)
                    if (!controller.Session.State.RevealedSymbols.Contains(id))
                    { Announce("The marks are still hidden."); return; }
            }
            var verdict = answer.Submit();
            if (verdict == AnswerVerdict.Incomplete) { Announce("Each slot must hold a glyph."); ShakeSlots(); return; }
            if (verdict == AnswerVerdict.Incorrect) { Announce("That is not the answer. Look again."); ShakeSlots(); Flash(ProductionTheme.Terracotta); return; }
            completing = true;
            Flash(ProductionTheme.Gold);
            Announce(string.Empty);
            var definition = controller.Session.Definition;
            progress.MarkCompleted(controller.ProductionIndex);
            banner.text = definition.DisplayName + "  ·  Complete";
            bannerPlate.gameObject.SetActive(true);
            controller.CompleteSession();
            RefreshChapterOverlay();
            advanceAt = Time.unscaledTime + 1.2f;
        }

        public void OpenChapter()
        {
            if (overlay == null) return;
            RefreshChapterOverlay();
            overlay.gameObject.SetActive(true);
            controller?.Session?.SetPaused(true);
        }

        public void CloseChapter()
        {
            if (overlay == null) return;
            overlay.gameObject.SetActive(false);
            controller?.Session?.SetPaused(false);
        }

        private void RefreshChapterOverlay()
        {
            for (var i = 0; i < levelPlates.Count; i++)
            {
                levelButtons[i].interactable = progress.IsUnlocked(i);
                var done = progress.IsCompleted(i);
                levelPlates[i].color = done
                    ? new Color(ProductionTheme.Turquoise.r, ProductionTheme.Turquoise.g, ProductionTheme.Turquoise.b, 0.95f)
                    : new Color(ProductionTheme.Parchment.r, ProductionTheme.Parchment.g, ProductionTheme.Parchment.b, 0.96f);
                levelLabels[i].color = done ? ProductionTheme.Ivory : ProductionTheme.Charcoal;
                levelLabels[i].text = ProductionTheme.Numeral(i) + (done ? " \u00b7" : string.Empty);
            }
        }

        private void Announce(string text, float seconds = 2.4f)
        {
            message.text = text ?? string.Empty;
            hintText.enabled = string.IsNullOrEmpty(text);
            messageUntil = string.IsNullOrEmpty(text) ? 0f : Time.unscaledTime + seconds;
        }

        private void ShakeSlots() => shakeUntil = Time.unscaledTime + 0.34f;
        private void Flash(Color color) { flashColor = color; flashUntil = Time.unscaledTime + 0.42f; }

        private void OnPuzzleEvent(PuzzleEvent e)
        {
            if (e == null) return;
            if (e is SymbolRevealedEvent) { Refresh(); Announce("Something has become legible."); }
            else if (e.Kind == PuzzleEventKind.Reset) AnswerReset();
            else if (e.Kind == PuzzleEventKind.Started) Refresh();
        }

        internal void Attach()
        {
            if (attached || controller?.Session == null) return;
            controller.Session.EventRaised += OnPuzzleEvent; attached = true;
        }
        internal void Detach()
        {
            if (!attached || controller?.Session == null) return;
            controller.Session.EventRaised -= OnPuzzleEvent; attached = false;
        }

        private void Update()
        {
            var now = Time.unscaledTime;
            if (messageUntil > 0f && now > messageUntil) { Announce(string.Empty); }
            var shaking = now < shakeUntil;
            var offset = shaking ? Mathf.Sin((shakeUntil - now) * 70f) * 9f * ((shakeUntil - now) / 0.34f) : 0f;
            if (answerRow != null) answerRow.anchoredPosition = new Vector2(offset, answerRow.anchoredPosition.y);
            if (flashUntil > 0f)
            {
                var active = now < flashUntil;
                var tint = active ? Color.Lerp(flashColor, ProductionTheme.Ivory, 0.35f) : ProductionTheme.Ivory;
                foreach (var plate in slotPlates) if (plate != null) plate.color = new Color(tint.r, tint.g, tint.b, plate.color.a);
                if (!active) { flashUntil = 0f; Refresh(); }
            }
            if (advanceAt > 0f && now >= advanceAt) { advanceAt = 0f; controller.AdvanceAfterCompletion(); }
        }

        private void OnDestroy() => Detach();
    }
}
