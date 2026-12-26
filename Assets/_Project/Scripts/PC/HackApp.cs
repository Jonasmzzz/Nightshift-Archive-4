using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// "Schlüsselbund": ein erfundenes Werkzeug des Vorgängers. Man errät einen Zahlencode; wer zu oft danebenliegt,
    /// wird zurückverfolgt, und dann kommt er früher.
    /// </summary>
    public class HackApp
    {
        public const string Key = "hack";

        readonly DesktopOS os;

        public HackApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Schlüsselbund", 620, 590, out bool created, UISprites.Key, "#5b3f8a");
            if (created) window.Content.gameObject.AddComponent<HackView>().Build(os);
        }
    }

    public class HackView : MonoBehaviour
    {
        class Target
        {
            public string id, name, text, needs, once;
            public int length, tries;
        }

        static readonly Target[] Targets =
        {
            new Target { id = "wallet", length = 4, tries = 8, name = "Wallet eines Bieters",
                text = "Jemand, der bei Tiefenspeicher mitbietet. Er wird es kaum melden. Beute: 120 mBTC." },
            new Target { id = "ortung", length = 4, tries = 7, needs = "act2Door", name = "Sein Telefon",
                text = "Neunzig Sekunden lang verraten dir die Kameras, wo er gerade ist." },
            new Target { id = "postfach", length = 5, tries = 9, needs = "act2", once = "hack_postfach",
                name = "Kesslers Postfach", text = "Was schreibt er, wenn du nicht dabei bist?" },
        };

        class Card
        {
            public Target target;
            public RectTransform rect;
            public Button button;
            public TextMeshProUGUI label;
        }

        DesktopOS os;
        GameObject listPage, codePage;
        TextMeshProUGUI status, head, history, entry, message;
        readonly List<Card> cards = new List<Card>();
        readonly StringBuilder rows = new StringBuilder();
        Target current;
        string code = "", typed = "";
        int left;
        static float lockedUntil;

        public void Build(DesktopOS system)
        {
            os = system;
            var content = (RectTransform)transform;

            var list = UIFactory.Rect("Liste", content).Stretch();
            listPage = list.gameObject;
            status = UIFactory.Text(list, "", 16, PcTheme.Muted, TextAlignmentOptions.Center);
            status.rectTransform.Place(0.5f, 1, 0, -12, 560, 44);
            foreach (var target in Targets)
            {
                var goal = target;
                var card = UIFactory.Panel("Ziel " + goal.id, list, PcTheme.Card, false).Rounded(10);
                var title = PcTheme.Line(card.transform, $"<b>{goal.name}</b>", 18, PcTheme.Text);
                title.rectTransform.Place(0, 1, 16, -10, 400, 26);
                var text = UIFactory.Text(card.transform, goal.text, 14, PcTheme.Muted);
                text.rectTransform.Place(0, 1, 16, -40, 410, 46);
                var button = UIFactory.Button(card.transform, "Angreifen", PcTheme.Button, PcTheme.Text, 16, () => Begin(goal));
                button.name = "Button Angreifen " + goal.id;
                ((RectTransform)button.transform).Place(1, 0.5f, -14, 0, 132, 42);
                cards.Add(new Card
                {
                    target = goal, rect = card.rectTransform, button = button,
                    label = button.GetComponentInChildren<TextMeshProUGUI>()
                });
            }

            var page = UIFactory.Rect("Code", content).Stretch();
            codePage = page.gameObject;
            head = UIFactory.Text(page, "", 17, PcTheme.Text, TextAlignmentOptions.Center);
            head.rectTransform.Place(0.5f, 1, 0, -8, 580, 46);
            var box = UIFactory.Panel("Verlauf", page, PcTheme.Side, false).Rounded(10);
            box.rectTransform.Place(0.5f, 1, 0, -58, 580, 280);
            history = UIFactory.Text(box.transform, "", 19, UIFactory.Hex("#9fe0b8"), TextAlignmentOptions.TopLeft);
            history.rectTransform.Stretch(20, 20, 10, 8);
            entry = UIFactory.Text(page, "", 34, PcTheme.Text, TextAlignmentOptions.Center);
            entry.rectTransform.Place(0.5f, 1, 0, -344, 580, 46);
            message = UIFactory.Text(page, "", 15, PcTheme.Muted, TextAlignmentOptions.Center);
            message.rectTransform.Place(0.5f, 0, 0, 6, 580, 40);

            for (int i = 0; i < 6; i++)
            {
                char digit = (char)('1' + i);
                var button = UIFactory.Button(page, digit.ToString(), PcTheme.Button, PcTheme.Text, 22, () => Type(digit));
                button.name = "Button Ziffer " + digit;
                ((RectTransform)button.transform).Place(0, 1, 20 + i * 76, -396, 68, 48);
            }
            var delete = UIFactory.Button(page, "Zurück", PcTheme.Card, PcTheme.Muted, 16, Delete);
            ((RectTransform)delete.transform).Place(0, 1, 480, -396, 120, 48);
            var quit = UIFactory.Button(page, "Abbrechen", PcTheme.Card, PcTheme.Muted, 15, ShowList);
            quit.name = "Button Abbrechen";
            ((RectTransform)quit.transform).Place(0.5f, 1, 0, -450, 150, 34);

            ShowList();
        }

        void ShowList()
        {
            current = null;
            listPage.SetActive(true);
            codePage.SetActive(false);
        }

        void Begin(Target target)
        {
            if (Time.time < lockedUntil) return;
            current = target;
            left = target.tries + (os.Wallet.Has("woerterbuch") ? 2 : 0);
            code = typed = "";
            for (int i = 0; i < target.length; i++) code += (char)('1' + Random.Range(0, 6));
            rows.Length = 0;
            history.text = "";
            message.text = "● richtige Ziffer am richtigen Platz     ○ Ziffer kommt vor, steht aber woanders";
            listPage.SetActive(false);
            codePage.SetActive(true);
            Head();
        }

        void Head()
        {
            head.text = $"<b>{current.name}</b>  ·  {current.length} Ziffern von 1 bis 6  ·  noch {left} Versuche";
            var shown = new StringBuilder();
            for (int i = 0; i < current.length; i++) shown.Append(i < typed.Length ? typed[i] : '·').Append("  ");
            entry.text = shown.ToString().TrimEnd();
        }

        void Type(char digit)
        {
            if (current == null || typed.Length >= current.length) return;
            typed += digit;
            AudioManager.Play("key", 0.4f);
            if (typed.Length == current.length) Check();
            else Head();
        }

        void Delete()
        {
            if (current == null || typed.Length == 0) return;
            typed = typed.Substring(0, typed.Length - 1);
            Head();
        }

        void Check()
        {
            int exact = 0, elsewhere = 0;
            var open = new int[6];
            for (int i = 0; i < code.Length; i++)
                if (typed[i] == code[i]) exact++;
                else open[code[i] - '1']++;
            for (int i = 0; i < code.Length; i++)
                if (typed[i] != code[i] && open[typed[i] - '1'] > 0)
                {
                    open[typed[i] - '1']--;
                    elsewhere++;
                }
            left--;
            rows.Append("<mspace=0.62em>").Append(typed).Append("</mspace>     ")
                .Append(new string('●', exact)).Append(new string('○', elsewhere)).Append('\n');
            history.text = rows.ToString();
            typed = "";

            if (exact == code.Length) Win();
            else if (left <= 0) Lose();
            else Head();
        }

        void Win()
        {
            var target = current;
            ShowList();
            AudioManager.Play("coin", 0.7f);
            if (!string.IsNullOrEmpty(target.once)) os.Wallet.Owned.Add(target.once);
            if (target.id == "wallet")
            {
                os.Wallet.Earn(120);
                HUD.Instance.Toast("<b>Zugriff</b>\n120 mBTC übertragen.");
            }
            else if (target.id == "ortung")
            {
                os.TrackUntil = Time.time + 90f;
                HUD.Instance.Toast("<b>Ortung läuft</b>\nSieh in die Kameras.");
            }
            else os.DeliverMail("kessler_intern");
        }

        void Lose()
        {
            ShowList();
            lockedUntil = Time.time + 30f;
            AudioManager.Play("error", 0.7f);
            bool coming = Stalker.Instance != null && Stalker.Instance.Hurry();
            HUD.Instance.Think(coming
                ? "Zurückverfolgt. Er weiß, dass ich wach bin. Die Kameras!"
                : "Die Verbindung wurde zurückverfolgt. Lieber kurz warten.", 5f);
        }

        void Update()
        {
            if (current != null)
            {
                var keys = Keyboard.current;
                if (keys == null || !os.Usable(transform)) return;
                if (keys.backspaceKey.wasPressedThisFrame) Delete();
                for (int i = 0; i < 6; i++)
                    if (keys[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i)].wasPressedThisFrame)
                        Type((char)('1' + i));
                return;
            }

            float wait = lockedUntil - Time.time;
            status.text = wait > 0
                ? $"Zurückverfolgt. Neue Verbindung in {Mathf.CeilToInt(wait)} Sekunden."
                : "Wer alle Versuche verbraucht, wird zurückverfolgt.";

            float y = -64;
            foreach (var card in cards)
            {
                var target = card.target;
                bool offered = string.IsNullOrEmpty(target.needs) || os.Story.HasFlag(target.needs);
                card.rect.gameObject.SetActive(offered);
                if (!offered) continue;
                card.rect.Place(0.5f, 1, 0, y, 580, 94);
                y -= 102;
                bool done = !string.IsNullOrEmpty(target.once) && os.Wallet.Has(target.once);
                card.button.interactable = !done && wait <= 0;
                card.label.text = done ? "Erledigt" : "Angreifen";
            }
        }
    }
}
