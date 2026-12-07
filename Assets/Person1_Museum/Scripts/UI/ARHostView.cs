using GameMuseum.Person1.Data;
using GameMuseum.Person1.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Host panel for Person 3's Vuforia AR scene/prefab inside Person 1's museum flow.
    /// </summary>
    public class ARHostView : MonoBehaviour
    {
        private ARModuleBridge _bridge;
        private GameRecord _game;
        private MuseumLanguage _lang = MuseumLanguage.English;

        private TextMeshProUGUI _headerLabel;
        private TextMeshProUGUI _instructionsLabel;
        private TextMeshProUGUI _targetInfoLabel;
        private TextMeshProUGUI _bridgeStatusLabel;
        private TextMeshProUGUI _launchBtnLabel;
        private TextMeshProUGUI _simBtnLabel;

        public void Initialize(RectTransform root, ARModuleBridge bridge)
        {
            _bridge = bridge;
            if (_bridge != null)
                _bridge.OnStatusChanged += OnBridgeStatusChanged;

            var card = MuseumTheme.CreatePanel("ARHostCard", root, MuseumTheme.PanelBase, false);
            MuseumTheme.StretchFill(card.rectTransform, 48f, 28f, 48f, 24f);

            _headerLabel = MuseumTheme.CreateLabel(
                "Header", card.rectTransform, "AR Character Display (Person 3 Integration)",
                MuseumTheme.FontHeading, MuseumTheme.AccentCyan, FontStyles.Bold);
            _headerLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.87f);
            _headerLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.96f);
            _headerLabel.rectTransform.offsetMin = Vector2.zero;
            _headerLabel.rectTransform.offsetMax = Vector2.zero;

            _instructionsLabel = MuseumTheme.CreateLabel(
                "Instructions", card.rectTransform, string.Empty,
                MuseumTheme.FontLabel, MuseumTheme.TextPrimary);
            _instructionsLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.72f);
            _instructionsLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.86f);
            _instructionsLabel.rectTransform.offsetMin = Vector2.zero;
            _instructionsLabel.rectTransform.offsetMax = Vector2.zero;

            var previewFrame = MuseumTheme.CreatePanel("ARViewportPlaceholder", card.rectTransform, MuseumTheme.BgDeep, false);
            previewFrame.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
            previewFrame.rectTransform.anchorMax = new Vector2(0.95f, 0.70f);
            previewFrame.rectTransform.offsetMin = Vector2.zero;
            previewFrame.rectTransform.offsetMax = Vector2.zero;

            _targetInfoLabel = MuseumTheme.CreateLabel(
                "TargetInfo", previewFrame.rectTransform, string.Empty,
                MuseumTheme.FontHeading, MuseumTheme.AccentAmber, FontStyles.Bold, TextAlignmentOptions.Center);
            _targetInfoLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.50f);
            _targetInfoLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.85f);
            _targetInfoLabel.rectTransform.offsetMin = Vector2.zero;
            _targetInfoLabel.rectTransform.offsetMax = Vector2.zero;

            _bridgeStatusLabel = MuseumTheme.CreateLabel(
                "BridgeStatus", previewFrame.rectTransform, string.Empty,
                MuseumTheme.FontLabel, MuseumTheme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center);
            _bridgeStatusLabel.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
            _bridgeStatusLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
            _bridgeStatusLabel.rectTransform.offsetMin = Vector2.zero;
            _bridgeStatusLabel.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button launchBtn = MuseumTheme.CreateButton(
                "LaunchARSceneBtn", card.rectTransform, "Load Linked AR Scene",
                MuseumTheme.AccentCyan, MuseumTheme.TextDark, MuseumTheme.FontBody, out _launchBtnLabel);
            RectTransform lRt = launchBtn.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.05f, 0.05f);
            lRt.anchorMax = new Vector2(0.45f, 0.14f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            launchBtn.onClick.AddListener(() => _bridge?.TryLoadArSceneAdditive());

            UnityEngine.UI.Button simBtn = MuseumTheme.CreateButton(
                "SimulateARTargetBtn", card.rectTransform, "Simulate AR Target Found",
                MuseumTheme.AccentAmber, MuseumTheme.TextDark, MuseumTheme.FontBody, out _simBtnLabel);
            RectTransform sRt = simBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.55f, 0.05f);
            sRt.anchorMax = new Vector2(0.95f, 0.14f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            simBtn.onClick.AddListener(() =>
            {
                string id = _game != null ? _game.vuforiaTargetId : "target_game_1";
                _bridge?.SimulateTargetDetected(id);
            });
        }

        public void SetData(GameRecord game, MuseumLanguage lang, bool activateBridge)
        {
            _game = game;
            _lang = lang;
            if (activateBridge && _bridge != null && _game != null)
                _bridge.ActivateForTarget(_game.vuforiaTargetId);
            Refresh();
        }

        public void OnHide()
        {
            _bridge?.Deactivate();
        }

        private void OnBridgeStatusChanged(string _) => Refresh();

        public void Refresh()
        {
            if (_headerLabel == null)
                return;

            MuseumTheme.ApplyLanguage(_headerLabel, LocalizationService.Get("ar.header", _lang), _lang);
            MuseumTheme.ApplyLanguage(_instructionsLabel, LocalizationService.Get("ar.instructions", _lang), _lang);
            MuseumTheme.ApplyLanguage(_launchBtnLabel, LocalizationService.Get("ar.launch_scene", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_simBtnLabel, LocalizationService.Get("ar.simulate_target", _lang), _lang, center: true);

            if (_game != null)
            {
                string info = $"Target ID: {_game.vuforiaTargetId}  •  Character ID: {_game.characterId}";
                MuseumTheme.ApplyLanguage(_targetInfoLabel, info, _lang, center: true);
            }

            if (_bridge != null)
                MuseumTheme.ApplyLanguage(_bridgeStatusLabel, _bridge.StatusMessage, _lang, center: true);
        }

        private void OnDestroy()
        {
            if (_bridge != null)
                _bridge.OnStatusChanged -= OnBridgeStatusChanged;
        }
    }
}
