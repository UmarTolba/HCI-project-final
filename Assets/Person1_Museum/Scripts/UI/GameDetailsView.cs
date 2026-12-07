using GameMuseum.Person1.Data;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Displays active game title, generation metadata, summary, and a scrollable historical details view.
    /// Follows ugui-scrollview-setup.md (ScrollRect -> Viewport + Image + RectMask2D -> Content + VerticalLayoutGroup + ContentSizeFitter).
    /// </summary>
    public class GameDetailsView : MonoBehaviour
    {
        private TextMeshProUGUI _headerLabel;
        private TextMeshProUGUI _gameTitleLabel;
        private TextMeshProUGUI _metaLabel;
        private TextMeshProUGUI _summaryLabel;
        private TextMeshProUGUI _historyBodyLabel;
        private TextMeshProUGUI _scrollHintLabel;
        private ScrollRect _scrollRect;
        private RectTransform _contentRt;

        private GameRecord _game;
        private MuseumLanguage _lang = MuseumLanguage.English;

        public ScrollRect ScrollRect => _scrollRect;

        public void Initialize(RectTransform root)
        {
            var card = MuseumTheme.CreatePanel("DetailsCard", root, MuseumTheme.PanelBase, false);
            MuseumTheme.StretchFill(card.rectTransform, 48f, 28f, 48f, 24f);

            _headerLabel = MuseumTheme.CreateLabel(
                "Header", card.rectTransform, "Game Information & History",
                MuseumTheme.FontHeading, MuseumTheme.AccentCyan, FontStyles.Bold);
            _headerLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.88f);
            _headerLabel.rectTransform.anchorMax = new Vector2(0.70f, 0.96f);
            _headerLabel.rectTransform.offsetMin = Vector2.zero;
            _headerLabel.rectTransform.offsetMax = Vector2.zero;

            _scrollHintLabel = MuseumTheme.CreateLabel(
                "ScrollHint", card.rectTransform, "Scroll text below",
                MuseumTheme.FontCaption, MuseumTheme.TextSecondary, FontStyles.Italic, TextAlignmentOptions.Right);
            _scrollHintLabel.rectTransform.anchorMin = new Vector2(0.65f, 0.88f);
            _scrollHintLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.96f);
            _scrollHintLabel.rectTransform.offsetMin = Vector2.zero;
            _scrollHintLabel.rectTransform.offsetMax = Vector2.zero;

            _gameTitleLabel = MuseumTheme.CreateLabel(
                "GameTitle", card.rectTransform, "---",
                MuseumTheme.FontDisplay, MuseumTheme.TextPrimary, FontStyles.Bold);
            _gameTitleLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.77f);
            _gameTitleLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.87f);
            _gameTitleLabel.rectTransform.offsetMin = Vector2.zero;
            _gameTitleLabel.rectTransform.offsetMax = Vector2.zero;

            _metaLabel = MuseumTheme.CreateLabel(
                "MetaLabel", card.rectTransform, "---",
                MuseumTheme.FontBody, MuseumTheme.AccentAmber, FontStyles.Bold);
            _metaLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.70f);
            _metaLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.77f);
            _metaLabel.rectTransform.offsetMin = Vector2.zero;
            _metaLabel.rectTransform.offsetMax = Vector2.zero;

            _summaryLabel = MuseumTheme.CreateLabel(
                "SummaryLabel", card.rectTransform, "---",
                MuseumTheme.FontBody, MuseumTheme.TextPrimary);
            _summaryLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.56f);
            _summaryLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.69f);
            _summaryLabel.rectTransform.offsetMin = Vector2.zero;
            _summaryLabel.rectTransform.offsetMax = Vector2.zero;

            // ScrollView hierarchy
            RectTransform scrollRoot = MuseumTheme.CreateRect("HistoryScrollView", card.rectTransform);
            scrollRoot.anchorMin = new Vector2(0.03f, 0.05f);
            scrollRoot.anchorMax = new Vector2(0.97f, 0.54f);
            scrollRoot.offsetMin = Vector2.zero;
            scrollRoot.offsetMax = Vector2.zero;

            var scrollBg = scrollRoot.gameObject.AddComponent<UnityEngine.UI.Image>();
            scrollBg.color = MuseumTheme.BgDeep;
            _scrollRect = scrollRoot.gameObject.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 28f;

            // Viewport with transparent Image (for drag) + RectMask2D
            RectTransform viewportRt = MuseumTheme.CreateRect("Viewport", scrollRoot);
            MuseumTheme.StretchFill(viewportRt, 12f, 12f, 24f, 12f);
            var vpImg = viewportRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.005f);
            vpImg.raycastTarget = true;
            viewportRt.gameObject.AddComponent<RectMask2D>();
            _scrollRect.viewport = viewportRt;

            // Content stretched top-left to top-right, pivot y = 1
            _contentRt = MuseumTheme.CreateRect("Content", viewportRt);
            _contentRt.anchorMin = new Vector2(0f, 1f);
            _contentRt.anchorMax = new Vector2(1f, 1f);
            _contentRt.pivot = new Vector2(0.5f, 1f);
            _contentRt.anchoredPosition = Vector2.zero;
            _contentRt.sizeDelta = new Vector2(0f, 0f);

            var vlg = _contentRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 16);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = _contentRt.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect.content = _contentRt;

            _historyBodyLabel = MuseumTheme.CreateLabel(
                "HistoryBody", _contentRt, "---",
                MuseumTheme.FontLabel, MuseumTheme.TextPrimary);

            // Optional vertical scrollbar indicator
            RectTransform sbRt = MuseumTheme.CreateRect("ScrollbarVertical", scrollRoot);
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = new Vector2(-6f, 0f);
            sbRt.sizeDelta = new Vector2(10f, -16f);
            var sbTrack = sbRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            sbTrack.color = MuseumTheme.PanelElevated;

            RectTransform handleRt = MuseumTheme.CreateRect("Handle", sbRt);
            MuseumTheme.StretchFill(handleRt);
            var handleImg = handleRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            handleImg.color = MuseumTheme.AccentCyan;

            var scrollbar = sbRt.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;
            _scrollRect.verticalScrollbar = scrollbar;
            _scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        public void SetData(GameRecord game, MuseumLanguage lang)
        {
            _game = game;
            _lang = lang;
            Refresh();
            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = 1f;
        }

        public void Refresh()
        {
            if (_headerLabel == null)
                return;

            MuseumTheme.ApplyLanguage(_headerLabel, LocalizationService.Get("details.header", _lang), _lang);
            MuseumTheme.ApplyLanguage(_scrollHintLabel, LocalizationService.Get("details.scroll_hint", _lang), _lang, center: false);

            if (_game == null)
                return;

            MuseumTheme.ApplyLanguage(_gameTitleLabel, _game.title.Get(_lang), _lang);
            string meta = $"{_game.platformGeneration.Get(_lang)}  •  {_game.releaseYear}";
            MuseumTheme.ApplyLanguage(_metaLabel, meta, _lang);
            MuseumTheme.ApplyLanguage(_summaryLabel, _game.summary.Get(_lang), _lang);
            MuseumTheme.ApplyLanguage(_historyBodyLabel, _game.historyDetails.Get(_lang), _lang);

            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRt);
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy || _scrollRect == null)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            float step = 0.85f * Time.deltaTime;
            if (kb.downArrowKey.isPressed || kb.sKey.isPressed)
                _scrollRect.verticalNormalizedPosition = Mathf.Clamp01(_scrollRect.verticalNormalizedPosition - step);
            else if (kb.upArrowKey.isPressed || kb.wKey.isPressed)
                _scrollRect.verticalNormalizedPosition = Mathf.Clamp01(_scrollRect.verticalNormalizedPosition + step);
        }
    }
}
