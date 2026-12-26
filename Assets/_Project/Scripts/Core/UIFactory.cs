using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Kleine Helfer, um die komplette UI per Code aufzubauen (keine fragilen Prefab-Verweise).</summary>
    public static class UIFactory
    {
        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        public static Canvas OverlayCanvas(string name, int sortingOrder, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anker + Position in einem Schritt. Der Pivot liegt auf dem Anker.</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Füllt das Elternelement mit Randabständen.</summary>
        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Panel(string name, Transform parent, Color color, bool raycast = true)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string content, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var mark = parent.GetComponentInParent<UiFont>(true);
            if (mark != null && mark.font != null) t.font = mark.font;
            t.textPreprocessor = Loc.Filter; // Sprache
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>Gibt einem Bild abgerundete Ecken.</summary>
        public static Image Rounded(this Image image, float radius)
        {
            image.sprite = UISprites.Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = UISprites.CornerPixels / Mathf.Max(1f, radius);
            return image;
        }

        /// <summary>Weicher Schatten hinter einem Element (als erstes Kind, ohne Klicks).</summary>
        public static Image DropShadow(RectTransform target, float spread = 30, float offset = 8, float alpha = 0.6f)
        {
            var shadow = Panel("Shadow", target, new Color(0, 0, 0, alpha), false);
            shadow.sprite = UISprites.Shadow;
            shadow.type = Image.Type.Sliced;
            shadow.rectTransform.Stretch(-spread, -spread, -spread + offset, -spread - offset);
            shadow.transform.SetAsFirstSibling();
            var ignore = shadow.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;
            return shadow;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color color, float size)
        {
            var image = Panel("Icon", parent, color, false);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.rectTransform.Place(0.5f, 0.5f, 0, 0, size, size);
            return image;
        }

        public static Button Button(Transform parent, string label, Color background, Color textColor, float size, Action onClick)
        {
            var img = Panel("Button " + label, parent, background).Rounded(9);
            var button = img.gameObject.AddComponent<Button>();
            // Ausdrücklich setzen: In ausgeblendeten Menüs läuft Awake noch nicht.
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                AudioManager.Play("click");
                onClick?.Invoke();
            });
            var text = Text(img.transform, label, size, textColor, TextAlignmentOptions.Center);
            text.rectTransform.Stretch(8, 8, 2, 2);
            return button;
        }

        /// <summary>Senkrecht scrollbare Liste. Rückgabe ist der Inhalts-Container mit automatischem Layout.</summary>
        public static RectTransform ScrollList(Transform parent, out RectTransform root, float spacing = 4, int padding = 8)
        {
            root = Panel("Scroll", parent, new Color(0, 0, 0, 0.001f)).rectTransform;
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root).Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            return content;
        }

        public static LayoutElement Height(Component c, float height)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            return le;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static Slider Slider(Transform parent, float min, float max, float value, Color fillColor, Action<float> onChanged)
        {
            var root = Panel("Slider", parent, new Color(0, 0, 0, 0.001f));
            var track = Panel("Track", root.transform, new Color(1, 1, 1, 0.14f), false).Rounded(4);
            track.rectTransform.anchorMin = new Vector2(0, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 8);

            var fillArea = Rect("Fill Area", root.transform).Stretch(0, 0, 0, 0);
            fillArea.anchorMin = new Vector2(0, 0.5f);
            fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.sizeDelta = new Vector2(0, 8);
            var fill = Panel("Fill", fillArea, fillColor, false).Rounded(4);
            fill.rectTransform.sizeDelta = Vector2.zero;

            // Slider streckt den Griff auf die Höhe seines Bereichs, deshalb ist dieser 0 hoch.
            var handleArea = Rect("Handle Area", root.transform).Stretch(12, 12, 0, 0);
            handleArea.anchorMin = new Vector2(0, 0.5f);
            handleArea.anchorMax = new Vector2(1, 0.5f);
            handleArea.sizeDelta = new Vector2(-24, 0);
            handleArea.anchoredPosition = Vector2.zero;
            var handle = Panel("Handle", handleArea, Color.white, false);
            handle.sprite = UISprites.Circle;
            handle.rectTransform.sizeDelta = new Vector2(24, 0);
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            handle.rectTransform.sizeDelta = new Vector2(24, 24);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        public static TMP_InputField InputField(Transform parent, string placeholder, float size)
        {
            var bg = Panel("Input", parent, Hex("#0c1116")).Rounded(8);
            var area = Rect("Area", bg.transform).Stretch(12, 12, 6, 6);
            area.gameObject.AddComponent<RectMask2D>();
            var hint = Text(area, placeholder, size, Hex("#5d6b75"), TextAlignmentOptions.MidlineLeft);
            hint.rectTransform.Stretch();
            var text = Text(area, "", size, Hex("#dfe8ee"), TextAlignmentOptions.MidlineLeft);
            text.rectTransform.Stretch();
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.textPreprocessor = null; // Getipptes bleibt, wie es ist

            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.customCaretColor = true;
            input.caretColor = Hex("#dfe8ee");
            input.navigation = new Navigation { mode = Navigation.Mode.None };
            return input;
        }
    }
}
