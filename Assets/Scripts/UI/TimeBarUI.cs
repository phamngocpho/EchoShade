using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace EchoShade
{
    /// <summary>
    /// Thanh thoi gian mong kieu thuoc duong ray / dong ho ga:
    /// khong dung hop pill SaaS, co vach chia thuoc + kim chi doc + chu tran sac net ben duoi.
    /// PausePanel dung khung bien bao SignBoard/SignFrame.
    /// </summary>
    public class TimeBarUI : MonoBehaviour
    {
        public LevelClock clock;
        public RectTransform fill;
        public Image fillImage;
        public TMP_Text label;
        public GameObject pausePanel;
        public string menuScene = "MainMenu";

        public Color forwardColor = new Color(0.34f, 0.71f, 0.785f);
        public Color backwardColor = new Color(0.84f, 0.51f, 0.185f);
        public Color frozenColor = new Color(0.75f, 0.73f, 0.68f);

        bool _paused;
        int _lastTimeCs = int.MinValue, _lastRewindDs = int.MinValue, _lastCount = int.MinValue;
        bool _lastQualified;
        TimeDirection _lastDir;

        RectTransform _playheadRt;
        Image _playheadImg;
        CanvasGroup _pauseCg;
        bool _styled;
        readonly System.Collections.Generic.List<Button> _pauseButtons = new System.Collections.Generic.List<Button>();
        int _pauseIndex;

        void Start()
        {
            EchoShadeUITheme.EnsureEventSystem();
            if (!clock) clock = LevelClock.Instance ? LevelClock.Instance : FindAnyObjectByType<LevelClock>();
            if (!pausePanel) { var p = transform.Find("PausePanel"); if (p) pausePanel = p.gameObject; }

            StyleTimeBar();
            StylePausePanel();
            if (pausePanel) pausePanel.SetActive(false);

            BuildMarks();

            var fx = gameObject.GetComponent<RewindFX>(); if (!fx) fx = gameObject.AddComponent<RewindFX>();
            fx.clock = clock;
        }

        public void BakeThemeInEditor()
        {
            _styled = false;
            if (!pausePanel) { var p = transform.Find("PausePanel"); if (p) pausePanel = p.gameObject; }
            StyleTimeBar();
            StylePausePanel();
            if (pausePanel) pausePanel.SetActive(false);
            if (label) label.text = "<color=#56b4c8>>></color>  <b>G0.0</b> / 40s   ·   Tua: 0";
        }

        void StyleTimeBar()
        {
            if (_styled || !fill) return;
            _styled = true;

            var barRt = fill.parent as RectTransform;
            if (!barRt) return;

            if (barRt.parent && barRt.parent.name == "TimeBarHousing")
            {
                _playheadRt = barRt.Find("Playhead") as RectTransform;
                _playheadImg = _playheadRt ? _playheadRt.GetComponent<Image>() : null;
                return;
            }

            var canvasRoot = barRt.parent;
            var regFont = EchoShadeUITheme.FindFont(false);

            // Minimal architectural brass-bracketed ruler base (NO rounded pill bubble!)
            var housing = new GameObject("TimeBarHousing", typeof(RectTransform));
            housing.transform.SetParent(canvasRoot, false);
            housing.transform.SetSiblingIndex(barRt.GetSiblingIndex());
            var hRt = (RectTransform)housing.transform;
            hRt.anchorMin = new Vector2(0.26f, 1f);
            hRt.anchorMax = new Vector2(0.74f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -24f);
            hRt.sizeDelta = new Vector2(0f, 20f);

            // End-cap vertical brass ticks
            var leftCap = EchoShadeUITheme.CreateImage("CapL", housing.transform, EchoShadeUITheme.Brass);
            leftCap.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftCap.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftCap.rectTransform.offsetMin = Vector2.zero;
            leftCap.rectTransform.offsetMax = new Vector2(3f, 0f);

            var rightCap = EchoShadeUITheme.CreateImage("CapR", housing.transform, EchoShadeUITheme.Brass);
            rightCap.rectTransform.anchorMin = new Vector2(1f, 0f);
            rightCap.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightCap.rectTransform.offsetMin = new Vector2(-3f, 0f);
            rightCap.rectTransform.offsetMax = Vector2.zero;

            // Track bar inside ruler
            barRt.SetParent(housing.transform, false);
            barRt.anchorMin = new Vector2(0f, 0.5f);
            barRt.anchorMax = new Vector2(1f, 0.5f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.offsetMin = new Vector2(4f, -4f);
            barRt.offsetMax = new Vector2(-4f, 4f);

            var trackImg = barRt.GetComponent<Image>();
            if (trackImg)
            {
                trackImg.sprite = null;
                trackImg.color = new Color(0.06f, 0.08f, 0.12f, 0.78f);
            }
            // Thin ochre hairline under ruler
            var railLine = EchoShadeUITheme.CreateImage("RailBottom", housing.transform, EchoShadeUITheme.BrassSoft);
            railLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            railLine.rectTransform.anchorMax = new Vector2(1f, 0f);
            railLine.rectTransform.offsetMin = new Vector2(0f, 4f);
            railLine.rectTransform.offsetMax = new Vector2(0f, 5.5f);

            // Subtle ruler ticks every 10%
            for (int i = 1; i < 10; i++)
            {
                float u = i / 10f;
                var tick = EchoShadeUITheme.CreateImage("Tick" + i, housing.transform, new Color(0.95f, 0.90f, 0.78f, i == 5 ? 0.55f : 0.28f));
                tick.rectTransform.anchorMin = new Vector2(u, 0f);
                tick.rectTransform.anchorMax = new Vector2(u, 0f);
                tick.rectTransform.pivot = new Vector2(0.5f, 0f);
                tick.rectTransform.anchoredPosition = new Vector2(0f, 0f);
                tick.rectTransform.sizeDelta = new Vector2(1.5f, i == 5 ? 8f : 5f);
            }

            if (fillImage)
            {
                fillImage.sprite = null;
                fillImage.color = forwardColor;
            }

            // Sharp vertical railway needle playhead
            _playheadImg = EchoShadeUITheme.CreateImage("Playhead", barRt, EchoShadeUITheme.BrassBright, "ui_diamond");
            _playheadImg.preserveAspect = true;
            _playheadRt = _playheadImg.rectTransform;
            _playheadRt.anchorMin = new Vector2(0f, 0.5f);
            _playheadRt.anchorMax = new Vector2(0f, 0.5f);
            _playheadRt.pivot = new Vector2(0.5f, 0.5f);
            _playheadRt.sizeDelta = new Vector2(18f, 24f);
            _playheadRt.anchoredPosition = new Vector2(0f, 2f);

            // Raw clean text directly below ruler — NO bubble pill!
            if (label)
            {
                label.transform.SetParent(canvasRoot, false);
                var lRt = label.rectTransform;
                lRt.anchorMin = new Vector2(0.26f, 1f);
                lRt.anchorMax = new Vector2(0.74f, 1f);
                lRt.pivot = new Vector2(0.5f, 1f);
                lRt.anchoredPosition = new Vector2(0f, -48f);
                lRt.sizeDelta = new Vector2(0f, 26f);
                if (regFont) label.font = regFont;
                label.fontSize = 15.5f;
                label.color = EchoShadeUITheme.TextPrimary;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                var ol = label.GetComponent<Outline>();
                if (!ol) ol = label.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.04f, 0.05f, 0.09f, 0.92f);
                ol.effectDistance = new Vector2(1.2f, -1.2f);
                EchoShadeUITheme.AddTextShadow(label, 0.88f);
            }
        }

        void StylePausePanel()
        {
            if (!pausePanel) return;

            var boldFont = EchoShadeUITheme.FindFont(true);
            var regFont = EchoShadeUITheme.FindFont(false);
            pausePanel.transform.SetAsLastSibling();

            var bg = pausePanel.GetComponent<Image>();
            if (bg) bg.color = new Color(0.03f, 0.04f, 0.06f, 0.80f);

            _pauseCg = pausePanel.GetComponent<CanvasGroup>();
            if (!_pauseCg) _pauseCg = pausePanel.AddComponent<CanvasGroup>();
            _pauseCg.alpha = 1f;

            var oldTxt = pausePanel.transform.Find("Text");
            if (oldTxt) oldTxt.gameObject.SetActive(false);

            var existingCard = pausePanel.transform.Find("PauseCard");
            if (existingCard)
            {
                _pauseButtons.Clear();
                RegisterPauseButton(existingCard, "Btn_Resume", ResumeGame, 0);
                RegisterPauseButton(existingCard, "Btn_RestartLevel", RestartLevel, 1);
                RegisterPauseButton(existingCard, "Btn_BackMenu", ReturnToMenu, 2);
                SetPauseSelection(0);
                return;
            }

            var card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(pausePanel.transform, false);
            var cRt = (RectTransform)card.transform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(440f, 360f);
            EchoShadeUITheme.ApplyPanel(card.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);

            var title = EchoShadeUITheme.CreateText("Title", card.transform, boldFont, 38f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            title.text = "TẠM DỪNG";
            title.alignment = TextAlignmentOptions.Center;
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(0f, -84f);
            title.rectTransform.offsetMax = new Vector2(0f, -26f);

            var div = EchoShadeUITheme.CreateDivider(card.transform, "PauseDivider", EchoShadeUITheme.BrassSoft);
            div.anchorMin = new Vector2(0.10f, 1f);
            div.anchorMax = new Vector2(0.90f, 1f);
            div.offsetMin = new Vector2(0f, -94f);
            div.offsetMax = new Vector2(0f, -92f);

            _pauseButtons.Clear();
            var resumeBtn = CreateModalButton(card.transform, "Btn_Resume", "Tiếp tục", -116f, UIBtnKind.Primary, boldFont);
            resumeBtn.onClick.AddListener(ResumeGame);
            _pauseButtons.Add(resumeBtn);

            var restartBtn = CreateModalButton(card.transform, "Btn_RestartLevel", "Chơi lại màn này", -184f, UIBtnKind.Secondary, boldFont);
            restartBtn.onClick.AddListener(RestartLevel);
            _pauseButtons.Add(restartBtn);

            var menuBtn = CreateModalButton(card.transform, "Btn_BackMenu", "Về Menu chính", -252f, UIBtnKind.Ghost, boldFont);
            menuBtn.onClick.AddListener(ReturnToMenu);
            _pauseButtons.Add(menuBtn);

            for (int i = 0; i < _pauseButtons.Count; i++)
            {
                int idx = i;
                EchoShadeUITheme.BindHover(_pauseButtons[i], () => SetPauseSelection(idx));
            }
            SetPauseSelection(0);

            var hint = EchoShadeUITheme.CreateText("ShortcutHint", card.transform, regFont, 14f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            hint.text = "Esc: tiếp tục  ·  M: về menu chính";
            hint.alignment = TextAlignmentOptions.Center;
            hint.rectTransform.anchorMin = new Vector2(0f, 0f);
            hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            hint.rectTransform.offsetMin = new Vector2(0f, 18f);
            hint.rectTransform.offsetMax = new Vector2(0f, 40f);
        }

        void RegisterPauseButton(Transform card, string name, UnityEngine.Events.UnityAction action, int idx)
        {
            var btn = card.Find(name)?.GetComponent<Button>();
            if (!btn) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
            EchoShadeUITheme.BindHover(btn, () => SetPauseSelection(idx));
            _pauseButtons.Add(btn);
        }

        void SetPauseSelection(int idx)
        {
            if (_pauseButtons.Count == 0) return;
            _pauseIndex = ((idx % _pauseButtons.Count) + _pauseButtons.Count) % _pauseButtons.Count;
            for (int i = 0; i < _pauseButtons.Count; i++)
            {
                var btn = _pauseButtons[i];
                if (!btn) continue;
                bool sel = i == _pauseIndex;
                var kind = sel ? UIBtnKind.Primary : (i == 2 ? UIBtnKind.Ghost : UIBtnKind.Secondary);
                EchoShadeUITheme.ApplyButton(btn, kind, 19.5f);
            }
        }

        Button CreateModalButton(Transform parent, string name, string text, float yTop, UIBtnKind kind, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(330f, 52f);

            var lbl = EchoShadeUITheme.CreateText("Label", go.transform, font, 20f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);
            lbl.text = text;
            lbl.alignment = TextAlignmentOptions.Center;
            EchoShadeUITheme.Stretch(lbl.rectTransform, 8f);

            var btn = go.GetComponent<Button>();
            EchoShadeUITheme.ApplyButton(btn, kind, 19.5f);
            return btn;
        }

        public void ResumeGame()
        {
            _paused = false;
            Time.timeScale = 1f;
            if (pausePanel) pausePanel.SetActive(false);
        }

        void RestartLevel()
        {
            _paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void ReturnToMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(menuScene)) return;
            _paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        void BuildMarks()
        {
            var lr = LevelRunner.Instance;
            if (!lr || !lr.data || !fill || !clock) return;
            var bar = fill.parent as RectTransform;
            foreach (var m in lr.data.marks)
            {
                float u = Mathf.Clamp01(m.time / clock.duration);
                var go = new GameObject("Mark_" + m.label, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(bar, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = new Vector2(u, 0.5f);
                rt.anchorMax = new Vector2(u, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(3f, 16f);
                rt.anchoredPosition = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.color = m.lane == 0 ? new Color(0.95f, 0.78f, 0.36f, 0.95f)
                          : m.lane == 1 ? new Color(0.45f, 0.76f, 0.88f, 0.95f)
                          : new Color(0.92f, 0.88f, 0.80f, 0.82f);
                if (_playheadRt) go.transform.SetSiblingIndex(_playheadRt.GetSiblingIndex());
            }
        }

        void Update()
        {
            if (KhangInput.Pause)
            {
                _paused = !_paused;
                Time.timeScale = _paused ? 0f : 1f;
                if (pausePanel)
                {
                    pausePanel.transform.SetAsLastSibling();
                    pausePanel.SetActive(_paused);
                    if (_paused)
                    {
                        if (_pauseCg) _pauseCg.alpha = 0f;
                        SetPauseSelection(0);
                    }
                }
            }
            if (_paused && _pauseCg && _pauseCg.alpha < 1f)
                _pauseCg.alpha = Mathf.MoveTowards(_pauseCg.alpha, 1f, Time.unscaledDeltaTime * 9f);

            if (_paused)
            {
                if (KhangInput.FarLane) SetPauseSelection(_pauseIndex - 1);
                else if (KhangInput.NearLane) SetPauseSelection(_pauseIndex + 1);
                else if (KhangInput.Submit && _pauseButtons.Count > 0)
                {
                    _pauseButtons[_pauseIndex].onClick.Invoke();
                    return;
                }
                else if (KhangInput.Menu && Application.CanStreamedLevelBeLoaded(menuScene))
                {
                    ReturnToMenu();
                    return;
                }
            }
            if (!clock) return;

            float norm = clock.Normalized;
            if (fill)
            {
                var max = fill.anchorMax;
                max.x = norm;
                fill.anchorMax = max;
            }
            if (_playheadRt)
            {
                _playheadRt.anchorMin = new Vector2(norm, 0.5f);
                _playheadRt.anchorMax = new Vector2(norm, 0.5f);
                _playheadRt.anchoredPosition = new Vector2(0f, 2f);
            }

            string dir;
            Color c;
            switch (clock.Direction)
            {
                case TimeDirection.Forward: dir = ">>"; c = forwardColor; break;
                case TimeDirection.Backward: dir = "<<"; c = backwardColor; break;
                default: dir = "||"; c = frozenColor; break;
            }
            if (fillImage) fillImage.color = c;
            if (_playheadImg) _playheadImg.color = clock.CurrentRewindQualified ? EchoShadeUITheme.BrassBright : EchoShadeUITheme.TextPrimary;

            int timeCs = Mathf.RoundToInt(clock.CurrentTime * 100f);
            int rewindDs = Mathf.RoundToInt(clock.CurrentRewindAmount * 10f);
            bool changed = timeCs != _lastTimeCs || rewindDs != _lastRewindDs || clock.RewindCount != _lastCount
                || clock.CurrentRewindQualified != _lastQualified || clock.Direction != _lastDir;
            if (label && changed)
            {
                _lastTimeCs = timeCs; _lastRewindDs = rewindDs; _lastCount = clock.RewindCount;
                _lastQualified = clock.CurrentRewindQualified; _lastDir = clock.Direction;
                string colHex = clock.Direction == TimeDirection.Forward ? "#56b4c8"
                              : clock.Direction == TimeDirection.Backward ? "#e08a32"
                              : "#c2bdb0";
                string rewind = clock.CurrentRewindAmount > 0.05f
                    ? (clock.CurrentRewindQualified
                        ? $"   ·   <color=#f0c462>lùi {clock.CurrentRewindAmount:0.0}s (đủ tính)</color>"
                        : $"   ·   <color=#d9924d>lùi {clock.CurrentRewindAmount:0.0}s</color>")
                    : "";
                label.text = $"<color={colHex}>{dir}</color>  <b>G{clock.CurrentTime:0.0}</b> / {clock.duration:0}s   ·   Tua: {clock.RewindCount}{rewind}";
            }
        }

        void OnDisable() { if (_paused) Time.timeScale = 1f; }
    }
}
