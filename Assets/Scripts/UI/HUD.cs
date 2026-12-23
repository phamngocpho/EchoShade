using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace EchoShade
{
    /// <summary>
    /// HUD (minimalist, floating straight over the dusk rooftop — ZERO bulky rounded dashboard cards):
    ///  - Top-left: stark flat crimson hearts floating cleanly + compact SignBoard Objective strip below.
    ///  - Top-right: stark industrial NHIP shutter eye + vertical signal bars + clean fragment/timer lines.
    ///  - Bottom-center: classic film subtitle with vertical tier accent bar + ultra-quiet key tag row.
    ///  - Supports both Edit Mode baking (BakeThemeInEditor) and live Play Mode re-binding.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        public Image[] hearts;
        public TMP_Text tierText;
        public TMP_Text objectiveText;
        public TMP_Text subtitleText;
        public TMP_Text bannerText;
        public TMP_Text hintText;
        public TMP_Text fragmentText;
        public Color fragmentColor = new Color(0.54f, 0.80f, 0.86f);
        public TMP_Text levelTimeText;
        public TMP_Text totalTimeText;

        [TextArea] public string objective = "Mang móc qua hẻm trước khi càng máy lấy mất.";
        [TextArea] public string startLine = "Ca giao đã trễ. Lịch không có chỗ cho thư đến muộn. Hãy quay lại vạch bắt đầu.";
        public float startLineDuration = 7f;
        [TextArea] public string tierUpLine = "Đã ghi nhận. Tôi nhớ thêm một bước của anh.";
        public string[] tierUpLines;

        public Color heartOn = new Color(0.84f, 0.25f, 0.24f);
        public Color heartOff = new Color(0.88f, 0.84f, 0.76f, 0.42f);
        public Color[] tierColors;

        float _subUntil, _hintUntil;
        float _tierFlashUntil;
        float _fragFlashUntil;
        float _hpShakeUntil;
        NhipBrain _brain;
        int _lastTier = int.MinValue, _lastCap = int.MinValue;
        int _lastHP = int.MinValue, _lastMaxHP = int.MinValue;
        int _lastLvlDs = int.MinValue, _lastTotDs = int.MinValue;

        TMP_Text _hpCountText;
        RectTransform _heartRootRt;
        Vector2 _heartBasePos;
        Image _nhipEyeImg;
        Image[] _tierPips;
        Image _fragIconImg;
        GameObject _objectiveCard;
        GameObject _hintCard;
        CanvasGroup _hintCg;
        GameObject _subtitleCard;
        CanvasGroup _subtitleCg;
        Image _subtitleAccent;
        TMP_Text _subtitleSpeaker;
        GameObject _bannerCard;
        CanvasGroup _bannerCg;
        bool _subFromNhip;
        bool _chromeBuilt;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; MemoryStore.OnChanged -= OnFragments; }

        void Start()
        {
            BuildGameChrome();

            SetObjective(objective);
            if (_bannerCard) _bannerCard.SetActive(false);
            if (bannerText) bannerText.gameObject.SetActive(false);
            if (_hintCard) _hintCard.SetActive(false);
            if (hintText) hintText.gameObject.SetActive(false);

            ShowSubtitle(startLine, startLineDuration, true);
            _brain = NhipBrain.Instance;
            if (_brain) _brain.OnTierChanged += OnTier;

            MemoryStore.OnChanged += OnFragments;
            RefreshFragments();

            AchievementToastUI.Ensure();
            GameFlow.Ensure();
        }

        public void BakeThemeInEditor()
        {
            _chromeBuilt = false;
            BuildGameChrome();
            SetObjective(objective);
            if (_bannerCard) _bannerCard.SetActive(false);
            if (_hintCard) _hintCard.SetActive(false);
            if (_subtitleCard) _subtitleCard.SetActive(false);
            if (tierText)
            {
                tierText.text = "NHỊP · BẬC 0/2";
                tierText.color = NhipBrain.TierColor(0);
            }
            if (fragmentText) fragmentText.text = "Mảnh 0/10  ·  màn 0/2";
            if (levelTimeText) levelTimeText.text = "00:00.0";
            if (totalTimeText) totalTimeText.text = "Tổng 00:00.0";
        }

        void BuildGameChrome()
        {
            if (_chromeBuilt) return;
            _chromeBuilt = true;

            var canvas = GetComponentInParent<Canvas>();
            if (!canvas) canvas = FindAnyObjectByType<Canvas>();
            if (!canvas) return;
            Transform root = canvas.transform;
            var regFont = EchoShadeUITheme.FindFont(false);
            var boldFont = EchoShadeUITheme.FindFont(true);

            var existingHearts = root.Find("HeartsGroup") as RectTransform;
            if (existingHearts && root.Find("StatusCluster"))
            {
                _heartRootRt = existingHearts;
                _heartBasePos = existingHearts.anchoredPosition;
                _hpCountText = existingHearts.Find("HPLabel")?.GetComponent<TMP_Text>();

                var st = root.Find("StatusCluster");
                _nhipEyeImg = st?.Find("NhipEye")?.GetComponent<Image>();
                _fragIconImg = st?.Find("FragmentIcon")?.GetComponent<Image>();
                _tierPips = new Image[4];
                for (int i = 0; i < 4; i++)
                    _tierPips[i] = st?.Find("TierPip" + i)?.GetComponent<Image>();
                if (!fragmentText) fragmentText = st?.Find("FragmentText")?.GetComponent<TMP_Text>();
                if (!levelTimeText) levelTimeText = st?.Find("LevelRunTimeText")?.GetComponent<TMP_Text>();
                if (!totalTimeText) totalTimeText = st?.Find("TotalRunTimeText")?.GetComponent<TMP_Text>();

                _objectiveCard = root.Find("ObjectiveStrip")?.gameObject;
                _hintCard = root.Find("HintStrip")?.gameObject;
                _hintCg = _hintCard ? _hintCard.GetComponent<CanvasGroup>() : null;
                _subtitleCard = root.Find("SubtitleScrim")?.gameObject;
                if (_subtitleCard)
                {
                    _subtitleCg = _subtitleCard.GetComponent<CanvasGroup>();
                    _subtitleAccent = _subtitleCard.transform.Find("SpeakerAccent")?.GetComponent<Image>();
                    _subtitleSpeaker = _subtitleCard.transform.Find("SpeakerTag")?.GetComponent<TMP_Text>();
                }
                _bannerCard = root.Find("BannerCard")?.gameObject;
                _bannerCg = _bannerCard ? _bannerCard.GetComponent<CanvasGroup>() : null;
                return;
            }

            // Subtle top-edge dark scrim (zero box borders!) so floating top HUD stays crisp over bright sunset sky
            if (!root.Find("TopScrim"))
            {
                var scrim = EchoShadeUITheme.CreateImage("TopScrim", root, new Color(0.05f, 0.06f, 0.10f, 0.68f), "ui_grad_left");
                scrim.transform.SetAsFirstSibling();
                var sRt = scrim.rectTransform;
                sRt.anchorMin = new Vector2(0.5f, 1f);
                sRt.anchorMax = new Vector2(0.5f, 1f);
                sRt.pivot = new Vector2(0f, 0.5f);
                // Rotate ui_grad_left (left=opaque, right=transparent) by -90 so top=opaque, bottom=transparent
                sRt.localEulerAngles = new Vector3(0f, 0f, -90f);
                sRt.anchoredPosition = new Vector2(0f, 0f);
                sRt.sizeDelta = new Vector2(150f, 2200f);
            }

            BuildFloatingHearts(root, boldFont);
            BuildStatusCluster(root, boldFont, regFont);
            BuildObjectiveStrip(root, regFont);
            BuildHintStrip(root, regFont);
            BuildSubtitleScrim(root, boldFont, regFont);
            BuildControlsRow(root, boldFont, regFont);
            BuildBannerCard(root, boldFont);
        }

        void BuildFloatingHearts(Transform root, TMP_FontAsset boldFont)
        {
            if (hearts == null || hearts.Length == 0) return;

            var grp = new GameObject("HeartsGroup", typeof(RectTransform));
            grp.transform.SetParent(root, false);
            _heartRootRt = (RectTransform)grp.transform;
            _heartRootRt.anchorMin = new Vector2(0f, 1f);
            _heartRootRt.anchorMax = new Vector2(0f, 1f);
            _heartRootRt.pivot = new Vector2(0f, 1f);
            _heartRootRt.anchoredPosition = new Vector2(28f, -20f);
            _heartBasePos = _heartRootRt.anchoredPosition;
            _heartRootRt.sizeDelta = new Vector2(220f, 36f);

            var fullHeart = EchoShadeUITheme.GetSprite("ui_heart_full");
            for (int i = 0; i < hearts.Length; i++)
            {
                if (!hearts[i]) continue;
                hearts[i].transform.SetParent(grp.transform, false);
                var rt = hearts[i].rectTransform;
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(i * 38f, 0f);
                rt.sizeDelta = new Vector2(32f, 32f);
                if (fullHeart) hearts[i].sprite = fullHeart;
                hearts[i].type = Image.Type.Simple;
                hearts[i].preserveAspect = true;
                hearts[i].raycastTarget = false;
                hearts[i].color = heartOn;
            }

            var oldHpLabel = root.Find("HPLabel");
            if (oldHpLabel)
            {
                _hpCountText = oldHpLabel.GetComponent<TMP_Text>();
                oldHpLabel.SetParent(grp.transform, false);
            }
            if (!_hpCountText)
                _hpCountText = EchoShadeUITheme.CreateText("HPLabel", grp.transform, boldFont, 18f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);

            var hpRt = _hpCountText.rectTransform;
            hpRt.anchorMin = new Vector2(0f, 0.5f);
            hpRt.anchorMax = new Vector2(0f, 0.5f);
            hpRt.pivot = new Vector2(0f, 0.5f);
            hpRt.anchoredPosition = new Vector2(hearts.Length * 38f + 6f, 0f);
            hpRt.sizeDelta = new Vector2(60f, 28f);
            if (boldFont) _hpCountText.font = boldFont;
            _hpCountText.fontSize = 18f;
            _hpCountText.fontStyle = FontStyles.Bold;
            _hpCountText.color = EchoShadeUITheme.TextPrimary;
            _hpCountText.alignment = TextAlignmentOptions.MidlineLeft;
            _hpCountText.text = $"{hearts.Length}/{hearts.Length}";
            AddCrispOutline(_hpCountText);
        }

        void BuildStatusCluster(Transform root, TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!tierText) return;

            // Naked clean right-aligned status cluster — NO heavy dashboard card!
            var grp = new GameObject("StatusCluster", typeof(RectTransform));
            grp.transform.SetParent(root, false);
            var cRt = (RectTransform)grp.transform;
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-28f, -18f);
            cRt.sizeDelta = new Vector2(360f, 92f);

            // Stark mechanical shutter eye
            _nhipEyeImg = EchoShadeUITheme.CreateImage("NhipEye", grp.transform, NhipBrain.TierColor(0), "ui_nhip_eye");
            var eyeRt = _nhipEyeImg.rectTransform;
            eyeRt.anchorMin = new Vector2(1f, 1f);
            eyeRt.anchorMax = new Vector2(1f, 1f);
            eyeRt.pivot = new Vector2(1f, 1f);
            eyeRt.anchoredPosition = new Vector2(0f, -2f);
            eyeRt.sizeDelta = new Vector2(44f, 44f);
            _nhipEyeImg.preserveAspect = true;

            // Tier label to the left of the eye
            tierText.transform.SetParent(grp.transform, false);
            var ttRt = tierText.rectTransform;
            ttRt.anchorMin = new Vector2(1f, 1f);
            ttRt.anchorMax = new Vector2(1f, 1f);
            ttRt.pivot = new Vector2(1f, 1f);
            ttRt.anchoredPosition = new Vector2(-54f, -2f);
            ttRt.sizeDelta = new Vector2(260f, 24f);
            if (boldFont) tierText.font = boldFont;
            tierText.fontSize = 17f;
            tierText.fontStyle = FontStyles.Bold;
            tierText.alignment = TextAlignmentOptions.MidlineRight;
            tierText.textWrappingMode = TextWrappingModes.NoWrap;
            AddCrispOutline(tierText);

            // 4 vertical railway signal tower bars under tier label
            _tierPips = new Image[4];
            var pipEmpty = EchoShadeUITheme.GetSprite("ui_pip_empty");
            for (int i = 0; i < 4; i++)
            {
                var pImg = EchoShadeUITheme.CreateImage("TierPip" + i, grp.transform, EchoShadeUITheme.Hairline);
                if (pipEmpty) pImg.sprite = pipEmpty;
                pImg.preserveAspect = true;
                var pRt = pImg.rectTransform;
                pRt.anchorMin = new Vector2(1f, 1f);
                pRt.anchorMax = new Vector2(1f, 1f);
                pRt.pivot = new Vector2(1f, 1f);
                pRt.anchoredPosition = new Vector2(-54f - (3 - i) * 16f, -28f);
                pRt.sizeDelta = new Vector2(13f, 16f);
                _tierPips[i] = pImg;
            }

            // Thin ochre underline separating NHIP state from counter line
            var line = EchoShadeUITheme.CreateDivider(grp.transform, "StatusLine", EchoShadeUITheme.BrassSoft);
            line.anchorMin = new Vector2(0.18f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.offsetMin = new Vector2(0f, -52f);
            line.offsetMax = new Vector2(0f, -50.5f);

            // Compact memory fragment + timer line
            _fragIconImg = EchoShadeUITheme.CreateImage("FragmentIcon", grp.transform, fragmentColor, "ui_fragment");
            var fIconRt = _fragIconImg.rectTransform;
            fIconRt.anchorMin = new Vector2(1f, 1f);
            fIconRt.anchorMax = new Vector2(1f, 1f);
            fIconRt.pivot = new Vector2(1f, 1f);
            fIconRt.anchoredPosition = new Vector2(-178f, -59f);
            fIconRt.sizeDelta = new Vector2(18f, 18f);
            _fragIconImg.preserveAspect = true;

            if (!fragmentText)
                fragmentText = EchoShadeUITheme.CreateText("FragmentText", grp.transform, regFont, 15f, FontStyles.Normal, fragmentColor);
            else
                fragmentText.transform.SetParent(grp.transform, false);
            var ftRt = fragmentText.rectTransform;
            ftRt.anchorMin = new Vector2(1f, 1f);
            ftRt.anchorMax = new Vector2(1f, 1f);
            ftRt.pivot = new Vector2(1f, 1f);
            ftRt.anchoredPosition = new Vector2(0f, -56f);
            ftRt.sizeDelta = new Vector2(174f, 22f);
            if (regFont) fragmentText.font = regFont;
            fragmentText.fontSize = 15f;
            fragmentText.color = fragmentColor;
            fragmentText.alignment = TextAlignmentOptions.MidlineRight;
            fragmentText.textWrappingMode = TextWrappingModes.NoWrap;
            AddCrispOutline(fragmentText);

            if (!levelTimeText)
                levelTimeText = EchoShadeUITheme.CreateText("LevelRunTimeText", grp.transform, boldFont, 21f, FontStyles.Bold, EchoShadeUITheme.BrassBright);
            else
                levelTimeText.transform.SetParent(grp.transform, false);
            var ltRt = levelTimeText.rectTransform;
            ltRt.anchorMin = new Vector2(1f, 1f);
            ltRt.anchorMax = new Vector2(1f, 1f);
            ltRt.pivot = new Vector2(1f, 1f);
            ltRt.anchoredPosition = new Vector2(-106f, -79f);
            ltRt.sizeDelta = new Vector2(110f, 24f);
            if (boldFont) levelTimeText.font = boldFont;
            levelTimeText.fontSize = 20f;
            levelTimeText.color = EchoShadeUITheme.BrassBright;
            levelTimeText.alignment = TextAlignmentOptions.MidlineRight;
            levelTimeText.text = "00:00.0";
            AddCrispOutline(levelTimeText);

            if (!totalTimeText)
                totalTimeText = EchoShadeUITheme.CreateText("TotalRunTimeText", grp.transform, regFont, 13.5f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            else
                totalTimeText.transform.SetParent(grp.transform, false);
            var totRt = totalTimeText.rectTransform;
            totRt.anchorMin = new Vector2(1f, 1f);
            totRt.anchorMax = new Vector2(1f, 1f);
            totRt.pivot = new Vector2(1f, 1f);
            totRt.anchoredPosition = new Vector2(0f, -81f);
            totRt.sizeDelta = new Vector2(104f, 22f);
            if (regFont) totalTimeText.font = regFont;
            totalTimeText.fontSize = 13.5f;
            totalTimeText.color = EchoShadeUITheme.TextPrimary;
            totalTimeText.alignment = TextAlignmentOptions.MidlineRight;
            totalTimeText.text = "Tổng 00:00.0";
            AddCrispOutline(totalTimeText);
        }

        void BuildObjectiveStrip(Transform root, TMP_FontAsset regFont)
        {
            if (!objectiveText) return;

            // Matches in-world SignBoard/SignFrame plate aesthetic!
            _objectiveCard = new GameObject("ObjectiveStrip", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            _objectiveCard.transform.SetParent(root, false);
            var rt = (RectTransform)_objectiveCard.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(28f, -64f);
            rt.sizeDelta = new Vector2(440f, 0f);
            EchoShadeUITheme.ApplyPanel(_objectiveCard.GetComponent<Image>(), EchoShadeUITheme.GlassDark, EchoShadeUITheme.BrassSoft);

            var hlg = _objectiveCard.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 12, 6, 6);
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var csf = _objectiveCard.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = EchoShadeUITheme.CreateImage("Accent", _objectiveCard.transform, EchoShadeUITheme.Brass);
            var bLe = bar.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 3f; bLe.preferredWidth = 3f; bLe.flexibleWidth = 0f;

            objectiveText.transform.SetParent(_objectiveCard.transform, false);
            var oLe = objectiveText.gameObject.AddComponent<LayoutElement>();
            oLe.flexibleWidth = 1f;
            if (regFont) objectiveText.font = regFont;
            objectiveText.fontSize = 15.5f;
            objectiveText.color = EchoShadeUITheme.TextPrimary;
            objectiveText.lineSpacing = 5f;
            objectiveText.alignment = TextAlignmentOptions.MidlineLeft;
            objectiveText.textWrappingMode = TextWrappingModes.Normal;

            var border = _objectiveCard.transform.Find("ES_Border");
            if (border)
            {
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                EchoShadeUITheme.Stretch((RectTransform)border, 0f);
            }
        }

        void BuildHintStrip(Transform root, TMP_FontAsset regFont)
        {
            if (!hintText) return;

            _hintCard = new GameObject("HintStrip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            _hintCard.transform.SetParent(root, false);
            var rt = (RectTransform)_hintCard.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(28f, -112f);
            rt.sizeDelta = new Vector2(520f, 0f);
            EchoShadeUITheme.ApplyPanel(_hintCard.GetComponent<Image>(), EchoShadeUITheme.GlassDark, EchoShadeUITheme.Brass);

            _hintCg = _hintCard.GetComponent<CanvasGroup>();
            _hintCg.alpha = 0f;
            _hintCg.blocksRaycasts = false;
            _hintCg.interactable = false;

            var hlg = _hintCard.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(0, 14, 7, 7);
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var csf = _hintCard.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = EchoShadeUITheme.CreateImage("Accent", _hintCard.transform, EchoShadeUITheme.BrassBright);
            var bLe = bar.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 4f; bLe.preferredWidth = 4f; bLe.flexibleWidth = 0f;

            hintText.transform.SetParent(_hintCard.transform, false);
            var hLe = hintText.gameObject.AddComponent<LayoutElement>();
            hLe.flexibleWidth = 1f;
            if (regFont) hintText.font = regFont;
            hintText.fontSize = 16.5f;
            hintText.color = EchoShadeUITheme.BrassBright;
            hintText.lineSpacing = 5f;
            hintText.alignment = TextAlignmentOptions.MidlineLeft;
            hintText.textWrappingMode = TextWrappingModes.Normal;

            var border = _hintCard.transform.Find("ES_Border");
            if (border)
            {
                border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                EchoShadeUITheme.Stretch((RectTransform)border, 0f);
            }
        }

        void BuildSubtitleScrim(Transform root, TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            if (!subtitleText) return;

            // Classic cinema subtitle over soft horizontal dark scrim — zero bulky chat card!
            _subtitleCard = new GameObject("SubtitleScrim", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _subtitleCard.transform.SetParent(root, false);
            var rt = (RectTransform)_subtitleCard.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 44f);
            rt.sizeDelta = new Vector2(1260f, 76f);

            var bg = _subtitleCard.GetComponent<Image>();
            var grad = EchoShadeUITheme.GetSprite("ui_grad_center");
            if (grad) bg.sprite = grad;
            bg.color = new Color(0.04f, 0.05f, 0.08f, 0.78f);
            bg.raycastTarget = false;

            _subtitleCg = _subtitleCard.GetComponent<CanvasGroup>();
            _subtitleCg.alpha = 0f;
            _subtitleCg.blocksRaycasts = false;
            _subtitleCg.interactable = false;

            _subtitleAccent = EchoShadeUITheme.CreateImage("SpeakerAccent", _subtitleCard.transform, NhipBrain.TierColor(0));
            var aRt = _subtitleAccent.rectTransform;
            aRt.anchorMin = new Vector2(0.10f, 0f);
            aRt.anchorMax = new Vector2(0.10f, 1f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.offsetMin = new Vector2(0f, 14f);
            aRt.offsetMax = new Vector2(4f, -14f);

            _subtitleSpeaker = EchoShadeUITheme.CreateText("SpeakerTag", _subtitleCard.transform, boldFont, 13f, FontStyles.Bold, NhipBrain.TierColor(0));
            _subtitleSpeaker.characterSpacing = 5f;
            var spRt = _subtitleSpeaker.rectTransform;
            spRt.anchorMin = new Vector2(0.10f, 1f);
            spRt.anchorMax = new Vector2(0.90f, 1f);
            spRt.offsetMin = new Vector2(18f, -27f);
            spRt.offsetMax = new Vector2(0f, -8f);
            _subtitleSpeaker.alignment = TextAlignmentOptions.MidlineLeft;
            _subtitleSpeaker.text = "NHỊP";
            EchoShadeUITheme.AddTextShadow(_subtitleSpeaker, 0.85f);

            subtitleText.transform.SetParent(_subtitleCard.transform, false);
            var stRt = subtitleText.rectTransform;
            stRt.anchorMin = new Vector2(0.10f, 0f);
            stRt.anchorMax = new Vector2(0.90f, 1f);
            stRt.offsetMin = new Vector2(18f, 8f);
            stRt.offsetMax = new Vector2(0f, -24f);
            if (regFont) subtitleText.font = regFont;
            subtitleText.fontSize = 23f;
            subtitleText.color = EchoShadeUITheme.TextPrimary;
            subtitleText.lineSpacing = 6f;
            subtitleText.alignment = TextAlignmentOptions.MidlineLeft;
            subtitleText.textWrappingMode = TextWrappingModes.Normal;
            EchoShadeUITheme.AddTextShadow(subtitleText, 0.90f);
        }

        void BuildControlsRow(Transform root, TMP_FontAsset boldFont, TMP_FontAsset regFont)
        {
            var oldControls = root.Find("Controls");
            if (oldControls) oldControls.gameObject.SetActive(false);

            // Bare quiet row directly on frame bottom (NO enclosing capsule box!)
            var barGo = new GameObject("ControlsBar", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            barGo.transform.SetParent(root, false);
            var rt = (RectTransform)barGo.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 10f);

            var hlg = barGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = barGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "A/D", "đi (lùi = tua)", boldFont, regFont, 11.5f, 13.5f);
            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "W/S", "đổi làn", boldFont, regFont, 11.5f, 13.5f);
            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "Space", "nhảy / vượt", boldFont, regFont, 11.5f, 13.5f);
            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "E", "nhặt / đặt", boldFont, regFont, 11.5f, 13.5f);
            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "R", "về hòm thư", boldFont, regFont, 11.5f, 13.5f);
            EchoShadeUITheme.CreateKeycapItem(barGo.transform, "Esc", "dừng", boldFont, regFont, 11.5f, 13.5f);
        }

        void BuildBannerCard(Transform root, TMP_FontAsset boldFont)
        {
            if (!bannerText) return;

            _bannerCard = new GameObject("BannerCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _bannerCard.transform.SetParent(root, false);
            var rt = (RectTransform)_bannerCard.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 52f);
            rt.sizeDelta = new Vector2(0f, 108f);

            var bg = _bannerCard.GetComponent<Image>();
            var grad = EchoShadeUITheme.GetSprite("ui_grad_center");
            if (grad) bg.sprite = grad;
            bg.color = new Color(0.05f, 0.06f, 0.10f, 0.90f);
            bg.raycastTarget = false;

            _bannerCg = _bannerCard.GetComponent<CanvasGroup>();
            _bannerCg.alpha = 0f;
            _bannerCg.blocksRaycasts = false;

            var topDiv = EchoShadeUITheme.CreateDivider(_bannerCard.transform, "TopRule", EchoShadeUITheme.Brass);
            topDiv.anchorMin = new Vector2(0.20f, 1f);
            topDiv.anchorMax = new Vector2(0.80f, 1f);
            topDiv.offsetMin = new Vector2(0f, -2f);
            topDiv.offsetMax = Vector2.zero;

            var botDiv = EchoShadeUITheme.CreateDivider(_bannerCard.transform, "BotRule", EchoShadeUITheme.Brass);
            botDiv.anchorMin = new Vector2(0.20f, 0f);
            botDiv.anchorMax = new Vector2(0.80f, 0f);
            botDiv.offsetMin = Vector2.zero;
            botDiv.offsetMax = new Vector2(0f, 2f);

            bannerText.transform.SetParent(_bannerCard.transform, false);
            EchoShadeUITheme.Stretch(bannerText.rectTransform, 60f, 8f, 60f, 8f);
            if (boldFont) bannerText.font = boldFont;
            bannerText.fontSize = 46f;
            bannerText.fontStyle = FontStyles.Bold;
            bannerText.color = EchoShadeUITheme.BrassBright;
            bannerText.alignment = TextAlignmentOptions.Center;
            EchoShadeUITheme.AddTextShadow(bannerText, 0.85f);
        }

        static void AddCrispOutline(TMP_Text t)
        {
            if (!t) return;
            var ol = t.GetComponent<Outline>();
            if (!ol) ol = t.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.04f, 0.05f, 0.09f, 0.92f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            ol.useGraphicAlpha = true;
            EchoShadeUITheme.AddTextShadow(t, 0.85f);
        }

        void OnFragments(string id) { if (id != null) _fragFlashUntil = Time.unscaledTime + 1.5f; RefreshFragments(); }

        public string FragmentLabel { get; private set; } = "";

        void RefreshFragments()
        {
            if (!fragmentText) return;
            var lr = LevelRunner.Instance;
            int lvl = lr && lr.data ? lr.data.levelIndex : 0;
            FragmentLabel = $"Mảnh {MemoryStore.Count}/{MemoryStore.Total}" + (lvl > 0 ? $"  ·  màn {MemoryStore.CountInLevel(lvl)}/{MemoryStore.PerLevel}" : "");
            fragmentText.text = FragmentLabel;
        }

        public void SetObjective(string text)
        {
            objective = text;
            if (objectiveText) objectiveText.text = text;
            if (_objectiveCard) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_objectiveCard.transform);
        }

        void OnTier(int oldTier, int newTier)
        {
            _tierFlashUntil = Time.unscaledTime + 2f;
            if (newTier > oldTier)
            {
                string line = tierUpLines != null && newTier < tierUpLines.Length && !string.IsNullOrEmpty(tierUpLines[newTier])
                    ? tierUpLines[newTier] : tierUpLine;
                ShowSubtitle(line, 4.5f, true);
            }
        }

        public void ShowSubtitle(string line, float seconds, bool fromNhip)
        {
            if (!subtitleText || string.IsNullOrEmpty(line)) return;
            _subFromNhip = fromNhip;
            subtitleText.text = fromNhip ? "“" + line + "”" : line;
            if (_subtitleSpeaker) _subtitleSpeaker.text = fromNhip ? "NHỊP" : "THÔNG BÁO";
            if (_subtitleCard) _subtitleCard.SetActive(true);
            subtitleText.gameObject.SetActive(true);
            _subUntil = Time.unscaledTime + seconds;
        }

        public void ShowHint(string line, float seconds)
        {
            if (!hintText) { ShowSubtitle("Gợi ý: " + line, seconds, false); return; }
            hintText.text = line;
            if (_hintCard)
            {
                if (_objectiveCard)
                {
                    var objRt = (RectTransform)_objectiveCard.transform;
                    LayoutRebuilder.ForceRebuildLayoutImmediate(objRt);
                    float y = -objRt.anchoredPosition.y + objRt.rect.height + 8f;
                    var hRt = (RectTransform)_hintCard.transform;
                    hRt.anchoredPosition = new Vector2(hRt.anchoredPosition.x, -Mathf.Max(110f, y));
                }
                _hintCard.SetActive(true);
            }
            hintText.gameObject.SetActive(true);
            if (_hintCard) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_hintCard.transform);
            _hintUntil = Time.unscaledTime + seconds;
        }

        public void ShowBanner(string text)
        {
            if (!bannerText) return;
            bannerText.text = text;
            if (_bannerCard)
            {
                _bannerCard.SetActive(true);
                if (_bannerCg) _bannerCg.alpha = 1f;
            }
            bannerText.gameObject.SetActive(true);
        }

        public string CurrentSubtitle => subtitleText && subtitleText.gameObject.activeSelf ? subtitleText.text : "";
        public string CurrentHint => hintText && hintText.gameObject.activeSelf ? hintText.text : "";

        void Update()
        {
            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            var ph = PlayerHealth.Instance;
            if (ph && hearts != null)
            {
                int hp = ph.HP;
                int maxHp = ph.maxHP;
                if (hp != _lastHP || maxHp != _lastMaxHP)
                {
                    if (_lastHP != int.MinValue && hp < _lastHP) _hpShakeUntil = now + 0.35f;
                    _lastHP = hp; _lastMaxHP = maxHp;
                    var fullSp = EchoShadeUITheme.GetSprite("ui_heart_full");
                    var emptySp = EchoShadeUITheme.GetSprite("ui_heart_empty");
                    for (int i = 0; i < hearts.Length; i++)
                    {
                        if (!hearts[i]) continue;
                        bool on = i < hp;
                        if (fullSp && emptySp) hearts[i].sprite = on ? fullSp : emptySp;
                        hearts[i].color = on ? heartOn : heartOff;
                    }
                    if (_hpCountText) _hpCountText.text = $"{hp}/{maxHp}";
                }

                if (hp == 1 && hearts.Length > 0 && hearts[0])
                {
                    float s = 1f + 0.08f * Mathf.Sin(now * 6.5f);
                    hearts[0].rectTransform.localScale = new Vector3(s, s, 1f);
                }
                else if (hearts.Length > 0 && hearts[0])
                {
                    hearts[0].rectTransform.localScale = Vector3.one;
                }
            }

            if (_heartRootRt)
            {
                if (now < _hpShakeUntil)
                {
                    float sx = Mathf.Sin(now * 58f) * 6f * ((_hpShakeUntil - now) / 0.35f);
                    _heartRootRt.anchoredPosition = _heartBasePos + new Vector2(sx, 0f);
                }
                else
                {
                    _heartRootRt.anchoredPosition = _heartBasePos;
                }
            }

            int activeTier = _brain ? _brain.Tier : 0;
            Color tierCol = NhipBrain.TierColor(activeTier);
            if (tierText && _brain)
            {
                if (activeTier != _lastTier || _brain.tierCap != _lastCap)
                {
                    _lastTier = activeTier; _lastCap = _brain.tierCap;
                    tierText.text = $"NHỊP · BẬC {activeTier}/{_brain.tierCap}";
                    if (_tierPips != null)
                    {
                        var pipFull = EchoShadeUITheme.GetSprite("ui_pip_full");
                        var pipEmpty = EchoShadeUITheme.GetSprite("ui_pip_empty");
                        for (int i = 0; i < _tierPips.Length; i++)
                        {
                            if (!_tierPips[i]) continue;
                            bool active = i < activeTier + 1;
                            if (pipFull && pipEmpty) _tierPips[i].sprite = active ? pipFull : pipEmpty;
                            _tierPips[i].color = active ? tierCol : EchoShadeUITheme.Hairline;
                        }
                    }
                }
                bool flash = now < _tierFlashUntil && Mathf.Repeat(now * 6f, 1f) > 0.5f;
                Color dispCol = flash ? Color.white : tierCol;
                tierText.color = dispCol;
                if (_nhipEyeImg)
                {
                    _nhipEyeImg.color = dispCol;
                    float eyeScale = flash ? 1.12f : 1f + 0.025f * Mathf.Sin(now * (2f + activeTier * 1.2f));
                    _nhipEyeImg.rectTransform.localScale = new Vector3(eyeScale, eyeScale, 1f);
                }
            }

            if (fragmentText)
            {
                bool flash = now < _fragFlashUntil;
                fragmentText.color = flash && Mathf.Repeat(now * 5f, 1f) > 0.5f ? Color.white : fragmentColor;
                if (_fragIconImg)
                {
                    float fs = flash ? 1.18f : 1f;
                    _fragIconImg.rectTransform.localScale = new Vector3(fs, fs, 1f);
                }
            }

            if (levelTimeText || totalTimeText)
            {
                var gf = GameFlow.Instance;
                float lvlSec = gf ? gf.LevelElapsedSeconds : 0f;
                float totSec = gf ? gf.TotalRunSeconds : lvlSec;
                int lDs = Mathf.FloorToInt(lvlSec * 10f);
                int tDs = Mathf.FloorToInt(totSec * 10f);
                if (lDs != _lastLvlDs)
                {
                    _lastLvlDs = lDs;
                    if (levelTimeText) levelTimeText.text = LeaderboardService.FormatTime(lvlSec);
                }
                if (tDs != _lastTotDs)
                {
                    _lastTotDs = tDs;
                    if (totalTimeText) totalTimeText.text = "Tổng " + LeaderboardService.FormatTime(totSec);
                }
            }

            if (_subtitleCard && _subtitleCard.activeSelf)
            {
                Color spCol = _subFromNhip ? tierCol : EchoShadeUITheme.BrassBright;
                if (_subtitleAccent) _subtitleAccent.color = spCol;
                if (_subtitleSpeaker) _subtitleSpeaker.color = spCol;

                float rem = _subUntil - now;
                if (_subtitleCg)
                {
                    float target = rem > 0f ? (rem < 0.35f ? Mathf.Clamp01(rem / 0.35f) : 1f) : 0f;
                    _subtitleCg.alpha = Mathf.MoveTowards(_subtitleCg.alpha, target, dt * 6f);
                }
                if (rem <= 0f)
                {
                    if (subtitleText) subtitleText.gameObject.SetActive(false);
                    _subtitleCard.SetActive(false);
                }
            }

            if (_hintCard && _hintCard.activeSelf)
            {
                float rem = _hintUntil - now;
                if (_hintCg)
                {
                    float target = rem > 0f ? (rem < 0.30f ? Mathf.Clamp01(rem / 0.30f) : 1f) : 0f;
                    _hintCg.alpha = Mathf.MoveTowards(_hintCg.alpha, target, dt * 6f);
                }
                if (rem <= 0f)
                {
                    if (hintText) hintText.gameObject.SetActive(false);
                    _hintCard.SetActive(false);
                }
            }
        }
    }
}
