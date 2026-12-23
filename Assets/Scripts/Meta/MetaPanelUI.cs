using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoShade
{
    /// <summary>
    /// Shared Achievement & Leaderboard panel with Fade Slide In motion.
    /// Harmonized with EchoShadeUITheme (Dusk Slate glass + Weathered Brass borders + Amber highlights).
    /// </summary>
    public class MetaPanelUI : MonoBehaviour
    {
        public bool isEndScreen = false;
        public float slideDuration = 0.28f;

        RectTransform _panelRt;
        CanvasGroup _panelCg;
        Button _toggleBtn;
        Image _toggleBg;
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

        // Detail modal
        GameObject _modalBackdrop;
        Image _modalIcon;
        Image _modalFrame;
        TMP_Text _modalTier;
        TMP_Text _modalTitle;
        TMP_Text _modalDesc;
        TMP_Text _modalStatus;

        // Record edit-name modal
        GameObject _recModalBackdrop;
        TMP_Text _recModalHeader;
        TMP_Text _recModalStats;
        TMP_InputField _recNameInput;
        int _editingRunNumber;

        bool _isOpen;
        bool _showingLeaderboard;
        int _levelFilter; // 0 = Overall, 1..5 = Level 1..5
        Coroutine _animRoutine;
        TMP_FontAsset _regFont;
        TMP_FontAsset _boldFont;

        readonly Vector2 _shownPos = new Vector2(-36f, -108f);
        readonly Vector2 _hiddenPos = new Vector2(180f, 36f);

        static readonly Color TabActiveBg = new Color(0.800f, 0.600f, 0.250f, 0.96f);
        static readonly Color TabInactiveBg = new Color(0.110f, 0.140f, 0.205f, 0.92f);
        static readonly Color FilterActiveBg = new Color(0.935f, 0.760f, 0.390f, 0.98f);
        static readonly Color FilterInactiveBg = new Color(0.110f, 0.140f, 0.205f, 0.90f);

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
            _regFont = EchoShadeUITheme.FindFont(false);
            _boldFont = EchoShadeUITheme.FindFont(true);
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

        public bool IsAnyOpen => _isOpen
            || (_modalBackdrop && _modalBackdrop.activeSelf)
            || (_recModalBackdrop && _recModalBackdrop.activeSelf);

        public bool HandleEscape()
        {
            if (_recModalBackdrop && _recModalBackdrop.activeSelf)
            {
                CloseRecordModal();
                return true;
            }
            if (_modalBackdrop && _modalBackdrop.activeSelf)
            {
                CloseAchievementModal();
                return true;
            }
            if (_isOpen)
            {
                SetOpen(false);
                return true;
            }
            return false;
        }

        void Update()
        {
            if (isEndScreen && KhangInput.Pause)
                HandleEscape();
        }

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
            if (_toggleBg)
            {
                var border = _toggleBtn.transform.Find("ES_Border")?.GetComponent<Image>();
                if (open)
                {
                    _toggleBg.color = EchoShadeUITheme.GlassDeep;
                    if (border) border.color = EchoShadeUITheme.Brass;
                }
                else
                {
                    _toggleBg.color = new Color(0.06f, 0.07f, 0.11f, 0.72f);
                    if (border) border.color = EchoShadeUITheme.BrassSoft;
                }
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
                _panelRt.transform.SetAsLastSibling();
                if (_toggleBtn) _toggleBtn.transform.SetAsLastSibling();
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
            {
                var ch = _contentRt.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(ch); else DestroyImmediate(ch);
            }

            StyleTabVisual(_tabAchBtn, _tabAchBg, !_showingLeaderboard);
            StyleTabVisual(_tabLbBtn, _tabLbBg, _showingLeaderboard);
            if (_filterBar) _filterBar.SetActive(_showingLeaderboard);

            if (!_showingLeaderboard)
            {
                if (_headerCount) _headerCount.text = $"Thành tựu đã mở: <b><color=#f5cf72>{AchievementService.UnlockedCount}/{AchievementService.All.Length}</color></b>";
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
                        if (_headerCount) _headerCount.text = $"Thành tích tổng  ·  <color=#f5cf72>{list.Count} lượt</color>";
                        for (int i = 0; i < list.Count; i++)
                            BuildOverallRow(i + 1, list[i]);
                    }
                    else
                    {
                        var allLevels = AchievementService.Data.levelRecords;
                        if (allLevels.Count == 0)
                        {
                            if (_headerCount) _headerCount.text = "Thành tích tổng  ·  0 lượt";
                            BuildEmptyRow("Chưa có lượt chơi nào được ghi nhận.");
                        }
                        else
                        {
                            var sortedLvls = new List<LevelRecord>(allLevels);
                            sortedLvls.Sort((a, b) => a.runSeconds.CompareTo(b.runSeconds));
                            if (_headerCount) _headerCount.text = $"Các màn đã qua  ·  <color=#f5cf72>{sortedLvls.Count} bản ghi</color>";
                            for (int i = 0; i < sortedLvls.Count; i++)
                                BuildLevelRow(i + 1, sortedLvls[i], showLevelTag: true);
                        }
                    }
                }
                else
                {
                    var list = LeaderboardService.GetLevelSorted(_levelFilter);
                    if (_headerCount) _headerCount.text = $"Màn {_levelFilter}  ·  <color=#f5cf72>{list.Count} lượt</color>";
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

        void StyleTabVisual(Button btn, Image bg, bool active)
        {
            if (bg) bg.color = active ? TabActiveBg : TabInactiveBg;
            if (!btn) return;
            var bdr = btn.transform.Find("ES_Border")?.GetComponent<Image>();
            if (bdr) bdr.color = active ? new Color(1f, 0.88f, 0.62f, 0.9f) : EchoShadeUITheme.Hairline;
            var txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt) txt.color = active ? EchoShadeUITheme.TextDark : EchoShadeUITheme.TextMuted;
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
                if (img) img.color = active ? FilterActiveBg : FilterInactiveBg;
                var bdr = b.transform.Find("ES_Border")?.GetComponent<Image>();
                if (bdr) bdr.color = active ? new Color(1f, 0.95f, 0.76f, 0.95f) : EchoShadeUITheme.Hairline;
                var txt = b.GetComponentInChildren<TMP_Text>();
                if (txt) txt.color = active ? EchoShadeUITheme.TextDark : EchoShadeUITheme.TextMuted;
            }
        }

        void BuildAchievementRow(AchievementDef def)
        {
            bool unlocked = AchievementService.IsUnlocked(def.id);
            string date = AchievementService.GetUnlockedDate(def.id);

            Color borderCol = unlocked
                ? (def.tier == AchievementTier.Gold ? EchoShadeUITheme.Brass
                  : def.tier == AchievementTier.Silver ? new Color(0.75f, 0.80f, 0.88f, 0.45f)
                  : new Color(0.80f, 0.54f, 0.34f, 0.45f))
                : EchoShadeUITheme.Hairline;

            var row = CreateRow(unlocked ? EchoShadeUITheme.CardSurface : EchoShadeUITheme.CardLocked, borderCol, 90f);
            var rowBtn = row.AddComponent<Button>();
            rowBtn.targetGraphic = row.GetComponent<Image>();
            var colors = rowBtn.colors;
            colors.highlightedColor = new Color(1.18f, 1.16f, 1.22f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.90f, 1f);
            rowBtn.colors = colors;
            var captured = def;
            rowBtn.onClick.AddListener(() => ShowAchievementModal(captured));

            var badgeGo = new GameObject("Badge", typeof(RectTransform));
            badgeGo.transform.SetParent(row.transform, false);
            var bRt = (RectTransform)badgeGo.transform;
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.anchoredPosition = new Vector2(14f, 0f);
            bRt.sizeDelta = new Vector2(70f, 70f);

            var tint = unlocked ? Color.white : new Color(0.32f, 0.34f, 0.38f, 0.55f);
            var icon = EchoShadeUITheme.CreateImage("Icon", badgeGo.transform, tint);
            icon.sprite = AchievementService.LoadIcon(def);
            icon.preserveAspect = true;
            EchoShadeUITheme.Stretch(icon.rectTransform, 4f);

            var frame = EchoShadeUITheme.CreateImage("Frame", badgeGo.transform, tint);
            frame.sprite = AchievementService.LoadFrame(def.tier);
            frame.preserveAspect = true;
            EchoShadeUITheme.Stretch(frame.rectTransform, 0f);

            string tierColor = def.tier == AchievementTier.Gold ? "#f5cf72" : def.tier == AchievementTier.Silver ? "#cbd5e1" : "#d99259";
            string titleStr = unlocked ? $"<color={tierColor}>{def.title}</color>" : $"<color=#7c8594>{def.title}</color>";

            var tTitle = EchoShadeUITheme.CreateText("Title", row.transform, _boldFont, 20f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);
            tTitle.text = titleStr;
            tTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            tTitle.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            tTitle.rectTransform.offsetMin = new Vector2(100f, 0f);
            tTitle.rectTransform.offsetMax = new Vector2(0f, -10f);
            tTitle.alignment = TextAlignmentOptions.BottomLeft;

            var tDesc = EchoShadeUITheme.CreateText("Desc", row.transform, _regFont, 15.5f, FontStyles.Normal, unlocked ? EchoShadeUITheme.TextMuted : EchoShadeUITheme.TextDim);
            tDesc.text = def.description;
            tDesc.lineSpacing = 4f;
            tDesc.rectTransform.anchorMin = new Vector2(0f, 0f);
            tDesc.rectTransform.anchorMax = new Vector2(0.77f, 0.5f);
            tDesc.rectTransform.offsetMin = new Vector2(100f, 8f);
            tDesc.rectTransform.offsetMax = new Vector2(0f, 0f);
            tDesc.alignment = TextAlignmentOptions.TopLeft;

            var tStatus = EchoShadeUITheme.CreateText("Status", row.transform, _boldFont, 13.5f, FontStyles.Bold, unlocked ? EchoShadeUITheme.CyanAccent : EchoShadeUITheme.TextDim);
            tStatus.text = unlocked ? (date.Length >= 10 ? date.Substring(0, 10) : "ĐÃ MỞ") : "KHÓA";
            tStatus.rectTransform.anchorMin = new Vector2(0.74f, 0f);
            tStatus.rectTransform.anchorMax = new Vector2(1f, 1f);
            tStatus.rectTransform.offsetMin = Vector2.zero;
            tStatus.rectTransform.offsetMax = new Vector2(-18f, 0f);
            tStatus.alignment = TextAlignmentOptions.MidlineRight;
        }

        void BuildOverallRow(int rank, RunRecord r)
        {
            bool hi = r.completed && rank == 1;
            var row = CreateRow(hi ? EchoShadeUITheme.CardGoldTint : EchoShadeUITheme.CardSurface, hi ? EchoShadeUITheme.Brass : EchoShadeUITheme.Hairline, 78f);

            string endLabel = r.completed ? (r.ending == "Vong" ? "Kết Vọng" : "Kết Lặng") : "Chưa xong";
            string color = r.completed ? "#f5f1e8" : "#9aa3b2";
            string line1 = $"<b>#{rank}</b>  <color={color}>{r.DisplayName}</color>   <size=80%><color=#8cd9ff>{endLabel}</color></size>";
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
            bool hi = rank == 1;
            var row = CreateRow(hi ? EchoShadeUITheme.CardGoldTint : EchoShadeUITheme.CardSurface, hi ? EchoShadeUITheme.Brass : EchoShadeUITheme.Hairline, 74f);
            string tag = showLevelTag ? $"   <size=80%><color=#f5cf72>Màn {r.levelIndex}</color></size>" : "";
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
            colors.highlightedColor = new Color(1.18f, 1.16f, 1.22f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.90f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);
        }

        void PopulateLeaderboardRow(GameObject row, string line1, string line2, string timeStr)
        {
            var t1 = EchoShadeUITheme.CreateText("L1", row.transform, _regFont, 19f, FontStyles.Normal, EchoShadeUITheme.TextPrimary);
            t1.text = line1;
            t1.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            t1.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            t1.rectTransform.offsetMin = new Vector2(18f, 0f);
            t1.rectTransform.offsetMax = new Vector2(0f, -8f);
            t1.alignment = TextAlignmentOptions.BottomLeft;

            var t2 = EchoShadeUITheme.CreateText("L2", row.transform, _regFont, 13.5f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            t2.text = line2;
            t2.rectTransform.anchorMin = new Vector2(0f, 0f);
            t2.rectTransform.anchorMax = new Vector2(0.78f, 0.50f);
            t2.rectTransform.offsetMin = new Vector2(18f, 8f);
            t2.rectTransform.offsetMax = new Vector2(0f, 0f);
            t2.alignment = TextAlignmentOptions.TopLeft;

            var tTime = EchoShadeUITheme.CreateText("Time", row.transform, _boldFont, 23f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            tTime.text = timeStr;
            tTime.rectTransform.anchorMin = new Vector2(0.74f, 0f);
            tTime.rectTransform.anchorMax = new Vector2(1f, 1f);
            tTime.rectTransform.offsetMin = Vector2.zero;
            tTime.rectTransform.offsetMax = new Vector2(-18f, 0f);
            tTime.alignment = TextAlignmentOptions.MidlineRight;
        }

        void BuildEmptyRow(string msg)
        {
            var row = CreateRow(EchoShadeUITheme.CardLocked, EchoShadeUITheme.Hairline, 72f);
            var t = EchoShadeUITheme.CreateText("Empty", row.transform, _regFont, 17.5f, FontStyles.Italic, EchoShadeUITheme.TextMuted);
            t.text = msg;
            EchoShadeUITheme.Stretch(t.rectTransform, 14f);
            t.alignment = TextAlignmentOptions.Center;
        }

        GameObject CreateRow(Color bgColor, Color borderCol, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(_contentRt, false);
            EchoShadeUITheme.ApplyPanel(go.GetComponent<Image>(), bgColor, borderCol);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return go;
        }

        void BuildUI()
        {
            // 1. Top-right trophy badge toggle button
            var tGo = new GameObject("MetaToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            tGo.transform.SetParent(transform, false);
            var tRt = (RectTransform)tGo.transform;
            tRt.anchorMin = new Vector2(1f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(1f, 1f);
            tRt.anchoredPosition = new Vector2(-28f, -24f);
            tRt.sizeDelta = new Vector2(68f, 68f);

            _toggleBg = tGo.GetComponent<Image>();
            EchoShadeUITheme.ApplyPanel(_toggleBg, new Color(0.082f, 0.106f, 0.155f, 0.85f), EchoShadeUITheme.BrassSoft, true);
            EchoShadeUITheme.AddSoftShadow(tGo, new Vector2(0f, -3f), 0.5f);
            _toggleBtn = tGo.GetComponent<Button>();
            var tcb = _toggleBtn.colors;
            tcb.highlightedColor = new Color(1.18f, 1.15f, 1.10f, 1f);
            _toggleBtn.colors = tcb;
            _toggleBtn.onClick.AddListener(TogglePanel);

            var trophySprite = Resources.Load<Sprite>("Achievements/icon_trophy");
            _toggleIconImg = EchoShadeUITheme.CreateImage("TrophyIcon", tGo.transform, Color.white);
            _toggleIconImg.sprite = trophySprite;
            _toggleIconImg.preserveAspect = true;
            EchoShadeUITheme.Stretch(_toggleIconImg.rectTransform, 10f);

            _toggleLabel = EchoShadeUITheme.CreateText("Label", tGo.transform, _boldFont, 26f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            _toggleLabel.text = trophySprite ? "X" : "TT";
            _toggleLabel.alignment = TextAlignmentOptions.Center;
            EchoShadeUITheme.Stretch(_toggleLabel.rectTransform, 0f);
            _toggleLabel.gameObject.SetActive(trophySprite == null);
            _toggleIconImg.gameObject.SetActive(trophySprite != null);

            // 2. Right-half dusk glass panel (Fade Slide In)
            var pGo = new GameObject("MetaPanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            pGo.transform.SetParent(transform, false);
            _panelRt = (RectTransform)pGo.transform;
            _panelRt.anchorMin = new Vector2(1f, 1f);
            _panelRt.anchorMax = new Vector2(1f, 1f);
            _panelRt.pivot = new Vector2(1f, 1f);
            _panelRt.sizeDelta = new Vector2(820f, 860f);
            _panelRt.anchoredPosition = _hiddenPos;

            EchoShadeUITheme.ApplyPanel(pGo.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            _panelCg = pGo.GetComponent<CanvasGroup>();
            _panelCg.alpha = 0f;
            _panelCg.interactable = false;
            _panelCg.blocksRaycasts = false;

            // Tabs row
            _tabAchBtn = CreateStyledButton("TabAch", pGo.transform, "THÀNH TỰU", TabActiveBg, out _tabAchBg);
            var taRt = (RectTransform)_tabAchBtn.transform;
            taRt.anchorMin = new Vector2(0f, 1f); taRt.anchorMax = new Vector2(0.5f, 1f);
            taRt.pivot = new Vector2(0.5f, 1f);
            taRt.offsetMin = new Vector2(24f, -76f);
            taRt.offsetMax = new Vector2(-8f, -22f);
            _tabAchBtn.onClick.AddListener(() => SelectTab(false));

            _tabLbBtn = CreateStyledButton("TabLb", pGo.transform, "THÀNH TÍCH", TabInactiveBg, out _tabLbBg);
            var tlRt = (RectTransform)_tabLbBtn.transform;
            tlRt.anchorMin = new Vector2(0.5f, 1f); tlRt.anchorMax = new Vector2(1f, 1f);
            tlRt.pivot = new Vector2(0.5f, 1f);
            tlRt.offsetMin = new Vector2(8f, -76f);
            tlRt.offsetMax = new Vector2(-24f, -22f);
            _tabLbBtn.onClick.AddListener(() => SelectTab(true));

            // Summary line
            _headerCount = EchoShadeUITheme.CreateText("HeaderCount", pGo.transform, _regFont, 16.5f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            _headerCount.rectTransform.anchorMin = new Vector2(0f, 1f);
            _headerCount.rectTransform.anchorMax = new Vector2(1f, 1f);
            _headerCount.rectTransform.offsetMin = new Vector2(26f, -118f);
            _headerCount.rectTransform.offsetMax = new Vector2(-26f, -86f);
            _headerCount.alignment = TextAlignmentOptions.MidlineLeft;

            // ScrollView + brass scrollbar
            var svGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            svGo.transform.SetParent(pGo.transform, false);
            var svRt = (RectTransform)svGo.transform;
            svRt.anchorMin = new Vector2(0f, 0f);
            svRt.anchorMax = new Vector2(1f, 1f);
            svRt.offsetMin = new Vector2(22f, 92f);
            svRt.offsetMax = new Vector2(-42f, -126f);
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

            // Harmonized antique brass scrollbar
            var sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(pGo.transform, false);
            var sbRt = (RectTransform)sbGo.transform;
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-26f, 92f);
            sbRt.offsetMax = new Vector2(-16f, -120f);
            var sbTrack = sbGo.GetComponent<Image>();
            sbTrack.sprite = null;
            sbTrack.color = new Color(1f, 1f, 1f, 0.10f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(sbGo.transform, false);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = null;
            handleImg.color = EchoShadeUITheme.Brass;
            EchoShadeUITheme.Stretch(handleImg.rectTransform, 0f);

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

            // Bottom filter bar
            _filterBar = new GameObject("FilterBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _filterBar.transform.SetParent(pGo.transform, false);
            var fbRt = (RectTransform)_filterBar.transform;
            fbRt.anchorMin = new Vector2(0f, 0f);
            fbRt.anchorMax = new Vector2(1f, 0f);
            fbRt.pivot = new Vector2(0.5f, 0f);
            fbRt.offsetMin = new Vector2(22f, 22f);
            fbRt.offsetMax = new Vector2(-22f, 74f);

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
                var b = CreateStyledButton("Filter_" + labels[i], _filterBar.transform, labels[i], FilterInactiveBg, out _);
                b.onClick.AddListener(() => SelectLevelFilter(idx));
                _filterBtns[i] = b;
            }
            _filterBar.SetActive(false);

            pGo.SetActive(false);

            BuildDetailModal();
            BuildRecordModal();
        }

        void BuildRecordModal()
        {
            _recModalBackdrop = new GameObject("RecordEditBackdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            _recModalBackdrop.transform.SetParent(transform, false);
            EchoShadeUITheme.Stretch((RectTransform)_recModalBackdrop.transform, 0f);
            _recModalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.025f, 0.05f, 0.72f);
            var bdBtn = _recModalBackdrop.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(CloseRecordModal);

            var cardGo = new GameObject("RecordCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(_recModalBackdrop.transform, false);
            var cRt = (RectTransform)cardGo.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(620f, 270f);
            EchoShadeUITheme.ApplyPanel(cardGo.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            cardGo.GetComponent<Image>().raycastTarget = true;

            _recModalHeader = EchoShadeUITheme.CreateText("Header", cardGo.transform, _boldFont, 26f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            _recModalHeader.alignment = TextAlignmentOptions.Center;
            _recModalHeader.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            _recModalHeader.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _recModalHeader.rectTransform.offsetMin = new Vector2(0f, -66f);
            _recModalHeader.rectTransform.offsetMax = new Vector2(0f, -22f);

            _recModalStats = EchoShadeUITheme.CreateText("Stats", cardGo.transform, _regFont, 16.5f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            _recModalStats.alignment = TextAlignmentOptions.Center;
            _recModalStats.rectTransform.anchorMin = new Vector2(0.06f, 1f);
            _recModalStats.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _recModalStats.rectTransform.offsetMin = new Vector2(0f, -112f);
            _recModalStats.rectTransform.offsetMax = new Vector2(0f, -70f);

            var inGo = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inGo.transform.SetParent(cardGo.transform, false);
            var inRt = (RectTransform)inGo.transform;
            inRt.anchorMin = new Vector2(0.07f, 0f);
            inRt.anchorMax = new Vector2(0.70f, 0f);
            inRt.offsetMin = new Vector2(0f, 78f);
            inRt.offsetMax = new Vector2(-10f, 130f);
            EchoShadeUITheme.ApplyPanel(inGo.GetComponent<Image>(), EchoShadeUITheme.CardSurface, EchoShadeUITheme.BrassSoft);

            var taGo = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            taGo.transform.SetParent(inGo.transform, false);
            EchoShadeUITheme.Stretch((RectTransform)taGo.transform, 16f, 6f, 16f, 6f);

            var ph = EchoShadeUITheme.CreateText("Placeholder", taGo.transform, _regFont, 18f, FontStyles.Italic, EchoShadeUITheme.TextDim);
            ph.text = "Nhập tên mới (trống = Run#XXXX)";
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            EchoShadeUITheme.Stretch(ph.rectTransform, 0f);

            var tx = EchoShadeUITheme.CreateText("Text", taGo.transform, _regFont, 20f, FontStyles.Normal, EchoShadeUITheme.TextPrimary);
            tx.alignment = TextAlignmentOptions.MidlineLeft;
            EchoShadeUITheme.Stretch(tx.rectTransform, 0f);

            _recNameInput = inGo.GetComponent<TMP_InputField>();
            _recNameInput.textViewport = (RectTransform)taGo.transform;
            _recNameInput.textComponent = tx;
            _recNameInput.placeholder = ph;
            _recNameInput.characterLimit = 24;

            var saveBtn = CreateStyledButton("SaveBtn", cardGo.transform, "LƯU TÊN", FilterActiveBg, out _);
            var sbRt = (RectTransform)saveBtn.transform;
            sbRt.anchorMin = new Vector2(0.70f, 0f);
            sbRt.anchorMax = new Vector2(0.93f, 0f);
            sbRt.offsetMin = new Vector2(0f, 78f);
            sbRt.offsetMax = new Vector2(0f, 130f);
            EchoShadeUITheme.ApplyButton(saveBtn, UIBtnKind.GoldActive, 18f);
            saveBtn.onClick.AddListener(SaveRecordName);

            var hint = EchoShadeUITheme.CreateText("Hint", cardGo.transform, _regFont, 14.5f, FontStyles.Italic, EchoShadeUITheme.TextDim);
            hint.text = "Tên sẽ đồng bộ cho cả tổng và các màn cùng lượt";
            hint.alignment = TextAlignmentOptions.Center;
            hint.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            hint.rectTransform.anchorMax = new Vector2(0.94f, 0f);
            hint.rectTransform.offsetMin = new Vector2(0f, 24f);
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
            EchoShadeUITheme.Stretch((RectTransform)_modalBackdrop.transform, 0f);
            _modalBackdrop.GetComponent<Image>().color = new Color(0.02f, 0.025f, 0.05f, 0.72f);
            var bdBtn = _modalBackdrop.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(CloseAchievementModal);

            var cardGo = new GameObject("ModalCard", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(_modalBackdrop.transform, false);
            var cRt = (RectTransform)cardGo.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(680f, 490f);
            EchoShadeUITheme.ApplyPanel(cardGo.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            cardGo.GetComponent<Image>().raycastTarget = true;

            var bGo = new GameObject("ModalBadge", typeof(RectTransform));
            bGo.transform.SetParent(cardGo.transform, false);
            var bRt = (RectTransform)bGo.transform;
            bRt.anchorMin = new Vector2(0.5f, 1f); bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, -34f);
            bRt.sizeDelta = new Vector2(204f, 204f);

            _modalIcon = EchoShadeUITheme.CreateImage("Icon", bGo.transform, Color.white);
            _modalIcon.preserveAspect = true;
            EchoShadeUITheme.Stretch(_modalIcon.rectTransform, 8f);

            _modalFrame = EchoShadeUITheme.CreateImage("Frame", bGo.transform, Color.white);
            _modalFrame.preserveAspect = true;
            EchoShadeUITheme.Stretch(_modalFrame.rectTransform, 0f);

            _modalTier = EchoShadeUITheme.CreateText("Tier", cardGo.transform, _boldFont, 15f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            _modalTier.characterSpacing = 6f;
            _modalTier.alignment = TextAlignmentOptions.Center;
            _modalTier.rectTransform.anchorMin = new Vector2(0.1f, 0f);
            _modalTier.rectTransform.anchorMax = new Vector2(0.9f, 1f);
            _modalTier.rectTransform.offsetMin = new Vector2(0f, 196f);
            _modalTier.rectTransform.offsetMax = new Vector2(0f, -252f);

            _modalTitle = EchoShadeUITheme.CreateText("Title", cardGo.transform, _boldFont, 34f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);
            _modalTitle.alignment = TextAlignmentOptions.Center;
            _modalTitle.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            _modalTitle.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            _modalTitle.rectTransform.offsetMin = new Vector2(0f, 140f);
            _modalTitle.rectTransform.offsetMax = new Vector2(0f, -286f);

            _modalDesc = EchoShadeUITheme.CreateText("Desc", cardGo.transform, _regFont, 21f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            _modalDesc.alignment = TextAlignmentOptions.Center;
            _modalDesc.lineSpacing = 8f;
            _modalDesc.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            _modalDesc.rectTransform.anchorMax = new Vector2(0.92f, 1f);
            _modalDesc.rectTransform.offsetMin = new Vector2(0f, 70f);
            _modalDesc.rectTransform.offsetMax = new Vector2(0f, -346f);

            _modalStatus = EchoShadeUITheme.CreateText("Status", cardGo.transform, _regFont, 17f, FontStyles.Italic, EchoShadeUITheme.CyanAccent);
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
            Color tierCol = def.tier == AchievementTier.Gold ? EchoShadeUITheme.BrassBright
                          : def.tier == AchievementTier.Silver ? new Color(0.80f, 0.84f, 0.90f)
                          : new Color(0.85f, 0.57f, 0.35f);
            _modalTier.text = tierName;
            _modalTier.color = tierCol;
            _modalTitle.text = def.title;
            _modalDesc.text = def.description;
            _modalStatus.text = unlocked
                ? $"Đã mở khóa ngày {(date.Length >= 10 ? date.Substring(0, 10) : date)}"
                : "Chưa mở khóa";
            _modalStatus.color = unlocked ? EchoShadeUITheme.CyanAccent : EchoShadeUITheme.TextDim;

            _modalBackdrop.transform.SetAsLastSibling();
            _modalBackdrop.SetActive(true);
        }

        public void CloseAchievementModal()
        {
            if (_modalBackdrop) _modalBackdrop.SetActive(false);
        }

        Button CreateStyledButton(string name, Transform parent, string label, Color bgCol, out Image bgImg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bgImg = go.GetComponent<Image>();
            var btn = go.GetComponent<Button>();
            var t = EchoShadeUITheme.CreateText("Label", go.transform, _boldFont, 18.5f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);
            t.text = label;
            t.alignment = TextAlignmentOptions.Center;
            EchoShadeUITheme.Stretch(t.rectTransform, 4f);

            var sp = EchoShadeUITheme.GetSprite("ui_btn_fill");
            if (sp) { bgImg.sprite = sp; bgImg.type = Image.Type.Sliced; }
            bgImg.color = bgCol;
            EchoShadeUITheme.SetChildBorder(go.transform, "ES_Border", "ui_btn_border", EchoShadeUITheme.Hairline);

            var cb = btn.colors;
            cb.highlightedColor = new Color(1.16f, 1.14f, 1.12f, 1f);
            cb.pressedColor = new Color(0.84f, 0.82f, 0.80f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            return btn;
        }
    }
}
