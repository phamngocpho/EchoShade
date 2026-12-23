using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace EchoShade
{
    /// <summary>
    /// MAN KET (v2 muc 5). Ket duoc quyet dinh boi LUA CHON o Man 5 (GameFlow.EndingVong), khong boi so lan tua:
    ///  - Ket Lang: Anh vong bi neo chan o G25. Thap tat tung vong, bong dung yen roi tan, toa tau treo ha xuong ray.
    ///  - Ket Vong: Anh vong di het quy dao. Thap tat, thanh pho chay lai, mot Khang trong suot van buoc tren san thuong.
    /// Hien: tong so lan tua, bac cao nhat, ten ket + bang "ket ban chua thay". Nut: Choi lai, Thoat.
    /// Khong bao gio sua sharedMaterial (tranh lam ban asset).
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
        /// <summary>v3.1: dong thoai phu khi du 10 Manh nho (rong neu chua du).</summary>
        public string ExtraLine { get; private set; } = "";

        TMP_InputField _nameInput;
        TMP_Text _nameFeedback;
        int _activeRunNumber;

        void Start()
        {
            var gf = GameFlow.Instance;
            bool vong = gf && gf.HasEnding ? gf.EndingVong : previewVong;
            _activeRunNumber = gf ? gf.CurrentRunNumber : 0;
            Show(gf ? gf.TotalRewinds : 0, gf ? gf.MaxTier : 0, vong);
            if (restartButton) restartButton.onClick.AddListener(Restart);
            if (quitButton) quitButton.onClick.AddListener(Quit);
            if (menuButton) menuButton.onClick.AddListener(() => GameFlow.Ensure().GoMenu());

            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (canvas) MetaPanelUI.AttachToCanvas(canvas, true);
            BuildNameInput();
            AchievementToastUI.Ensure();
        }

        public void Show(int rewinds, int maxTier, bool vong)
        {
            IsVong = vong;
            EndingName = vong ? VongName : LangName;
            EndingLine = vong ? VongLine : LangLine;
            if (titleText) titleText.text = EndingName.ToUpperInvariant();
            ExtraLine = MemoryStore.AllCollected ? (vong ? VongAllLine : LangAllLine) : "";
            if (lineText) lineText.text = "NHỊP: “" + EndingLine + "”" + (ExtraLine.Length > 0 ? "\n<size=85%><color=#9fd8ff>NHỊP: “" + ExtraLine + "”</color></size>" : "");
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
                statsText.fontSize = 21f;
                statsText.text =
                    $"<b>{runIdStr}</b>  ·  Hạng: <color=#f2c94c>{rankStr}</color>  ·  Kết: {EndingName}\n" +
                    $"Thời gian: <color=#f2c94c>{LeaderboardService.FormatTime(runSec)}</color>   ·   Mảnh nhớ: {MemoryStore.Count}/{MemoryStore.Total}\n" +
                    $"Tổng lần tua: {rewinds}   ·   Số lần chết: {deaths}   ·   Bậc NHỊP cao nhất: {maxTier}";
            }

            if (langRoot) langRoot.SetActive(!vong);
            if (vongRoot) vongRoot.SetActive(vong);
            if (unseenText)
            {
                bool seenL = PlayerPrefs.GetInt("ES_SeenLang", 0) == 1 || !vong;
                bool seenV = PlayerPrefs.GetInt("ES_SeenVong", 0) == 1 || vong;
                if (seenL && seenV) unseenText.text = "Kết bạn chưa thấy: không còn — bạn đã thấy cả hai kết.";
                else if (!seenV) unseenText.text = "Kết bạn chưa thấy: <b>Kết Vọng</b> — ở tầng 2 Tháp Nhịp, đừng đặt thùng vào ô vàng; để Ảnh vọng đi hết đường.";
                else unseenText.text = "Kết bạn chưa thấy: <b>Kết Lặng</b> — ở tầng 2 Tháp Nhịp, đặt thùng vào ô vàng G25 làn gần để chặn Ảnh vọng.";
            }
        }

        void BuildNameInput()
        {
            if (!statsText || _nameInput) return;
            var font = statsText.font ? statsText.font : AchievementToastUI.FindProjectFont();
            var parent = statsText.transform.parent;
            var sRt = (RectTransform)statsText.transform;

            var rowGo = new GameObject("PlayerNameRow", typeof(RectTransform));
            rowGo.transform.SetParent(parent, false);
            var rRt = (RectTransform)rowGo.transform;
            rRt.anchorMin = sRt.anchorMin;
            rRt.anchorMax = sRt.anchorMax;
            rRt.pivot = sRt.pivot;
            rRt.anchoredPosition = sRt.anchoredPosition + new Vector2(0f, -74f);
            rRt.sizeDelta = new Vector2(Mathf.Max(460f, sRt.sizeDelta.x), 44f);

            // InputField background
            var inGo = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inGo.transform.SetParent(rowGo.transform, false);
            var inRt = (RectTransform)inGo.transform;
            inRt.anchorMin = new Vector2(0f, 0f);
            inRt.anchorMax = new Vector2(0.72f, 1f);
            inRt.offsetMin = Vector2.zero;
            inRt.offsetMax = new Vector2(-8f, 0f);
            inGo.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.18f, 0.90f);

            var textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inGo.transform, false);
            var taRt = (RectTransform)textArea.transform;
            taRt.anchorMin = Vector2.zero; taRt.anchorMax = Vector2.one;
            taRt.offsetMin = new Vector2(12f, 4f); taRt.offsetMax = new Vector2(-12f, -4f);

            var phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phGo.transform.SetParent(textArea.transform, false);
            var ph = phGo.GetComponent<TextMeshProUGUI>();
            if (font) ph.font = font;
            ph.fontSize = 18f;
            ph.color = new Color(0.62f, 0.68f, 0.78f, 0.85f);
            ph.text = "Nhập tên lưu thành tích (bỏ trống = " + (_activeRunNumber > 0 ? LeaderboardService.FormatRunId(_activeRunNumber) : "Run#XXXX") + ")";
            var phRt = (RectTransform)phGo.transform;
            phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.offsetMin = Vector2.zero; phRt.offsetMax = Vector2.zero;

            var txGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txGo.transform.SetParent(textArea.transform, false);
            var tx = txGo.GetComponent<TextMeshProUGUI>();
            if (font) tx.font = font;
            tx.fontSize = 19f;
            tx.color = Color.white;
            var txRt = (RectTransform)txGo.transform;
            txRt.anchorMin = Vector2.zero; txRt.anchorMax = Vector2.one; txRt.offsetMin = Vector2.zero; txRt.offsetMax = Vector2.zero;

            _nameInput = inGo.GetComponent<TMP_InputField>();
            _nameInput.textViewport = taRt;
            _nameInput.textComponent = tx;
            _nameInput.placeholder = ph;
            _nameInput.characterLimit = 24;

            // Save button
            var btnGo = new GameObject("SaveNameBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(rowGo.transform, false);
            var btnRt = (RectTransform)btnGo.transform;
            btnRt.anchorMin = new Vector2(0.72f, 0f);
            btnRt.anchorMax = new Vector2(1f, 1f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
            btnGo.GetComponent<Image>().color = new Color(0.60f, 0.42f, 0.82f, 0.95f);

            var bTxtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            bTxtGo.transform.SetParent(btnGo.transform, false);
            var bTxt = bTxtGo.GetComponent<TextMeshProUGUI>();
            if (font) bTxt.font = font;
            bTxt.fontSize = 18f;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.color = Color.white;
            bTxt.text = "LƯU TÊN";
            bTxt.alignment = TextAlignmentOptions.Center;
            var bTxtRt = (RectTransform)bTxtGo.transform;
            bTxtRt.anchorMin = Vector2.zero; bTxtRt.anchorMax = Vector2.one; bTxtRt.offsetMin = Vector2.zero; bTxtRt.offsetMax = Vector2.zero;

            btnGo.GetComponent<Button>().onClick.AddListener(SavePlayerName);

            var fbGo = new GameObject("NameFeedback", typeof(RectTransform), typeof(TextMeshProUGUI));
            fbGo.transform.SetParent(rowGo.transform, false);
            _nameFeedback = fbGo.GetComponent<TextMeshProUGUI>();
            if (font) _nameFeedback.font = font;
            _nameFeedback.fontSize = 14f;
            _nameFeedback.color = new Color(0.55f, 0.90f, 0.68f);
            var fbRt = (RectTransform)fbGo.transform;
            fbRt.anchorMin = new Vector2(0f, -0.55f); fbRt.anchorMax = new Vector2(1f, 0f);
            fbRt.offsetMin = Vector2.zero; fbRt.offsetMax = Vector2.zero;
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
