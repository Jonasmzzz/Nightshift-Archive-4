using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Was Hauptmenü, Pause und Einstellungen teilen: Kassetten, Filzstift und Schreibmaschine.</summary>
    public static class MenuStyle
    {
        public static TMP_FontAsset Marker, Typewriter;

        public static readonly Color Ink = new Color(0.92f, 0.92f, 0.9f);
        public static readonly Color Note = UIFactory.Hex("#e4ddcc");
        public static readonly Color Muted = new Color(0.62f, 0.66f, 0.72f);
        public static readonly Color Paper = UIFactory.Hex("#b9a983");
        public static readonly Color PaperLit = UIFactory.Hex("#f4dea3");
        public static readonly Color PenInk = UIFactory.Hex("#1c140e");
        public static readonly Color Red = new Color(0.8f, 0.16f, 0.12f);
        public static readonly Color Dark = UIFactory.Hex("#1b1d22");

        static readonly string[] Shells = { "#23262d", "#47211d", "#22333f", "#332f25" };

        /// <summary>Schreibmaschinenschrift.</summary>
        public static TextMeshProUGUI Typed(Transform parent, string content, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var text = UIFactory.Text(parent, content, size, color, align);
            if (Typewriter != null) text.font = Typewriter;
            return text;
        }

        /// <summary>Von Hand beschriftet.</summary>
        public static TextMeshProUGUI Hand(Transform parent, string content, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var text = UIFactory.Text(parent, content, size, color, align);
            if (Marker != null) text.font = Marker;
            return text;
        }

        /// <summary>Ein Knopf ohne Unity-Farbwechsel; das Aussehen regelt der Aufrufer.</summary>
        public static Button Plain(GameObject target, Action onClick)
        {
            var button = target.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                AudioManager.Play("switch", 0.6f);
                onClick?.Invoke();
            });
            return button;
        }

        /// <summary>Eine Kassette mit beschriftetem Etikett, wie die auf dem Tisch im Hauptmenü.</summary>
        public static TapeButton Tape(Transform parent, string label, int color, float x, float y, float width, float height,
            Action onClick, TapeList list = null)
        {
            // Die Trefferfläche bleibt liegen, nur die Kassette darin rutscht: so flackert nichts am Rand.
            var area = UIFactory.Panel("Kassette " + label, parent, new Color(1, 1, 1, 0.001f));
            area.rectTransform.Place(0, 1, x, y, width, height);
            var body = UIFactory.Rect("Koerper", area.transform).Stretch();

            var shell = UIFactory.Panel("Gehaeuse", body, UIFactory.Hex(Shells[color % Shells.Length]), false).Rounded(10);
            shell.rectTransform.Stretch();
            UIFactory.DropShadow(shell.rectTransform, 22, 8, 0.7f);

            var paper = UIFactory.Panel("Etikett", body, Paper, false).Rounded(5);
            paper.rectTransform.Place(0.5f, 1, 0, -7, width - 26, height - 36);
            var stripe = UIFactory.Panel("Streifen", paper.transform, new Color(Red.r, Red.g, Red.b, 0.55f), false);
            stripe.rectTransform.Place(0.5f, 0, 0, 3, width - 44, 2);
            var text = Hand(paper.transform, label, 32, PenInk);
            text.rectTransform.Stretch(8, 8, 1, 4);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = height > 90 ? 32 : 27;
            text.lineSpacing = -14;

            var window = UIFactory.Panel("Sichtfenster", body, new Color(0, 0, 0, 0.55f), false).Rounded(8);
            window.rectTransform.Place(0.5f, 0, 0, 6, width * 0.44f, 20);
            foreach (float side in new[] { -0.15f, 0.15f })
            {
                var reel = UIFactory.Icon(window.transform, UISprites.Circle, new Color(0.83f, 0.79f, 0.68f), 15);
                reel.rectTransform.anchoredPosition = new Vector2(width * side, 0);
                UIFactory.Icon(reel.transform, UISprites.Circle, Dark, 6);
            }

            var tape = area.gameObject.AddComponent<TapeButton>();
            tape.body = body;
            tape.paper = paper;
            tape.text = text;
            tape.list = list;
            tape.button = Plain(area.gameObject, onClick);
            // Jede liegt ein bisschen anders, wie hingeworfen.
            body.localRotation = Quaternion.Euler(0, 0, new[] { -1.2f, 0.9f, -0.6f, 1.3f }[color % 4]);
            if (list != null) list.Add(tape);
            return tape;
        }
    }

    public class TapeButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform body;
        public Image paper;
        public TextMeshProUGUI text;
        public Button button;
        public TapeList list;

        /// <summary>In einer Liste: die gerade gewählte. Sonst: der aktive Reiter.</summary>
        public bool Marked;
        /// <summary>Wohin die gewählte rückt: in Listen zur Seite, bei Reitern nach oben.</summary>
        public Vector2 push = new Vector2(26, 0);

        bool hovered;

        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            if (list != null) list.Select(this);
            else AudioManager.Play("key", 0.4f);
        }

        public void OnPointerExit(PointerEventData e) => hovered = false;

        void OnDisable() => hovered = false;

        void Update()
        {
            bool lit = Marked || list == null && hovered;
            paper.color = lit ? MenuStyle.PaperLit : MenuStyle.Paper;
            var goal = lit ? push : Vector2.zero;
            body.anchoredPosition = Vector2.Lerp(body.anchoredPosition, goal, Time.unscaledDeltaTime * 12f);
        }
    }

    /// <summary>Kassetten untereinander, bedient wie im Hauptmenü: Maus, Pfeiltasten und Enter.</summary>
    public class TapeList : MonoBehaviour
    {
        readonly List<TapeButton> tapes = new List<TapeButton>();
        CanvasGroup group;
        int selected, openedFrame;

        public void Add(TapeButton tape) => tapes.Add(tape);

        public void Select(TapeButton tape)
        {
            int index = tapes.IndexOf(tape);
            if (index < 0 || index == selected && tape.Marked) return;
            selected = index;
            AudioManager.Play("key", 0.5f);
            Paint();
        }

        void Paint()
        {
            for (int i = 0; i < tapes.Count; i++) tapes[i].Marked = i == selected;
        }

        // Beim Öffnen liegt die erste oben auf: sie ist immer die harmlose.
        void OnEnable()
        {
            openedFrame = Time.frameCount;
            selected = 0;
            Paint();
        }

        void Update()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            var keys = Keyboard.current;
            // Der Tastendruck, der das Menü geöffnet hat, zählt nicht gleich noch einmal.
            if (keys == null || group.alpha < 0.5f || Time.frameCount == openedFrame || tapes.Count == 0) return;
            int step = keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame ? 1
                : keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0) Select(tapes[(selected + step + tapes.Count) % tapes.Count]);
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                tapes[selected].button.onClick.Invoke();
        }
    }

    /// <summary>Großer Titel, der ab und zu aufreißt wie ein schlechtes Band.</summary>
    public class GlitchTitle : MonoBehaviour
    {
        TextMeshProUGUI main, red, cyan;
        Vector2 place;
        float at, until;

        public static GlitchTitle Create(Transform parent, string content, float size, float x, float y)
        {
            var root = UIFactory.Rect("Titel " + content, parent).Place(0, 1, x, y, 1100, size * 1.25f);
            var title = root.gameObject.AddComponent<GlitchTitle>();
            title.red = Layer(root, content, size, new Color(0.85f, 0.08f, 0.05f, 0.75f));
            title.cyan = Layer(root, content, size, new Color(0.1f, 0.75f, 0.8f, 0.55f));
            title.main = Layer(root, content, size, MenuStyle.Ink);
            title.red.enabled = title.cyan.enabled = false;
            return title;
        }

        static TextMeshProUGUI Layer(Transform root, string content, float size, Color color)
        {
            var text = UIFactory.Text(root, content, size, color, TextAlignmentOptions.TopLeft);
            text.rectTransform.Stretch();
            text.fontStyle = FontStyles.Bold;
            text.characterSpacing = 10;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (t >= at)
            {
                until = t + UnityEngine.Random.Range(0.07f, 0.28f);
                at = t + UnityEngine.Random.Range(2.5f, 7f);
            }
            bool on = t < until && !GameSettings.CalmLight.On;
            red.enabled = cyan.enabled = on;
            main.rectTransform.anchoredPosition = place + (on ? new Vector2(UnityEngine.Random.Range(-5f, 5f), 0) : Vector2.zero);
            if (!on) return;
            var shift = new Vector2(UnityEngine.Random.Range(6f, 16f), UnityEngine.Random.Range(-3f, 3f));
            red.rectTransform.anchoredPosition = place + shift;
            cyan.rectTransform.anchoredPosition = place - shift;
        }
    }
}
