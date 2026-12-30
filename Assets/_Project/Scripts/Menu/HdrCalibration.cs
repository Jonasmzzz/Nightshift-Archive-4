using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// HDR in drei Schritten einstellen: Spitzenhelligkeit, Weiß im Spiel, Weiß in den Menüs. Das Testbild
    /// zeichnet der Shader NsHdrCal in Nits (über DisplaySettings), hier liegen nur Text, Knöpfe und Eingaben.
    /// </summary>
    public class HdrCalibration : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static int Step { get; private set; }

        Action closed;
        GameObject root, menuSample;
        TextMeshProUGUI title, help, value, next;
        int openedFrame;
        float repeat;

        static readonly string[] Titles = { "Spitzenhelligkeit", "Spielhelligkeit", "Menühelligkeit" };

        static readonly string[] Help =
        {
            "Erhöhe den Wert, bis die Raute im hellen Feld gerade eben verschwindet.",
            "Die dunklen Felder zeigen von links 0, 0,05, 0,2 und 1 Nit: Das erste muss unsichtbar bleiben.\nDas große Feld soll wirken wie ein Blatt Papier im Zimmer.",
            "Links die Menüs, rechts das Weiß im Spiel. So hell, dass du gut liest und nichts blendet."
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Active = false;
            Step = 0;
        }

        public void Open(Action onClosed)
        {
            closed = onClosed;
            if (root == null) Build();
            root.SetActive(true);
            Active = true;
            Step = 0;
            openedFrame = Time.frameCount;
            Refresh();
        }

        public void Close()
        {
            Active = false;
            root.SetActive(false);
            GameSettings.Save();
            closed?.Invoke();
        }

        void Build()
        {
            var canvas = UIFactory.OverlayCanvas("HDR Kalibrierung", 150, transform).transform;
            root = canvas.gameObject;

            // Unsichtbar, fängt aber Klicks ab. Jede Deckung würde das Schwarz anheben.
            var block = UIFactory.Panel("Sperre", canvas, new Color(0, 0, 0, 0));
            block.rectTransform.Stretch();

            title = MenuStyle.Hand(canvas, "", 44, MenuStyle.PaperLit);
            title.rectTransform.Place(0.5f, 1, 0, -50, 1200, 60);
            help = MenuStyle.Typed(canvas, "", 22, MenuStyle.Note, TextAlignmentOptions.Top);
            help.rectTransform.Place(0.5f, 1, 0, -130, 1300, 70);
            value = MenuStyle.Hand(canvas, "", 40, MenuStyle.PaperLit);
            value.rectTransform.Place(0.5f, 0, 0, 170, 500, 56);

            Tape(canvas, "WENIGER", 0, -340, () => Change(-1));
            Tape(canvas, "MEHR", 1, -80, () => Change(1));
            next = Tape(canvas, "WEITER", 2, 340, Next);

            var keys = MenuStyle.Typed(canvas, "A / D oder Mausrad     ENTER  Weiter     ESC  Abbrechen", 18, MenuStyle.Muted,
                TextAlignmentOptions.Bottom);
            keys.rectTransform.Place(0.5f, 0, 0, 20, 1200, 26);

            // Im letzten Schritt: ein weißes Feld und Schrift, wie die Menüs sie zeigen.
            menuSample = UIFactory.Rect("Menuprobe", canvas).Stretch().gameObject;
            var white = UIFactory.Panel("Weiss", menuSample.transform, Color.white, false);
            white.rectTransform.Place(0.5f, 0.5f, -378, 0, 216, 216);
            var sample = MenuStyle.Typed(menuSample.transform, "Menü und Hinweise", 26, Color.white, TextAlignmentOptions.Center);
            sample.rectTransform.Place(0.5f, 0.5f, -378, -150, 420, 40);
        }

        TextMeshProUGUI Tape(Transform parent, string label, int color, float x, Action onClick)
        {
            var tape = MenuStyle.Tape(parent, label, color, 0, 0, 230, 82, onClick);
            tape.GetComponent<RectTransform>().Place(0.5f, 0, x, 62, 230, 82);
            return tape.GetComponentInChildren<TextMeshProUGUI>();
        }

        void Refresh()
        {
            title.text = Titles[Step];
            help.text = Help[Step];
            next.text = Step < 2 ? "WEITER" : "FERTIG";
            menuSample.SetActive(Step == 2);
            ShowValue();
        }

        void ShowValue()
        {
            float nits = Step == 0 ? DisplaySettings.PeakNits : Step == 1 ? GameSettings.HdrGame.Value : GameSettings.HdrUi.Value;
            value.text = Mathf.RoundToInt(nits) + " nit";
        }

        void Change(int direction)
        {
            if (Step == 0)
                GameSettings.HdrPeak.Value = Mathf.Clamp(Mathf.Round(DisplaySettings.PeakNits / 10f) * 10f + direction * 10, 400, 4000);
            else
            {
                var option = Step == 1 ? GameSettings.HdrGame : GameSettings.HdrUi;
                option.Value = Mathf.Round(option.Value) + direction;
            }
            ShowValue();
        }

        void Next()
        {
            if (Step >= 2)
            {
                Close();
                return;
            }
            Step++;
            Refresh();
        }

        void Update()
        {
            if (!Active) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;

            int direction = 0;
            if (keys != null)
            {
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) direction--;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) direction++;
                if (Time.frameCount != openedFrame && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
                {
                    Next();
                    return;
                }
            }
            // Gehalten läuft der Wert nach kurzem Warten weiter.
            if (direction == 0) repeat = 0;
            else if (Time.unscaledTime >= repeat)
            {
                Change(direction);
                repeat = Time.unscaledTime + (repeat == 0 ? 0.35f : 0.04f);
            }

            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0;
            if (wheel != 0) Change(wheel > 0 ? 1 : -1);
        }
    }
}
