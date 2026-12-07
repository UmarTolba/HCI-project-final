using System.IO;
using GameMuseum.Person1.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Handles trailer and ~50-second educational gaming-history video playback via Unity's VideoPlayer + RenderTexture.
    /// Gracefully shows a status prompt if the media file has not yet been placed in StreamingAssets.
    /// </summary>
    public class VideoTrailerView : MonoBehaviour
    {
        private TextMeshProUGUI _headerLabel;
        private TextMeshProUGUI _clipTitleLabel;
        private TextMeshProUGUI _statusLabel;
        private TextMeshProUGUI _timeLabel;
        private TextMeshProUGUI _trailerBtnLabel;
        private TextMeshProUGUI _eduBtnLabel;
        private UnityEngine.UI.Button _trailerModeBtn;
        private UnityEngine.UI.Button _eduModeBtn;
        private TextMeshProUGUI _playBtnLabel;
        private TextMeshProUGUI _restartBtnLabel;
        private TextMeshProUGUI _muteBtnLabel;

        private RawImage _videoSurface;
        private Slider _progressSlider;
        private VideoPlayer _videoPlayer;
        private RenderTexture _renderTexture;

        private GameRecord _game;
        private MuseumLanguage _lang = MuseumLanguage.English;
        private bool _isEduMode;
        private bool _hasValidClip;

        public void Initialize(RectTransform root)
        {
            var card = MuseumTheme.CreatePanel("VideoCard", root, MuseumTheme.PanelBase, false);
            MuseumTheme.StretchFill(card.rectTransform, 48f, 28f, 48f, 24f);

            _headerLabel = MuseumTheme.CreateLabel(
                "Header", card.rectTransform, "Trailer & 50s Educational Video",
                MuseumTheme.FontHeading, MuseumTheme.AccentCyan, FontStyles.Bold);
            _headerLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.89f);
            _headerLabel.rectTransform.anchorMax = new Vector2(0.60f, 0.97f);
            _headerLabel.rectTransform.offsetMin = Vector2.zero;
            _headerLabel.rectTransform.offsetMax = Vector2.zero;

            // Mode switch buttons (Trailer vs 50s Educational Video)
            _trailerModeBtn = MuseumTheme.CreateButton(
                "TrailerModeBtn", card.rectTransform, "Game Trailer",
                MuseumTheme.AccentCyan, MuseumTheme.TextDark, MuseumTheme.FontBody, out _trailerBtnLabel);
            RectTransform tRt = _trailerModeBtn.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.60f, 0.89f);
            tRt.anchorMax = new Vector2(0.77f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            _trailerModeBtn.onClick.AddListener(() => SelectMode(false));

            _eduModeBtn = MuseumTheme.CreateButton(
                "EduModeBtn", card.rectTransform, "50s History Video",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out _eduBtnLabel);
            RectTransform eRt = _eduModeBtn.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.78f, 0.89f);
            eRt.anchorMax = new Vector2(0.97f, 0.96f);
            eRt.offsetMin = Vector2.zero;
            eRt.offsetMax = Vector2.zero;
            _eduModeBtn.onClick.AddListener(() => SelectMode(true));

            _clipTitleLabel = MuseumTheme.CreateLabel(
                "ClipTitle", card.rectTransform, "---",
                MuseumTheme.FontLabel, MuseumTheme.AccentAmber, FontStyles.Bold);
            _clipTitleLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.82f);
            _clipTitleLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.88f);
            _clipTitleLabel.rectTransform.offsetMin = Vector2.zero;
            _clipTitleLabel.rectTransform.offsetMax = Vector2.zero;

            // Video viewport
            var surfacePanel = MuseumTheme.CreatePanel("VideoViewport", card.rectTransform, MuseumTheme.BgDeep, false);
            surfacePanel.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
            surfacePanel.rectTransform.anchorMax = new Vector2(0.95f, 0.81f);
            surfacePanel.rectTransform.offsetMin = Vector2.zero;
            surfacePanel.rectTransform.offsetMax = Vector2.zero;

            RectTransform rawRt = MuseumTheme.CreateRect("VideoSurface", surfacePanel.rectTransform);
            MuseumTheme.StretchFill(rawRt, 8f, 8f, 8f, 8f);
            _videoSurface = rawRt.gameObject.AddComponent<RawImage>();
            _videoSurface.color = Color.white;

            _statusLabel = MuseumTheme.CreateLabel(
                "VideoStatusOverlay", surfacePanel.rectTransform, string.Empty,
                MuseumTheme.FontLabel, MuseumTheme.TextPrimary, FontStyles.Normal, TextAlignmentOptions.Center);
            MuseumTheme.StretchFill(_statusLabel.rectTransform, 40f, 40f, 40f, 40f);

            // Progress bar
            _progressSlider = CreateProgressBar(card.rectTransform);

            _timeLabel = MuseumTheme.CreateLabel(
                "TimeLabel", card.rectTransform, "00:00 / 00:00",
                MuseumTheme.FontCaption, MuseumTheme.TextSecondary, FontStyles.Bold, TextAlignmentOptions.Right);
            _timeLabel.rectTransform.anchorMin = new Vector2(0.80f, 0.12f);
            _timeLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.18f);
            _timeLabel.rectTransform.offsetMin = Vector2.zero;
            _timeLabel.rectTransform.offsetMax = Vector2.zero;

            // Transport buttons
            UnityEngine.UI.Button playBtn = MuseumTheme.CreateButton(
                "PlayPauseBtn", card.rectTransform, "Play",
                MuseumTheme.AccentGreen, MuseumTheme.TextDark, MuseumTheme.FontBody, out _playBtnLabel);
            RectTransform pRt = playBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.05f, 0.04f);
            pRt.anchorMax = new Vector2(0.22f, 0.11f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;
            playBtn.onClick.AddListener(TogglePlayPause);

            UnityEngine.UI.Button restartBtn = MuseumTheme.CreateButton(
                "RestartBtn", card.rectTransform, "Restart",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out _restartBtnLabel);
            RectTransform rRt = restartBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.24f, 0.04f);
            rRt.anchorMax = new Vector2(0.40f, 0.11f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;
            restartBtn.onClick.AddListener(RestartVideo);

            UnityEngine.UI.Button muteBtn = MuseumTheme.CreateButton(
                "MuteBtn", card.rectTransform, "Audio: ON",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out _muteBtnLabel);
            RectTransform mRt = muteBtn.GetComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.42f, 0.04f);
            mRt.anchorMax = new Vector2(0.58f, 0.11f);
            mRt.offsetMin = Vector2.zero;
            mRt.offsetMax = Vector2.zero;
            muteBtn.onClick.AddListener(ToggleMute);

            // VideoPlayer component + RenderTexture
            _renderTexture = new RenderTexture(1280, 720, 0);
            _renderTexture.name = "MuseumVideoRT";
            _videoSurface.texture = _renderTexture;

            _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _renderTexture;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            _videoPlayer.errorReceived += (_, err) =>
            {
                _hasValidClip = false;
                if (_statusLabel != null)
                {
                    _statusLabel.gameObject.SetActive(true);
                    MuseumTheme.ApplyLanguage(_statusLabel, err, _lang, center: true);
                }
            };
        }

        private Slider CreateProgressBar(Transform parent)
        {
            RectTransform sliderRt = MuseumTheme.CreateRect("VideoProgress", parent);
            sliderRt.anchorMin = new Vector2(0.05f, 0.13f);
            sliderRt.anchorMax = new Vector2(0.78f, 0.17f);
            sliderRt.offsetMin = Vector2.zero;
            sliderRt.offsetMax = Vector2.zero;

            var bg = sliderRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.color = MuseumTheme.PanelElevated;

            RectTransform fillArea = MuseumTheme.CreateRect("FillArea", sliderRt);
            MuseumTheme.StretchFill(fillArea);
            RectTransform fill = MuseumTheme.CreateRect("Fill", fillArea);
            MuseumTheme.StretchFill(fill);
            var fillImg = fill.gameObject.AddComponent<UnityEngine.UI.Image>();
            fillImg.color = MuseumTheme.AccentCyan;

            var slider = sliderRt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = false;
            return slider;
        }

        public void SetData(GameRecord game, MuseumLanguage lang)
        {
            _game = game;
            _lang = lang;
            LoadSelectedClip();
            RefreshLabels();
        }

        public void StopPlayback()
        {
            if (_videoPlayer != null && _videoPlayer.isPlaying)
                _videoPlayer.Pause();
            RefreshLabels();
        }

        private void SelectMode(bool eduMode)
        {
            _isEduMode = eduMode;
            LoadSelectedClip();
            RefreshLabels();
        }

        private void LoadSelectedClip()
        {
            if (_videoPlayer == null || _game == null)
                return;

            _videoPlayer.Stop();
            string relPath = _isEduMode ? _game.educationalVideoPath : _game.trailerPath;
            string fullPath = string.IsNullOrEmpty(relPath)
                ? string.Empty
                : Path.Combine(Application.streamingAssetsPath, relPath);

            if (!string.IsNullOrEmpty(fullPath) && File.Exists(fullPath))
            {
                _hasValidClip = true;
                _videoPlayer.source = VideoSource.Url;
                _videoPlayer.url = "file://" + fullPath;
                _videoPlayer.Prepare();
                _videoSurface.color = Color.white;
                _statusLabel.gameObject.SetActive(false);
            }
            else
            {
                _hasValidClip = false;
                _videoSurface.color = new Color(0.08f, 0.11f, 0.18f, 1f);
                _statusLabel.gameObject.SetActive(true);
                string msg = $"{LocalizationService.Get("video.missing_clip", _lang)}\n\nExpected: StreamingAssets/{relPath}";
                MuseumTheme.ApplyLanguage(_statusLabel, msg, _lang, center: true);
            }
        }

        public void TogglePlayPause()
        {
            if (!_hasValidClip || _videoPlayer == null)
                return;

            if (_videoPlayer.isPlaying)
                _videoPlayer.Pause();
            else
                _videoPlayer.Play();
            RefreshLabels();
        }

        public void RestartVideo()
        {
            if (!_hasValidClip || _videoPlayer == null)
                return;

            _videoPlayer.time = 0;
            _videoPlayer.Play();
            RefreshLabels();
        }

        private void ToggleMute()
        {
            if (_videoPlayer == null)
                return;
            bool muted = !_videoPlayer.GetDirectAudioMute(0);
            _videoPlayer.SetDirectAudioMute(0, muted);
            RefreshLabels();
        }

        public void RefreshLabels()
        {
            if (_headerLabel == null)
                return;

            MuseumTheme.ApplyLanguage(_headerLabel, LocalizationService.Get("video.header", _lang), _lang);
            MuseumTheme.ApplyLanguage(_trailerBtnLabel, LocalizationService.Get("video.mode_trailer", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_eduBtnLabel, LocalizationService.Get("video.mode_edu", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_restartBtnLabel, LocalizationService.Get("video.restart", _lang), _lang, center: true);

            if (_trailerModeBtn != null)
                _trailerModeBtn.GetComponent<UnityEngine.UI.Image>().color = !_isEduMode ? MuseumTheme.AccentCyan : MuseumTheme.PanelElevated;
            if (_trailerBtnLabel != null)
                _trailerBtnLabel.color = !_isEduMode ? MuseumTheme.TextDark : MuseumTheme.TextPrimary;
            if (_eduModeBtn != null)
                _eduModeBtn.GetComponent<UnityEngine.UI.Image>().color = _isEduMode ? MuseumTheme.AccentCyan : MuseumTheme.PanelElevated;
            if (_eduBtnLabel != null)
                _eduBtnLabel.color = _isEduMode ? MuseumTheme.TextDark : MuseumTheme.TextPrimary;

            bool playing = _videoPlayer != null && _videoPlayer.isPlaying;
            MuseumTheme.ApplyLanguage(_playBtnLabel, LocalizationService.Get(playing ? "video.pause" : "video.play", _lang), _lang, center: true);

            bool muted = _videoPlayer != null && _videoPlayer.GetDirectAudioMute(0);
            _muteBtnLabel.text = muted ? "Audio: OFF" : "Audio: ON";

            if (_game != null)
            {
                string modeName = LocalizationService.Get(_isEduMode ? "video.mode_edu" : "video.mode_trailer", _lang);
                MuseumTheme.ApplyLanguage(_clipTitleLabel, $"{_game.title.Get(_lang)} — {modeName}", _lang);
            }
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy || _videoPlayer == null || _progressSlider == null)
                return;

            double len = _videoPlayer.length;
            double cur = _videoPlayer.time;
            _progressSlider.value = len > 0.01 ? (float)(cur / len) : 0f;

            if (_timeLabel != null)
                _timeLabel.text = $"{FormatSeconds(cur)} / {FormatSeconds(len)}";
        }

        private static string FormatSeconds(double sec)
        {
            if (sec <= 0 || double.IsNaN(sec))
                return "00:00";
            int total = Mathf.FloorToInt((float)sec);
            return $"{total / 60:00}:{total % 60:00}";
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }
        }
    }
}
