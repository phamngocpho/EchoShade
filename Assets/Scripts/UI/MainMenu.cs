using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace EchoShade
{
    /// <summary>
    /// MENU CHINH: nen san thuong pho Cu dang dong bang, toa tau treo giua troi.
    /// Open atmospheric typography directly over the dusk sky — zero rounded SaaS cards.
    /// Guide/Select modals use the exact SignBoard/SignFrame enamel street-sign look.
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

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.volume = PlayerPrefs.GetFloat("ES_Volume", 0.8f);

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

            if (canvas) MetaPanelUI.AttachToCanvas(canvas, false);
            AchievementService.EnsureInitialized();
            AchievementToastUI.Ensure();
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

            // Soft atmospheric fade — lets rooftop sunset shine through
            EchoShadeUITheme.ReplaceLeftShadeWithGradient(root, "Shade", 0.50f, 0.78f);

            // Stark title lockup directly over sky (no SaaS eyebrow caps)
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

                // Clean flat painted SignFrame rule underneath title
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

            // Minimal atmospheric typographic menu items (no stacked rounded cards!)
            StyleMenuItem(playButton, true, -360f, 62f, "CHƠI", 30f);
            StyleMenuItem(selectButton, false, -442f, 48f, "Chọn màn", 25f);
            StyleMenuItem(guideButton, false, -502f, 48f, "Hướng dẫn", 25f);
            StyleMenuItem(quitButton, false, -562f, 48f, "Thoát", 25f);

            // Raw minimalist volume fader directly over background (no card box!)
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

            // Quiet raw corner text (no pill box!)
            if (progressText)
            {
                var pRt = progressText.rectTransform;
                pRt.anchorMin = new Vector2(0f, 0f);
                pRt.anchorMax = new Vector2(0f, 0f);
                pRt.pivot = new Vector2(0f, 0f);
                pRt.anchoredPosition = new Vector2(92f, 44f);
                pRt.sizeDelta = new Vector2(320f, 32f);
                if (regFont) progressText.font = regFont;
                progressText.fontSize = 16f;
                progressText.color = new Color(0.84f, 0.76f, 0.58f, 0.85f);
                progressText.alignment = TextAlignmentOptions.MidlineLeft;
                EchoShadeUITheme.AddTextShadow(progressText, 0.75f);
            }

            // Modal dimmer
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

        void StyleMenuItem(Button btn, bool isPrimary, float yTop, float height, string label, float fontSize)
        {
            if (!btn) return;
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(92f, yTop);
            rt.sizeDelta = new Vector2(isPrimary ? 290f : 260f, height);

            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl) lbl.text = label;
            EchoShadeUITheme.ApplyMenuTextButton(btn, isPrimary, fontSize);
        }

        void StyleGuidePanel(TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!guidePanel) return;
            var rt = (RectTransform)guidePanel.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(1020f, 720f);
            EchoShadeUITheme.ApplyPanel(guidePanel.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            _guideCg = guidePanel.GetComponent<CanvasGroup>();
            if (!_guideCg) _guideCg = guidePanel.AddComponent<CanvasGroup>();

            var title = guidePanel.transform.Find("GuideTitle")?.GetComponent<TMP_Text>();
            if (title)
            {
                if (boldFont) title.font = boldFont;
                title.fontSize = 36f;
                title.color = EchoShadeUITheme.BrassBright;
                title.alignment = TextAlignmentOptions.Center;
                title.rectTransform.offsetMin = new Vector2(40f, -80f);
                title.rectTransform.offsetMax = new Vector2(-40f, -24f);
            }

            if (!guidePanel.transform.Find("GuideDivider"))
            {
                var div = EchoShadeUITheme.CreateDivider(guidePanel.transform, "GuideDivider", EchoShadeUITheme.BrassSoft);
                div.anchorMin = new Vector2(0.06f, 1f);
                div.anchorMax = new Vector2(0.94f, 1f);
                div.offsetMin = new Vector2(0f, -92f);
                div.offsetMax = new Vector2(0f, -90f);
            }

            var txt = guidePanel.transform.Find("GuideText")?.GetComponent<TMP_Text>();
            if (txt)
            {
                if (regFont) txt.font = regFont;
                txt.fontSize = 18.5f;
                txt.lineSpacing = 8f;
                txt.color = EchoShadeUITheme.TextPrimary;
                int keyLineIdx = txt.text.IndexOf("<b>Phím:");
                if (keyLineIdx < 0) keyLineIdx = txt.text.IndexOf("Phím:");
                if (keyLineIdx > 0) txt.text = txt.text.Substring(0, keyLineIdx).TrimEnd();
                txt.rectTransform.anchorMin = new Vector2(0f, 0f);
                txt.rectTransform.anchorMax = new Vector2(1f, 1f);
                txt.rectTransform.offsetMin = new Vector2(56f, 162f);
                txt.rectTransform.offsetMax = new Vector2(-56f, -110f);
            }

            if (!guidePanel.transform.Find("GuideKeys"))
            {
                var keysCard = new GameObject("GuideKeys", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
                keysCard.transform.SetParent(guidePanel.transform, false);
                var kRt = (RectTransform)keysCard.transform;
                kRt.anchorMin = new Vector2(0.055f, 0f);
                kRt.anchorMax = new Vector2(0.945f, 0f);
                kRt.pivot = new Vector2(0.5f, 0f);
                kRt.offsetMin = new Vector2(0f, 94f);
                kRt.offsetMax = new Vector2(0f, 142f);
                EchoShadeUITheme.ApplyPill(keysCard.GetComponent<Image>(), EchoShadeUITheme.CardSurface, EchoShadeUITheme.Hairline);

                var hlg = keysCard.GetComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(20, 20, 6, 6);
                hlg.spacing = 22f;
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
                EchoShadeUITheme.ApplyButton(guideClose, UIBtnKind.Secondary, 19f);
            }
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
                EchoShadeUITheme.ApplyButton(selectClose, UIBtnKind.Secondary, 19f);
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
            }
        }

        void UpdateVolLabel(float v)
        {
            if (_volValueText) _volValueText.text = $"{Mathf.RoundToInt(v * 100f)}%";
        }

        void Update()
        {
            if (KhangInput.Pause && _activeModal != null)
                ShowModal(null);

            if (_activeModal)
            {
                var cg = _activeModal == guidePanel ? _guideCg : _selectCg;
                if (cg && cg.alpha < 1f)
                    cg.alpha = Mathf.MoveTowards(cg.alpha, 1f, Time.unscaledDeltaTime * 9f);
            }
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
