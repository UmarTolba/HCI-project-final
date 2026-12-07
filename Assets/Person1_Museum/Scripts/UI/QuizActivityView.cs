using System;
using System.Collections.Generic;
using GameMuseum.Person1.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameMuseum.Person1.UI
{
    /// <summary>
    /// Houses three interactive museum modes required by Person 1:
    /// 1) Game/History Quiz
    /// 2) 3x3 Sliding Tile Puzzle
    /// 3) Hardware Generation Matching Activity
    /// </summary>
    public class QuizActivityView : MonoBehaviour
    {
        private enum SubMode { Quiz = 0, Puzzle = 1, Activity = 2 }

        private SubMode _subMode = SubMode.Quiz;
        private GameRecord _game;
        private MuseumLanguage _lang = MuseumLanguage.English;

        private TextMeshProUGUI _headerLabel;
        private TextMeshProUGUI _quizTabLabel, _puzzleTabLabel, _activityTabLabel;
        private UnityEngine.UI.Button _quizTabBtn, _puzzleTabBtn, _activityTabBtn;
        private RectTransform _quizPanel, _puzzlePanel, _activityPanel;

        // Quiz state
        private int _questionIdx;
        private int _quizScore;
        private bool _questionAnswered;
        private TextMeshProUGUI _quizPromptLabel, _quizFeedbackLabel, _quizNextBtnLabel, _quizResetBtnLabel;
        private readonly List<UnityEngine.UI.Button> _quizOptionButtons = new List<UnityEngine.UI.Button>();
        private readonly List<TextMeshProUGUI> _quizOptionLabels = new List<TextMeshProUGUI>();

        // 3x3 Puzzle state (0 = empty, 1..8 = tiles)
        private readonly int[] _tiles = new int[9];
        private int _puzzleMoves;
        private TextMeshProUGUI _puzzleStatusLabel, _puzzleShuffleLabel;
        private readonly List<UnityEngine.UI.Button> _tileButtons = new List<UnityEngine.UI.Button>();
        private readonly List<TextMeshProUGUI> _tileLabels = new List<TextMeshProUGUI>();

        // Hardware Activity state
        private int _actIdx;
        private int _actScore;
        private TextMeshProUGUI _actHeaderLabel, _actPromptLabel, _actFeedbackLabel;
        private readonly List<UnityEngine.UI.Button> _actButtons = new List<UnityEngine.UI.Button>();
        private readonly List<TextMeshProUGUI> _actBtnLabels = new List<TextMeshProUGUI>();

        private struct ActivityItem
        {
            public LocalizedText Feature;
            public string[] Choices;
            public int CorrectIndex;
        }

        private static readonly ActivityItem[] ActivityItems =
        {
            new ActivityItem
            {
                Feature = new LocalizedText("Impulse Triggers (dedicated vibration motors inside LT/RT)", "محفزات اهتزاز مستقلة داخل أزرار الكتف LT/RT"),
                Choices = new[] { "Xbox 360", "Xbox One", "PS3 DualShock 3" },
                CorrectIndex = 1
            },
            new ActivityItem
            {
                Feature = new LocalizedText("Motorized Adaptive Resistance Triggers & HD Voice-Coil Haptics", "مقاومة تكيفية ميكانيكية واهتزاز عالي الدقة"),
                Choices = new[] { "PS4 DualShock 4", "PS5 DualSense", "Switch 1 Joy-Con" },
                CorrectIndex = 1
            },
            new ActivityItem
            {
                Feature = new LocalizedText("Magnetic Snap Attachment & Optical Sensor Mode", "تثبيت مغناطيسي ومستشعر بصري"),
                Choices = new[] { "Switch 1 Joy-Cons", "Switch 2 Controllers", "Xbox 360" },
                CorrectIndex = 1
            }
        };

        public void Initialize(RectTransform root)
        {
            var card = MuseumTheme.CreatePanel("QuizActivityCard", root, MuseumTheme.PanelBase, false);
            MuseumTheme.StretchFill(card.rectTransform, 48f, 28f, 48f, 24f);

            _headerLabel = MuseumTheme.CreateLabel(
                "Header", card.rectTransform, "Interactive Quiz, Puzzle & Activity",
                MuseumTheme.FontHeading, MuseumTheme.AccentCyan, FontStyles.Bold);
            _headerLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.89f);
            _headerLabel.rectTransform.anchorMax = new Vector2(0.55f, 0.97f);
            _headerLabel.rectTransform.offsetMin = Vector2.zero;
            _headerLabel.rectTransform.offsetMax = Vector2.zero;

            // Sub-mode tabs
            _quizTabBtn = CreateSubTab(card.rectTransform, "QuizTab", 0.54f, 0.67f, SubMode.Quiz, out _quizTabLabel);
            _puzzleTabBtn = CreateSubTab(card.rectTransform, "PuzzleTab", 0.68f, 0.82f, SubMode.Puzzle, out _puzzleTabLabel);
            _activityTabBtn = CreateSubTab(card.rectTransform, "ActivityTab", 0.83f, 0.97f, SubMode.Activity, out _activityTabLabel);

            _quizPanel = MuseumTheme.CreateRect("QuizPanel", card.rectTransform);
            MuseumTheme.StretchFill(_quizPanel, 28f, 24f, 28f, 92f);
            BuildQuizPanel(_quizPanel);

            _puzzlePanel = MuseumTheme.CreateRect("PuzzlePanel", card.rectTransform);
            MuseumTheme.StretchFill(_puzzlePanel, 28f, 24f, 28f, 92f);
            BuildPuzzlePanel(_puzzlePanel);

            _activityPanel = MuseumTheme.CreateRect("ActivityPanel", card.rectTransform);
            MuseumTheme.StretchFill(_activityPanel, 28f, 24f, 28f, 92f);
            BuildActivityPanel(_activityPanel);

            ResetPuzzleSolved();
            ShufflePuzzle(18);
            SwitchSubMode(SubMode.Quiz);
        }

        private UnityEngine.UI.Button CreateSubTab(Transform parent, string name, float xMin, float xMax, SubMode target, out TextMeshProUGUI lbl)
        {
            UnityEngine.UI.Button btn = MuseumTheme.CreateButton(
                name, parent, name, MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out lbl);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, 0.89f);
            rt.anchorMax = new Vector2(xMax, 0.96f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            btn.onClick.AddListener(() => SwitchSubMode(target));
            return btn;
        }

        private void BuildQuizPanel(RectTransform parent)
        {
            _quizPromptLabel = MuseumTheme.CreateLabel(
                "Prompt", parent, "Question...",
                MuseumTheme.FontHeading, MuseumTheme.TextPrimary, FontStyles.Bold);
            _quizPromptLabel.rectTransform.anchorMin = new Vector2(0.02f, 0.72f);
            _quizPromptLabel.rectTransform.anchorMax = new Vector2(0.98f, 0.95f);
            _quizPromptLabel.rectTransform.offsetMin = Vector2.zero;
            _quizPromptLabel.rectTransform.offsetMax = Vector2.zero;

            _quizOptionButtons.Clear();
            _quizOptionLabels.Clear();
            for (int i = 0; i < 3; i++)
            {
                int optIdx = i;
                float yMax = 0.68f - i * 0.16f;
                float yMin = yMax - 0.13f;
                UnityEngine.UI.Button optBtn = MuseumTheme.CreateButton(
                    $"QuizOption_{i}", parent, $"Option {i + 1}",
                    MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontLabel, out TextMeshProUGUI lbl);
                RectTransform rt = optBtn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.04f, yMin);
                rt.anchorMax = new Vector2(0.96f, yMax);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                optBtn.onClick.AddListener(() => AnswerQuiz(optIdx));
                _quizOptionButtons.Add(optBtn);
                _quizOptionLabels.Add(lbl);
            }

            _quizFeedbackLabel = MuseumTheme.CreateLabel(
                "Feedback", parent, string.Empty,
                MuseumTheme.FontLabel, MuseumTheme.AccentAmber, FontStyles.Bold);
            _quizFeedbackLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.12f);
            _quizFeedbackLabel.rectTransform.anchorMax = new Vector2(0.62f, 0.22f);
            _quizFeedbackLabel.rectTransform.offsetMin = Vector2.zero;
            _quizFeedbackLabel.rectTransform.offsetMax = Vector2.zero;

            UnityEngine.UI.Button nextBtn = MuseumTheme.CreateButton(
                "NextQuestionBtn", parent, "Next Question",
                MuseumTheme.AccentCyan, MuseumTheme.TextDark, MuseumTheme.FontBody, out _quizNextBtnLabel);
            RectTransform nRt = nextBtn.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.64f, 0.04f);
            nRt.anchorMax = new Vector2(0.81f, 0.15f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;
            nextBtn.onClick.AddListener(NextQuestion);

            UnityEngine.UI.Button resetBtn = MuseumTheme.CreateButton(
                "ResetQuizBtn", parent, "Restart",
                MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontBody, out _quizResetBtnLabel);
            RectTransform rRt = resetBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.82f, 0.04f);
            rRt.anchorMax = new Vector2(0.96f, 0.15f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;
            resetBtn.onClick.AddListener(ResetQuiz);
        }

        private void BuildPuzzlePanel(RectTransform parent)
        {
            _puzzleStatusLabel = MuseumTheme.CreateLabel(
                "PuzzleStatus", parent, "Order tiles 1 to 8 by clicking adjacent tiles.",
                MuseumTheme.FontLabel, MuseumTheme.TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            _puzzleStatusLabel.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            _puzzleStatusLabel.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            _puzzleStatusLabel.rectTransform.offsetMin = Vector2.zero;
            _puzzleStatusLabel.rectTransform.offsetMax = Vector2.zero;

            RectTransform gridRt = MuseumTheme.CreateRect("PuzzleGrid", parent);
            gridRt.anchorMin = new Vector2(0.5f, 0.5f);
            gridRt.anchorMax = new Vector2(0.5f, 0.5f);
            gridRt.pivot = new Vector2(0.5f, 0.5f);
            gridRt.anchoredPosition = new Vector2(0f, -10f);
            gridRt.sizeDelta = new Vector2(390f, 390f);

            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(122f, 122f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            _tileButtons.Clear();
            _tileLabels.Clear();
            for (int i = 0; i < 9; i++)
            {
                int cell = i;
                UnityEngine.UI.Button tileBtn = MuseumTheme.CreateButton(
                    $"Tile_{i}", gridRt, $"{i + 1}",
                    MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontDisplay, out TextMeshProUGUI lbl);
                tileBtn.onClick.AddListener(() => TryMoveTile(cell));
                _tileButtons.Add(tileBtn);
                _tileLabels.Add(lbl);
            }

            UnityEngine.UI.Button shuffleBtn = MuseumTheme.CreateButton(
                "ShufflePuzzleBtn", parent, "Shuffle Tiles",
                MuseumTheme.AccentAmber, MuseumTheme.TextDark, MuseumTheme.FontBody, out _puzzleShuffleLabel);
            RectTransform sRt = shuffleBtn.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.38f, 0.02f);
            sRt.anchorMax = new Vector2(0.62f, 0.12f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            shuffleBtn.onClick.AddListener(() => ShufflePuzzle(24));
        }

        private void BuildActivityPanel(RectTransform parent)
        {
            _actHeaderLabel = MuseumTheme.CreateLabel(
                "ActivityHeader", parent, "Match hardware feature to console generation:",
                MuseumTheme.FontLabel, MuseumTheme.AccentAmber, FontStyles.Bold);
            _actHeaderLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.80f);
            _actHeaderLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.94f);
            _actHeaderLabel.rectTransform.offsetMin = Vector2.zero;
            _actHeaderLabel.rectTransform.offsetMax = Vector2.zero;

            _actPromptLabel = MuseumTheme.CreateLabel(
                "ActivityPrompt", parent, "---",
                MuseumTheme.FontHeading, MuseumTheme.TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            _actPromptLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.56f);
            _actPromptLabel.rectTransform.anchorMax = new Vector2(0.96f, 0.78f);
            _actPromptLabel.rectTransform.offsetMin = Vector2.zero;
            _actPromptLabel.rectTransform.offsetMax = Vector2.zero;

            _actButtons.Clear();
            _actBtnLabels.Clear();
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xMin = 0.04f + i * 0.32f;
                float xMax = xMin + 0.28f;
                UnityEngine.UI.Button btn = MuseumTheme.CreateButton(
                    $"ActChoice_{i}", parent, "Choice",
                    MuseumTheme.PanelElevated, MuseumTheme.TextPrimary, MuseumTheme.FontLabel, out TextMeshProUGUI lbl);
                RectTransform rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(xMin, 0.28f);
                rt.anchorMax = new Vector2(xMax, 0.48f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                btn.onClick.AddListener(() => AnswerActivity(idx));
                _actButtons.Add(btn);
                _actBtnLabels.Add(lbl);
            }

            _actFeedbackLabel = MuseumTheme.CreateLabel(
                "ActFeedback", parent, string.Empty,
                MuseumTheme.FontLabel, MuseumTheme.AccentCyan, FontStyles.Bold, TextAlignmentOptions.Center);
            _actFeedbackLabel.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
            _actFeedbackLabel.rectTransform.anchorMax = new Vector2(0.96f, 0.22f);
            _actFeedbackLabel.rectTransform.offsetMin = Vector2.zero;
            _actFeedbackLabel.rectTransform.offsetMax = Vector2.zero;
        }

        public void SetData(GameRecord game, MuseumLanguage lang)
        {
            bool gameChanged = _game != game;
            _game = game;
            _lang = lang;
            if (gameChanged)
            {
                _questionIdx = 0;
                _quizScore = 0;
                _questionAnswered = false;
            }
            Refresh();
        }

        private void SwitchSubMode(SubMode mode)
        {
            _subMode = mode;
            if (_quizPanel != null) _quizPanel.gameObject.SetActive(mode == SubMode.Quiz);
            if (_puzzlePanel != null) _puzzlePanel.gameObject.SetActive(mode == SubMode.Puzzle);
            if (_activityPanel != null) _activityPanel.gameObject.SetActive(mode == SubMode.Activity);
            Refresh();
        }

        public void Refresh()
        {
            if (_headerLabel == null)
                return;

            MuseumTheme.ApplyLanguage(_headerLabel, LocalizationService.Get("qpa.header", _lang), _lang);
            MuseumTheme.ApplyLanguage(_quizTabLabel, LocalizationService.Get("qpa.tab_quiz", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_puzzleTabLabel, LocalizationService.Get("qpa.tab_puzzle", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_activityTabLabel, LocalizationService.Get("qpa.tab_activity", _lang), _lang, center: true);

            StyleSubTab(_quizTabBtn, _quizTabLabel, _subMode == SubMode.Quiz);
            StyleSubTab(_puzzleTabBtn, _puzzleTabLabel, _subMode == SubMode.Puzzle);
            StyleSubTab(_activityTabBtn, _activityTabLabel, _subMode == SubMode.Activity);
            MuseumTheme.ApplyLanguage(_quizNextBtnLabel, LocalizationService.Get("qpa.next_q", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_quizResetBtnLabel, LocalizationService.Get("qpa.reset_q", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_puzzleShuffleLabel, LocalizationService.Get("qpa.shuffle", _lang), _lang, center: true);
            MuseumTheme.ApplyLanguage(_actHeaderLabel, LocalizationService.Get("qpa.activity_prompt", _lang), _lang);

            RefreshQuiz();
            RefreshPuzzle();
            RefreshActivity();
        }

        private static void StyleSubTab(UnityEngine.UI.Button btn, TextMeshProUGUI lbl, bool active)
        {
            if (btn != null)
                btn.GetComponent<UnityEngine.UI.Image>().color = active ? MuseumTheme.AccentCyan : MuseumTheme.PanelElevated;
            if (lbl != null)
                lbl.color = active ? MuseumTheme.TextDark : MuseumTheme.TextPrimary;
        }

        private void RefreshQuiz()
        {
            if (_game == null || _game.quizQuestions == null || _game.quizQuestions.Length == 0)
            {
                MuseumTheme.ApplyLanguage(_quizPromptLabel, "No quiz questions available for this exhibit.", _lang);
                return;
            }

            _questionIdx = Mathf.Clamp(_questionIdx, 0, _game.quizQuestions.Length - 1);
            QuizQuestionRecord q = _game.quizQuestions[_questionIdx];
            string prefix = $"({_questionIdx + 1}/{_game.quizQuestions.Length}) ";
            MuseumTheme.ApplyLanguage(_quizPromptLabel, prefix + q.question.Get(_lang), _lang);

            for (int i = 0; i < _quizOptionButtons.Count; i++)
            {
                bool hasOpt = q.options != null && i < q.options.Length;
                _quizOptionButtons[i].gameObject.SetActive(hasOpt);
                if (hasOpt)
                {
                    MuseumTheme.ApplyLanguage(_quizOptionLabels[i], q.options[i].Get(_lang), _lang, center: true);
                    if (!_questionAnswered)
                        _quizOptionButtons[i].GetComponent<UnityEngine.UI.Image>().color = MuseumTheme.PanelElevated;
                }
            }

            if (!_questionAnswered)
                _quizFeedbackLabel.text = $"Score: {_quizScore}/{_game.quizQuestions.Length}";
        }

        private void AnswerQuiz(int chosen)
        {
            if (_game == null || _game.quizQuestions == null || _questionAnswered)
                return;

            QuizQuestionRecord q = _game.quizQuestions[_questionIdx];
            _questionAnswered = true;
            bool correct = chosen == q.correctIndex;
            if (correct)
                _quizScore++;

            for (int i = 0; i < _quizOptionButtons.Count; i++)
            {
                var img = _quizOptionButtons[i].GetComponent<UnityEngine.UI.Image>();
                if (i == q.correctIndex)
                    img.color = MuseumTheme.AccentGreen;
                else if (i == chosen)
                    img.color = MuseumTheme.AccentRose;
            }

            string msg = correct
                ? (_lang == MuseumLanguage.Arabic ? $"إجابة صحيحة! النتيجة: {_quizScore}" : $"Correct! Score: {_quizScore}/{_game.quizQuestions.Length}")
                : (_lang == MuseumLanguage.Arabic ? $"إجابة غير صحيحة. النتيجة: {_quizScore}" : $"Not quite. Score: {_quizScore}/{_game.quizQuestions.Length}");
            MuseumTheme.ApplyLanguage(_quizFeedbackLabel, msg, _lang);
        }

        private void NextQuestion()
        {
            if (_game == null || _game.quizQuestions == null || _game.quizQuestions.Length == 0)
                return;
            _questionIdx = (_questionIdx + 1) % _game.quizQuestions.Length;
            _questionAnswered = false;
            RefreshQuiz();
        }

        private void ResetQuiz()
        {
            _questionIdx = 0;
            _quizScore = 0;
            _questionAnswered = false;
            RefreshQuiz();
        }

        private void ResetPuzzleSolved()
        {
            for (int i = 0; i < 8; i++)
                _tiles[i] = i + 1;
            _tiles[8] = 0;
            _puzzleMoves = 0;
        }

        public void ShufflePuzzle(int randomSteps)
        {
            ResetPuzzleSolved();
            var rng = new System.Random();
            int empty = 8;
            int prev = -1;
            for (int s = 0; s < randomSteps; s++)
            {
                List<int> neighbors = GetNeighbors(empty);
                neighbors.Remove(prev);
                int pick = neighbors[rng.Next(neighbors.Count)];
                _tiles[empty] = _tiles[pick];
                _tiles[pick] = 0;
                prev = empty;
                empty = pick;
            }
            _puzzleMoves = 0;
            RefreshPuzzle();
        }

        public void TryMoveTile(int cellIndex)
        {
            int empty = Array.IndexOf(_tiles, 0);
            if (!AreAdjacent(cellIndex, empty))
                return;

            _tiles[empty] = _tiles[cellIndex];
            _tiles[cellIndex] = 0;
            _puzzleMoves++;
            RefreshPuzzle();
        }

        private bool IsPuzzleSolved()
        {
            for (int i = 0; i < 8; i++)
            {
                if (_tiles[i] != i + 1)
                    return false;
            }
            return _tiles[8] == 0;
        }

        private void RefreshPuzzle()
        {
            if (_tileButtons.Count < 9)
                return;

            bool solved = IsPuzzleSolved();
            for (int i = 0; i < 9; i++)
            {
                int val = _tiles[i];
                bool isEmpty = val == 0;
                _tileButtons[i].interactable = !isEmpty;
                _tileButtons[i].GetComponent<UnityEngine.UI.Image>().color = isEmpty
                    ? MuseumTheme.BgDeep
                    : (solved ? MuseumTheme.AccentGreen : MuseumTheme.PanelElevated);
                _tileLabels[i].text = isEmpty ? string.Empty : val.ToString();
            }

            string status = solved
                ? $"{LocalizationService.Get("qpa.puzzle_solved", _lang)} ({_puzzleMoves})"
                : (_lang == MuseumLanguage.Arabic
                    ? $"رتّب الأرقام ١-٨ • الحركات: {_puzzleMoves}"
                    : $"Order tiles 1–8 • Moves: {_puzzleMoves}");
            MuseumTheme.ApplyLanguage(_puzzleStatusLabel, status, _lang, center: true);
        }

        private void RefreshActivity()
        {
            if (_actPromptLabel == null)
                return;
            ActivityItem item = ActivityItems[_actIdx % ActivityItems.Length];
            MuseumTheme.ApplyLanguage(_actPromptLabel, item.Feature.Get(_lang), _lang, center: true);

            for (int i = 0; i < _actButtons.Count && i < item.Choices.Length; i++)
            {
                _actBtnLabels[i].text = item.Choices[i];
                _actButtons[i].GetComponent<UnityEngine.UI.Image>().color = MuseumTheme.PanelElevated;
            }
        }

        private void AnswerActivity(int chosen)
        {
            ActivityItem item = ActivityItems[_actIdx % ActivityItems.Length];
            bool ok = chosen == item.CorrectIndex;
            if (ok) _actScore++;
            string fb = ok
                ? (_lang == MuseumLanguage.Arabic ? $"أحسنت! النقاط: {_actScore}" : $"Match Confirmed! Score: {_actScore}")
                : (_lang == MuseumLanguage.Arabic ? $"الصحيح هو {item.Choices[item.CorrectIndex]}" : $"Correct answer: {item.Choices[item.CorrectIndex]}");
            MuseumTheme.ApplyLanguage(_actFeedbackLabel, fb, _lang, center: true);

            _actIdx = (_actIdx + 1) % ActivityItems.Length;
            RefreshActivity();
        }

        private static bool AreAdjacent(int a, int b)
        {
            int ra = a / 3, ca = a % 3;
            int rb = b / 3, cb = b % 3;
            return Mathf.Abs(ra - rb) + Mathf.Abs(ca - cb) == 1;
        }

        private static List<int> GetNeighbors(int idx)
        {
            var list = new List<int>(4);
            int r = idx / 3, c = idx % 3;
            if (r > 0) list.Add((r - 1) * 3 + c);
            if (r < 2) list.Add((r + 1) * 3 + c);
            if (c > 0) list.Add(r * 3 + (c - 1));
            if (c < 2) list.Add(r * 3 + (c + 1));
            return list;
        }
    }
}
