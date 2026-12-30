using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>"Darknet": die Seite, die nicht für einen bestimmt ist. Livestream, Katalog, frühere Plätze, Markt.</summary>
    public class NetApp
    {
        public const string Key = "netz";

        readonly DesktopOS os;

        /// <summary>Der Zuschauerchat bleibt stehen, auch wenn das Fenster zu war.</summary>
        public readonly List<string> Chat = new List<string>();

        public bool Nudged;

        /// <summary>Bis zu welcher Stufe die Zuschauer über Platz 5 schon geredet haben (-1 = noch gar nicht).</summary>
        public int FiveSaid = -1;

        public NetApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Darknet", 920, 600, out bool created, UISprites.Darknet, "#6b1f22");
            if (created) window.Content.gameObject.AddComponent<NetView>().Build(os, this);
        }
    }

    public partial class NetView : MonoBehaviour
    {
        static readonly string[] Pages = { "live", "katalog", "plaetze", "markt", "auktion" };
        static readonly string[] Titles = { "●  LIVE: Platz 4", "Katalog", "Frühere Plätze", "Markt", "Auktion" };

        static readonly string[] Small =
        {
            "nachtfalter|er guckt schon wieder so dumm",
            "kunde_09|400 extra wenn er weint",
            "m_h|rike war besser. die hat wenigstens geschrien",
            "sammler|das zimmer kenn ich noch von der letzten",
            "nachtfalter|wetten er ruft nicht mal die polizei",
            "elster|der riegel ist alt. ich sag kurz nach drei",
            "sammler|nehme die aufzeichnung. egal wie es ausgeht",
            "vera|hat die alte frau einfach einsortiert. eiskalt der typ",
            "elster|wen nimmt er als nächstes",
            "kunde_09|er riecht bestimmt schon nach angst",
            "gast_51|seine hände zittern",
            "m_h|bitte diesmal nicht so schnell"
        };

        static readonly (string file, string title, string note)[] Offers =
        {
            ("strand", "Paar, 2. OG", "Schlafen tief. Zweitschlüssel beim Hausmeister."),
            ("geburtstag", "M. Kranz, 34", "Lebt allein. Schlüssel liegt unter dem Blumentopf."),
            ("clip", "Schläfer, 16 Sekunden", "Wacht nicht auf. Auch nicht, wenn man ganz nah herangeht."),
            ("strasse", "Mann, 2. OG, Fenster zur Straße", "Sitzt mit dem Rücken zum Fenster. Du kennst ihn."),
            ("w_zelt", "R. Winter", "Zuschlag erteilt. 3. November.")
        };

        DesktopOS os;
        NetApp app;
        RectTransform page;
        TextMeshProUGUI address, chat, counter;
        readonly Button[] tabs = new Button[5];
        RawImage screen;
        RenderTexture picture;
        float nextLine, hello = 1.5f;
        bool doorShouted, lurkShouted;
        string current;

        static StoryDirector Story => StoryDirector.Instance;

        public void Build(DesktopOS desktop, NetApp netApp)
        {
            os = desktop;
            app = netApp;
            var content = (RectTransform)transform;

            var bar = UIFactory.Panel("Address", content, PcTheme.Side, false).Rounded(8);
            bar.rectTransform.Place(0.5f, 1, 0, -8, 896, 30);
            address = PcTheme.Line(bar.transform, "", 15, PcTheme.Muted);
            address.rectTransform.Stretch(12, 12, 0, 0);

            for (int i = 0; i < Pages.Length; i++)
            {
                string id = Pages[i];
                tabs[i] = UIFactory.Button(content, Titles[i], PcTheme.Button, PcTheme.Text, 16, () => Go(id));
                tabs[i].name = "Button " + id;
                ((RectTransform)tabs[i].transform).Place(0, 1, 12 + i * 180, -44, 176, 34);
            }

            page = UIFactory.Rect("Page", content).Stretch(12, 12, 86, 6);
            picture = new RenderTexture(640, 360, 24) { filterMode = FilterMode.Point };
            auctionState = AuctionKey;
            Go(Has("auktionOffen") && !Has("auktionEntschieden") ? "auktion" : "live");
        }

        void Go(string id)
        {
            current = id;
            UIFactory.Clear(page);
            screen = null;
            chat = counter = null;
            bidText = feedText = null;
            feed = null;
            if (StreamRoom.Instance != null) StreamRoom.Instance.Show(null);
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].GetComponent<Image>().color = Pages[i] == id ? UIFactory.Hex("#6b1f22") : PcTheme.Button;
            tabs[4].gameObject.SetActive(AuctionVisible);
            tabs[0].GetComponentInChildren<TextMeshProUGUI>().text = FiveIsLive ? "●  LIVE: Platz 5" : Titles[0];
            address.text = "http://p4xk9q2vhn7tsz3r.onion/" + (id == "live" ? (FiveIsLive ? "platz5" : "platz4") : id);

            if (id == "live" && FiveIsLive) BuildFive();
            else if (id == "live") BuildLive();
            else if (id == "katalog") BuildCatalogue();
            else if (id == "plaetze") BuildSeats();
            else if (id == "auktion") BuildAuction();
            else BuildMarket();
            // Das fremde Zimmer ist eine eigene Seite: die Gedanken zum eigenen Zimmer passen dort nicht.
            GameEvents.Raise("netPage", id == "live" && FiveIsLive ? "fuenf" : id);
        }

        // ---- Seiten ----

        void BuildLive()
        {
            var frame = UIFactory.Panel("Frame", page, Color.black, false);
            frame.rectTransform.Place(0, 1, 0, 0, 600, 338);
            screen = UIFactory.Rect("Feed", frame.transform).Stretch().gameObject.AddComponent<RawImage>();
            screen.texture = picture;
            screen.raycastTarget = false;

            counter = UIFactory.Text(page, "", 18, PcTheme.Text);
            counter.rectTransform.Place(0, 1, 0, -348, 600, 120);

            var side = UIFactory.Panel("Chat", page, PcTheme.Side, false).Rounded(8);
            side.rectTransform.Place(1, 1, 0, 0, 286, 468);
            chat = UIFactory.Text(side.transform, "", 15, PcTheme.Text, TextAlignmentOptions.BottomLeft);
            chat.rectTransform.Stretch(10, 10, 8, 8);
            chat.overflowMode = TextOverflowModes.Truncate;
            WriteChat();
        }

        void BuildCatalogue()
        {
            var list = UIFactory.ScrollList(page, out var root, 10, 10);
            root.Stretch();
            var head = UIFactory.Text(list, "<b>Ausgewählt von Platz 4.</b> Danke für deine Sorgfalt.", 20,
                UIFactory.Hex("#e0626a"));
            UIFactory.Height(head, 34);

            int shown = 0;
            foreach (var offer in Offers)
            {
                var file = os.FindFile(offer.file);
                if (file == null || !os.Marks.TryGetValue(offer.file, out var mark)) continue;
                shown++;
                var row = UIFactory.Panel("Offer", list, PcTheme.Card, false).Rounded(8);
                UIFactory.Height(row, 120);
                var thumb = UIFactory.Rect("Bild", row.transform).Place(0, 0.5f, 8, 0, 170, 106)
                    .gameObject.AddComponent<RawImage>();
                var key = file.type == "video" ? file.image + "_0" : file.image;
                thumb.texture = ProceduralImages.Find(key) != null ? ProceduralImages.Find(key) : ProceduralImages.Get(file.image);
                thumb.color = new Color(0.75f, 0.75f, 0.75f);
                var text = UIFactory.Text(row.transform,
                    $"<b>{offer.title}</b>\n<size=15>{offer.note}\nEinstufung durch Platz 4: <b>{mark}</b>  ·  {file.name}</size>\n" +
                    $"<color=#e7a445>{(offer.file == "w_zelt" ? "abgeschlossen" : "Gebote offen")}</color>",
                    18, PcTheme.Text, TextAlignmentOptions.MidlineLeft);
                text.rectTransform.Stretch(192, 8, 4, 4);
            }
            if (shown == 0)
                UIFactory.Height(UIFactory.Text(list, "Noch keine Auswahl. Platz 4 arbeitet.", 18, PcTheme.Muted), 30);
        }

        static readonly (string image, string title, string note)[] Seats =
        {
            ("demir", "A. Demir  ·  Platz 1  ·  Finale abgeschlossen",
                "Hat die Kameras nach der zweiten Stunde abgeklebt. Hat nichts genützt.\nAufzeichnung 1.900 TSC · 4,1 von 5"),
            ("brandt", "L. Brandt  ·  Platz 2  ·  Finale abgeschlossen",
                "Wollte Platz 5 nicht benennen. Zuschauer: „langweilig, aber das Ende lohnt“.\nAufzeichnung 2.400 TSC · 4,4 von 5"),
            ("rike_heute", "R. Winter  ·  Platz 4  ·  <color=#e7a445>ZUGABE läuft</color>",
                "Publikumsliebling. 2.911 Zuschauer beim Finale. Auf Wunsch der Zuschauer nicht beendet.\nAufnahme von heute Nacht."),
            ("wanne", "Kundenwunsch 07  ·  Zuschlag 6.800 TSC",
                "„Bitte im Bad. Das Wasser zuerst.“\nGeliefert."),
            ("werkzeug", "Aus dem Lager  ·  für die laufende Staffel",
                "Säge, Brecheisen, Verbandskasten (damit es länger dauert), ein Schlüssel.\nGebote auf die Reihenfolge offen.")
        };

        void BuildSeats()
        {
            var list = UIFactory.ScrollList(page, out var root, 10, 10);
            root.Stretch();
            foreach (var seat in Seats)
            {
                var row = UIFactory.Panel("Seat", list, PcTheme.Card, false).Rounded(8);
                UIFactory.Height(row, 214);
                var shot = UIFactory.Rect("Bild", row.transform).Place(0, 0.5f, 8, 0, 318, 198)
                    .gameObject.AddComponent<RawImage>();
                shot.texture = ProceduralImages.Get(seat.image);
                var text = UIFactory.Text(row.transform,
                    $"<color=#e0626a><b>{seat.title}</b></color>\n<size=15>{seat.note}</size>", 18, PcTheme.Text,
                    TextAlignmentOptions.TopLeft);
                text.rectTransform.Stretch(340, 10, 10, 10);
            }
        }

        // ---- Laufender Betrieb ----

        void Update()
        {
            UpdateAuction();
            var room = StreamRoom.Instance;
            if (current != "live" || room == null || screen == null) return;
            // Das Bild läuft weiter, auch wenn man aufsteht: Sonst säße man darin für immer auf dem Stuhl.
            var eye = Camera.main;
            bool home = eye != null && Vector3.Distance(eye.transform.position, room.shelf.transform.position) < 12f;
            room.Show(home && !GameState.Blocked ? picture : null);
            if (!GameState.Seated || GameState.Blocked) return;

            float minutes = Story.GameMinutes;
            int viewers = 1204 + (int)(minutes * 4) + (int)(Mathf.PerlinNoise(Time.time * 0.2f, 0.5f) * 60);
            bool sold = Story.HasFlag("act4");
            bool auction = Story.HasFlag("auktionOffen") && !Story.HasFlag("auktionEntschieden");
            int bonus = Story.HasFlag(Reported) ? ReportBonus : 0;
            int bid = sold ? 5000 : auction ? AuctionBid : (int)Mathf.Clamp(1200 + bonus + (minutes - 140) * 52, 900, 4850) / 50 * 50;
            int filled = bid / 250;
            bool cancelled = !sold && Story.HasFlag("platz5");
            if (cancelled) { bid = 0; filled = 0; }
            counter.text = $"<color=#ff4a3d>● LIVE</color>   {viewers:N0} Zuschauer   ·   Kamera {(room.Covered ? "2" : "1")}\n\n" +
                           $"Auftrag „Cleaner“:  <b>{bid:N0} / 5.000 TSC</b>\n" +
                           $"<color=#e0626a>{new string('█', filled)}</color><color=#3a4356>{new string('█', 20 - filled)}</color>\n" +
                           (sold ? "<color=#e0626a><b>ZUSCHLAG. Er ist unterwegs.</b></color>"
                               : cancelled ? "<color=#8d9bb3><b>ABGESAGT. Er fährt heute woanders hin.</b></color>"
                               : "<color=#8d9bb3>Bei 5.000 kommt er hoch.</color>");

            if (hello > 0)
            {
                hello -= Time.deltaTime;
                if (hello <= 0 && app.Chat.Count == 0)
                {
                    Say("kunde_09", "OH. er sieht uns");
                    Say("nachtfalter", "winken!!! wink mal");
                    Say("m_h", "jetzt wirds gut");
                }
                return;
            }

            if (Stalker.Instance != null && Stalker.Instance.IsAtDoor && !doorShouted)
            {
                doorShouted = true;
                Say("gast_51", "<b>ER STEHT VOR DER TÜR</b>");
                Say("kunde_09", "nicht hinsehen. bitte nicht hinsehen");
            }
            if (room.Lurking && !lurkShouted)
            {
                lurkShouted = true;
                Say("gast_51", "dreh dich um");
                Say("gast_51", "<b>DREH DICH UM</b>");
            }
            if (!room.Lurking) lurkShouted = false;

            // Wer den Markt noch nicht kennt, wird von den Zuschauern hingeschickt.
            if (app.Chat.Count > 5 && !app.Nudged && !Story.HasFlag("sawMarket"))
            {
                app.Nudged = true;
                Say("elster", "<b>schau mal in den markt. du stehst drin</b>");
            }

            nextLine -= Time.deltaTime;
            if (nextLine > 0) return;
            nextLine = Random.Range(3f, 7f);
            var pick = Small[Random.Range(0, Small.Length)].Split('|');
            Say(pick[0], pick[1]);
        }

        void Say(string who, string what)
        {
            app.Chat.Add($"<color=#8d9bb3>{who}</color>  {what}");
            if (app.Chat.Count > 16) app.Chat.RemoveAt(0);
            WriteChat();
        }

        void WriteChat()
        {
            if (chat != null) chat.text = string.Join("\n", app.Chat);
        }

        void OnDisable()
        {
            if (StreamRoom.Instance != null) StreamRoom.Instance.Show(null);
        }

        void OnDestroy()
        {
            if (StreamRoom.Instance != null) StreamRoom.Instance.Show(null);
            if (picture != null) picture.Release();
        }
    }
}
