using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Ein Blatt Papier vor den Augen: Zettel, Gästebuch, Ausdruck. Schließt mit E, ESC oder Klick.</summary>
    public class DocumentView : MonoBehaviour
    {
        static DocumentView instance;

        CanvasGroup group;
        TextMeshProUGUI title, body;
        int openedFrame;
        float typed;
        bool typing, open, release;

        public static void Show(string heading, string text, TMP_FontAsset font, bool typewriter = false)
        {
            if (instance == null) instance = new GameObject("Blatt").AddComponent<DocumentView>();
            instance.Open(heading, text, font, typewriter);
        }

        void Awake()
        {
            var canvas = UIFactory.OverlayCanvas("Blatt Canvas", 30, transform).transform;
            var all = UIFactory.Rect("Alles", canvas).Stretch();
            group = all.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;

            var shade = UIFactory.Panel("Schatten", all, new Color(0, 0, 0, 0.72f), false);
            shade.rectTransform.Stretch();

            var sheet = UIFactory.Rect("Papier", all).Place(0.5f, 0.5f, 0, 0, 720, 940).gameObject.AddComponent<RawImage>();
            sheet.texture = Resources.Load<Texture2D>("Waldruh/Papier");
            sheet.raycastTarget = false;
            sheet.rectTransform.localRotation = Quaternion.Euler(0, 0, -0.8f);

            var ink = new Color(0.12f, 0.09f, 0.07f);
            title = UIFactory.Text(sheet.transform, "", 38, ink, TextAlignmentOptions.Top);
            title.rectTransform.Place(0.5f, 1, 0, -70, 600, 110);
            body = UIFactory.Text(sheet.transform, "", 27, ink, TextAlignmentOptions.TopLeft);
            body.rectTransform.Place(0.5f, 1, 0, -200, 590, 680);
            body.enableAutoSizing = true;
            body.fontSizeMin = 18;
            body.fontSizeMax = 27;
            body.lineSpacing = 14;

            var close = UIFactory.Text(all, "ESC  Zurücklegen", 20, new Color(1, 1, 1, 0.5f), TextAlignmentOptions.Bottom);
            close.rectTransform.Place(0.5f, 0, 0, 26, 600, 30);
        }

        void Start()
        {
            InputRouter.RegisterBack(35, () =>
            {
                if (this == null || !open) return false;
                Hide();
                return true;
            });
        }

        void Open(string heading, string text, TMP_FontAsset font, bool typewriter)
        {
            if (font != null) title.font = body.font = font;
            title.text = heading;
            body.text = text;
            typing = typewriter;
            typed = 0;
            body.maxVisibleCharacters = typewriter ? 0 : 99999;
            open = true;
            release = false;
            openedFrame = Time.frameCount;
            group.alpha = 1;
            GameState.Puzzle = true;
            AudioManager.Play("tap", 0.6f);
        }

        void Hide()
        {
            open = false;
            release = true;
            group.alpha = 0;
            AudioManager.Play("tap", 0.4f);
        }

        // Erst am Ende des Bildes freigeben, sonst öffnet derselbe Tastendruck das Blatt gleich wieder.
        void LateUpdate()
        {
            if (!release) return;
            release = false;
            GameState.Puzzle = false;
        }

        void Update()
        {
            if (!open) return;
            if (GameState.Ended || GameState.Locked || GameState.Scare || GameState.InMenu)
            {
                Hide();
                return;
            }
            if (typing)
            {
                int before = (int)typed;
                typed += Time.deltaTime * 28f;
                body.maxVisibleCharacters = (int)typed;
                if ((int)typed / 3 != before / 3) AudioManager.Play("key", 0.25f);
                if (typed >= body.text.Length + 2) typing = false;
            }
            if (Time.frameCount <= openedFrame + 1 || GameState.Paused) return;
            var mouse = Mouse.current;
            if (!KeyBinds.Down(KeyBinds.Bind.Interact) && !(mouse != null && mouse.leftButton.wasPressedThisFrame)) return;
            if (typing)
            {
                typing = false;
                body.maxVisibleCharacters = 99999;
                return;
            }
            Hide();
        }
    }
}
