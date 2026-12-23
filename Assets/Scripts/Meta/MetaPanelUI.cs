using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoShade
{
    /// <summary>
    /// Shared Achievement & Leaderboard panel with Fade Slide In motion.
    /// Used in both MainMenu (orange top-right toggle) and EndScreen (red top-right toggle).
    /// Layout:
    /// - Translucent dark section (right half) with diagonal Fade Slide In.
    /// - Top tabs: "Thành Tựu" | "Thành Tích"
    /// - ScrollRect with vertical Scrollbar
    /// - Bottom filter bar (Leaderboard tab only): "Tổng" + yellow buttons M1..M5
    /// </summary>
    public class MetaPanelUI : MonoBehaviour
    {
        public bool isEndScreen = false;
        public float slideDuration = 0.28f;

        RectTransform _panelRt;
        CanvasGroup _panelCg;
        Button _toggleBtn;
        Image _toggleIconImg;
        TMP_Text _toggleLabel;
        Button _tabAchBtn;
        Button _tabLbBtn;
        Image _tabAchBg;
        Image _tabLbBg;
        TMP_Text _headerCount;
        RectTransform _contentRt;
        GameObject _filterBar;
        Button[] _filterBtns; // 0 = Tổng, 1..5 = M1..M5
        ScrollRect _scrollRect;

        // Detail modal (click achievement row to open, click backdrop outside to close)
        GameObject _modalBackdrop;
        Image _modalIcon;
        Image _modalFrame;
        TMP_Text _modalTier;
        TMP_Text _modalTitle;
        TMP_Text _modalDesc;
        TMP_Text _modalStatus;

        // Record edit-name modal (click any leaderboard row to open, click backdrop outside to close)
        GameObject _recModalBackdrop;
        TMP_Text _recModalHeader;
        TMP_Text _recModalStats;
        TMP_InputField _recNameInput;
        int _editingRunNumber;

        bool _isOpen;
        bool _showingLeaderboard;
        int _levelFilter; // 0 = Overall, 1..5 = Level 1..5
        Coroutine _animRoutine;
        TMP_FontAsset _font;

        readonly Vector2 _shownPos = new Vector2(-44f, -108f);
        readonly Vector2 _hiddenPos = new Vector2(180f, 36f);

        static readonly Color BgDark = new Color(0.08f, 0.09f, 0.14f, 0.84f);
        static readonly Color CardBg = new Color(0.14f, 0.16f, 0.22f, 0.88f);
        static readonly Color CardLockedBg = new Color(0.09f, 0.10f, 0.13f, 0.72f);
        static readonly Color TabActive = new Color(0.60f, 0.42f, 0.82f, 0.95f);
        static readonly Color TabInactive = new Color(0.22f, 0.24f, 0.32f, 0.85f);
        static readonly Color FilterActive = new Color(0.95f, 0.82f, 0.30f, 0.98f);
        static readonly Color FilterInactive = new Color(0.28f, 0.29f, 0.34f, 0.88f);
        static readonly Color MenuToggleCol = new Color(0.94f, 0.56f, 0.24f, 0.95f);
        static readonly Color EndToggleCol = new Color(0.86f, 0.26f, 0.26f, 0.95f);

        public static MetaPanelUI AttachToCanvas(Canvas canvas, bool isEnd)
        {
            if (!canvas) return null;
            var existing = canvas.GetComponentInChildren<MetaPanelUI>(true);
            if (existing) return existing;
            var go = new GameObject("MetaPanelController", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var ui = go.AddComponent<MetaPanelUI>();
            ui.isEndScreen = isEnd;
            return ui;
        }

        void Start()
        {
            AchievementService.EnsureInitialized();
            _font = AchievementToastUI.FindProjectFont();
            BuildUI();
            AchievementService.OnUnlocked += OnMetaChanged;
            LeaderboardService.OnChanged += OnLeaderboardChanged;
            RefreshContent();
        }

        void OnDestroy()
        {
            AchievementService.OnUnlocked -= OnMetaChanged;
            LeaderboardService.OnChanged -= OnLeaderboardChanged;
        }

        void OnMetaChanged(AchievementDef _) { if (_isOpen && !_showingLeaderboard) RefreshContent(); }
        void OnLeaderboardChanged() { if (_isOpen && _showingLeaderboard) RefreshContent(); }

        public void TogglePanel()
        {
            SetOpen(!_isOpen);
        }

        public void SetOpen(bool open)
        {
            _isOpen = open;
            if (!open)
            {
                if (_modalBackdrop) _modalBackdrop.SetActive(false);
                if (_recModalBackdrop) _recModalBackdrop.SetActive(false);
            }
            if (_toggleBtn)
            {
                var bg = _toggleBtn.GetComponent<Image>();
                if (bg) bg.color = open ? (isEndScreen ? EndToggleCol : new Color(0.18f, 0.20f, 0.28f, 0.88f)) : new Color(0f, 0f, 0f, 0f);
            }
            if (_toggleIconImg) _toggleIconImg.gameObject.SetActive(!open);
            if (_toggleLabel)
            {
                _toggleLabel.gameObject.SetActive(open);
                _toggleLabel.text = "X";
            }
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            if (open)
            {
                RefreshContent();
                _panelRt.gameObject.SetActive(true);
            }
            _animRoutine = StartCoroutine(AnimatePanel(open));
        }

        public void SelectTab(bool leaderboard)
        {
            _showingLeaderboard = leaderboard;
            RefreshContent();
        }

        public void SelectLevelFilter(int levelIdx)
        {
            _levelFilter = Mathf.Clamp(levelIdx, 0, 5);
            RefreshContent();
        }

        IEnumerator AnimatePanel(bool open)
        {
            float startA = _panelCg.alpha;
            float endA = open ? 1f : 0f;
            Vector2 startP = _panelRt.anchoredPosition;
            Vector2 endP = open ? _shownPos : _hiddenPos;
            _panelCg.interactable = open;
            _panelCg.blocksRaycasts = open;

            float t = 0f;
            float dur = Mathf.Max(0.08f, slideDuration);
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                _panelCg.alpha = Mathf.Lerp(startA, endA, e);
                _panelRt.anchoredPosition = Vector2.Lerp(startP, endP, e);
                yield return null;
            }
            _panelCg.alpha = endA;
            _panelRt.anchoredPosition = endP;
            if (!open) _panelRt.gameObject.SetActive(false);
            _animRoutine = null;
        }

        void RefreshContent()
        {
            if (!_contentRt) return;
            for (int i = _contentRt.childCount - 1; i >= 0; i--)
                Destroy(_contentRt.GetChild(i).gameObject);

            if (_tabAchBg) _tabAchBg.color = !_showingLeaderboard ? TabActive : TabInactive;
            if (_tabLbBg) _tabLbBg.color = _showingLeaderboard ? TabActive : TabInactive;
            if (_filterBar) _filterBar.SetActive(_showingLeaderboard);

            if (!_showingLeaderboard)
            {
                if (_headerCount) _headerCount.text = $"Thành tựu: {AchievementService.UnlockedCount}/{AchievementService.All.Length}";
                foreach (var def in AchievementService.All)
                    BuildAchievementRow(def);
            }
            else
            {
                UpdateFilterButtons();
                if (_levelFilter == 0)
                {
                    var list = LeaderboardService.GetOverallSorted();
                    if (list.Count > 0)
                    {
                        if (_headerCount) _headerCount.text = $"Thành tích tổng · {list.Count} lượt";
                        for (int i = 0; i < list.Count; i++)
                            BuildOverallRow(i + 1, list[i]);
                    }
                    else
                    {
                        // Fallback: show completed per-level records when no overall run exists yet
                        var allLevels = AchievementService.Data.levelRecords;
                        if (allLevels.Count == 0)
                        {
                            if (_headerCount) _headerCount.text = "Thành tích tổng · 0 lượt";
                            BuildEmptyRow("Chưa có lượt chơi nào được ghi nhận.");
                        }
                        else
                        {
                            var sortedLvls = new List<LevelRecord>(allLevels);
                            sortedLvls.Sort((a, b) => a.runSeconds.CompareTo(b.runSeconds));
                            if (_headerCount) _headerCount.text = $"Các màn đã qua · {sortedLvls.Count} bản ghi";
                            for (int i = 0; i < sortedLvls.Count; i++)
                                BuildLevelRow(i + 1, sortedLvls[i], showLevelTag: true);
                        }
                    }
                }
                else
                {
                    var list = LeaderboardService.GetLevelSorted(_levelFilter);
                    if (_headerCount) _headerCount.text = $"Màn {_levelFilter} · {list.Count} lượt";
                    if (list.Count == 0) BuildEmptyRow($"Chưa có thành tích cho Màn {_levelFilter}.");
                    else
                    {
                        for (int i = 0; i < list.Count; i++)
                            BuildLevelRow(i + 1, list[i], showLevelTag: false);
                    }
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRt);
            if (_scrollRect) _scrollRect.verticalNormalizedPosition = 1f;
        }

        void UpdateFilterButtons()
        {
            if (_filterBtns == null) return;
            for (int i = 0; i < _filterBtns.Length; i++)
            {
                var b = _filterBtns[i];
                if (!b) continue;
                bool active = (i == _levelFilter);
                var img = b.GetComponent<Image>();
                if (img) img.color = active ? FilterActive : FilterInactive;
                var txt = b.GetComponentInChildren<TMP_Text>();
                if (txt) txt.color = active ? new Color(0.10f, 0.10f, 0.12f) : Color.white;
            }
        }

        void BuildAchievementRow(AchievementDef def)
        {
            bool unlocked = AchievementService.IsUnlocked(def.id);
            string date = AchievementService.GetUnlockedDate(def.id);

            var row = CreateRow(unlocked ? CardBg : CardLockedBg, 92f);
            var rowBtn = row.AddComponent<Button>();
            var rowImg = row.GetComponent<Image>();
            rowBtn.targetGraphic = rowImg;
            var colors = rowBtn.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.22f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.90f, 1f);
            rowBtn.colors = colors;
            var captured = def;
            rowBtn.onClick.AddListener(() => ShowAchievementModal(captured));

            // Badge container
            var badgeGo = new GameObject("Badge", typeof(RectTransform));
            badgeGo.transform.SetParent(row.transform, false);
            var bRt = (RectTransform)badgeGo.transform;
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(14f, 0f);
            bRt.sizeDelta = new Vector2(72f, 72f);

            var tint = unlocked ? Color.white : new Color(0.32f, 0.34f, 0.38f, 0.55f);
            var icon = CreateImg("Icon", badgeGo.transform, tint);
            icon.sprite = AchievementService.LoadIcon(def);
            icon.preserveAspect = true;
            Stretch(icon.rectTransform, 3f);

            var frame = CreateImg("Frame", badgeGo.transform, tint);
            frame.sprite = AchievementService.LoadFrame(def.tier);
            frame.preserveAspect = true;
            Stretch(frame.rectTransform, 0f);

            // Title + description
            string tierColor = def.tier == AchievementTier.Gold ? "#f2c94c" : def.tier == AchievementTier.Silver ? "#cbd5e1" : "#d99259";
            string titleStr = unlocked
                ? $"<color={tierColor}>{def.title}</color>"
                : $"<color=#7c8594>{def.title}</color>";

            var tTitle = CreateTxt("Title", row.transform, 21f, FontStyles.Bold, Color.white);
            tTitle.text = titleStr;
            tTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            tTitle.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            tTitle.rectTransform.offsetMin = new Vector2(102f, 0f);
            tTitle.rectTransform.offsetMax = new Vector2(0f, -10f);
            tTitle.alignment = TextAlignmentOptions.BottomLeft;

            var tDesc = CreateTxt("Desc", row.transform, 16f, FontStyles.Normal, unlocked ? new Color(0.80f, 0.85f, 0.92f) : new Color(0.50f, 0.54f, 0.60f));
            tDesc.text = def.description;
            tDesc.rectTransform.anchorMin = new Vector2(0f, 0f);
            tDesc.rectTransform.anchorMax = new Vector2(0.78f, 0.5f);
            tDesc.rectTransform.offsetMin = new Vector2(102f, 8f);
            tDesc.rectTransform.offsetMax = new Vector2(0f, 0f);
            tDesc.alignment = TextAlignmentOptions.TopLeft;

            var tStatus = CreateTxt("Status", row.transform, 14f, FontStyles.Normal, unlocked ? new Color(0.42f, 0.86f, 0.98f) : new Color(0.46f, 0.49f, 0.55f));
            tStatus.text = unlocked ? (date.Length >= 10 ? date.Substring(0, 10) : "ĐÃ MỞ") : "KHÓA";
            tStatus.rectTransform.anchorMin = new Vector2(0.74f, 0f);
            tStatus.rectTransform.anchorMax = new Vector2(1f, 1f);
            tStatus.rectTransform.offsetMin = new Vector2(0f, 0f);
            tStatus.rectTransform.offsetMax = new Vector2(-14f, 0f);
            tStatus.alignment = TextAlignmentOptions.MidlineRight;
        }

        void BuildOverallRow(int rank, RunRecord r)
        {
            bool hi = r.completed && rank == 1;
            var row = CreateRow(hi ? new Color(0.24f, 0.22f, 0.14f, 0.92f) : CardBg, 78f);

            string endLabel = r.completed ? (r.ending == "Vong" ? "Kết Vọng" : "Kết Lặng") : "Chưa xong";
            string color = r.completed ? "#f5f5f5" : "#9aa3b2";
            string line1 = $"<b>#{rank}</b>  <color={color}>{r.DisplayName}</color>   <size=80%><color=#9fd8ff>{endLabel}</color></size>";
            string dateShort = r.dateIso != null && r.dateIso.Length >= 10 ? r.dateIso.Substring(0, 10) : "";
            string line2 = $"Mảnh: {r.fragments}/10  ·  Tua: {r.totalRewinds}  ·  Chết: {r.totalDeaths}  ·  Bậc: {r.maxTier}  ·  {dateShort}";

            PopulateLeaderboardRow(row, line1, line2, LeaderboardService.FormatTime(r.runSeconds));

            int runNum = r.runNumber;
            string curName = r.playerName;
            string header = $"{r.runId}  ·  {endLabel}";
            string stats = $"Thời gian: {LeaderboardService.FormatTime(r.runSeconds)}  ·  Mảnh: {r.fragments}/10  ·  Tua: {r.totalRewinds}  ·  Chết: {r.totalDeaths}  ·  Bậc: {r.maxTier}";
            AttachRowClick(row, () => ShowRecordModal(runNum, header, stats, curName));
        }

        void BuildLevelRow(int rank, LevelRecord r, bool showLevelTag = false)
        {
            var row = CreateRow(rank == 1 ? new Color(0.22f, 0.21f, 0.14f, 0.92f) : CardBg, 74f);
            string tag = showLevelTag ? $"   <size=80%><color=#f2c94c>Màn {r.levelIndex}</color></size>" : "";
            string line1 = $"<b>#{rank}</b>  {r.DisplayName}{tag}";
            string dateShort = r.dateIso != null && r.dateIso.Length >= 10 ? r.dateIso.Substring(0, 10) : "";
            string line2 = $"Mảnh: {r.fragments}/2  ·  Tua: {r.totalRewinds}  ·  Chết: {r.totalDeaths}  ·  Bậc: {r.maxTier}  ·  {dateShort}";
            PopulateLeaderboardRow(row, line1, line2, LeaderboardService.FormatTime(r.runSeconds));

            int runNum = r.runNumber;
            string curName = r.playerName;
            string header = $"{r.runId}  ·  Màn {r.levelIndex}";
            string stats = $"Thời gian: {LeaderboardService.FormatTime(r.runSeconds)}  ·  Mảnh: {r.fragments}/2  ·  Tua: {r.totalRewinds}  ·  Chết: {r.totalDeaths}  ·  Bậc: {r.maxTier}";
            AttachRowClick(row, () => ShowRecordModal(runNum, header, stats, curName));
        }

        static void AttachRowClick(GameObject row, UnityEngine.Events.UnityAction onClick)
        {
            var btn = row.AddComponent<Button>();
            btn.targetGraphic = row.GetComponent<Image>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.22f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.90f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);
        }

        void PopulateLeaderboardRow(GameObject row, string line1, string line2, string timeStr)
        {
            var t1 = CreateTxt("L1", row.transform, 19f, FontStyles.Normal, Color.white);
            t1.text = line1;
            t1.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            t1.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            t1.rectTransform.offsetMin = new Vector2(16f, 0f);
            t1.rectTransform.offsetMax = new Vector2(0f, -8f);
            t1.alignment = TextAlignmentOptions.BottomLeft;

            var t2 = CreateTxt("L2", row.transform, 14f, FontStyles.Normal, new Color(0.75f, 0.80f, 0.88f));
            t2.text = line2;
            t2.rectTransform.anchorMin = new Vector2(0f, 0f);
            t2.rectTransform.anchorMax = new Vector2(0.78f, 0.50f);
            t2.rectTransform.offsetMin = new Vector2(16f, 8f);
            t2.rectTransform.offsetMax = new Vector2(0f, 0f);
            t2.alignment = TextAlignmentOptions.TopLeft;

            var tTime = CreateTxt("Time", row.transform, 24f, FontStyles.Bold, new Color(0.95f, 0.82f, 0.30f));
            tTime.text = timeStr;
            tTime.rectTransform.anchorMin = new Vector2(0.74f, 0f);
            tTime.rectTransform.anchorMax = new Vector2(1f, 1f);
            tTime.rectTransform.offsetMin = new Vector2(0f, 0f);
            tTime.rectTransform.offsetMax = new Vector2(-16f, 0f);
            tTime.alignment = TextAlignmentOptions.MidlineRight;
        }

        void BuildEmptyRow(string msg)
        {
            var row = CreateRow(CardLockedBg, 68f);
            var t = CreateTxt("Empty", row.transform, 18f, FontStyles.Italic, new Color(0.68f, 0.72f, 0.80f));
            t.text = msg;
            Stretch(t.rectTransform, 12f);
            t.alignment = TextAlignmentOptions.Center;
        }

        GameObject CreateRow(Color bgColor, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(_contentRt, false);
            go.GetComponent<Image>().color = bgColor;
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return go;
        }

        void BuildUI()
        {
            // 1. Top-right toggle button (orange on MainMenu, red on EndScreen)
            var tGo = new GameObject("MetaToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            tGo.transform.SetParent(transform, false);
            var tRt = (RectTransform)tGo.transform;
            tRt.anchorMin = new Vector2(1f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(1f, 1f);
            tRt.anchoredPosition = new Vector2(-28f, -24f);
            tRt.sizeDelta = new Vector2(72f, 72f);

            var tImg = tGo.GetComponent<Image>();
            // Transparent background so the golden trophy icon floats cleanly without an orange box
            tImg.color = new Color(0f, 0f, 0f, 0f);
            _toggleBtn = tGo.GetComponent<Button>();
            _toggleBtn.onClick.AddListener(TogglePanel);

            // Trophy icon sprite on toggle button
            var trophySprite = Resources.Load<Sprite>("Achievements/icon_trophy");
            _toggleIconImg = CreateImg("TrophyIcon", tGo.transform, Color.white);
            _toggleIconImg.sprite = trophySprite;
            _toggleIconImg.preserveAspect = true;
            Stretch(_toggleIconImg.rectTransform, 0f);

            _toggleLabel = CreateTxt("Label", tGo.transform, 30f, FontStyles.Bold, Color.white);
            _toggleLabel.text = trophySprite ? "X" : "TT";
            _toggleLabel.alignment = TextAlignmentOptions.Center;
            Stretch(_toggleLabel.rectTransform, 0f);
            _toggleLabel.gameObject.SetActive(trophySprite == null);
            _toggleIconImg.gameObject.SetActive(trophySprite != null);

            // 2. Right-half translucent panel (Fade Slide In)
            var pGo = new GameObject("MetaPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            pGo.transform.SetParent(transform, false);
            _panelRt = (RectTransform)pGo.transform;
            _panelRt.anchorMin = new Vector2(1f, 1f);
            _panelRt.anchorMax = new Vector2(1f, 1f);
            _panelRt.pivot = new Vector2(1f, 1f);
            _panelRt.sizeDelta = new Vector2(820f, 840f);
            _panelRt.anchoredPosition = _hiddenPos;

            pGo.GetComponent<Image>().color = BgDark;
            _panelCg = pGo.GetComponent<CanvasGroup>();
            _panelCg.alpha = 0f;
            _panelCg.interactable = false;
            _panelCg.blocksRaycasts = false;

            // Tabs row (purple/pink)
            _tabAchBtn = CreateButton("TabAch", pGo.transform, "THÀNH TỰU", TabActive, out _tabAchBg);
            var taRt = (RectTransform)_tabAchBtn.transform;
            taRt.anchorMin = new Vector2(0f, 1f);
            taRt.anchorMax = new Vector2(0.5f, 1f);
            taRt.pivot = new Vector2(0.5f, 1f);
            taRt.offsetMin = new Vector2(24f, -78f);
            taRt.offsetMax = new Vector2(-10f, -22f);
            _tabAchBtn.onClick.AddListener(() => SelectTab(false));

            _tabLbBtn = CreateButton("TabLb", pGo.transform, "THÀNH TÍCH", TabInactive, out _tabLbBg);
            var tlRt = (RectTransform)_tabLbBtn.transform;
            tlRt.anchorMin = new Vector2(0.5f, 1f);
            tlRt.anchorMax = new Vector2(1f, 1f);
            tlRt.pivot = new Vector2(0.5f, 1f);
            tlRt.offsetMin = new Vector2(10f, -78f);
            tlRt.offsetMax = new Vector2(-24f, -22f);
            _tabLbBtn.onClick.AddListener(() => SelectTab(true));

            // Summary line
            _headerCount = CreateTxt("HeaderCount", pGo.transform, 17f, FontStyles.Normal, new Color(0.80f, 0.86f, 0.94f));
            _headerCount.rectTransform.anchorMin = new Vector2(0f, 1f);
            _headerCount.rectTransform.anchorMax = new Vector2(1f, 1f);
            _headerCount.rectTransform.offsetMin = new Vector2(26f, -114f);
            _headerCount.rectTransform.offsetMax = new Vector2(-26f, -84f);
            _headerCount.alignment = TextAlignmentOptions.MidlineLeft;

            // ScrollView + vertical Scrollbar
            var svGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            svGo.transform.SetParent(pGo.transform, false);
            var svRt = (RectTransform)svGo.transform;
            svRt.anchorMin = new Vector2(0f, 0f);
            svRt.anchorMax = new Vector2(1f, 1f);
            svRt.offsetMin = new Vector2(22f, 92f);
            svRt.offsetMax = new Vector2(-42f, -122f);
            svGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.02f);
            svGo.GetComponent<Mask>().showMaskGraphic = false;

            var cGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            cGo.transform.SetParent(svGo.transform, false);
            _contentRt = (RectTransform)cGo.transform;
            _contentRt.anchorMin = new Vector2(0f, 1f);
            _contentRt.anchorMax = new Vector2(1f, 1f);
            _contentRt.pivot = new Vector2(0.5f, 1f);
            _contentRt.offsetMin = Vector2.zero;
            _contentRt.offsetMax = Vector2.zero;

            var vlg = cGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            var fitter = cGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Vertical Scrollbar (light green accent)
            var sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(pGo.transform, false);
            var sbRt = (RectTransform)sbGo.transform;
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-28f, 92f);
            sbRt.offsetMax = new Vector2(-14f, -122f);
            sbGo.GetComponent<Image>().color = new Color(0.16f, 0.22f, 0.20f, 0.70f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(sbGo.transform, false);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.color = new Color(0.55f, 0.90f, 0.68f, 0.92f);
            Stretch(handleImg.rectTransform, 0f);

            var sb = sbGo.GetComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handleImg.rectTransform;
            sb.targetGraphic = handleImg;

            _scrollRect = svGo.GetComponent<ScrollRect>();
            _scrollRect.content = _contentRt;
            _scrollRect.viewport = svRt;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 36f;
            _scrollRect.verticalScrollbar = sb;

            // Bottom filter bar (shown on Leaderboard tab): Tổng + 5 yellow level buttons
            _filterBar = new GameObject("FilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _filterBar.transform.SetParent(pGo.transform, false);
            var fbRt = (RectTransform)_filterBar.transform;
            fbRt.anchorMin = new Vector2(0f, 0f);
            fbRt.anchorMax = new Vector2(1f, 0f);
            fbRt.pivot = new Vector2(0.5f, 0f);
            fbRt.offsetMin = new Vector2(22f, 20f);
            fbRt.offsetMax = new Vector2(-22f, 76f);

            var hlg = _filterBar.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            _filterBtns = new Button[6];
            string[] labels = { "Tổng", "M1", "M2", "M3", "M4", "M5" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var b = CreateButton("Filter_" + labels[i], _filterBar.transform, labels[i], FilterInactive, out _);
                b.onClick.AddListener(() => SelectLevelFilter(idx));
                _filterBtns[i] = b;
            }
            _filterBar.SetActive(false);

            pGo.SetActive(false);

            // 3. Achievement Detail Modal (backdrop click closes)
            BuildDetailModal();

            // 4. Record Edit-Name Modal (click any leaderboard row to rename, backdrop click closes)
            BuildRecordModal();
        }

        void BuildRecordModal()
        {
            _recModalBackdrop = new GameObject("RecordEditBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            _recModalBackdrop.transform.SetParent(transform, false);
            Stretch((RectTransform)_recModalBackdrop.transform, 0f);
            _recModalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.68f);
            var bdBtn = _recModalBackdrop.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(CloseRecordModal);

            var cardGo = new GameObject("RecordCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(_recModalBackdrop.transform, false);
            var cRt = (RectTransform)cardGo.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(600f, 260f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.color = new Color(0.11f, 0.12f, 0.17f, 0.96f);
            cImg.raycastTarget = true;

            _recModalHeader = CreateTxt("Header", cardGo.transform, 26f, FontStyles.Bold, Color.white);
            _recModalHeader.alignment = TextAlignmentOptions.Center;
            _recModalHeader.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            _recModalHeader.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _recModalHeader.rectTransform.offsetMin = new Vector2(0f, -66f);
            _recModalHeader.rectTransform.offsetMax = new Vector2(0f, -22f);

            _recModalStats = CreateTxt("Stats", cardGo.transform, 17f, FontStyles.Normal, new Color(0.78f, 0.84f, 0.92f));
            _recModalStats.alignment = TextAlignmentOptions.Center;
            _recModalStats.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            _recModalStats.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _recModalStats.rectTransform.offsetMin = new Vector2(0f, -112f);
            _recModalStats.rectTransform.offsetMax = new Vector2(0f, -70f);

            // InputField for editing playerName only
            var inGo = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inGo.transform.SetParent(cardGo.transform, false);
            var inRt = (RectTransform)inGo.transform;
            inRt.anchorMin = new Vector2(0.07f, 0f);
            inRt.anchorMax = new Vector2(0.70f, 0f);
            inRt.offsetMin = new Vector2(0f, 76f);
            inRt.offsetMax = new Vector2(-10f, 128f);
            inGo.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.95f);

            var taGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            taGo.transform.SetParent(inGo.transform, false);
            var taRt = (RectTransform)taGo.transform;
            taRt.anchorMin = Vector2.zero; taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(14f, 4f); taRt.offsetMax = new Vector2(-14f, -4f);

            var ph = CreateTxt("Placeholder", taGo.transform, 19f, FontStyles.Italic, new Color(0.55f, 0.60f, 0.68f));
            ph.text = "Nhập tên mới (trống = Run#XXXX)";
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(ph.rectTransform, 0f);

            var tx = CreateTxt("Text", taGo.transform, 21f, FontStyles.Normal, Color.white);
            tx.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(tx.rectTransform, 0f);

            _recNameInput = inGo.GetComponent<TMP_InputField>();
            _recNameInput.textViewport = taRt;
            _recNameInput.textComponent = tx;
            _recNameInput.placeholder = ph;
            _recNameInput.characterLimit = 24;

            var saveBtn = CreateButton("SaveBtn", cardGo.transform, "LƯU TÊN", TabActive, out _);
            var sbRt = (RectTransform)saveBtn.transform;
            sbRt.anchorMin = new Vector2(0.70f, 0f);
            sbRt.anchorMax = new Vector2(0.93f, 0f);
            sbRt.offsetMin = new Vector2(0f, 76f);
            sbRt.offsetMax = new Vector2(0f, 128f);
            saveBtn.onClick.AddListener(SaveRecordName);

            var hint = CreateTxt("Hint", cardGo.transform, 15f, FontStyles.Italic, new Color(0.58f, 0.64f, 0.72f));
            hint.text = "Tên sẽ đồng bộ cho cả tổng và các màn cùng lượt";
            hint.alignment = TextAlignmentOptions.Center;
            hint.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            hint.rectTransform.anchorMax = new Vector2(0.94f, 0f);
            hint.rectTransform.offsetMin = new Vector2(0f, 22f);
            hint.rectTransform.offsetMax = new Vector2(0f, 54f);

            _recModalBackdrop.SetActive(false);
        }

        public void ShowRecordModal(int runNumber, string header, string stats, string currentName)
        {
            if (!_recModalBackdrop) return;
            _editingRunNumber = runNumber;
            _recModalHeader.text = header;
            _recModalStats.text = stats;
            _recNameInput.text = currentName ?? "";
            _recModalBackdrop.transform.SetAsLastSibling();
            _recModalBackdrop.SetActive(true);
            _recNameInput.ActivateInputField();
        }

        void SaveRecordName()
        {
            if (_editingRunNumber > 0 && _recNameInput)
                LeaderboardService.SetPlayerNameForRun(_editingRunNumber, _recNameInput.text);
            CloseRecordModal();
        }

        public void CloseRecordModal()
        {
            if (_recModalBackdrop) _recModalBackdrop.SetActive(false);
        }

        void BuildDetailModal()
        {
            _modalBackdrop = new GameObject("AchDetailBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            _modalBackdrop.transform.SetParent(transform, false);
            var bdRt = (RectTransform)_modalBackdrop.transform;
            Stretch(bdRt, 0f);
            _modalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.68f);
            var bdBtn = _modalBackdrop.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(CloseAchievementModal);

            // Modal card (blocks backdrop click via raycastTarget)
            var cardGo = new GameObject("ModalCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(_modalBackdrop.transform, false);
            var cRt = (RectTransform)cardGo.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(700f, 480f);
            var cImg = cardGo.GetComponent<Image>();
            cImg.color = new Color(0.11f, 0.12f, 0.17f, 0.96f);
            cImg.raycastTarget = true;

            // Badge (210x210)
            var bGo = new GameObject("ModalBadge", typeof(RectTransform));
            bGo.transform.SetParent(cardGo.transform, false);
            var bRt = (RectTransform)bGo.transform;
            bRt.anchorMin = new Vector2(0.5f, 1f);
            bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, -32f);
            bRt.sizeDelta = new Vector2(210f, 210f);

            _modalIcon = CreateImg("Icon", bGo.transform, Color.white);
            _modalIcon.preserveAspect = true;
            Stretch(_modalIcon.rectTransform, 8f);

            _modalFrame = CreateImg("Frame", bGo.transform, Color.white);
            _modalFrame.preserveAspect = true;
            Stretch(_modalFrame.rectTransform, 0f);

            _modalTier = CreateTxt("Tier", cardGo.transform, 17f, FontStyles.Bold, new Color(0.95f, 0.82f, 0.30f));
            _modalTier.alignment = TextAlignmentOptions.Center;
            _modalTier.rectTransform.anchorMin = new Vector2(0.1f, 0f);
            _modalTier.rectTransform.anchorMax = new Vector2(0.9f, 1f);
            _modalTier.rectTransform.offsetMin = new Vector2(0f, 188f);
            _modalTier.rectTransform.offsetMax = new Vector2(0f, -252f);

            _modalTitle = CreateTxt("Title", cardGo.transform, 34f, FontStyles.Bold, Color.white);
            _modalTitle.alignment = TextAlignmentOptions.Center;
            _modalTitle.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            _modalTitle.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _modalTitle.rectTransform.offsetMin = new Vector2(0f, 134f);
            _modalTitle.rectTransform.offsetMax = new Vector2(0f, -286f);

            _modalDesc = CreateTxt("Desc", cardGo.transform, 22f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.94f));
            _modalDesc.alignment = TextAlignmentOptions.Center;
            _modalDesc.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            _modalDesc.rectTransform.anchorMax = new Vector2(0.92f, 1f);
            _modalDesc.rectTransform.offsetMin = new Vector2(0f, 68f);
            _modalDesc.rectTransform.offsetMax = new Vector2(0f, -346f);

            _modalStatus = CreateTxt("Status", cardGo.transform, 18f, FontStyles.Italic, new Color(0.42f, 0.86f, 0.98f));
            _modalStatus.alignment = TextAlignmentOptions.Center;
            _modalStatus.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            _modalStatus.rectTransform.anchorMax = new Vector2(0.92f, 0f);
            _modalStatus.rectTransform.offsetMin = new Vector2(0f, 24f);
            _modalStatus.rectTransform.offsetMax = new Vector2(0f, 60f);

            _modalBackdrop.SetActive(false);
        }

        public void ShowAchievementModal(AchievementDef def)
        {
            if (def == null || !_modalBackdrop) return;
            bool unlocked = AchievementService.IsUnlocked(def.id);
            string date = AchievementService.GetUnlockedDate(def.id);
            var tint = unlocked ? Color.white : new Color(0.36f, 0.38f, 0.42f, 0.70f);

            _modalIcon.sprite = AchievementService.LoadIcon(def);
            _modalIcon.color = tint;
            _modalFrame.sprite = AchievementService.LoadFrame(def.tier);
            _modalFrame.color = tint;

            string tierName = def.tier == AchievementTier.Gold ? "HUY HIỆU VÀNG"
                            : def.tier == AchievementTier.Silver ? "HUY HIỆU BẠC"
                            : "HUY HIỆU ĐỒNG";
            Color tierCol = def.tier == AchievementTier.Gold ? new Color(0.95f, 0.79f, 0.30f)
                          : def.tier == AchievementTier.Silver ? new Color(0.80f, 0.84f, 0.90f)
                          : new Color(0.85f, 0.57f, 0.35f);
            _modalTier.text = tierName;
            _modalTier.color = tierCol;
            _modalTitle.text = def.title;
            _modalDesc.text = def.description;
            _modalStatus.text = unlocked
                ? $"Đã mở khóa ngày {(date.Length >= 10 ? date.Substring(0, 10) : date)}"
                : "Chưa mở khóa";
            _modalStatus.color = unlocked ? new Color(0.42f, 0.86f, 0.98f) : new Color(0.60f, 0.64f, 0.70f);

            _modalBackdrop.transform.SetAsLastSibling();
            _modalBackdrop.SetActive(true);
        }

        public void CloseAchievementModal()
        {
            if (_modalBackdrop) _modalBackdrop.SetActive(false);
        }

        Button CreateButton(string name, Transform parent, string label, Color bgCol, out Image bgImg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bgImg = go.GetComponent<Image>();
            bgImg.color = bgCol;
            var btn = go.GetComponent<Button>();
            var t = CreateTxt("Label", go.transform, 19f, FontStyles.Bold, Color.white);
            t.text = label;
            t.alignment = TextAlignmentOptions.Center;
            Stretch(t.rectTransform, 4f);
            return btn;
        }

        Image CreateImg(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        TMP_Text CreateTxt(string name, Transform parent, float size, FontStyles style, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (_font) t.font = _font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
