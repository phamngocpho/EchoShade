using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace EchoShade
{
    /// <summary>
    /// MENU CHINH: nen san thuong pho Cu dang dong bang, toa tau treo giua troi.
    /// - Dieu khien duoc bang chuot (hover tu chuyen lua chon) VA ban phim (Len/Xuong, W/S, Enter/Space, Esc).
    /// - Esc dong theo thu tu: modal chi tiet Meta -> bang Meta -> bang Huong dan / Chon man.
    /// - GuidePanel trinh bay 2 cot thoang dang, tach muc ro rang, de doc.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public Button playButton, selectButton, guideButton, quitButton;
        public GameObject guidePanel, selectPanel;
        public Button guideClose, selectClose;
        public Button[] levelButtons;
        public Slider volume;
        public TMP_Text progressText;

        TMP_Text _volValueText;
        GameObject _modalDimmer;
        CanvasGroup _guideCg;
        CanvasGroup _selectCg;
        GameObject _activeModal;
        MetaPanelUI _metaPanel;

        readonly List<Button> _mainItems = new List<Button>();
        readonly List<Button> _selectItems = new List<Button>();
        int _mainIndex;
        int _selectIndex;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.volume = PlayerPrefs.GetFloat("ES_Volume", 0.8f);
            EchoShadeUITheme.EnsureEventSystem();

            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (canvas) StyleMainMenu(canvas.transform);

            if (guidePanel) guidePanel.SetActive(false);
            if (selectPanel) selectPanel.SetActive(false);
            if (_modalDimmer) _modalDimmer.SetActive(false);

            if (playButton) playButton.onClick.AddListener(() => GameFlow.Ensure().StartLevel(1));
            if (guideButton) guideButton.onClick.AddListener(() => ShowModal(guidePanel));
            if (guideClose) guideClose.onClick.AddListener(() => ShowModal(null));
            if (selectButton) selectButton.onClick.AddListener(() => ShowModal(selectPanel));
            if (selectClose) selectClose.onClick.AddListener(() => ShowModal(null));
            if (quitButton) quitButton.onClick.AddListener(Quit);

            int unlocked = GameFlow.Unlocked;
            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int lv = i + 1;
                    var b = levelButtons[i];
                    if (!b) continue;
                    bool isOpen = lv <= unlocked;
                    b.interactable = isOpen;
                    b.onClick.AddListener(() => GameFlow.Ensure().StartLevel(lv));
                    StyleLevelButton(b, isOpen);
                }
            }

            if (volume)
            {
                volume.value = AudioListener.volume;
                UpdateVolLabel(volume.value);
                volume.onValueChanged.AddListener(v =>
                {
                    AudioListener.volume = v;
                    PlayerPrefs.SetFloat("ES_Volume", v);
                    UpdateVolLabel(v);
                });
            }

            if (progressText) progressText.text = $"Đã mở {unlocked}/5 màn";

            if (canvas) _metaPanel = MetaPanelUI.AttachToCanvas(canvas, false);
            AchievementService.EnsureInitialized();
            AchievementToastUI.Ensure();

            BuildNavigationLists();
            SetMainSelection(0);
        }

        void BuildNavigationLists()
        {
            _mainItems.Clear();
            if (playButton) _mainItems.Add(playButton);
            if (selectButton) _mainItems.Add(selectButton);
            if (guideButton) _mainItems.Add(guideButton);
            if (quitButton) _mainItems.Add(quitButton);

            for (int i = 0; i < _mainItems.Count; i++)
            {
                int idx = i;
                EchoShadeUITheme.BindHover(_mainItems[i], () =>
                {
                    if (_activeModal != null || (_metaPanel && _metaPanel.IsAnyOpen)) return;
                    SetMainSelection(idx);
                });
            }

            _selectItems.Clear();
            if (levelButtons != null)
            {
                foreach (var b in levelButtons)
                    if (b && b.interactable) _selectItems.Add(b);
            }
            if (selectClose) _selectItems.Add(selectClose);

            for (int i = 0; i < _selectItems.Count; i++)
            {
                int idx = i;
                EchoShadeUITheme.BindHover(_selectItems[i], () =>
                {
                    if (_activeModal != selectPanel) return;
                    SetSelectSelection(idx);
                });
            }
        }

        void SetMainSelection(int idx)
        {
            if (_mainItems.Count == 0) return;
            _mainIndex = ((idx % _mainItems.Count) + _mainItems.Count) % _mainItems.Count;
            for (int i = 0; i < _mainItems.Count; i++)
            {
                var btn = _mainItems[i];
                if (!btn) continue;
                bool sel = i == _mainIndex;
                float sz = i == 0 ? 30f : 25f;
                EchoShadeUITheme.ApplyMenuTextButton(btn, sel, sz);
            }
        }

        void SetSelectSelection(int idx)
        {
            if (_selectItems.Count == 0) return;
            _selectIndex = ((idx % _selectItems.Count) + _selectItems.Count) % _selectItems.Count;
            for (int i = 0; i < _selectItems.Count; i++)
            {
                var btn = _selectItems[i];
                if (!btn) continue;
                bool sel = i == _selectIndex;
                bool isClose = btn == selectClose;
                EchoShadeUITheme.ApplyButton(btn, sel ? UIBtnKind.Primary : (isClose ? UIBtnKind.Ghost : UIBtnKind.Secondary), isClose ? 19f : 20f);
                var lbl = btn.GetComponentInChildren<TMP_Text>(true);
                if (lbl)
                {
                    lbl.alignment = isClose ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                    EchoShadeUITheme.Stretch(lbl.rectTransform, isClose ? 8f : 24f, 0f, isClose ? 8f : 56f, 0f);
                }
            }
        }

        public void BakeThemeInEditor()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (!canvas) return;
            StyleMainMenu(canvas.transform);
            if (guidePanel) guidePanel.SetActive(false);
            if (selectPanel) selectPanel.SetActive(false);
            if (_modalDimmer) _modalDimmer.SetActive(false);
            int unlocked = GameFlow.Unlocked;
            if (levelButtons != null)
                for (int i = 0; i < levelButtons.Length; i++)
                    if (levelButtons[i]) StyleLevelButton(levelButtons[i], (i + 1) <= unlocked);
            if (volume) { volume.value = PlayerPrefs.GetFloat("ES_Volume", 0.8f); UpdateVolLabel(volume.value); }
            if (progressText) progressText.text = $"Đã mở {unlocked}/5 màn";
        }

        void StyleMainMenu(Transform root)
        {
            if (root.Find("TitleRule") && root.Find("ModalDimmer"))
            {
                _volValueText = root.Find("VolPct")?.GetComponent<TMP_Text>();
                _modalDimmer = root.Find("ModalDimmer")?.gameObject;
                if (_modalDimmer)
                {
                    var b = _modalDimmer.GetComponent<Button>();
                    if (b) { b.onClick.RemoveAllListeners(); b.onClick.AddListener(() => ShowModal(null)); }
                }
                _guideCg = null;
                if (guidePanel)
                {
                    _guideCg = guidePanel.GetComponent<CanvasGroup>();
                    if (!_guideCg) _guideCg = guidePanel.AddComponent<CanvasGroup>();
                    EnsureStructuredGuideBody(EchoShadeUITheme.FindFont(true), EchoShadeUITheme.FindFont(false));
                }
                _selectCg = null;
                if (selectPanel)
                {
                    _selectCg = selectPanel.GetComponent<CanvasGroup>();
                    if (!_selectCg) _selectCg = selectPanel.AddComponent<CanvasGroup>();
                }
                return;
            }

            var boldFont = EchoShadeUITheme.FindFont(true);
            var regFont = EchoShadeUITheme.FindFont(false);

            EchoShadeUITheme.ReplaceLeftShadeWithGradient(root, "Shade", 0.50f, 0.78f);

            var titleTr = root.Find("Title");
            if (titleTr)
            {
                var titleTxt = titleTr.GetComponent<TMP_Text>();
                if (titleTxt)
                {
                    if (boldFont) titleTxt.font = boldFont;
                    titleTxt.fontSize = 96f;
                    titleTxt.color = EchoShadeUITheme.TextPrimary;
                    titleTxt.characterSpacing = 3f;
                    EchoShadeUITheme.AddTextShadow(titleTxt, 0.85f);
                }
                var tRt = (RectTransform)titleTr;
                tRt.anchorMin = new Vector2(0f, 1f);
                tRt.anchorMax = new Vector2(0f, 1f);
                tRt.pivot = new Vector2(0f, 1f);
                tRt.anchoredPosition = new Vector2(88f, -110f);
                tRt.sizeDelta = new Vector2(720f, 120f);

                var rule = EchoShadeUITheme.CreateDivider(root, "TitleRule", EchoShadeUITheme.Brass, false);
                rule.anchorMin = new Vector2(0f, 1f);
                rule.anchorMax = new Vector2(0f, 1f);
                rule.pivot = new Vector2(0f, 0.5f);
                rule.anchoredPosition = new Vector2(92f, -238f);
                rule.sizeDelta = new Vector2(280f, 3f);
            }

            var subTr = root.Find("Subtitle");
            if (subTr)
            {
                var subTxt = subTr.GetComponent<TMP_Text>();
                if (subTxt)
                {
                    if (regFont) subTxt.font = regFont;
                    subTxt.fontSize = 21f;
                    subTxt.color = new Color(0.86f, 0.83f, 0.77f, 0.92f);
                    subTxt.text = "EchoShade · Thành phố chỉ chạy khi anh bước.";
                    EchoShadeUITheme.AddTextShadow(subTxt, 0.78f);
                }
                var sRt = (RectTransform)subTr;
                sRt.anchorMin = new Vector2(0f, 1f);
                sRt.anchorMax = new Vector2(0f, 1f);
                sRt.pivot = new Vector2(0f, 1f);
                sRt.anchoredPosition = new Vector2(92f, -258f);
                sRt.sizeDelta = new Vector2(620f, 38f);
            }

            StyleMenuItem(playButton, true, -360f, 60f, "CHƠI", 30f);
            StyleMenuItem(selectButton, false, -434f, 52f, "Chọn màn", 25f);
            StyleMenuItem(guideButton, false, -496f, 52f, "Hướng dẫn", 25f);
            StyleMenuItem(quitButton, false, -558f, 52f, "Thoát", 25f);

            var volLabelTr = root.Find("VolLabel");
            if (volLabelTr)
            {
                var vlRt = (RectTransform)volLabelTr;
                vlRt.anchorMin = new Vector2(0f, 1f);
                vlRt.anchorMax = new Vector2(0f, 1f);
                vlRt.pivot = new Vector2(0f, 1f);
                vlRt.anchoredPosition = new Vector2(92f, -660f);
                vlRt.sizeDelta = new Vector2(120f, 32f);
                var vlTxt = volLabelTr.GetComponent<TMP_Text>();
                if (vlTxt)
                {
                    if (regFont) vlTxt.font = regFont;
                    vlTxt.fontSize = 17f;
                    vlTxt.color = EchoShadeUITheme.TextMuted;
                    vlTxt.alignment = TextAlignmentOptions.MidlineLeft;
                    EchoShadeUITheme.AddTextShadow(vlTxt, 0.75f);
                }
            }

            if (volume)
            {
                var slRt = (RectTransform)volume.transform;
                slRt.anchorMin = new Vector2(0f, 1f);
                slRt.anchorMax = new Vector2(0f, 1f);
                slRt.pivot = new Vector2(0f, 0.5f);
                slRt.anchoredPosition = new Vector2(204f, -676f);
                slRt.sizeDelta = new Vector2(200f, 22f);

                var bg = volume.transform.Find("Background")?.GetComponent<Image>();
                if (bg)
                {
                    bg.sprite = null;
                    bg.color = new Color(0.92f, 0.88f, 0.80f, 0.24f);
                    bg.rectTransform.anchorMin = new Vector2(0f, 0.40f);
                    bg.rectTransform.anchorMax = new Vector2(1f, 0.60f);
                    bg.rectTransform.offsetMin = Vector2.zero;
                    bg.rectTransform.offsetMax = Vector2.zero;
                }
                var fill = volume.fillRect ? volume.fillRect.GetComponent<Image>() : null;
                if (fill)
                {
                    fill.sprite = null;
                    fill.color = EchoShadeUITheme.Brass;
                    var fArea = volume.transform.Find("Fill Area") as RectTransform;
                    if (fArea)
                    {
                        fArea.anchorMin = new Vector2(0f, 0.40f);
                        fArea.anchorMax = new Vector2(1f, 0.60f);
                        fArea.offsetMin = Vector2.zero;
                        fArea.offsetMax = Vector2.zero;
                    }
                }
                var handle = volume.handleRect ? volume.handleRect.GetComponent<Image>() : null;
                if (handle)
                {
                    var knob = EchoShadeUITheme.GetSprite("ui_knob");
                    if (knob) { handle.sprite = knob; handle.type = Image.Type.Simple; }
                    handle.color = EchoShadeUITheme.BrassBright;
                    handle.rectTransform.sizeDelta = new Vector2(12f, 22f);
                }

                _volValueText = EchoShadeUITheme.CreateText("VolPct", root, regFont, 16f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
                _volValueText.rectTransform.anchorMin = new Vector2(0f, 1f);
                _volValueText.rectTransform.anchorMax = new Vector2(0f, 1f);
                _volValueText.rectTransform.pivot = new Vector2(0f, 0.5f);
                _volValueText.rectTransform.anchoredPosition = new Vector2(418f, -676f);
                _volValueText.rectTransform.sizeDelta = new Vector2(60f, 28f);
                _volValueText.alignment = TextAlignmentOptions.MidlineLeft;
                EchoShadeUITheme.AddTextShadow(_volValueText, 0.75f);
            }

            if (progressText)
            {
                var pRt = progressText.rectTransform;
                pRt.anchorMin = new Vector2(0f, 0f);
                pRt.anchorMax = new Vector2(0f, 0f);
                pRt.pivot = new Vector2(0f, 0f);
                pRt.anchoredPosition = new Vector2(92f, 44f);
                pRt.sizeDelta = new Vector2(360f, 32f);
                if (regFont) progressText.font = regFont;
                progressText.fontSize = 16f;
                progressText.color = new Color(0.84f, 0.76f, 0.58f, 0.85f);
                progressText.alignment = TextAlignmentOptions.MidlineLeft;
                EchoShadeUITheme.AddTextShadow(progressText, 0.75f);
            }

            _modalDimmer = new GameObject("ModalDimmer", typeof(RectTransform), typeof(Image), typeof(Button));
            _modalDimmer.transform.SetParent(root, false);
            EchoShadeUITheme.Stretch((RectTransform)_modalDimmer.transform, 0f);
            _modalDimmer.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.76f);
            var bdBtn = _modalDimmer.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(() => ShowModal(null));

            StyleGuidePanel(boldFont, regFont);
            StyleSelectPanel(boldFont, regFont);
        }

        void StyleMenuItem(Button btn, bool selected, float yTop, float height, string label, float fontSize)
        {
            if (!btn) return;
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(92f, yTop);
            rt.sizeDelta = new Vector2(300f, height);

            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl) lbl.text = label;
            EchoShadeUITheme.ApplyMenuTextButton(btn, selected, fontSize);
        }

        void StyleGuidePanel(TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!guidePanel) return;
            var rt = (RectTransform)guidePanel.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1080f, 700f);
            EchoShadeUITheme.ApplyPanel(guidePanel.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            _guideCg = guidePanel.GetComponent<CanvasGroup>();
            if (!_guideCg) _guideCg = guidePanel.AddComponent<CanvasGroup>();

            var title = guidePanel.transform.Find("GuideTitle")?.GetComponent<TMP_Text>();
            if (title)
            {
                if (boldFont) title.font = boldFont;
                title.fontSize = 34f;
                title.color = EchoShadeUITheme.BrassBright;
                title.alignment = TextAlignmentOptions.Center;
                title.rectTransform.offsetMin = new Vector2(40f, -76f);
                title.rectTransform.offsetMax = new Vector2(-40f, -22f);
            }

            if (!guidePanel.transform.Find("GuideDivider"))
            {
                var div = EchoShadeUITheme.CreateDivider(guidePanel.transform, "GuideDivider", EchoShadeUITheme.BrassSoft);
                div.anchorMin = new Vector2(0.05f, 1f);
                div.anchorMax = new Vector2(0.95f, 1f);
                div.offsetMin = new Vector2(0f, -88f);
                div.offsetMax = new Vector2(0f, -86f);
            }

            EnsureStructuredGuideBody(boldFont, regFont);

            if (!guidePanel.transform.Find("GuideKeys"))
            {
                var keysCard = new GameObject("GuideKeys", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
                keysCard.transform.SetParent(guidePanel.transform, false);
                var kRt = (RectTransform)keysCard.transform;
                kRt.anchorMin = new Vector2(0.05f, 0f);
                kRt.anchorMax = new Vector2(0.95f, 0f);
                kRt.pivot = new Vector2(0.5f, 0f);
                kRt.offsetMin = new Vector2(0f, 92f);
                kRt.offsetMax = new Vector2(0f, 140f);
                EchoShadeUITheme.ApplyPill(keysCard.GetComponent<Image>(), EchoShadeUITheme.CardSurface, EchoShadeUITheme.Hairline);

                var hlg = keysCard.GetComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(20, 20, 6, 6);
                hlg.spacing = 24f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "A/D", "Đi / Tua", boldFont, regFont, 12f, 14f);
                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "W/S", "Đổi làn", boldFont, regFont, 12f, 14f);
                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "Space", "Nhảy / Vượt", boldFont, regFont, 12f, 14f);
                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "E", "Nhặt / Đặt", boldFont, regFont, 12f, 14f);
                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "R", "Về hòm thư", boldFont, regFont, 12f, 14f);
                EchoShadeUITheme.CreateKeycapItem(keysCard.transform, "Esc", "Tạm dừng", boldFont, regFont, 12f, 14f);

                var border = keysCard.transform.Find("ES_Border");
                if (border)
                {
                    border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                    EchoShadeUITheme.Stretch((RectTransform)border, 0f);
                }
            }

            if (guideClose)
            {
                var cRt = (RectTransform)guideClose.transform;
                cRt.anchorMin = new Vector2(0.5f, 0f);
                cRt.anchorMax = new Vector2(0.5f, 0f);
                cRt.pivot = new Vector2(0.5f, 0f);
                cRt.anchoredPosition = new Vector2(0f, 24f);
                cRt.sizeDelta = new Vector2(220f, 48f);
                EchoShadeUITheme.ApplyButton(guideClose, UIBtnKind.Primary, 19f);
            }
        }

        void EnsureStructuredGuideBody(TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!guidePanel) return;

            var rt = (RectTransform)guidePanel.transform;
            rt.sizeDelta = new Vector2(1080f, 700f);

            // Hide legacy wall-of-text GuideText
            var legacy = guidePanel.transform.Find("GuideText");
            if (legacy) legacy.gameObject.SetActive(false);

            if (guidePanel.transform.Find("GuideColumns")) return;

            var cols = new GameObject("GuideColumns", typeof(RectTransform));
            cols.transform.SetParent(guidePanel.transform, false);
            var cRt = (RectTransform)cols.transform;
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.offsetMin = new Vector2(54f, 162f);
            cRt.offsetMax = new Vector2(-54f, -108f);

            // Vertical center separator matching SignFrame
            var vSep = EchoShadeUITheme.CreateImage("CenterLine", cols.transform, EchoShadeUITheme.Hairline);
            vSep.rectTransform.anchorMin = new Vector2(0.5f, 0.04f);
            vSep.rectTransform.anchorMax = new Vector2(0.5f, 0.96f);
            vSep.rectTransform.offsetMin = new Vector2(-0.75f, 0f);
            vSep.rectTransform.offsetMax = new Vector2(0.75f, 0f);

            var leftCol = CreateGuideColumn("ColLeft", cols.transform, new Vector2(0f, 0f), new Vector2(0.475f, 1f));
            var rightCol = CreateGuideColumn("ColRight", cols.transform, new Vector2(0.525f, 0f), new Vector2(1f, 1f));

            AddGuideSection(leftCol, "THỜI GIAN = VỊ TRÍ",
                "Đi tới (D) thì thời gian chạy. Lùi lại (A) thì thời gian tua ngược.\nĐứng im thì thành phố nín thở.\nĐổi làn (W/S) và nhảy (Space) không làm thời gian trôi.",
                boldFont, regFont);

            AddGuideSection(leftCol, "NHỊP HỌC ANH",
                "Mỗi lần lùi một mạch từ 2 giây trên thước trở lên, NHỊP nhớ làn anh đã đi và chỗ anh dừng, rồi tăng một bậc:\nXanh  >  Vàng  >  Cam  >  Đỏ.\nVòng đỏ trên sàn báo nơi nó sắp ra tay.",
                boldFont, regFont);

            AddGuideSection(leftCol, "ĐỒ VẬT & VẬT NEO",
                "Đồ theo lịch (tàu, cẩu, giá treo) chạy theo thời gian.\nVật neo (thùng, móc) khi đặt xuống (E) nằm ngoài thời gian — tua lại vẫn đứng yên tại chỗ.\nRơi khỏi sân khấu sẽ tự hồi vị về chỗ cũ.",
                boldFont, regFont);

            AddGuideSection(rightCol, "BÀN ĐẠP",
                "Bàn đạp tải chỉ nhận vật nặng.\nBàn đạp cảm biến chỉ nhận người — hoặc Ảnh vọng của anh.",
                boldFont, regFont);

            AddGuideSection(rightCol, "ẢNH VỌNG (BẬC 3)",
                "Khi NHỊP ở bậc 3, mỗi lần lùi đủ xa sẽ xuất hiện một bóng đi lại đúng đường anh vừa đi.\nBóng đứng được trên bàn đạp, kéo được mắt tháp và có thể bị vật neo chặn lại.",
                boldFont, regFont);

            AddGuideSection(rightCol, "MÁU & THÙNG THƯ",
                "Anh có 3 máu.\nHết máu (hoặc bấm R) sẽ quay về thùng thư gần nhất.\nCái giá phải trả: NHỊP hạ một bậc và quên điều vừa học.",
                boldFont, regFont);
        }

        static Transform CreateGuideColumn(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var vlg = go.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 24f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return go.transform;
        }

        static void AddGuideSection(Transform col, string heading, string body, TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            var sec = new GameObject("Sec_" + heading, typeof(RectTransform), typeof(VerticalLayoutGroup));
            sec.transform.SetParent(col, false);
            var vlg = sec.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var hRow = new GameObject("HeadRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hRow.transform.SetParent(sec.transform, false);
            var hl = hRow.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 10f;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;

            var bar = EchoShadeUITheme.CreateImage("Bar", hRow.transform, EchoShadeUITheme.Brass);
            var bl = bar.gameObject.AddComponent<LayoutElement>();
            bl.minWidth = 4f; bl.preferredWidth = 4f; bl.minHeight = 18f; bl.preferredHeight = 18f;

            var ht = EchoShadeUITheme.CreateText("Heading", hRow.transform, boldFont, 17.5f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            ht.text = heading;
            ht.alignment = TextAlignmentOptions.MidlineLeft;
            ht.characterSpacing = 1.5f;
            ht.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var bt = EchoShadeUITheme.CreateText("Body", sec.transform, regFont, 16.5f, FontStyles.Normal, EchoShadeUITheme.TextPrimary);
            bt.text = body;
            bt.alignment = TextAlignmentOptions.TopLeft;
            bt.lineSpacing = 10f;
            bt.paragraphSpacing = 4f;
        }

        void StyleSelectPanel(TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!selectPanel) return;
            var rt = (RectTransform)selectPanel.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(640f, 620f);
            EchoShadeUITheme.ApplyPanel(selectPanel.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            _selectCg = selectPanel.GetComponent<CanvasGroup>();
            if (!_selectCg) _selectCg = selectPanel.AddComponent<CanvasGroup>();

            var title = selectPanel.transform.Find("SelectTitle")?.GetComponent<TMP_Text>();
            if (title)
            {
                if (boldFont) title.font = boldFont;
                title.fontSize = 34f;
                title.fontStyle = FontStyles.Bold;
                title.color = EchoShadeUITheme.BrassBright;
                title.alignment = TextAlignmentOptions.Center;
                title.rectTransform.offsetMin = new Vector2(40f, -78f);
                title.rectTransform.offsetMax = new Vector2(-40f, -22f);
            }

            if (!selectPanel.transform.Find("SelectDivider"))
            {
                var div = EchoShadeUITheme.CreateDivider(selectPanel.transform, "SelectDivider", EchoShadeUITheme.BrassSoft);
                div.anchorMin = new Vector2(0.08f, 1f);
                div.anchorMax = new Vector2(0.92f, 1f);
                div.offsetMin = new Vector2(0f, -90f);
                div.offsetMax = new Vector2(0f, -88f);
            }

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    var b = levelButtons[i];
                    if (!b) continue;
                    var bRt = (RectTransform)b.transform;
                    bRt.anchorMin = new Vector2(0.5f, 1f);
                    bRt.anchorMax = new Vector2(0.5f, 1f);
                    bRt.pivot = new Vector2(0.5f, 1f);
                    bRt.anchoredPosition = new Vector2(0f, -112f - i * 78f);
                    bRt.sizeDelta = new Vector2(540f, 62f);
                }
            }

            if (selectClose)
            {
                var cRt = (RectTransform)selectClose.transform;
                cRt.anchorMin = new Vector2(0.5f, 0f);
                cRt.anchorMax = new Vector2(0.5f, 0f);
                cRt.pivot = new Vector2(0.5f, 0f);
                cRt.anchoredPosition = new Vector2(0f, 24f);
                cRt.sizeDelta = new Vector2(220f, 48f);
                EchoShadeUITheme.ApplyButton(selectClose, UIBtnKind.Ghost, 19f);
            }
        }

        void StyleLevelButton(Button b, bool unlocked)
        {
            EchoShadeUITheme.ApplyButton(b, unlocked ? UIBtnKind.Secondary : UIBtnKind.Ghost, 20f);
            var lbl = b.GetComponentInChildren<TMP_Text>(true);
            if (lbl)
            {
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                EchoShadeUITheme.Stretch(lbl.rectTransform, 24f, 0f, 56f, 0f);
                lbl.color = unlocked ? EchoShadeUITheme.TextPrimary : EchoShadeUITheme.TextDim;
            }
            var oldLock = b.transform.Find("LockIcon");
            if (oldLock) oldLock.gameObject.SetActive(!unlocked);
            if (!unlocked && !oldLock)
            {
                var lockImg = EchoShadeUITheme.CreateImage("LockIcon", b.transform, EchoShadeUITheme.TextDim, "ui_lock");
                lockImg.preserveAspect = true;
                var lRt = lockImg.rectTransform;
                lRt.anchorMin = new Vector2(1f, 0.5f);
                lRt.anchorMax = new Vector2(1f, 0.5f);
                lRt.pivot = new Vector2(1f, 0.5f);
                lRt.anchoredPosition = new Vector2(-20f, 0f);
                lRt.sizeDelta = new Vector2(22f, 22f);
            }
        }

        void ShowModal(GameObject target)
        {
            _activeModal = target;
            if (guidePanel) guidePanel.SetActive(target == guidePanel);
            if (selectPanel) selectPanel.SetActive(target == selectPanel);
            if (_modalDimmer) _modalDimmer.SetActive(target != null);

            if (target)
            {
                if (_modalDimmer) _modalDimmer.transform.SetAsLastSibling();
                target.transform.SetAsLastSibling();
                var cg = target == guidePanel ? _guideCg : _selectCg;
                if (cg) cg.alpha = 0f;
                if (target == selectPanel) SetSelectSelection(0);
            }
            else
            {
                SetMainSelection(_mainIndex);
            }
        }

        void UpdateVolLabel(float v)
        {
            if (_volValueText) _volValueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        }

        void Update()
        {
            if (EchoShadeUITheme.IsTypingInInputField())
            {
                if (KhangInput.Pause && _metaPanel) _metaPanel.HandleEscape();
                return;
            }

            // 1. Esc closes top-most open layer cleanly: Meta modals -> Meta panel -> Guide/Select
            if (KhangInput.Pause)
            {
                if (_metaPanel && _metaPanel.HandleEscape()) return;
                if (_activeModal != null) { ShowModal(null); return; }
            }

            // Ignore menu keyboard navigation while MetaPanel is open
            if (_metaPanel && _metaPanel.IsAnyOpen) return;

            // 2. Smooth fade for Guide/Select
            if (_activeModal)
            {
                var cg = _activeModal == guidePanel ? _guideCg : _selectCg;
                if (cg && cg.alpha < 1f)
                    cg.alpha = Mathf.MoveTowards(cg.alpha, 1f, Time.unscaledDeltaTime * 9f);

                if (_activeModal == selectPanel)
                {
                    if (KhangInput.FarLane) SetSelectSelection(_selectIndex - 1);
                    else if (KhangInput.NearLane) SetSelectSelection(_selectIndex + 1);
                    else if (KhangInput.Submit && _selectItems.Count > 0)
                        _selectItems[_selectIndex].onClick.Invoke();
                }
                else if (_activeModal == guidePanel)
                {
                    if (KhangInput.Submit) ShowModal(null);
                }
                return;
            }

            // 3. Main Menu keyboard navigation (W/S, Up/Down, Enter/Space)
            if (KhangInput.FarLane) SetMainSelection(_mainIndex - 1);
            else if (KhangInput.NearLane) SetMainSelection(_mainIndex + 1);
            else if (KhangInput.Submit && _mainItems.Count > 0)
                _mainItems[_mainIndex].onClick.Invoke();
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
