using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Die Auktion im "Darknet": Wer Platz 5 aussucht, dem wird das eigene Finale abgesagt. Danach läuft statt des
    /// eigenen Zimmers das Zimmer der ausgesuchten Person, und man kann sie noch warnen.
    /// Die Folgen stehen in story.json: Die Seite meldet nur, was angeklickt wurde.
    /// </summary>
    public partial class NetView
    {
        class Candidate
        {
            public string id, name, note;
            public string[] viewers;
        }

        static readonly Candidate[] Candidates =
        {
            new Candidate
            {
                id = "neu", name = "Jana Roth, 24",
                note = "Bewerbung eingegangen 00:52.\n„Ich bin eh nachts wach.“\nBraucht bis Freitag 600 Euro Miete.",
                viewers = new[] { "kunde_09|neue show!! danke platz 4", "vera|die sieht nett aus. schade", "m_h|sie hat noch nichts gemerkt" }
            },
            new Candidate
            {
                id = "mutter", name = "Karin Winter, 58",
                note = "Sucht ihre Tochter.\nHat heute Nacht deine Nummer gewählt.\nLässt seit sieben Wochen das Licht an.",
                viewers = new[] { "sammler|die mutter! das ist kunst, platz 4", "elster|rikes augen. genau dieselben", "vera|sie schaut dauernd aufs handy" }
            },
            new Candidate
            {
                id = "tobi", name = "Tobi, 26",
                note = "Dein Freund.\nHat heute gefragt, ob alles okay ist.\nWenn du ihm schreibst, macht er auf.",
                viewers = new[] { "nachtfalter|SEIN FREUND. ich kann nicht mehr", "gast_51|eiskalt", "m_h|ob er weiß, wer ihn eingetragen hat" }
            }
        };

        float armed;            // so lange gilt der erste Klick
        string armedId;
        string auctionState;
        TextMeshProUGUI bidText, feedText;
        Image bidFill;
        RawImage feed;
        int feedStage = -1;

        static bool Has(string flag) => Story.HasFlag(flag);

        static Candidate Chosen
        {
            get
            {
                foreach (var c in Candidates)
                    if (Has("platz5_" + c.id)) return c;
                return null;
            }
        }

        /// <summary>Läuft gerade das Zimmer von Platz 5 statt des eigenen?</summary>
        static bool FiveIsLive => Chosen != null && Has("fuenfLive") && !Has("act4");

        static bool AuctionVisible => (Has("auktionOffen") || Has("auktionEntschieden")) && !Has("act4");

        /// <summary>Höhe des Gebots während der Frist.</summary>
        static int AuctionBid => (int)Mathf.Lerp(5000, 4400, Story.Auction / StoryDirector.AuctionSeconds) / 10 * 10;

        static string AuctionKey =>
            $"{Has("auktionOffen")}{Has("auktionEntschieden")}{Has("fuenfLive")}{Has("fuenfGewarnt")}{Has("fuenfVorbei")}{Has("act4")}{Chosen?.id}{Has("tobiRunter")}";

        // ---- Auktionsseite ----

        void BuildAuction()
        {
            var chosen = Chosen;
            bool open = Has("auktionOffen") && !Has("auktionEntschieden");

            var head = UIFactory.Text(page, "", 19, PcTheme.Text);
            head.rectTransform.Place(0, 1, 0, 0, 896, 28);
            var bar = UIFactory.Panel("Gebot", page, UIFactory.Hex("#3a4356"), false);
            bar.rectTransform.Place(0, 1, 0, -32, 896, 8);
            bidFill = UIFactory.Panel("Stand", bar.transform, UIFactory.Hex("#e0626a"), false);
            bidFill.rectTransform.anchorMin = Vector2.zero;
            bidFill.rectTransform.offsetMin = bidFill.rectTransform.offsetMax = Vector2.zero;
            bidFill.rectTransform.anchorMax = new Vector2(open ? 0 : 1, 1);
            bidText = head;
            if (!open)
            {
                bidFill.color = UIFactory.Hex("#3a4356");
                head.text = Has("auktionAbgelehnt") || chosen == null
                    ? "<color=#e0626a><b>Keine Auswahl.</b></color>  Das Gebot auf Platz 4 ist erfüllt."
                    : $"<color=#e0626a><b>Platz 5 vergeben:</b></color>  {chosen.name}";
            }

            for (int i = 0; i < Candidates.Length; i++)
            {
                var c = Candidates[i];
                bool gone = c.id == "tobi" && Has("tobiRunter");
                bool picked = chosen == c;
                var card = UIFactory.Panel("Card", page, picked ? UIFactory.Hex("#3a1417") : PcTheme.Card, false).Rounded(8);
                card.rectTransform.Place(0, 1, i * 302, -50, 292, 352);

                var shot = UIFactory.Rect("Bild", card.transform).Place(0, 1, 8, -8, 276, 155)
                    .gameObject.AddComponent<RawImage>();
                shot.texture = ProceduralImages.Get("kand_" + c.id + "_0");
                shot.color = gone || (!open && !picked) ? new Color(0.25f, 0.25f, 0.25f) : Color.white;

                var text = UIFactory.Text(card.transform,
                    $"<color=#e0626a><b>{c.name}</b></color>\n<size=15>{(gone ? "Bereits vergeben.\nSteht als Los 13 in der Vermittlung." : c.note)}</size>",
                    18, PcTheme.Text, TextAlignmentOptions.TopLeft);
                text.rectTransform.Place(0, 1, 12, -170, 270, 124);

                if (!open || gone) continue;
                string id = c.id;
                var button = UIFactory.Button(card.transform, armedId == id ? "Wirklich? Noch einmal klicken." : "Als Platz 5 einstufen",
                    armedId == id ? UIFactory.Hex("#8a2a30") : PcTheme.Button, PcTheme.Text, 16, () => Pick(id));
                button.name = "Button platz5_" + id;
                ((RectTransform)button.transform).Place(0.5f, 0, 0, 10, 270, 38);
            }

            if (!open) return;
            var none = UIFactory.Button(page, armedId == "niemand" ? "Wirklich? Dann fährt er hoch. Noch einmal klicken." : "Niemanden. Soll er zu mir kommen.",
                armedId == "niemand" ? UIFactory.Hex("#8a2a30") : PcTheme.Side, PcTheme.Muted, 15, () => Pick("niemand"));
            none.name = "Button platz5_niemand";
            ((RectTransform)none.transform).Place(0.5f, 1, 0, -410, 420, 34);
        }

        /// <summary>Erst der zweite Klick zählt.</summary>
        void Pick(string id)
        {
            if (!Has("auktionOffen") || Has("auktionEntschieden")) return;
            if (armedId != id)
            {
                armedId = id;
                armed = 4f;
                Go("auktion");
                return;
            }
            armedId = null;
            GameEvents.Raise("netPage", "waehle_" + id);
            Go("auktion");
        }

        // ---- Live: Platz 5 ----

        void BuildFive()
        {
            var frame = UIFactory.Panel("Frame", page, Color.black, false);
            frame.rectTransform.Place(0, 1, 0, 0, 600, 338);
            feed = UIFactory.Rect("Feed", frame.transform).Stretch().gameObject.AddComponent<RawImage>();
            feed.raycastTarget = false;
            feedStage = -1;

            feedText = UIFactory.Text(page, "", 18, PcTheme.Text);
            feedText.rectTransform.Place(0, 1, 0, -348, 600, 60);

            if (!Has("fuenfGewarnt") && !Has("fuenfVorbei"))
            {
                var warn = UIFactory.Button(page, "Dem Zimmer schreiben: DREH DICH UM", UIFactory.Hex("#6b1f22"), PcTheme.Text, 17, () =>
                {
                    GameEvents.Raise("netPage", "warnen");
                    Go("live");
                });
                warn.name = "Button warnen";
                ((RectTransform)warn.transform).Place(0, 1, 0, -416, 600, 42);
            }

            var side = UIFactory.Panel("Chat", page, PcTheme.Side, false).Rounded(8);
            side.rectTransform.Place(1, 1, 0, 0, 286, 458);
            chat = UIFactory.Text(side.transform, "", 15, PcTheme.Text, TextAlignmentOptions.BottomLeft);
            chat.rectTransform.Stretch(10, 10, 8, 8);
            chat.overflowMode = TextOverflowModes.Truncate;
            WriteChat();
            UpdateFive();
        }

        void UpdateFive()
        {
            var c = Chosen;
            if (c == null || feed == null) return;
            bool warned = Has("fuenfGewarnt");
            int stage = warned ? 3 : Has("fuenf2") ? 2 : Has("fuenf1") ? 1 : 0;
            if (stage != feedStage)
            {
                feedStage = stage;
                feed.texture = ProceduralImages.Get("kand_" + c.id + "_" + (stage == 3 ? "w" : stage.ToString()));
            }

            // Die Zuschauer reden mit, jede Stufe einmal.
            if (app.FiveSaid < 0)
            {
                app.FiveSaid = 0;
                app.Chat.Clear();
                foreach (var line in c.viewers) Say(line);
            }
            while (app.FiveSaid < stage)
            {
                app.FiveSaid++;
                if (app.FiveSaid == 3)
                {
                    Say("elster|WAS HAT ER GEMACHT");
                    Say("m_h|spielverderber. 5000 auf platz 4. sofort");
                }
                else if (warned) continue;
                else if (app.FiveSaid == 1) Say("nachtfalter|er ist drin");
                else Say("gast_51|<b>dreh dich nicht um dreh dich nicht um</b>");
            }

            // Leichtes Flackern wie bei einer schlechten Leitung.
            feed.color = Color.white * (0.92f + Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 0.12f);
            feed.uvRect = new Rect(0, Mathf.PerlinNoise(0.7f, Time.time * 3f) > 0.78f ? 0.006f : 0, 1, 1);
            int viewers = 2400 + stage * 390 + (int)(Mathf.PerlinNoise(Time.time * 0.2f, 0.2f) * 70);
            feedText.text = $"<color=#ff4a3d>● LIVE</color>   Platz 5: {c.name}   ·   {viewers:N0} Zuschauer\n" +
                            "<color=#8d9bb3>Auf deine Empfehlung.</color>";
        }

        void Say(string line)
        {
            var parts = line.Split('|');
            Say(parts[0], parts[1]);
        }

        /// <summary>Läuft jedes Bild, solange das Fenster offen ist.</summary>
        void UpdateAuction()
        {
            var key = AuctionKey;
            if (key != auctionState)
            {
                auctionState = key;
                Go(current == "auktion" && !AuctionVisible ? "live" : current);
                return;
            }

            if (armedId != null)
            {
                armed -= Time.deltaTime;
                if (armed <= 0)
                {
                    armedId = null;
                    if (current == "auktion") Go("auktion");
                }
            }

            if (current == "auktion" && bidText != null && Has("auktionOffen") && !Has("auktionEntschieden"))
            {
                int left = Mathf.CeilToInt(Story.Auction);
                bidText.text = $"<b>Such Platz 5 aus.</b>   Gebot auf deinen Außendienst: <color=#e0626a><b>{AuctionBid:N0} / 5.000 TSC</b></color>   ·   noch {left / 60}:{left % 60:00}";
                bidFill.rectTransform.anchorMax = new Vector2(1f - Story.Auction / StoryDirector.AuctionSeconds, 1);
            }
            if (current == "live" && FiveIsLive) UpdateFive();
        }
    }
}
