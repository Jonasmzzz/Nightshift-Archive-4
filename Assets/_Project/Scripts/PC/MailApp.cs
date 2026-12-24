using TMPro;
using UnityEngine;

namespace Nachtschicht
{
    public class MailApp
    {
        readonly DesktopOS os;
        RectTransform list, body;
        string selected;

        public MailApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow("mail", "Mail", 1040, 600, out bool created, UISprites.Mail, "#3f86d8");
            if (!created) return;

            var side = UIFactory.Panel("Side", window.Content, PcTheme.Side);
            side.rectTransform.anchorMin = Vector2.zero;
            side.rectTransform.anchorMax = new Vector2(0, 1);
            side.rectTransform.pivot = new Vector2(0, 0.5f);
            side.rectTransform.sizeDelta = new Vector2(350, 0);
            list = UIFactory.ScrollList(side.transform, out var listRoot, 6, 8);
            listRoot.Stretch();

            body = UIFactory.ScrollList(window.Content, out var bodyRoot, 16, 26);
            bodyRoot.Stretch(354, 4, 0, 0);

            os.Changed += Refresh;
            window.Closed += () => os.Changed -= Refresh;
            Refresh();
        }

        static string Sender(string from)
        {
            int cut = from.IndexOf('<');
            return cut > 0 ? from.Substring(0, cut).Trim() : from;
        }

        void Refresh()
        {
            UIFactory.Clear(list);
            foreach (var item in os.Inbox)
            {
                var mail = item;
                var color = mail.data.id == selected ? PcTheme.CardActive : PcTheme.Card;
                var button = UIFactory.Button(list, "", color, Color.white, 17, () => Select(mail.data.id));
                button.name = "Button " + mail.data.subject;
                UIFactory.Height(button, 78);

                var avatar = PcTheme.Avatar(button.transform, Sender(mail.data.from), 44);
                avatar.rectTransform.Place(0, 0.5f, 12, 0, 44, 44);

                var subject = PcTheme.Line(button.transform, mail.data.subject, 17, PcTheme.Text);
                subject.rectTransform.Place(0, 0.5f, 68, 13, 240, 26);
                if (!mail.read) subject.fontStyle = FontStyles.Bold;

                var from = PcTheme.Line(button.transform, $"{Sender(mail.data.from)}  ·  {mail.time}", 15, PcTheme.Muted);
                from.rectTransform.Place(0, 0.5f, 68, -13, 240, 24);

                if (mail.read) continue;
                var dot = UIFactory.Panel("Dot", button.transform, PcTheme.Accent, false);
                dot.sprite = UISprites.Circle;
                dot.rectTransform.Place(1, 0.5f, -10, 0, 12, 12);
            }
            ShowBody();
        }

        void Select(string id)
        {
            selected = id;
            os.ReadMail(id); // löst Refresh aus
            Refresh();
        }

        void ShowBody()
        {
            UIFactory.Clear(body);
            var mail = os.Inbox.Find(m => m.data.id == selected);
            if (mail == null)
            {
                UIFactory.Height(UIFactory.Text(body, os.Inbox.Count == 0 ? "Keine Nachrichten." : "Wähle links eine Nachricht.",
                    19, PcTheme.Muted, TextAlignmentOptions.Center), 200);
                return;
            }

            UIFactory.Text(body, $"<b>{mail.data.subject}</b>", 26, PcTheme.Text);

            var head = UIFactory.Rect("From", body);
            UIFactory.Height(head, 52);
            var avatar = PcTheme.Avatar(head, Sender(mail.data.from), 48);
            avatar.rectTransform.Place(0, 0.5f, 0, 0, 48, 48);
            var who = PcTheme.Line(head, Sender(mail.data.from), 18, PcTheme.Text);
            who.rectTransform.Place(0, 0.5f, 62, 12, 560, 26);
            var when = PcTheme.Line(head, $"{mail.data.from}  ·  {mail.time}", 14, PcTheme.Muted);
            when.rectTransform.Place(0, 0.5f, 62, -13, 560, 22);

            var line = UIFactory.Panel("Line", body, new Color(1, 1, 1, 0.1f), false);
            UIFactory.Height(line, 2);

            var text = UIFactory.Text(body, mail.data.body, 19, UIFactory.Hex("#d5ddea"));
            text.lineSpacing = 8;
        }
    }
}
