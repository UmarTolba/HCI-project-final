using System;
using System.Collections.Generic;
using GameMuseum.Person1.Data;
using GameMuseum.Person1.Input;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// 6-slice tangible radial pie selector driven by TUIO 1.1 fiducial rotation,
    /// with mouse-angle and keyboard (Q/E or Left/Right + Enter/Click) fallback.
    /// </summary>
    public class RadialPieMenuController : MonoBehaviour
    {
        public struct SliceDef
        {
            public string LocKey;
            public MuseumSection TargetSection;
            public bool CyclesNextGame;
        }

        private static readonly SliceDef[] DefaultSlices =
        {
            new SliceDef { LocKey = "pie.details", TargetSection = MuseumSection.GameDetails, CyclesNextGame = false },
            new SliceDef { LocKey = "pie.trailer", TargetSection = MuseumSection.TrailerVideo, CyclesNextGame = false },
            new SliceDef { LocKey = "pie.activity", TargetSection = MuseumSection.QuizPuzzleActivity, CyclesNextGame = false },
            new SliceDef { LocKey = "pie.compare", TargetSection = MuseumSection.ControllerComparison, CyclesNextGame = false },
            new SliceDef { LocKey = "pie.ar", TargetSection = MuseumSection.ARView, CyclesNextGame = false },
            new SliceDef { LocKey = "pie.hub", TargetSection = MuseumSection.PieHub, CyclesNextGame = true }
        };

        [Header("Dwell Confirmation (for TUIO tangible puck)")]
        [SerializeField] private bool enableTuioDwellConfirm = true;
        [SerializeField] private float dwellConfirmSeconds = 1.25f;

        private readonly List<RadialWedgeGraphic> _sliceGraphics = new List<RadialWedgeGraphic>();
        private readonly List<TextMeshProUGUI> _sliceLabels = new List<TextMeshProUGUI>();
        private readonly List<UnityEngine.UI.Button> _sliceButtons = new List<UnityEngine.UI.Button>();

        private RectTransform _pieContainer;
        private RectTransform _pointerNeedle;
        private RadialWedgeGraphic _dwellProgressRing;
        private TextMeshProUGUI _centerActionLabel;
        private TextMeshProUGUI _centerGameLabel;
        private TextMeshProUGUI _hintLabel;

        private TuioUdpReceiver _tuioReceiver;
        private MuseumLanguage _currentLang = MuseumLanguage.English;
        private GameRecord _activeGame;

        private int _highlightedIndex = 0;
        private float _currentAngleDeg = 30f;
        private float _dwellTimer = 0f;
        private bool _dwellFiredForCurrentSlice = false;

        public int HighlightedIndex => _highlightedIndex;
        public event Action<MuseumSection> OnSectionConfirmed;
        public event Action OnNextGameRequested;

        public void Initialize(RectTransform rootContainer, TuioUdpReceiver tuioReceiver)
        {
            _tuioReceiver = tuioReceiver;
            BuildHierarchy(rootContainer);
            RefreshSliceVisuals();
        }

        private void BuildHierarchy(RectTransform root)
        {
            // Main pie ring container
            _pieContainer = MuseumTheme.CreateRect("PieContainer", root);
            _pieContainer.anchorMin = new Vector2(0.5f, 0.5f);
            _pieContainer.anchorMax = new Vector2(0.5f, 0.5f);
            _pieContainer.pivot = new Vector2(0.5f, 0.5f);
            _pieContainer.anchoredPosition = new Vector2(0f, 18f);
            _pieContainer.sizeDelta = new Vector2(560f, 560f);

            // Subtle outer ring backdrop
            RectTransform bgRingRt = MuseumTheme.CreateRect("OuterBackdrop", _pieContainer);
            MuseumTheme.StretchFill(bgRingRt);
            var bgWedge = bgRingRt.gameObject.AddComponent<RadialWedgeGraphic>();
            bgWedge.color = new Color32(15, 23, 42, 180);
            bgWedge.Configure(0.28f, 1.0f, 0f, 360f, 48);
            bgWedge.raycastTarget = false;

            float sliceSweep = 360f / DefaultSlices.Length;
            float gapDeg = 4f;

            _sliceGraphics.Clear();
            _sliceLabels.Clear();
            _sliceButtons.Clear();

            for (int i = 0; i < DefaultSlices.Length; i++)
            {
                int sliceIdx = i;
                float startDeg = i * sliceSweep + gapDeg * 0.5f;
                float actualSweep = sliceSweep - gapDeg;
                float midDeg = i * sliceSweep + sliceSweep * 0.5f;

                RectTransform sliceRt = MuseumTheme.CreateRect($"Slice_{i}", _pieContainer);
                MuseumTheme.StretchFill(sliceRt);

                var wedge = sliceRt.gameObject.AddComponent<RadialWedgeGraphic>();
                wedge.color = MuseumTheme.PieNormal;
                wedge.Configure(0.37f, 0.96f, startDeg, actualSweep, 20);
                _sliceGraphics.Add(wedge);

                // Interactive clickable label badge positioned at slice centroid
                float mathRad = (90f - midDeg) * Mathf.Deg2Rad;
                Vector2 labelPos = new Vector2(Mathf.Cos(mathRad), Mathf.Sin(mathRad)) * 188f;

                UnityEngine.UI.Button btn = MuseumTheme.CreateButton(
                    $"SliceButton_{i}",
                    _pieContainer,
                    LocalizationService.Get(DefaultSlices[i].LocKey, _currentLang),
                    new Color(0f, 0f, 0f, 0.01f),
                    MuseumTheme.TextPrimary,
                    MuseumTheme.FontBody,
                    out TextMeshProUGUI lbl);

                RectTransform btnRt = btn.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = labelPos;
                btnRt.sizeDelta = new Vector2(156f, 64f);

                btn.onClick.AddListener(() =>
                {
                    SetHighlightedSlice(sliceIdx);
                    ConfirmSlice(sliceIdx);
                });

                _sliceButtons.Add(btn);
                _sliceLabels.Add(lbl);
            }

            // Dwell progress ring around center hub
            RectTransform dwellRt = MuseumTheme.CreateRect("DwellProgressRing", _pieContainer);
            MuseumTheme.StretchFill(dwellRt);
            _dwellProgressRing = dwellRt.gameObject.AddComponent<RadialWedgeGraphic>();
            _dwellProgressRing.color = MuseumTheme.AccentAmber;
            _dwellProgressRing.Configure(0.32f, 0.36f, 0f, 0f, 36);
            _dwellProgressRing.raycastTarget = false;

            // Pointer needle from hub toward current TUIO angle
            _pointerNeedle = MuseumTheme.CreateRect("PointerNeedle", _pieContainer);
            _pointerNeedle.anchorMin = new Vector2(0.5f, 0.5f);
            _pointerNeedle.anchorMax = new Vector2(0.5f, 0.5f);
            _pointerNeedle.pivot = new Vector2(0.5f, 0f);
            _pointerNeedle.anchoredPosition = Vector2.zero;
            _pointerNeedle.sizeDelta = new Vector2(8f, 126f);
            var needleImg = _pointerNeedle.gameObject.AddComponent<UnityEngine.UI.Image>();
            needleImg.color = MuseumTheme.AccentAmber;
            needleImg.raycastTarget = false;

            // Circular Center Hub Button (click center to confirm current highlighted slice)
            RectTransform centerRt = MuseumTheme.CreateRect("CenterHubButton", _pieContainer);
            centerRt.anchorMin = new Vector2(0.5f, 0.5f);
            centerRt.anchorMax = new Vector2(0.5f, 0.5f);
            centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = Vector2.zero;
            centerRt.sizeDelta = new Vector2(178f, 178f);

            var centerCircle = centerRt.gameObject.AddComponent<RadialWedgeGraphic>();
            centerCircle.color = MuseumTheme.PanelHeader;
            centerCircle.Configure(0f, 1f, 0f, 360f, 48);

            var centerBtn = centerRt.gameObject.AddComponent<UnityEngine.UI.Button>();
            centerBtn.targetGraphic = centerCircle;
            centerBtn.onClick.AddListener(() => ConfirmSlice(_highlightedIndex));

            _centerGameLabel = MuseumTheme.CreateLabel(
                "CenterGameLabel",
                centerRt,
                "Exhibit",
                MuseumTheme.FontCaption,
                MuseumTheme.AccentAmber,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            _centerGameLabel.rectTransform.anchorMin = new Vector2(0.08f, 0.52f);
            _centerGameLabel.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            _centerGameLabel.rectTransform.offsetMin = Vector2.zero;
            _centerGameLabel.rectTransform.offsetMax = Vector2.zero;

            _centerActionLabel = MuseumTheme.CreateLabel(
                "CenterActionLabel",
                centerRt,
                "Game Info",
                MuseumTheme.FontLabel,
                MuseumTheme.TextPrimary,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            _centerActionLabel.rectTransform.anchorMin = new Vector2(0.08f, 0.14f);
            _centerActionLabel.rectTransform.anchorMax = new Vector2(0.92f, 0.52f);
            _centerActionLabel.rectTransform.offsetMin = Vector2.zero;
            _centerActionLabel.rectTransform.offsetMax = Vector2.zero;

            // Bottom instruction bar inside PieHub
            _hintLabel = MuseumTheme.CreateLabel(
                "PieHintLabel",
                root,
                LocalizationService.Get("pie.hint", _currentLang),
                MuseumTheme.FontBody,
                MuseumTheme.TextSecondary,
                FontStyles.Normal,
                TextAlignmentOptions.Center);
            RectTransform hintRt = _hintLabel.rectTransform;
            hintRt.anchorMin = new Vector2(0.08f, 0.02f);
            hintRt.anchorMax = new Vector2(0.92f, 0.10f);
            hintRt.offsetMin = Vector2.zero;
            hintRt.offsetMax = Vector2.zero;
        }

        public void SetContext(GameRecord game, MuseumLanguage lang)
        {
            _activeGame = game;
            _currentLang = lang;
            RefreshLocalization();
        }

        public void RefreshLocalization()
        {
            for (int i = 0; i < DefaultSlices.Length && i < _sliceLabels.Count; i++)
            {
                string txt = LocalizationService.Get(DefaultSlices[i].LocKey, _currentLang);
                MuseumTheme.ApplyLanguage(_sliceLabels[i], txt, _currentLang, center: true);
            }

            if (_centerGameLabel != null)
            {
                string gameTitle = _activeGame != null && _activeGame.title != null
                    ? _activeGame.title.Get(_currentLang)
                    : "---";
                MuseumTheme.ApplyLanguage(_centerGameLabel, gameTitle, _currentLang, center: true);
            }

            if (_hintLabel != null)
                MuseumTheme.ApplyLanguage(_hintLabel, LocalizationService.Get("pie.hint", _currentLang), _currentLang, center: true);

            RefreshSliceVisuals();
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy || _pieContainer == null)
                return;

            bool tuioActive = _tuioReceiver != null && _tuioReceiver.HasActiveTuioObject;
            if (tuioActive)
            {
                float deg = (_tuioReceiver.PrimaryObject.angleRadians * Mathf.Rad2Deg) % 360f;
                if (deg < 0f) deg += 360f;
                SetAngleDegrees(deg);

                if (enableTuioDwellConfirm)
                {
                    _dwellTimer += Time.deltaTime;
                    float progress = Mathf.Clamp01(_dwellTimer / Mathf.Max(0.25f, dwellConfirmSeconds));
                    _dwellProgressRing.Configure(0.32f, 0.36f, 0f, 360f * progress, 36);

                    if (!_dwellFiredForCurrentSlice && _dwellTimer >= dwellConfirmSeconds)
                    {
                        _dwellFiredForCurrentSlice = true;
                        ConfirmSlice(_highlightedIndex);
                    }
                }
            }
            else
            {
                _dwellTimer = 0f;
                _dwellFiredForCurrentSlice = false;
                if (_dwellProgressRing != null)
                    _dwellProgressRing.Configure(0.32f, 0.36f, 0f, 0f, 36);

                HandleFallbackInput();
            }
        }

        private void HandleFallbackInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                    StepSlice(-1);
                else if (kb.eKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                    StepSlice(1);
                else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    ConfirmSlice(_highlightedIndex);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 screenPos = mouse.position.ReadValue();
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_pieContainer, screenPos, null, out Vector2 localPt))
                {
                    float dist = localPt.magnitude;
                    if (dist > 95f && dist < 290f)
                    {
                        // Convert math angle (0 = right, CCW) to clockwise-from-top degrees
                        float degFromTop = 90f - Mathf.Atan2(localPt.y, localPt.x) * Mathf.Rad2Deg;
                        if (degFromTop < 0f) degFromTop += 360f;
                        SetAngleDegrees(degFromTop);
                    }
                }
            }
        }

        public void StepSlice(int delta)
        {
            int count = DefaultSlices.Length;
            int next = (_highlightedIndex + delta) % count;
            if (next < 0) next += count;
            float sliceSweep = 360f / count;
            SetAngleDegrees(next * sliceSweep + sliceSweep * 0.5f);
        }

        public void SetAngleDegrees(float clockwiseFromTopDeg)
        {
            float normalized = clockwiseFromTopDeg % 360f;
            if (normalized < 0f) normalized += 360f;

            _currentAngleDeg = normalized;
            if (_pointerNeedle != null)
                _pointerNeedle.localRotation = Quaternion.Euler(0f, 0f, -_currentAngleDeg);

            int idx = Mathf.FloorToInt(normalized / (360f / DefaultSlices.Length)) % DefaultSlices.Length;
            if (idx != _highlightedIndex)
                SetHighlightedSlice(idx);
        }

        public void SetHighlightedSlice(int index)
        {
            if (index < 0 || index >= DefaultSlices.Length)
                return;

            if (index != _highlightedIndex)
            {
                _highlightedIndex = index;
                _dwellTimer = 0f;
                _dwellFiredForCurrentSlice = false;
            }
            RefreshSliceVisuals();
        }

        public void ConfirmCurrentSlice() => ConfirmSlice(_highlightedIndex);

        private void ConfirmSlice(int index)
        {
            if (index < 0 || index >= DefaultSlices.Length)
                return;

            SliceDef def = DefaultSlices[index];
            if (def.CyclesNextGame)
                OnNextGameRequested?.Invoke();
            else
                OnSectionConfirmed?.Invoke(def.TargetSection);
        }

        private void RefreshSliceVisuals()
        {
            for (int i = 0; i < _sliceGraphics.Count; i++)
            {
                bool active = i == _highlightedIndex;
                _sliceGraphics[i].color = active ? MuseumTheme.PieSelected : MuseumTheme.PieNormal;
                if (i < _sliceLabels.Count)
                    _sliceLabels[i].color = active ? MuseumTheme.TextDark : MuseumTheme.TextPrimary;
            }

            if (_centerActionLabel != null && _highlightedIndex >= 0 && _highlightedIndex < DefaultSlices.Length)
            {
                string actText = LocalizationService.Get(DefaultSlices[_highlightedIndex].LocKey, _currentLang);
                MuseumTheme.ApplyLanguage(_centerActionLabel, actText, _currentLang, center: true);
            }
        }
    }
}
