using System;
using Riddler.Audio;
using Riddler.Util;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>Theme + builders for UGUI created from code (dark detective-thriller look).</summary>
    public static class UIFactory
    {
        public static readonly Color Charcoal = Prim.Hex("0D0E10");
        public static readonly Color DarkGrey = Prim.Hex("1A1C20");
        public static readonly Color MidGrey = Prim.Hex("2A2D33");
        public static readonly Color Line = Prim.Hex("3A3E46");
        public static readonly Color MutedRed = Prim.Hex("8E2A2A");
        public static readonly Color BrightRed = Prim.Hex("C23B32");
        public static readonly Color OffWhite = Prim.Hex("E8E4DA");
        public static readonly Color Dim = Prim.Hex("8B8A86");
        public static readonly Color Green = Prim.Hex("4FBF6A");
        public static readonly Color Amber = Prim.Hex("D9A441");

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static Canvas Canvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            // Expand: the whole 1920x1080 layout always fits on screen, whatever the aspect ratio
            // (ultrawide, 16:10, 4:3, a short Free Aspect game view); extra space is added, never cropped
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
            => rt.Place(Vector2.zero, Vector2.one, new Vector2(l, b), new Vector2(-r, -t));

        /// <summary>Fixed-size box anchored at a point (pivot = anchor).</summary>
        public static RectTransform Box(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Font font = null,
            TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text; t.fontSize = size; t.color = color; t.font = font ? font : Fonts.UI;
            t.alignment = align; t.fontStyle = style; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Action onClick, int size = 26,
            Color? bg = null, Color? fg = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var img = Panel(parent, "Button_" + label, bg ?? new Color(1, 1, 1, 0.04f));
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.6f, 1.3f, 1.3f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            cb.colorMultiplier = 2f; cb.fadeDuration = 0.08f;
            b.colors = cb;
            var t = Label(img.transform, label, size, fg ?? OffWhite, Fonts.UI, align);
            ((RectTransform)t.transform).Stretch(align == TextAnchor.MiddleLeft ? 18 : 6, 0, 6, 0);
            img.gameObject.AddComponent<UIHoverAccent>();
            b.onClick.AddListener(() =>
            {
                AudioManager.Instance?.Play2D("click", 0.6f);
                onClick?.Invoke();
            });
            return b;
        }

        public static InputField Input(Transform parent, string placeholder, int size = 24, bool mono = true)
        {
            var img = Panel(parent, "Input", new Color(0, 0, 0, 0.55f));
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = Line; outline.effectDistance = new Vector2(1, -1);
            var f = img.gameObject.AddComponent<InputField>();
            var text = Label(img.transform, "", size, OffWhite, mono ? Fonts.Mono : Fonts.UI);
            ((RectTransform)text.transform).Stretch(12, 4, 12, 4);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ph = Label(img.transform, placeholder, size, new Color(1, 1, 1, 0.25f), mono ? Fonts.Mono : Fonts.UI);
            ((RectTransform)ph.transform).Stretch(12, 4, 12, 4);
            ph.fontStyle = FontStyle.Italic;
            f.textComponent = text; f.placeholder = ph;
            f.caretColor = Green; f.selectionColor = new Color(0.3f, 0.75f, 0.4f, 0.35f);
            return f;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, Action<float> onChange)
        {
            var root = Rect("Slider", parent);
            var bg = Panel(root, "Track", MidGrey); ((RectTransform)bg.transform).Place(new Vector2(0, 0.42f), new Vector2(1, 0.58f), Vector2.zero, Vector2.zero);
            var fillArea = Rect("FillArea", root).Place(new Vector2(0, 0.42f), new Vector2(1, 0.58f), Vector2.zero, Vector2.zero);
            var fill = Panel(fillArea, "Fill", MutedRed); ((RectTransform)fill.transform).Stretch();
            var handleArea = Rect("HandleArea", root).Stretch(8, 0, 8, 0);
            var handle = Panel(handleArea, "Handle", OffWhite); ((RectTransform)handle.transform).sizeDelta = new Vector2(14, 0);
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = (RectTransform)fill.transform; s.handleRect = (RectTransform)handle.transform;
            s.targetGraphic = handle; s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        public static Toggle Toggle(Transform parent, bool value, Action<bool> onChange)
        {
            var root = Rect("Toggle", parent);
            var bg = Panel(root, "Box", MidGrey); ((RectTransform)bg.transform).Box(new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30));
            var check = Panel(bg.transform, "Check", MutedRed); ((RectTransform)check.transform).Stretch(5, 5, 5, 5);
            var t = root.gameObject.AddComponent<Toggle>();
            t.targetGraphic = bg; t.graphic = check; t.isOn = value;
            t.onValueChanged.AddListener(v => { AudioManager.Instance?.Play2D("click", 0.5f); onChange?.Invoke(v); });
            return t;
        }

        /// <summary>Vertical scroll view; returns the content Text (rich text, wraps).</summary>
        public static Text ScrollText(Transform parent, int size, Font font, out ScrollRect scroll)
        {
            var root = Panel(parent, "Scroll", new Color(0, 0, 0, 0.35f));
            scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root.transform).Stretch(10, 10, 18, 10);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var text = content.gameObject.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.color = OffWhite; text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.UpperLeft; text.raycastTarget = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;
            return text;
        }

        /// <summary>Vertical list container inside a scroll view, for buttons/rows.</summary>
        public static RectTransform ScrollList(Transform parent, out ScrollRect scroll, float spacing = 6)
        {
            var root = Panel(parent, "ScrollList", new Color(0, 0, 0, 0.25f));
            scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root.transform).Stretch(6, 6, 6, 6);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlHeight = false; v.childControlWidth = true; v.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;
            return content;
        }

        public static void Height(Component c, float h)
        {
            var le = c.gameObject.GetComponent<LayoutElement>(); if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = h; le.minHeight = h;
            var rt = (RectTransform)c.transform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);   // layout groups with childControlHeight=false read sizeDelta
        }

        /// <summary>World-space text (shop signs, labels). Uses the UI shader, which needs no lighting.</summary>
        public static Text WorldText(Transform parent, string text, Vector3 localPos, Vector3 euler, Vector2 sizeMeters,
            int fontSize, Color color, Font font = null, FontStyle style = FontStyle.Bold)
        {
            var go = new GameObject("WorldText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            // canvas pixels per meter chosen so the requested font size fits the sign's height
            int lines = Mathf.Max(1, text.Split('\n').Length);
            float ppm = Mathf.Max(20f, fontSize * 1.25f * lines / Mathf.Max(0.01f, sizeMeters.y));
            rt.sizeDelta = sizeMeters * ppm;
            rt.localScale = Vector3.one / ppm;
            var t = Label(go.transform, text, fontSize, color, font ? font : Fonts.UI, TextAnchor.MiddleCenter, style);
            ((RectTransform)t.transform).Stretch();
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = fontSize;
            return t;
        }
    }

    /// <summary>Thin red accent bar that slides in on hover (menu buttons).</summary>
    public class UIHoverAccent : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        RectTransform bar; float target, cur;
        void Awake()
        {
            var img = UIFactory.Panel(transform, "Accent", UIFactory.MutedRed);
            bar = (RectTransform)img.transform;
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(0, 1); bar.pivot = new Vector2(0, 0.5f);
            bar.sizeDelta = new Vector2(0, 0); bar.anchoredPosition = Vector2.zero;
            img.raycastTarget = false;
        }
        public void OnPointerEnter(PointerEventData e) { target = 4f; AudioManager.Instance?.Play2D("click", 0.15f, 1.6f); }
        public void OnPointerExit(PointerEventData e) => target = 0f;
        void Update() { cur = Mathf.Lerp(cur, target, Time.unscaledDeltaTime * 18f); bar.sizeDelta = new Vector2(cur, 0); }
    }
}
