using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace EchoShade
{
    public enum UIBtnKind { Primary, Secondary, Ghost, Danger, GoldActive }

    /// <summary>Forwards mouse hover events so keyboard menu focus follows the cursor.</summary>
    public class UIPointerEnterHook : MonoBehaviour, IPointerEnterHandler
    {
        public System.Action OnEnter;
        public void OnPointerEnter(PointerEventData eventData) { OnEnter?.Invoke(); }
    }

    /// <summary>
    /// EchoShade UI visual system — derived directly from the game's in-world
    /// SignBoard.mat (#1F293D) and SignFrame.mat (#CC9940) transit/enamel signage.
    /// Sharp 90° matte plates, flat painted ochre borders, minimal open HUD typography.
    /// </summary>
    public static class EchoShadeUITheme
    {
        // Exact match to in-world SignBoard.mat & SignFrame.mat (slightly deepened for UI contrast)
        public static readonly Color GlassDark    = new Color(0.082f, 0.106f, 0.155f, 0.90f);
        public static readonly Color GlassDeep    = new Color(0.058f, 0.076f, 0.114f, 0.95f);
        public static readonly Color CardSurface  = new Color(0.110f, 0.140f, 0.205f, 0.92f);
        public static readonly Color CardLocked   = new Color(0.070f, 0.085f, 0.120f, 0.78f);
        public static readonly Color CardGoldTint = new Color(0.200f, 0.155f, 0.082f, 0.94f);

        public static readonly Color Brass        = new Color(0.800f, 0.600f, 0.250f, 0.94f); // SignFrame.mat
        public static readonly Color BrassSoft    = new Color(0.800f, 0.600f, 0.250f, 0.48f);
        public static readonly Color BrassBright  = new Color(0.935f, 0.760f, 0.390f, 1.00f);
        public static readonly Color Hairline     = new Color(0.920f, 0.880f, 0.800f, 0.22f);

        public static readonly Color AmberPrimary = new Color(0.840f, 0.510f, 0.185f, 0.96f);
        public static readonly Color AmberSoft    = new Color(0.840f, 0.510f, 0.185f, 0.28f);
        public static readonly Color CyanAccent   = new Color(0.340f, 0.710f, 0.785f, 1.00f);
        public static readonly Color CyanSoft     = new Color(0.340f, 0.710f, 0.785f, 0.22f);
        public static readonly Color SlateBtn     = new Color(0.115f, 0.150f, 0.220f, 0.94f);
        public static readonly Color GhostBtn     = new Color(0.085f, 0.108f, 0.155f, 0.68f);
        public static readonly Color DangerCol    = new Color(0.760f, 0.250f, 0.230f, 0.95f);
        public static readonly Color HeartFullCol = new Color(0.840f, 0.250f, 0.240f, 1.00f);

        public static readonly Color TextPrimary  = new Color(0.950f, 0.915f, 0.840f, 1.00f); // warm enamel cream
        public static readonly Color TextMuted    = new Color(0.720f, 0.700f, 0.655f, 1.00f); // muted parchment
        public static readonly Color TextDim      = new Color(0.470f, 0.468f, 0.455f, 1.00f);
        public static readonly Color TextDark     = new Color(0.090f, 0.080f, 0.060f, 1.00f);

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        static TMP_FontAsset _cachedRegular;
        static TMP_FontAsset _cachedBold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _cache.Clear();
            _cachedRegular = null;
            _cachedBold = null;
        }

        public static Sprite GetSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_cache.TryGetValue(name, out var sp) && sp) return sp;
            sp = Resources.Load<Sprite>("UI/" + name);
            _cache[name] = sp;
            return sp;
        }

        public static TMP_FontAsset FindFont(bool bold = false)
        {
            if (bold && _cachedBold) return _cachedBold;
            if (!bold && _cachedRegular) return _cachedRegular;

            var all = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (!t || !t.font) continue;
                string n = t.font.name;
                if (n.Contains("Bold") && !_cachedBold) _cachedBold = t.font;
                else if (n.Contains("Regular") && !_cachedRegular) _cachedRegular = t.font;
                else if (!_cachedRegular) _cachedRegular = t.font;
            }
            var fallback = TMP_Settings.defaultFontAsset;
            if (!_cachedRegular) _cachedRegular = _cachedBold ? _cachedBold : fallback;
            if (!_cachedBold) _cachedBold = _cachedRegular ? _cachedRegular : fallback;
            return bold ? _cachedBold : _cachedRegular;
        }

        /// <summary>Applies a sharp matte SignBoard plate with bolted SignFrame border.</summary>
        public static void ApplyPanel(Image img, Color bg, Color borderColor, bool addShadow = false)
        {
            if (!img) return;
            var sp = GetSprite("ui_panel");
            if (sp)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
            }
            img.color = bg;

            SetChildBorder(img.transform, "ES_Border", "ui_panel_border", borderColor);
            if (addShadow) AddSoftShadow(img.gameObject, new Vector2(0f, -4f), 0.50f);
        }

        /// <summary>Sharp flat enamel strip (keeps method name for callers).</summary>
        public static void ApplyPill(Image img, Color bg, Color borderColor, float targetHeight = 0f)
        {
            if (!img) return;
            var sp = GetSprite("ui_pill");
            if (sp)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
            }
            img.color = bg;
            SetChildBorder(img.transform, "ES_Border", "ui_pill_border", borderColor);
        }

        public static void SetPillPPU(Image img, float targetHeight)
        {
            if (!img) return;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static void ApplyBorderOnly(Image img, string spriteName, Color color)
        {
            if (!img) return;
            var sp = GetSprite(spriteName);
            if (sp)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = false;
        }

        public static Image SetChildBorder(Transform parent, string childName, string spriteName, Color color)
        {
            var existing = parent.Find(childName);
            Image bImg;
            if (existing)
            {
                bImg = existing.GetComponent<Image>();
                if (!bImg) bImg = existing.gameObject.AddComponent<Image>();
            }
            else
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                Stretch((RectTransform)go.transform, 0f);
                bImg = go.GetComponent<Image>();
                go.transform.SetAsFirstSibling();
            }
            ApplyBorderOnly(bImg, spriteName, color);
            bImg.enabled = color.a > 0.001f;
            return bImg;
        }

        public static void ApplyButton(Button btn, UIBtnKind kind, float fontSize = -1f, bool forceBold = true)
        {
            if (!btn) return;
            var img = btn.GetComponent<Image>();
            Color fillCol, borderCol, labelCol;
            ColorBlock cb = btn.colors;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.07f;

            switch (kind)
            {
                case UIBtnKind.Primary:
                    fillCol = Brass;
                    borderCol = BrassBright;
                    labelCol = TextDark;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.14f, 1.12f, 1.05f, 1f);
                    cb.pressedColor = new Color(0.82f, 0.78f, 0.70f, 1f);
                    cb.selectedColor = cb.highlightedColor;
                    cb.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.50f);
                    break;
                case UIBtnKind.GoldActive:
                    fillCol = BrassBright;
                    borderCol = new Color(1f, 0.94f, 0.75f, 0.95f);
                    labelCol = TextDark;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.08f, 1.06f, 1.0f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.80f, 0.70f, 1f);
                    cb.selectedColor = cb.highlightedColor;
                    cb.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.50f);
                    break;
                case UIBtnKind.Danger:
                    fillCol = DangerCol;
                    borderCol = new Color(1f, 0.72f, 0.68f, 0.65f);
                    labelCol = TextPrimary;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.15f, 1.08f, 1.08f, 1f);
                    cb.pressedColor = new Color(0.80f, 0.72f, 0.72f, 1f);
                    cb.selectedColor = cb.highlightedColor;
                    cb.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.50f);
                    break;
                case UIBtnKind.Ghost:
                    fillCol = GhostBtn;
                    borderCol = Hairline;
                    labelCol = TextMuted;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.30f, 1.28f, 1.24f, 1f);
                    cb.pressedColor = new Color(0.80f, 0.80f, 0.84f, 1f);
                    cb.selectedColor = cb.highlightedColor;
                    cb.disabledColor = new Color(0.40f, 0.40f, 0.44f, 0.40f);
                    break;
                default: // Secondary — exact SignBoard/SignFrame flat plate
                    fillCol = SlateBtn;
                    borderCol = BrassSoft;
                    labelCol = TextPrimary;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.26f, 1.22f, 1.15f, 1f);
                    cb.pressedColor = new Color(0.82f, 0.80f, 0.76f, 1f);
                    cb.selectedColor = cb.highlightedColor;
                    cb.disabledColor = new Color(0.40f, 0.42f, 0.46f, 0.45f);
                    break;
            }

            if (img)
            {
                var sp = GetSprite("ui_btn_fill");
                if (sp)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                }
                img.color = fillCol;
                SetChildBorder(img.transform, "ES_Border", "ui_btn_border", borderCol);
            }

            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = cb;

            var label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label)
            {
                label.color = labelCol;
                if (forceBold) label.fontStyle |= FontStyles.Bold;
                if (fontSize > 0f) label.fontSize = fontSize;
                if (kind == UIBtnKind.Secondary || kind == UIBtnKind.Danger)
                    AddTextShadow(label, 0.45f);
            }
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current) return;
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static bool IsTypingInInputField()
        {
            var es = EventSystem.current;
            if (!es || !es.currentSelectedGameObject) return false;
            var inp = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            return inp && inp.isFocused;
        }

        public static void BindHover(Component target, System.Action onEnter)
        {
            if (!target) return;
            var hook = target.GetComponent<UIPointerEnterHook>();
            if (!hook) hook = target.gameObject.AddComponent<UIPointerEnterHook>();
            hook.OnEnter = onEnter;
        }

        public static void ApplyMenuTextButton(Button btn, bool selected, float fontSize)
        {
            if (!btn) return;
            var img = btn.GetComponent<Image>();
            if (img)
            {
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = selected ? new Color(0.082f, 0.106f, 0.155f, 0.86f) : new Color(0.082f, 0.106f, 0.155f, 0.0f);
                var oldB = img.transform.Find("ES_Border");
                if (oldB) oldB.gameObject.SetActive(false);
            }

            ColorBlock cb = btn.colors;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.06f;
            cb.normalColor = Color.white;
            cb.highlightedColor = selected ? new Color(1.20f, 1.16f, 1.10f, 1f) : new Color(1f, 1f, 1f, 1f);
            cb.pressedColor = new Color(0.82f, 0.78f, 0.70f, 1f);
            cb.selectedColor = cb.highlightedColor;
            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = cb;

            var oldBar = btn.transform.Find("LeftRule");
            Image bar = oldBar ? oldBar.GetComponent<Image>() : null;
            if (!bar)
            {
                bar = CreateImage("LeftRule", btn.transform, Brass);
                var bRt = bar.rectTransform;
                bRt.anchorMin = new Vector2(0f, 0f);
                bRt.anchorMax = new Vector2(0f, 1f);
                bRt.pivot = new Vector2(0f, 0.5f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = new Vector2(5f, 0f);
            }
            if (bar)
            {
                bar.gameObject.SetActive(selected);
                bar.color = Brass;
            }

            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl)
            {
                var f = FindFont(selected);
                if (f) lbl.font = f;
                lbl.fontSize = fontSize;
                lbl.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                lbl.color = selected ? BrassBright : TextPrimary;
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                Stretch(lbl.rectTransform, selected ? 22f : 8f, 0f, 12f, 0f);
                AddTextShadow(lbl, 0.75f);
            }
        }

        public static void AddSoftShadow(GameObject go, Vector2 dist, float alpha = 0.55f)
        {
            if (!go) return;
            var sh = go.GetComponent<Shadow>();
            if (!sh) sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, alpha);
            sh.effectDistance = dist;
            sh.useGraphicAlpha = true;
        }

        public static void AddTextShadow(TMP_Text t, float alpha = 0.72f)
        {
            if (!t) return;
            AddSoftShadow(t.gameObject, new Vector2(1.5f, -2f), alpha);
        }

        /// <summary>Clean flat straight transit rule (no AI diamond ornament).</summary>
        public static RectTransform CreateDivider(Transform parent, string name, Color lineColor, bool withDiamond = false, float diamondSize = 2f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = lineColor;
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(0f, 2f);
            return rt;
        }

        public static GameObject CreateKeycapItem(Transform parent, string keyLabel, string actionText, TMP_FontAsset boldFont, TMP_FontAsset regFont, float keySize = 12f, float descSize = 14f)
        {
            float chipH = Mathf.Round(keySize + 10f);
            var row = new GameObject("Key_" + keyLabel, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            row.transform.SetParent(parent, false);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = row.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var cap = new GameObject("Cap", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            cap.transform.SetParent(row.transform, false);
            var capRt = (RectTransform)cap.transform;
            capRt.sizeDelta = new Vector2(0f, chipH);
            var capImg = cap.GetComponent<Image>();
            var capSp = GetSprite("ui_keycap");
            if (capSp)
            {
                capImg.sprite = capSp;
                capImg.type = Image.Type.Sliced;
            }
            capImg.color = Color.white;
            capImg.raycastTarget = false;

            var capHlg = cap.GetComponent<HorizontalLayoutGroup>();
            capHlg.padding = new RectOffset(7, 7, 1, 1);
            capHlg.childAlignment = TextAnchor.MiddleCenter;
            capHlg.childControlWidth = true;
            capHlg.childControlHeight = true;
            capHlg.childForceExpandWidth = false;
            capHlg.childForceExpandHeight = false;
            var capLe = cap.GetComponent<LayoutElement>();
            capLe.minHeight = chipH;
            capLe.preferredHeight = chipH;
            capLe.flexibleHeight = 0f;

            var kt = CreateText("KeyText", cap.transform, boldFont, keySize, FontStyles.Bold, TextPrimary);
            kt.text = keyLabel;
            kt.alignment = TextAlignmentOptions.Center;
            kt.textWrappingMode = TextWrappingModes.NoWrap;

            if (!string.IsNullOrEmpty(actionText))
            {
                var dt = CreateText("DescText", row.transform, regFont, descSize, FontStyles.Normal, TextPrimary);
                dt.color = new Color(0.88f, 0.85f, 0.78f, 0.90f);
                dt.text = actionText;
                dt.alignment = TextAlignmentOptions.MidlineLeft;
                dt.textWrappingMode = TextWrappingModes.NoWrap;
                AddTextShadow(dt, 0.80f);
                var dLe = dt.gameObject.AddComponent<LayoutElement>();
                dLe.minHeight = chipH;
                dLe.preferredHeight = chipH;
            }
            return row;
        }

        public static Image CreateImage(string name, Transform parent, Color color, string spriteName = null, bool sliced = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            if (!string.IsNullOrEmpty(spriteName))
            {
                var sp = GetSprite(spriteName);
                if (sp)
                {
                    img.sprite = sp;
                    img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                }
            }
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, Color color)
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

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void ReplaceLeftShadeWithGradient(Transform canvasTransform, string shadeName, float widthFrac, float maxAlpha)
        {
            var shade = canvasTransform.Find(shadeName);
            if (!shade) return;
            var img = shade.GetComponent<Image>();
            var rt = shade as RectTransform;
            if (!img || !rt) return;

            var grad = GetSprite("ui_grad_left");
            if (grad)
            {
                img.sprite = grad;
                img.type = Image.Type.Simple;
            }
            img.color = new Color(0.050f, 0.060f, 0.095f, maxAlpha);
            img.raycastTarget = false;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(widthFrac, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
