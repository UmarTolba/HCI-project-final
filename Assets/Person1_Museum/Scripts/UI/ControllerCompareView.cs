using System;
using System.Collections.Generic;
using GameMuseum.Person1.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Side-by-side controller generation comparison screen using shared catalogue data:
    /// Xbox 360 vs Xbox One, PS3 vs PS4 vs PS5, Switch 1 vs Switch 2.
    /// Highlights any controller detected by Person 2/4 events.
    /// </summary>
    public class ControllerCompareView : MonoBehaviour
    {
        private MuseumCatalogueService _catalogue;
        private MuseumLanguage _lang = MuseumLanguage.English;
        private string _activeGroup = "Xbox 360 vs Xbox One";
        private string _highlightedController = string.Empty;

        private TextMeshProUGUI _headerLabel;
        private TextMeshProUGUI _xboxTabLbl, _psTabLbl, _switchTabLbl;
        private UnityEngine.UI.Button _xboxTabBtn, _psTabBtn, _switchTabBtn;
        private RectTransform _cardsContainer;

        private readonly List<RectTransform> _spawnedCards = new List<RectTransform>();

        public string ActiveGroup => _activeGroup;

        public void Initialize(RectTransform root, MuseumCatalogueService catalogue)
        {
            _catalogue = catalogue;

            var card = MuseumTheme.CreatePanel("CompareCard", root, MuseumTheme.PanelBase, false);
            MuseumTheme.StretchFill(card.rectTransform, 48f, 28f, 48f, 24f);

            _headerLabel = MuseumTheme.CreateLabel(
                "Header", card.rectTransform, "Controller Generation Comparison",
                MuseumTheme.FontHeading, MuseumTheme.AccentCyan, FontStyles.Bold);
            _headerLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.89f);
            _headerLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.97f);
            _headerLabel.rectTransform.offsetMin = Vector2.zero;
            _headerLabel.rectTransform.offsetMax = Vector2.zero;

            _xboxTabBtn = CreateGroupTab(card.rectTransform, "XboxTab", 0.03f, 0.33f, "Xbox 360 vs Xbox One", out _xboxTabLbl);
            _psTabBtn = CreateGroupTab(card.rectTransform, "PSTab", 0.35f, 0.65f, "PS3 vs PS4 vs PS5", out _psTabLbl);
            _switchTabBtn = CreateGroupTab(card.rectTransform, "SwitchTab", 0.67f, 0.97f, "Switch 1 vs Switch 2", out _switchTabLbl);

            _cardsContainer = MuseumTheme.CreateRect("ComparisonCardsRow", card.rectTransform);
            _cardsContainer.anchorMin = new Vector2(0.03f, 0.05f);
            _cardsContainer.anchorMax = new Vector2(0.97f, 0.78f);
            _cardsContainer.offsetMin = Vector2.zero;
            _cardsContainer.offsetMax = Vector2.zero;

            var hlg = _cardsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            Refresh();
        }

        private UnityEngine.UI.Button CreateGroupTab(Transform parent, string name, float xMin, float xMax, string groupName, out TextMeshProUGUI lbl)
        {
            UnityEngine.UI.Button btn = MuseumTheme.CreateButton(
                name, parent, groupName, MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out lbl);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, 0.80f);
            rt.anchorMax = new Vector2(xMax, 0.87f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            btn.onClick.AddListener(() => SelectGroup(groupName));
            return btn;
        }

        public void SetLanguage(MuseumLanguage lang)
        {
            _lang = lang;
            Refresh();
        }

        public void SelectGroup(string groupName, string detectedControllerName = "")
        {
            if (!string.IsNullOrEmpty(groupName))
                _activeGroup = groupName;
            if (!string.IsNullOrEmpty(detectedControllerName))
                _highlightedController = detectedControllerName;
            Refresh();
        }

        public void Refresh()
        {
            if (_headerLabel == null || _catalogue == null)
                return;

            MuseumTheme.ApplyLanguage(_headerLabel, LocalizationService.Get("compare.header", _lang), _lang);
            MuseumTheme.ApplyLanguage(_xboxTabLbl, LocalizationService.Get("compare.group_xbox", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_psTabLbl, LocalizationService.Get("compare.group_ps", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_switchTabLbl, LocalizationService.Get("compare.group_switch", _lang), _lang, center: true);

            StyleTab(_xboxTabBtn, _xboxTabLbl, _activeGroup == "Xbox 360 vs Xbox One");
            StyleTab(_psTabBtn, _psTabLbl, _activeGroup == "PS3 vs PS4 vs PS5");
            StyleTab(_switchTabBtn, _switchTabLbl, _activeGroup == "Switch 1 vs Switch 2");

            foreach (RectTransform old in _spawnedCards)
            {
                if (old != null)
                    Destroy(old.gameObject);
            }
            _spawnedCards.Clear();

            List<ControllerRecord> items = _catalogue.GetControllersInGroup(_activeGroup);
            foreach (ControllerRecord ctrl in items)
            {
                bool isHighlighted = !string.IsNullOrEmpty(_highlightedController) &&
                                     ctrl.displayName.IndexOf(_highlightedController, StringComparison.OrdinalIgnoreCase) >= 0;
                CreateControllerCard(ctrl, isHighlighted);
            }
        }

        private static void StyleTab(UnityEngine.UI.Button btn, TextMeshProUGUI lbl, bool active)
        {
            btn.GetComponent<UnityEngine.UI.Image>().color = active ? MuseumTheme.AccentCyan : MuseumTheme.PanelElevated;
            lbl.color = active ? MuseumTheme.TextDark : MuseumTheme.TextPrimary;
        }

        private void CreateControllerCard(ControllerRecord ctrl, bool highlighted)
        {
            var cardImg = MuseumTheme.CreatePanel(
                $"CtrlCard_{ctrl.id}",
                _cardsContainer,
                highlighted ? new Color32(14, 116, 144, 240) : MuseumTheme.BgDeep,
                false);
            _spawnedCards.Add(cardImg.rectTransform);

            if (highlighted)
            {
                var outline = cardImg.gameObject.AddComponent<Outline>();
                outline.effectColor = MuseumTheme.AccentAmber;
                outline.effectDistance = new Vector2(3f, 3f);
            }

            var vlg = cardImg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 20);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            TextMeshProUGUI nameLbl = MuseumTheme.CreateLabel(
                "Name", cardImg.rectTransform, ctrl.displayName,
                MuseumTheme.FontHeading, highlighted ? MuseumTheme.AccentAmber : MuseumTheme.AccentCyan, FontStyles.Bold);
            SetPreferredHeight(nameLbl.gameObject, 44f);

            TextMeshProUGUI genLbl = MuseumTheme.CreateLabel(
                "Generation", cardImg.rectTransform, ctrl.generation.Get(_lang),
                MuseumTheme.FontBody, MuseumTheme.AccentAmber, FontStyles.Bold);
            MuseumTheme.ApplyLanguage(genLbl, ctrl.generation.Get(_lang), _lang);
            SetPreferredHeight(genLbl.gameObject, 32f);

            TextMeshProUGUI descLbl = MuseumTheme.CreateLabel(
                "Description", cardImg.rectTransform, string.Empty,
                MuseumTheme.FontBody, MuseumTheme.TextPrimary);
            MuseumTheme.ApplyLanguage(descLbl, ctrl.description.Get(_lang), _lang);
            SetPreferredHeight(descLbl.gameObject, 84f);

            TextMeshProUGUI featLbl = MuseumTheme.CreateLabel(
                "Features", cardImg.rectTransform, string.Empty,
                MuseumTheme.FontBody, MuseumTheme.TextPrimary);
            MuseumTheme.ApplyLanguage(featLbl, ctrl.keyFeatures.Get(_lang), _lang);
            SetPreferredHeight(featLbl.gameObject, 140f);

            TextMeshProUGUI impLbl = MuseumTheme.CreateLabel(
                "Improvements", cardImg.rectTransform, string.Empty,
                MuseumTheme.FontBody, MuseumTheme.TextSecondary);
            MuseumTheme.ApplyLanguage(impLbl, ctrl.improvements.Get(_lang), _lang);
            SetPreferredHeight(impLbl.gameObject, 110f);
        }

        private static void SetPreferredHeight(GameObject go, float height)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
        }
    }
}
