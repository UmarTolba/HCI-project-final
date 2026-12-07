using System;
using GameMuseum.Person1.Data;
using GameMuseum.Person1.Input;
using GameMuseum.Person1.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Root controller for Person 1's Game Museum scene.
    /// Coordinates language selection (EN/AR), TUIO radial pie navigation, content views,
    /// and incoming detection/context events from the integration layer.
    /// </summary>
    public class MuseumAppController : MonoBehaviour
    {
        [Header("Runtime Components (Auto-created if empty)")]
        [SerializeField] private TuioUdpReceiver tuioReceiver;
        [SerializeField] private MuseumSocketClient socketClient;
        [SerializeField] private ARModuleBridge arBridge;
        [SerializeField] private RectTransform uiRoot;

        private readonly MuseumCatalogueService _catalogue = new MuseumCatalogueService();

        private MuseumLanguage _language = MuseumLanguage.English;
        private MuseumSection _currentSection = MuseumSection.PieHub;
        private int _currentGameIndex = 0;

        // Top bar & status labels
        private TextMeshProUGUI _appTitleLabel;
        private TextMeshProUGUI _activeGameBannerLabel;
        private TextMeshProUGUI _langBtnLabel;
        private TextMeshProUGUI _backBtnLabel;
        private TextMeshProUGUI _prevGameBtnLabel;
        private TextMeshProUGUI _nextGameBtnLabel;
        private TextMeshProUGUI _tuioStatusLabel;
        private TextMeshProUGUI _detectionStatusLabel;
        private TextMeshProUGUI _visitorStatusLabel;
        private TextMeshProUGUI _simToggleLabel;

        private UnityEngine.UI.Button _backButton;
        private RectTransform _simDrawer;

        // Section containers & controllers
        private RectTransform _pieHubRoot;
        private RectTransform _detailsRoot;
        private RectTransform _videoRoot;
        private RectTransform _quizRoot;
        private RectTransform _compareRoot;
        private RectTransform _arRoot;

        private RadialPieMenuController _pieMenu;
        private GameDetailsView _detailsView;
        private VideoTrailerView _videoView;
        private QuizActivityView _quizView;
        private ControllerCompareView _compareView;
        private ARHostView _arView;

        private bool _built;

        public MuseumLanguage CurrentLanguage => _language;
        public MuseumSection CurrentSection => _currentSection;
        public int CurrentGameIndex => _currentGameIndex;
        public RadialPieMenuController PieMenu => _pieMenu;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_built)
                return;
            _built = true;

            _catalogue.Load();
            LocalizationService.EnsureArabicFallbackFont();

            if (tuioReceiver == null)
                tuioReceiver = GetComponent<TuioUdpReceiver>() ?? gameObject.AddComponent<TuioUdpReceiver>();
            if (socketClient == null)
                socketClient = GetComponent<MuseumSocketClient>() ?? gameObject.AddComponent<MuseumSocketClient>();
            if (arBridge == null)
                arBridge = GetComponent<ARModuleBridge>() ?? gameObject.AddComponent<ARModuleBridge>();

            socketClient.OnEventReceived += HandleIncomingEvent;

            if (uiRoot == null)
                uiRoot = GetComponent<RectTransform>();

            BuildShellUI();
            RefreshAllUI();
            NavigateToSection(MuseumSection.PieHub);
        }

        private void BuildShellUI()
        {
            // Fullscreen background
            var bg = MuseumTheme.CreatePanel("MuseumBackground", uiRoot, MuseumTheme.BgDeep, false);
            MuseumTheme.StretchFill(bg.rectTransform);

            // Top header bar (height ~100px)
            var header = MuseumTheme.CreatePanel("TopHeaderBar", uiRoot, MuseumTheme.PanelHeader, false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = Vector2.zero;
            header.rectTransform.sizeDelta = new Vector2(0f, 98f);

            _appTitleLabel = MuseumTheme.CreateLabel(
                "AppTitle", header.rectTransform, "Interactive Video Game Museum",
                MuseumTheme.FontHeading, MuseumTheme.TextPrimary, FontStyles.Bold);
            _appTitleLabel.rectTransform.anchorMin = new Vector2(0.02f, 0.44f);
            _appTitleLabel.rectTransform.anchorMax = new Vector2(0.42f, 0.92f);
            _appTitleLabel.rectTransform.offsetMin = Vector2.zero;
            _appTitleLabel.rectTransform.offsetMax = Vector2.zero;

            _activeGameBannerLabel = MuseumTheme.CreateLabel(
                "ActiveGameBanner", header.rectTransform, "Exhibit",
                MuseumTheme.FontCaption, MuseumTheme.AccentAmber, FontStyles.Bold);
            _activeGameBannerLabel.rectTransform.anchorMin = new Vector2(0.02f, 0.08f);
            _activeGameBannerLabel.rectTransform.anchorMax = new Vector2(0.46f, 0.44f);
            _activeGameBannerLabel.rectTransform.offsetMin = Vector2.zero;
            _activeGameBannerLabel.rectTransform.offsetMax = Vector2.zero;

            // Header action buttons
            _backButton = MuseumTheme.CreateButton(
                "BackToPieButton", header.rectTransform, "Back to Pie Menu",
                MuseumTheme.AccentAmber, MuseumTheme.TextDark, MuseumTheme.FontBody, out _backBtnLabel);
            RectTransform bRt = _backButton.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.48f, 0.22f);
            bRt.anchorMax = new Vector2(0.64f, 0.78f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            _backButton.onClick.AddListener(() => NavigateToSection(MuseumSection.PieHub));

            UnityEngine.UI.Button prevGameBtn = MuseumTheme.CreateButton(
                "PrevGameButton", header.rectTransform, "< Prev",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _prevGameBtnLabel);
            RectTransform pRt = prevGameBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.65f, 0.22f);
            pRt.anchorMax = new Vector2(0.75f, 0.78f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            prevGameBtn.onClick.AddListener(() => StepGame(-1));

            UnityEngine.UI.Button nextGameBtn = MuseumTheme.CreateButton(
                "NextGameButton", header.rectTransform, "Next >",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _nextGameBtnLabel);
            RectTransform nRt = nextGameBtn.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.76f, 0.22f);
            nRt.anchorMax = new Vector2(0.86f, 0.78f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;
            nextGameBtn.onClick.AddListener(() => StepGame(1));

            UnityEngine.UI.Button langBtn = MuseumTheme.CreateButton(
                "LanguageToggleButton", header.rectTransform, "العربية",
                MuseumTheme.AccentCyan, MuseumTheme.TextDark, MuseumTheme.FontBody, out _langBtnLabel);
            RectTransform lRt = langBtn.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.87f, 0.22f);
            lRt.anchorMax = new Vector2(0.98f, 0.78f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            langBtn.onClick.AddListener(ToggleLanguage);

            // Bottom telemetry/status bar (height ~52px)
            var statusBar = MuseumTheme.CreatePanel("BottomStatusBar", uiRoot, MuseumTheme.PanelHeader, false);
            statusBar.rectTransform.anchorMin = new Vector2(0f, 0f);
            statusBar.rectTransform.anchorMax = new Vector2(1f, 0f);
            statusBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            statusBar.rectTransform.anchoredPosition = Vector2.zero;
            statusBar.rectTransform.sizeDelta = new Vector2(0f, 54f);

            _tuioStatusLabel = MuseumTheme.CreateLabel(
                "TuioStatusLabel", statusBar.rectTransform, "TUIO Fallback",
                MuseumTheme.FontCaption, MuseumTheme.AccentCyan, FontStyles.Bold);
            _tuioStatusLabel.rectTransform.anchorMin = new Vector2(0.02f, 0.12f);
            _tuioStatusLabel.rectTransform.anchorMax = new Vector2(0.28f, 0.88f);
            _tuioStatusLabel.rectTransform.offsetMin = Vector2.zero;
            _tuioStatusLabel.rectTransform.offsetMax = Vector2.zero;

            _detectionStatusLabel = MuseumTheme.CreateLabel(
                "DetectionStatusLabel", statusBar.rectTransform, "No object detected",
                MuseumTheme.FontCaption, MuseumTheme.TextSecondary);
            _detectionStatusLabel.rectTransform.anchorMin = new Vector2(0.29f, 0.12f);
            _detectionStatusLabel.rectTransform.anchorMax = new Vector2(0.64f, 0.88f);
            _detectionStatusLabel.rectTransform.offsetMin = Vector2.zero;
            _detectionStatusLabel.rectTransform.offsetMax = Vector2.zero;

            _visitorStatusLabel = MuseumTheme.CreateLabel(
                "VisitorStatusLabel", statusBar.rectTransform, "Visitor: Guest",
                MuseumTheme.FontCaption, MuseumTheme.TextSecondary, FontStyles.Normal, TextAlignmentOptions.Right);
            _visitorStatusLabel.rectTransform.anchorMin = new Vector2(0.65f, 0.12f);
            _visitorStatusLabel.rectTransform.anchorMax = new Vector2(0.84f, 0.88f);
            _visitorStatusLabel.rectTransform.offsetMin = Vector2.zero;
            _visitorStatusLabel.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button simToggleBtn = MuseumTheme.CreateButton(
                "SimToggleButton", statusBar.rectTransform, "Simulate P4 Event",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _simToggleLabel);
            RectTransform simBtnRt = simToggleBtn.GetComponent<RectTransform>();
            simBtnRt.anchorMin = new Vector2(0.85f, 0.14f);
            simBtnRt.anchorMax = new Vector2(0.98f, 0.86f);
            simBtnRt.offsetMin = Vector2.zero;
            simBtnRt.offsetMax = Vector2.zero;
            simToggleBtn.onClick.AddListener(ToggleSimDrawer);

            // Content body area between Header (98px) and StatusBar (54px)
            RectTransform bodyRoot = MuseumTheme.CreateRect("ContentBodyArea", uiRoot);
            MuseumTheme.StretchFill(bodyRoot, 0f, 54f, 0f, 98f);

            // Section roots
            _pieHubRoot = MuseumTheme.CreateRect("PieHubView", bodyRoot);
            MuseumTheme.StretchFill(_pieHubRoot);
            _pieMenu = _pieHubRoot.gameObject.AddComponent<RadialPieMenuController>();
            _pieMenu.Initialize(_pieHubRoot, tuioReceiver);
            _pieMenu.OnSectionConfirmed += NavigateToSection;
            _pieMenu.OnNextGameRequested += () => StepGame(1);

            _detailsRoot = MuseumTheme.CreateRect("GameDetailsView", bodyRoot);
            MuseumTheme.StretchFill(_detailsRoot);
            _detailsView = _detailsRoot.gameObject.AddComponent<GameDetailsView>();
            _detailsView.Initialize(_detailsRoot);

            _videoRoot = MuseumTheme.CreateRect("VideoTrailerView", bodyRoot);
            MuseumTheme.StretchFill(_videoRoot);
            _videoView = _videoRoot.gameObject.AddComponent<VideoTrailerView>();
            _videoView.Initialize(_videoRoot);

            _quizRoot = MuseumTheme.CreateRect("QuizActivityView", bodyRoot);
            MuseumTheme.StretchFill(_quizRoot);
            _quizView = _quizRoot.gameObject.AddComponent<QuizActivityView>();
            _quizView.Initialize(_quizRoot);

            _compareRoot = MuseumTheme.CreateRect("ControllerCompareView", bodyRoot);
            MuseumTheme.StretchFill(_compareRoot);
            _compareView = _compareRoot.gameObject.AddComponent<ControllerCompareView>();
            _compareView.Initialize(_compareRoot, _catalogue);

            _arRoot = MuseumTheme.CreateRect("ARHostView", bodyRoot);
            MuseumTheme.StretchFill(_arRoot);
            _arView = _arRoot.gameObject.AddComponent<ARHostView>();
            _arView.Initialize(_arRoot, arBridge);

            BuildEventSimulatorDrawer(bodyRoot);
        }

        private void BuildEventSimulatorDrawer(RectTransform bodyRoot)
        {
            var drawerImg = MuseumTheme.CreatePanel("EventSimulatorDrawer", bodyRoot, MuseumTheme.PanelHeader, true);
            _simDrawer = drawerImg.rectTransform;
            _simDrawer.anchorMin = new Vector2(0.68f, 0.02f);
            _simDrawer.anchorMax = new Vector2(0.98f, 0.34f);
            _simDrawer.offsetMin = Vector2.zero;
            _simDrawer.offsetMax = Vector2.zero;

            var vlg = _simDrawer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            MuseumTheme.CreateButton("SimXboxBtn", _simDrawer, "Detect: Xbox 360", MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _).onClick
                .AddListener(() => socketClient.InjectLocalEvent(new MuseumIncomingEvent
                {
                    @event = "object_detected",
                    object_type = "controller",
                    object_name = "Xbox 360",
                    confidence = 0.94f
                }));

            MuseumTheme.CreateButton("SimPs5Btn", _simDrawer, "Detect: PS5 DualSense", MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _).onClick
                .AddListener(() => socketClient.InjectLocalEvent(new MuseumIncomingEvent
                {
                    @event = "object_detected",
                    object_type = "controller",
                    object_name = "PS5",
                    confidence = 0.96f
                }));

            MuseumTheme.CreateButton("SimSwitchBtn", _simDrawer, "Detect: Switch 2", MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _).onClick
                .AddListener(() => socketClient.InjectLocalEvent(new MuseumIncomingEvent
                {
                    @event = "object_detected",
                    object_type = "controller",
                    object_name = "Switch 2",
                    confidence = 0.91f
                }));

            MuseumTheme.CreateButton("SimGameBtn", _simDrawer, "Detect: Game Exhibit 02", MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontCaption, out _).onClick
                .AddListener(() => socketClient.InjectLocalEvent(new MuseumIncomingEvent
                {
                    @event = "object_detected",
                    object_type = "game",
                    object_name = "placeholder_game_2",
                    confidence = 0.93f
                }));

            _simDrawer.gameObject.SetActive(false);
        }

        private void ToggleSimDrawer()
        {
            if (_simDrawer != null)
                _simDrawer.gameObject.SetActive(!_simDrawer.gameObject.activeSelf);
        }

        public void ToggleLanguage()
        {
            SetLanguage(_language == MuseumLanguage.English ? MuseumLanguage.Arabic : MuseumLanguage.English);
        }

        public void SetLanguage(MuseumLanguage lang)
        {
            _language = lang;
            RefreshAllUI();
        }

        public void StepGame(int delta)
        {
            if (_catalogue.Games.Count == 0)
                return;
            _currentGameIndex = (_currentGameIndex + delta) % _catalogue.Games.Count;
            if (_currentGameIndex < 0) _currentGameIndex += _catalogue.Games.Count;
            RefreshAllUI();
        }

        public void NavigateToSection(MuseumSection section)
        {
            if (_currentSection == MuseumSection.TrailerVideo && section != MuseumSection.TrailerVideo)
                _videoView?.StopPlayback();
            if (_currentSection == MuseumSection.ARView && section != MuseumSection.ARView)
                _arView?.OnHide();

            _currentSection = section;

            if (_pieHubRoot != null) _pieHubRoot.gameObject.SetActive(section == MuseumSection.PieHub);
            if (_detailsRoot != null) _detailsRoot.gameObject.SetActive(section == MuseumSection.GameDetails);
            if (_videoRoot != null) _videoRoot.gameObject.SetActive(section == MuseumSection.TrailerVideo);
            if (_quizRoot != null) _quizRoot.gameObject.SetActive(section == MuseumSection.QuizPuzzleActivity);
            if (_compareRoot != null) _compareRoot.gameObject.SetActive(section == MuseumSection.ControllerComparison);
            if (_arRoot != null) _arRoot.gameObject.SetActive(section == MuseumSection.ARView);

            if (_backButton != null)
                _backButton.gameObject.SetActive(section != MuseumSection.PieHub);

            RefreshActiveSectionData();
        }

        private GameRecord GetActiveGame()
        {
            if (_catalogue.Games.Count == 0)
                return null;
            _currentGameIndex = Mathf.Clamp(_currentGameIndex, 0, _catalogue.Games.Count - 1);
            return _catalogue.Games[_currentGameIndex];
        }

        private void RefreshAllUI()
        {
            MuseumTheme.ApplyLanguage(_appTitleLabel, LocalizationService.Get("app.title", _language), _language);
            MuseumTheme.ApplyLanguage(_langBtnLabel, LocalizationService.Get("lang.toggle", _language), _language, center: true);
            MuseumTheme.ApplyLanguage(_backBtnLabel, LocalizationService.Get("nav.back", _language), _language, center: true);
            MuseumTheme.ApplyLanguage(_prevGameBtnLabel, LocalizationService.Get("nav.prev_game", _language), _language, center: true);
            MuseumTheme.ApplyLanguage(_nextGameBtnLabel, LocalizationService.Get("nav.next_game", _language), _language, center: true);
            MuseumTheme.ApplyLanguage(_simToggleLabel, LocalizationService.Get("sim.toggle", _language), _language, center: true);

            GameRecord active = GetActiveGame();
            if (active != null && _activeGameBannerLabel != null)
            {
                string placeholderNote = _catalogue.UsingPlaceholderData ? $" • {LocalizationService.Get("status.placeholder_badge", _language)}" : string.Empty;
                MuseumTheme.ApplyLanguage(_activeGameBannerLabel, active.title.Get(_language) + placeholderNote, _language);
            }

            if (_detectionStatusLabel != null && string.IsNullOrEmpty(_detectionStatusLabel.text))
                MuseumTheme.ApplyLanguage(_detectionStatusLabel, LocalizationService.Get("status.detected_none", _language), _language);

            MuseumTheme.ApplyLanguage(_visitorStatusLabel, LocalizationService.Get("status.visitor_guest", _language), _language);

            RefreshActiveSectionData();
        }

        private void RefreshActiveSectionData()
        {
            GameRecord active = GetActiveGame();
            _pieMenu?.SetContext(active, _language);
            _detailsView?.SetData(active, _language);
            _videoView?.SetData(active, _language);
            _quizView?.SetData(active, _language);
            _compareView?.SetLanguage(_language);
            _arView?.SetData(active, _language, _currentSection == MuseumSection.ARView);
        }

        public void HandleIncomingEvent(MuseumIncomingEvent evt)
        {
            if (evt == null)
                return;

            if (evt.@event == "object_detected")
            {
                string confStr = evt.confidence > 0f ? $" ({Mathf.RoundToInt(evt.confidence * 100f)}%)" : string.Empty;
                string statusText = $"Detected [{evt.object_type}]: {evt.object_name}{confStr}";
                if (_detectionStatusLabel != null)
                    _detectionStatusLabel.text = statusText;

                if (string.Equals(evt.object_type, "controller", StringComparison.OrdinalIgnoreCase))
                {
                    string group = _catalogue.FindComparisonGroupForController(evt.object_name);
                    if (!string.IsNullOrEmpty(group))
                    {
                        _compareView?.SelectGroup(group, evt.object_name);
                        NavigateToSection(MuseumSection.ControllerComparison);
                    }
                }
                else if (string.Equals(evt.object_type, "game", StringComparison.OrdinalIgnoreCase))
                {
                    GameRecord found = _catalogue.FindGameByIdOrName(evt.object_name);
                    if (found != null)
                    {
                        _currentGameIndex = _catalogue.Games.IndexOf(found);
                        RefreshAllUI();
                        NavigateToSection(MuseumSection.GameDetails);
                    }
                }
            }
            else if (evt.@event == "gesture_detected")
            {
                if (string.Equals(evt.action, "back", StringComparison.OrdinalIgnoreCase))
                    NavigateToSection(MuseumSection.PieHub);
                else if (string.Equals(evt.action, "next", StringComparison.OrdinalIgnoreCase))
                    StepGame(1);
                else if (string.Equals(evt.action, "select", StringComparison.OrdinalIgnoreCase) && _currentSection == MuseumSection.PieHub)
                    _pieMenu?.ConfirmCurrentSlice();
            }
            else if (evt.@event == "visitor_profile" || evt.@event == "context_changed")
            {
                if (!string.IsNullOrEmpty(evt.language))
                {
                    SetLanguage(evt.language.StartsWith("ar", StringComparison.OrdinalIgnoreCase)
                        ? MuseumLanguage.Arabic
                        : MuseumLanguage.English);
                }

                if (!string.IsNullOrEmpty(evt.visitor_label) && _visitorStatusLabel != null)
                    _visitorStatusLabel.text = $"Visitor: {evt.visitor_label}";
            }
        }

        private void Update()
        {
            if (_tuioStatusLabel != null && tuioReceiver != null)
            {
                if (tuioReceiver.HasActiveTuioObject)
                {
                    float deg = Mathf.Repeat(tuioReceiver.PrimaryObject.angleRadians * Mathf.Rad2Deg, 360f);
                    _tuioStatusLabel.text = $"{LocalizationService.Get("status.tuio_live", _language)} (#{tuioReceiver.PrimaryObject.symbolId} {deg:0}°)";
                }
                else
                {
                    _tuioStatusLabel.text = LocalizationService.Get("status.tuio_sim", _language);
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if ((kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) && _currentSection != MuseumSection.PieHub)
                    NavigateToSection(MuseumSection.PieHub);
                else if (kb.f9Key.wasPressedThisFrame)
                    ToggleSimDrawer();
            }
        }
    }
}
