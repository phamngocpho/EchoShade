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
    /// Uses Fade Slide In motion.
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

        readonly Vector2 _shownPos = new Vector2(-28f, 64f);
        readonly Vector2 _hiddenPos = new Vector2(360f, 36f);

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
                // Fade Slide In (0.35s)
                yield return Animate(0f, 1f, _hiddenPos, _shownPos, 0.35f);
                // Hold (3.4s)
                yield return new WaitForSecondsRealtime(3.4f);
                // Fade Slide Out (0.30s)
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
                float e = 1f - Mathf.Pow(1f - u, 3f); // smooth ease-out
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
            if (_titleText) _titleText.text = $"<color=#f29d4b>ĐÃ MỞ THÀNH TỰU</color>\n{def.title}";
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
            _card.sizeDelta = new Vector2(410f, 104f);
            _card.anchoredPosition = _hiddenPos;

            var bg = cardGo.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.13f, 0.90f);
            bg.raycastTarget = false;

            _cg = cardGo.GetComponent<CanvasGroup>();
            _cg.alpha = 0f;
            _cg.blocksRaycasts = false;
            _cg.interactable = false;

            // Left accent bar
            var accent = CreateImage("Accent", cardGo.transform, new Color(0.95f, 0.61f, 0.29f, 1f));
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.sizeDelta = new Vector2(6f, 0f);

            // Badge icon + frame
            var badgeGo = new GameObject("Badge", typeof(RectTransform));
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = (RectTransform)badgeGo.transform;
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(18f, 0f);
            badgeRt.sizeDelta = new Vector2(74f, 74f);

            _iconImg = CreateImage("Icon", badgeGo.transform, Color.white);
            Stretch(_iconImg.rectTransform, 3f);
            _iconImg.preserveAspect = true;

            _frameImg = CreateImage("Frame", badgeGo.transform, Color.white);
            Stretch(_frameImg.rectTransform, 0f);
            _frameImg.preserveAspect = true;

            // Text
            var font = FindProjectFont();
            _titleText = CreateText("Title", cardGo.transform, font, 19f, FontStyles.Bold, new Color(0.96f, 0.96f, 0.98f));
            _titleText.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            _titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _titleText.rectTransform.offsetMin = new Vector2(106f, 0f);
            _titleText.rectTransform.offsetMax = new Vector2(-16f, -10f);
            _titleText.alignment = TextAlignmentOptions.BottomLeft;

            _descText = CreateText("Desc", cardGo.transform, font, 15f, FontStyles.Normal, new Color(0.75f, 0.80f, 0.88f));
            _descText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _descText.rectTransform.anchorMax = new Vector2(1f, 0.46f);
            _descText.rectTransform.offsetMin = new Vector2(106f, 10f);
            _descText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            _descText.alignment = TextAlignmentOptions.TopLeft;

            cardGo.SetActive(false);
        }

        static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font) t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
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

        public static TMP_FontAsset FindProjectFont()
        {
            var existing = FindAnyObjectByType<TMP_Text>();
            if (existing && existing.font) return existing.font;
            return TMP_Settings.defaultFontAsset;
        }
    }
}
