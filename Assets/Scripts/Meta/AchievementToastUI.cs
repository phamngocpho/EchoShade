using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoShade
{
    /// <summary>
    /// Steam-like achievement toast popup (bottom-right, above key-hint bar).
    /// DontDestroyOnLoad; subscribes to AchievementService.OnUnlocked and queues simultaneous unlocks.
    /// Styled with EchoShadeUITheme (dusk glass + antique brass border + Fade Slide In motion).
    /// </summary>
    public class AchievementToastUI : MonoBehaviour
    {
        public static AchievementToastUI Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }

        CanvasGroup _cg;
        RectTransform _card;
        Image _iconImg;
        Image _frameImg;
        TMP_Text _titleText;
        TMP_Text _descText;

        readonly Queue<AchievementDef> _queue = new Queue<AchievementDef>();
        bool _showing;

        readonly Vector2 _shownPos = new Vector2(-26f, 64f);
        readonly Vector2 _hiddenPos = new Vector2(420f, 36f);

        public static AchievementToastUI Ensure()
        {
            if (Instance) return Instance;
            var go = new GameObject("AchievementToastUI");
            Instance = go.AddComponent<AchievementToastUI>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            AchievementService.OnUnlocked += Enqueue;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                AchievementService.OnUnlocked -= Enqueue;
                Instance = null;
            }
        }

        public void Enqueue(AchievementDef def)
        {
            if (def == null) return;
            _queue.Enqueue(def);
            if (!_showing) StartCoroutine(ProcessQueue());
        }

        IEnumerator ProcessQueue()
        {
            _showing = true;
            while (_queue.Count > 0)
            {
                var def = _queue.Dequeue();
                ApplyDef(def);

                _card.gameObject.SetActive(true);
                yield return Animate(0f, 1f, _hiddenPos, _shownPos, 0.35f);
                yield return new WaitForSecondsRealtime(3.4f);
                yield return Animate(1f, 0f, _shownPos, _hiddenPos, 0.30f);
                _card.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(0.15f);
            }
            _showing = false;
        }

        IEnumerator Animate(float a0, float a1, Vector2 p0, Vector2 p1, float dur)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                _cg.alpha = Mathf.Lerp(a0, a1, e);
                _card.anchoredPosition = Vector2.Lerp(p0, p1, e);
                yield return null;
            }
            _cg.alpha = a1;
            _card.anchoredPosition = p1;
        }

        void ApplyDef(AchievementDef def)
        {
            var icon = AchievementService.LoadIcon(def);
            var frame = AchievementService.LoadFrame(def.tier);
            if (_iconImg) { _iconImg.sprite = icon; _iconImg.enabled = icon != null; }
            if (_frameImg) { _frameImg.sprite = frame; _frameImg.enabled = frame != null; }
            if (_titleText) _titleText.text = $"<size=68%><color=#f5cf72>THÀNH TỰU MỚI</color></size>\n{def.title}";
            if (_descText) _descText.text = def.description;
        }

        void BuildUI()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var cardGo = new GameObject("ToastCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            cardGo.transform.SetParent(transform, false);
            _card = (RectTransform)cardGo.transform;
            _card.anchorMin = new Vector2(1f, 0f);
            _card.anchorMax = new Vector2(1f, 0f);
            _card.pivot = new Vector2(1f, 0f);
            _card.sizeDelta = new Vector2(424f, 106f);
            _card.anchoredPosition = _hiddenPos;

            EchoShadeUITheme.ApplyPanel(cardGo.GetComponent<Image>(), EchoShadeUITheme.GlassDeep, EchoShadeUITheme.Brass, true);
            cardGo.GetComponent<Image>().raycastTarget = false;

            _cg = cardGo.GetComponent<CanvasGroup>();
            _cg.alpha = 0f;
            _cg.blocksRaycasts = false;
            _cg.interactable = false;

            // Left ochre signal bar
            var accent = EchoShadeUITheme.CreateImage("Accent", cardGo.transform, EchoShadeUITheme.Brass);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.offsetMin = Vector2.zero;
            accent.rectTransform.offsetMax = new Vector2(5f, 0f);

            // Badge icon + frame
            var badgeGo = new GameObject("Badge", typeof(RectTransform));
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = (RectTransform)badgeGo.transform;
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(26f, 0f);
            badgeRt.sizeDelta = new Vector2(74f, 74f);

            _iconImg = EchoShadeUITheme.CreateImage("Icon", badgeGo.transform, Color.white);
            EchoShadeUITheme.Stretch(_iconImg.rectTransform, 4f);
            _iconImg.preserveAspect = true;

            _frameImg = EchoShadeUITheme.CreateImage("Frame", badgeGo.transform, Color.white);
            EchoShadeUITheme.Stretch(_frameImg.rectTransform, 0f);
            _frameImg.preserveAspect = true;

            var boldFont = EchoShadeUITheme.FindFont(true);
            var regFont = EchoShadeUITheme.FindFont(false);

            _titleText = EchoShadeUITheme.CreateText("Title", cardGo.transform, boldFont, 19f, FontStyles.Bold, EchoShadeUITheme.TextPrimary);
            _titleText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            _titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _titleText.rectTransform.offsetMin = new Vector2(114f, 0f);
            _titleText.rectTransform.offsetMax = new Vector2(-18f, -10f);
            _titleText.alignment = TextAlignmentOptions.BottomLeft;

            _descText = EchoShadeUITheme.CreateText("Desc", cardGo.transform, regFont, 14.5f, FontStyles.Normal, EchoShadeUITheme.TextMuted);
            _descText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _descText.rectTransform.anchorMax = new Vector2(1f, 0.45f);
            _descText.rectTransform.offsetMin = new Vector2(114f, 10f);
            _descText.rectTransform.offsetMax = new Vector2(-18f, 0f);
            _descText.alignment = TextAlignmentOptions.TopLeft;

            cardGo.SetActive(false);
        }

        public static TMP_FontAsset FindProjectFont()
        {
            return EchoShadeUITheme.FindFont(false);
        }
    }
}
