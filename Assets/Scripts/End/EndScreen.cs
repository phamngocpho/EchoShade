using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace EchoShade
{
    /// <summary>
    /// MAN KET: typography tran, thien ve cam giac dien anh, cac the thong tin dung dung mau bien bao SignBoard/SignFrame.
    /// </summary>
    public class EndScreen : MonoBehaviour
    {
        public const string LangName = "Kết Lặng";
        public const string VongName = "Kết Vọng";
        public const string LangLine = "Không đủ dữ liệu để chắc. Lần này tôi quên. Anh đi giao nốt những thư còn lại.";
        public const string VongLine = "Thư đã tới. Tôi cũng đã thuộc đường của anh. Lần khác tôi đứng sẵn ở đó.";
        public const string LangDesc = "Ảnh vọng bị thùng neo chặn ở G25. Tháp tắt từng vòng, bóng đứng yên rồi tan. Toa tàu treo trên trời hạ xuống ray, như một lịch mới.";
        public const string LangAllLine = "Anh mang theo đủ mười mảnh. Tôi để anh giữ chúng. Lịch không cần nhớ thay anh nữa.";
        public const string VongAllLine = "Mười mảnh, đủ thành một người. Ca đêm sau, tôi sẽ gọi đúng tên anh.";
        public const string VongDesc = "Ảnh vọng đi hết quỹ đạo. Tháp tắt, thành phố chạy lại. Trên sân thượng phố Cũ, một Khang trong suốt vẫn bước đúng ca đêm đó.";

        public TMP_Text titleText, lineText, statsText, descText, unseenText;
        public Button restartButton, quitButton, menuButton;
        public GameObject langRoot, vongRoot;
        public string firstScene = "Level1";
        [Tooltip("Xem truoc trong editor khi khong co GameFlow: true = Ket Vong.")]
        public bool previewVong;

        public string EndingName { get; private set; }
        public string EndingLine { get; private set; }
        public bool IsVong { get; private set; }
        public string ExtraLine { get; private set; } = "";

        TMP_InputField _nameInput;
        TMP_Text _nameFeedback;
        int _activeRunNumber;
        Image _quoteAccent;
        RectTransform _statsCardRt;

        void Start()
        {
            EchoShadeUITheme.EnsureEventSystem();
            var gf = GameFlow.Instance;
            bool vong = gf && gf.HasEnding ? gf.EndingVong : previewVong;
            _activeRunNumber = gf ? gf.CurrentRunNumber : 0;

            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (canvas) StyleEndScreen(canvas.transform, vong);

            Show(gf ? gf.TotalRewinds : 0, gf ? gf.MaxTier : 0, vong);

            if (restartButton) restartButton.onClick.AddListener(Restart);
            if (quitButton) quitButton.onClick.AddListener(Quit);
            if (menuButton) menuButton.onClick.AddListener(() => GameFlow.Ensure().GoMenu());

            if (canvas) MetaPanelUI.AttachToCanvas(canvas, true);
            BuildNameInput();
            AchievementToastUI.Ensure();
        }

        public void BakeThemeInEditor()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (!canvas) return;
            StyleEndScreen(canvas.transform, previewVong);
            Show(0, 0, previewVong);
        }

        void StyleEndScreen(Transform root, bool vong)
        {
            if (root.Find("EndDivider") && root.Find("QuoteBlock"))
            {
                _quoteAccent = root.Find("QuoteBlock/QuoteAccent")?.GetComponent<Image>();
                _statsCardRt = root.Find("StatsCard") as RectTransform;
                return;
            }

            var boldFont = EchoShadeUITheme.FindFont(true);
            var regFont = EchoShadeUITheme.FindFont(false);
            Color accent = vong ? EchoShadeUITheme.AmberPrimary : EchoShadeUITheme.CyanAccent;

            EchoShadeUITheme.ReplaceLeftShadeWithGradient(root, "Shade", 0.66f, 0.88f);

            // Stark title straight on dusk sky
            if (titleText)
            {
                if (boldFont) titleText.font = boldFont;
                titleText.fontSize = 84f;
                titleText.color = EchoShadeUITheme.TextPrimary;
                titleText.characterSpacing = 3f;
                EchoShadeUITheme.AddTextShadow(titleText, 0.85f);
                var tRt = titleText.rectTransform;
                tRt.anchorMin = new Vector2(0f, 1f); tRt.anchorMax = new Vector2(0f, 1f);
                tRt.pivot = new Vector2(0f, 1f);
                tRt.anchoredPosition = new Vector2(88f, -84f);
                tRt.sizeDelta = new Vector2(760f, 102f);
            }

            var div = EchoShadeUITheme.CreateDivider(root, "EndDivider", EchoShadeUITheme.Brass);
            div.anchorMin = new Vector2(0f, 1f); div.anchorMax = new Vector2(0f, 1f);
            div.pivot = new Vector2(0f, 0.5f);
            div.anchoredPosition = new Vector2(92f, -192f);
            div.sizeDelta = new Vector2(360f, 3f);

            // Clean open quote block (vertical signal bar, NO heavy card box)
            if (lineText)
            {
                var qGo = new GameObject("QuoteBlock", typeof(RectTransform));
                qGo.transform.SetParent(root, false);
                var qRt = (RectTransform)qGo.transform;
                qRt.anchorMin = new Vector2(0f, 1f); qRt.anchorMax = new Vector2(0f, 1f);
                qRt.pivot = new Vector2(0f, 1f);
                qRt.anchoredPosition = new Vector2(92f, -220f);
                qRt.sizeDelta = new Vector2(820f, 128f);

                _quoteAccent = EchoShadeUITheme.CreateImage("QuoteAccent", qGo.transform, accent);
                var qaRt = _quoteAccent.rectTransform;
                qaRt.anchorMin = new Vector2(0f, 0f); qaRt.anchorMax = new Vector2(0f, 1f);
                qaRt.pivot = new Vector2(0f, 0.5f);
                qaRt.offsetMin = new Vector2(0f, 6f);
                qaRt.offsetMax = new Vector2(4f, -6f);

                lineText.transform.SetParent(qGo.transform, false);
                EchoShadeUITheme.Stretch(lineText.rectTransform, 22f, 4f, 8f, 4f);
                if (regFont) lineText.font = regFont;
                lineText.fontSize = 24f;
                lineText.lineSpacing = 8f;
                lineText.paragraphSpacing = 6f;
                lineText.color = EchoShadeUITheme.TextPrimary;
                lineText.alignment = TextAlignmentOptions.MidlineLeft;
                lineText.textWrappingMode = TextWrappingModes.Normal;
                EchoShadeUITheme.AddTextShadow(lineText, 0.85f);
            }

            if (descText)
            {
                if (regFont) descText.font = regFont;
                descText.fontSize = 20f;
                descText.color = EchoShadeUITheme.TextMuted;
                descText.lineSpacing = 8f;
                EchoShadeUITheme.AddTextShadow(descText, 0.78f);
                var dRt = descText.rectTransform;
                dRt.anchorMin = new Vector2(0f, 1f); dRt.anchorMax = new Vector2(0f, 1f);
                dRt.pivot = new Vector2(0f, 1f);
                dRt.anchoredPosition = new Vector2(92f, -368f);
                dRt.sizeDelta = new Vector2(820f, 102f);
            }

            // Sharp SignBoard/SignFrame stat strip
            if (statsText)
            {
                var sCard = new GameObject("StatsCard", typeof(RectTransform), typeof(Image));
                sCard.transform.SetParent(root, false);
                _statsCardRt = (RectTransform)sCard.transform;
                _statsCardRt.anchorMin = new Vector2(0f, 1f); _statsCardRt.anchorMax = new Vector2(0f, 1f);
                _statsCardRt.pivot = new Vector2(0f, 1f);
                _statsCardRt.anchoredPosition = new Vector2(92f, -490f);
                _statsCardRt.sizeDelta = new Vector2(820f, 106f);
                EchoShadeUITheme.ApplyPanel(sCard.GetComponent<Image>(), EchoShadeUITheme.GlassDark, EchoShadeUITheme.BrassSoft, true);

                statsText.transform.SetParent(sCard.transform, false);
                EchoShadeUITheme.Stretch(statsText.rectTransform, 24f, 10f, 24f, 10f);
                if (regFont) statsText.font = regFont;
                statsText.fontSize = 19.5f;
                statsText.lineSpacing = 12f;
                statsText.color = EchoShadeUITheme.TextPrimary;
                statsText.alignment = TextAlignmentOptions.MidlineLeft;
                statsText.textWrappingMode = TextWrappingModes.Normal;
            }

            if (unseenText)
            {
                var uGo = new GameObject("UnseenStrip", typeof(RectTransform), typeof(Image));
                uGo.transform.SetParent(root, false);
                var uRt = (RectTransform)uGo.transform;
                uRt.anchorMin = new Vector2(0f, 1f); uRt.anchorMax = new Vector2(0f, 1f);
                uRt.pivot = new Vector2(0f, 1f);
                uRt.anchoredPosition = new Vector2(92f, -700f);
                uRt.sizeDelta = new Vector2(820f, 68f);
                EchoShadeUITheme.ApplyPanel(uGo.GetComponent<Image>(), new Color(0.10f, 0.12f, 0.17f, 0.85f), EchoShadeUITheme.Hairline);

                var bar = EchoShadeUITheme.CreateImage("Bar", uGo.transform, EchoShadeUITheme.Brass);
                bar.rectTransform.anchorMin = new Vector2(0f, 0f);
                bar.rectTransform.anchorMax = new Vector2(0f, 1f);
                bar.rectTransform.offsetMin = Vector2.zero;
                bar.rectTransform.offsetMax = new Vector2(4f, 0f);

                unseenText.transform.SetParent(uGo.transform, false);
                EchoShadeUITheme.Stretch(unseenText.rectTransform, 20f, 8f, 18f, 8f);
                if (regFont) unseenText.font = regFont;
                unseenText.fontSize = 17f;
                unseenText.lineSpacing = 6f;
                unseenText.color = EchoShadeUITheme.TextPrimary;
                unseenText.alignment = TextAlignmentOptions.MidlineLeft;
                unseenText.textWrappingMode = TextWrappingModes.Normal;
            }

            StyleActionButton(restartButton, new Vector2(92f, 84f), new Vector2(300f, 56f), UIBtnKind.Primary);
            StyleActionButton(menuButton, new Vector2(410f, 84f), new Vector2(250f, 56f), UIBtnKind.Secondary);
            StyleActionButton(quitButton, new Vector2(678f, 84f), new Vector2(234f, 56f), UIBtnKind.Ghost);
        }

        void StyleActionButton(Button btn, Vector2 pos, Vector2 size, UIBtnKind kind)
        {
            if (!btn) return;
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl)
            {
                var boldF = EchoShadeUITheme.FindFont(true);
                if (boldF) lbl.font = boldF;
                lbl.alignment = TextAlignmentOptions.Center;
            }
            EchoShadeUITheme.ApplyButton(btn, kind, 20f);
        }

        public void Show(int rewinds, int maxTier, bool vong)
        {
            IsVong = vong;
            EndingName = vong ? VongName : LangName;
            EndingLine = vong ? VongLine : LangLine;
            Color accent = vong ? EchoShadeUITheme.AmberPrimary : EchoShadeUITheme.CyanAccent;
            if (_quoteAccent) _quoteAccent.color = accent;

            if (titleText) titleText.text = EndingName.ToUpperInvariant();
            ExtraLine = MemoryStore.AllCollected ? (vong ? VongAllLine : LangAllLine) : "";
            if (lineText)
            {
                string speakerCol = vong ? "#e08a32" : "#56b4c8";
                lineText.text = $"<size=62%><color={speakerCol}><b>NHỊP</b></color></size>\n“{EndingLine}”"
                    + (ExtraLine.Length > 0 ? $"\n<size=78%><color=#9fd8ff>“{ExtraLine}”</color></size>" : "");
            }
            if (descText) descText.text = vong ? VongDesc : LangDesc;

            var gf = GameFlow.Instance;
            int deaths = gf ? gf.TotalDeaths : 0;
            float runSec = gf ? gf.TotalRunSeconds : 0f;
            int rank = _activeRunNumber > 0 ? LeaderboardService.GetOverallRank(_activeRunNumber) : -1;
            string rankStr = rank > 0 ? $"#{rank}" : "—";
            string runIdStr = _activeRunNumber > 0 ? LeaderboardService.FormatRunId(_activeRunNumber) : "Run#0000";

            if (statsText)
            {
                statsText.textWrappingMode = TextWrappingModes.Normal;
                statsText.fontSize = 19.5f;
                statsText.text =
                    $"<b><color=#ebc16b>{runIdStr}</color></b>   ·   Hạng: <b><color=#ebc16b>{rankStr}</color></b>   ·   Thời gian: <b><color=#ebc16b>{LeaderboardService.FormatTime(runSec)}</color></b>\n" +
                    $"Mảnh nhớ: <color=#85cad8><b>{MemoryStore.Count}/{MemoryStore.Total}</b></color>   ·   Tổng lần tua: <b>{rewinds}</b>   ·   Số lần chết: <b>{deaths}</b>   ·   Bậc NHỊP max: <b>{maxTier}</b>";
            }

            if (langRoot) langRoot.SetActive(!vong);
            if (vongRoot) vongRoot.SetActive(vong);
            if (unseenText)
            {
                bool seenL = PlayerPrefs.GetInt("ES_SeenLang", 0) == 1 || !vong;
                bool seenV = PlayerPrefs.GetInt("ES_SeenVong", 0) == 1 || vong;
                if (seenL && seenV) unseenText.text = "Bạn đã khám phá cả hai kết cục của EchoShade.";
                else if (!seenV) unseenText.text = "Kết chưa thấy: <b>Kết Vọng</b> — ở tầng 2 Tháp Nhịp, đừng đặt thùng vào ô vàng; để Ảnh vọng đi hết đường.";
                else unseenText.text = "Kết chưa thấy: <b>Kết Lặng</b> — ở tầng 2 Tháp Nhịp, đặt thùng vào ô vàng G25 làn gần để chặn Ảnh vọng.";
            }
        }

        void BuildNameInput()
        {
            if (!_statsCardRt || _nameInput) return;
            var regFont = EchoShadeUITheme.FindFont(false);
            var boldFont = EchoShadeUITheme.FindFont(true);
            var parent = _statsCardRt.parent;

            var rowGo = new GameObject("PlayerNameRow", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rRt = (RectTransform)rowGo.transform;
            rRt.anchorMin = new Vector2(0f, 1f); rRt.anchorMax = new Vector2(0f, 1f);
            rRt.pivot = new Vector2(0f, 1f);
            rRt.anchoredPosition = new Vector2(92f, -616f);
            rRt.sizeDelta = new Vector2(820f, 50f);

            var inGo = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inGo.transform.SetParent(rowGo.transform, false);
            var inRt = (RectTransform)inGo.transform;
            inRt.anchorMin = new Vector2(0f, 0f);
            inRt.anchorMax = new Vector2(0.76f, 1f);
            inRt.offsetMin = Vector2.zero;
            inRt.offsetMax = new Vector2(-10f, 0f);
            EchoShadeUITheme.ApplyPanel(inGo.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.BrassSoft);

            var textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inGo.transform, false);
            EchoShadeUITheme.Stretch((RectTransform)textArea.transform, 16f, 6f, 16f, 6f);

            var ph = EchoShadeUITheme.CreateText("Placeholder", textArea.transform, regFont, 17.5f, FontStyles.Italic, EchoShadeUITheme.TextDim);
            ph.text = "Nhập tên lưu thành tích (bỏ trống = " + (_activeRunNumber > 0 ? LeaderboardService.FormatRunId(_activeRunNumber) : "Run#XXXX") + ")";
            ph.alignment = TextAlignmentOptions.MidlineLeft;
            EchoShadeUITheme.Stretch(ph.rectTransform, 0f);

            var tx = EchoShadeUITheme.CreateText("Text", textArea.transform, regFont, 19f, FontStyles.Normal, EchoShadeUITheme.TextPrimary);
            tx.alignment = TextAlignmentOptions.MidlineLeft;
            EchoShadeUITheme.Stretch(tx.rectTransform, 0f);

            _nameInput = inGo.GetComponent<TMP_InputField>();
            _nameInput.textViewport = (RectTransform)textArea.transform;
            _nameInput.textComponent = tx;
            _nameInput.placeholder = ph;
            _nameInput.characterLimit = 24;

            var btnGo = new GameObject("SaveNameBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(rowGo.transform, false);
            var btnRt = (RectTransform)btnGo.transform;
            btnRt.anchorMin = new Vector2(0.76f, 0f);
            btnRt.anchorMax = new Vector2(1f, 1f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;

            var bTxt = EchoShadeUITheme.CreateText("Label", btnGo.transform, boldFont, 18f, FontStyles.Bold, EchoShadeUITheme.TextDark);
            bTxt.text = "LƯU TÊN";
            bTxt.alignment = TextAlignmentOptions.Center;
            EchoShadeUITheme.Stretch(bTxt.rectTransform, 6f);

            var saveBtn = btnGo.GetComponent<Button>();
            EchoShadeUITheme.ApplyButton(saveBtn, UIBtnKind.Primary, 17.5f);
            saveBtn.onClick.AddListener(SavePlayerName);

            _nameFeedback = EchoShadeUITheme.CreateText("NameFeedback", rowGo.transform, regFont, 14f, FontStyles.Normal, new Color(0.62f, 0.86f, 0.68f));
            var fbRt = _nameFeedback.rectTransform;
            fbRt.anchorMin = new Vector2(0f, -0.48f); fbRt.anchorMax = new Vector2(1f, 0f);
            fbRt.offsetMin = new Vector2(4f, 0f); fbRt.offsetMax = Vector2.zero;
            _nameFeedback.text = "";
        }

        void SavePlayerName()
        {
            if (!_nameInput || _activeRunNumber <= 0)
            {
                if (_nameFeedback) _nameFeedback.text = "(Chưa có lượt chơi thực — bấm Chơi để ghi kỷ lục.)";
                return;
            }
            LeaderboardService.SetPlayerNameForRun(_activeRunNumber, _nameInput.text);
            string shown = string.IsNullOrWhiteSpace(_nameInput.text) ? LeaderboardService.FormatRunId(_activeRunNumber) : _nameInput.text.Trim();
            if (_nameFeedback) _nameFeedback.text = $"Đã lưu tên '{shown}' cho tổng & từng màn.";
        }

        public void Restart()
        {
            GameFlow.Ensure().ResetRun();
            Time.timeScale = 1f;
            SceneManager.LoadScene(firstScene);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
