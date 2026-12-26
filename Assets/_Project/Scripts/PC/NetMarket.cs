using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Die Marktseiten im "Darknet". In jeder Abteilung steht zwischen den Angeboten eines, das Platz 4 selbst betrifft
    /// (mine); was beim Ansehen passiert, steht in story.json (netPage markt_*).
    /// </summary>
    public partial class NetView
    {
        /// <summary>Gebotsaufschlag, nachdem man ein Angebot gemeldet hat.</summary>
        const int ReportBonus = 400;
        const string Reported = "marktGemeldet";

        class Listing
        {
            public string image, title, price, text, comments;
            public bool mine;
        }

        class Stall
        {
            public string id, tab, name, motto;
            public Listing[] listings;
        }

        static readonly Stall[] Stalls =
        {
            new Stall
            {
                id = "organe", tab = "Ersatzteile", name = "ERSATZTEILE", motto = "Frisch. Mit Herkunftsnachweis. Kein Umtausch.",
                listings = new[]
                {
                    new Listing
                    {
                        image = "street", mine = true, title = "Vorbestellung: Spender „P4“", price = "reserviert",
                        text = "0 negativ. 2. OG. Nachtarbeiter, wenig Schlaf. Lieferung nach dem Finale, am Stück oder in Teilen.",
                        comments = "sammler: ich nehm die hände. die waren heute fleißig\nvera: 0 negativ!! sofort"
                    },
                    new Listing
                    {
                        image = "markt_niere", title = "Niere, zwei Stück", price = "4.200 TSC",
                        text = "Spender 44, Handwerker, Nichtraucher. War bis zuletzt sehr kooperativ. Abholung gekühlt.",
                        comments = "k_07: kam noch warm an, top\ndoc_m: eine davon hatte eine narbe. abzug"
                    },
                    new Listing
                    {
                        image = "markt_glas", title = "Herz im Glas, dazu ein Paar Augen", price = "2.900 TSC",
                        text = "Die Augen haben zuletzt sieben Stunden auf einen Bildschirm gesehen. Archivarbeit.",
                        comments = "elster: fürs regal\nnachtfalter: kann man sich aussuchen von wem?"
                    }
                }
            },
            new Stall
            {
                id = "apotheke", tab = "Apotheke", name = "APOTHEKE OHNE REZEPT", motto = "Wir fragen nicht, für wen.",
                listings = new[]
                {
                    new Listing
                    {
                        image = "markt_tee", mine = true, title = "Hausbesuch: bereits verabreicht", price = "bezahlt",
                        text = "Rote Tasse, Schreibtisch Platz 4. Zugestellt um 23:40, vor Schichtbeginn. Damit er wach bleibt.",
                        comments = "kunde_09: deshalb ist der so zappelig\nm_h: trink ruhig aus"
                    },
                    new Listing
                    {
                        image = "markt_flaschen", title = "Sortiment „Stille Nacht“", price = "600 TSC",
                        text = "„Nr. 9“ für Gäste, die nicht schlafen wollen. „Still“ für Nachbarn. „Wach“ für lange Aufträge: damit niemand etwas verpasst.",
                        comments = "gast_51: nr. 9 hat bei meinem nie gewirkt. er hat alles gehört\nvera: gut so"
                    }
                }
            },
            new Stall
            {
                id = "vermittlung", tab = "Vermittlung", name = "VERMITTLUNG", motto = "Personal auf Dauer. Wird nicht zurückgenommen.",
                listings = new[]
                {
                    new Listing
                    {
                        image = "markt_los13", mine = true, title = "Los 13  ·  Mann, 26  ·  neu", price = "Gebote offen",
                        text = "Freund von Platz 4. Ruft zurück, wenn man ihm schreibt. Wohnt allein. Abholung: heute Nacht.",
                        comments = "sammler: freunde sind immer lustig. die glauben es zuerst nicht"
                    },
                    new Listing
                    {
                        image = "markt_los11", title = "Los 11  ·  Frau, 29", price = "7.500 TSC",
                        text = "Seit vier Tagen nicht vermisst. Spricht drei Sprachen, schreit nur in einer.",
                        comments = "k_07: hat jemand die zähne geprüft?"
                    },
                    new Listing
                    {
                        image = "markt_los12", title = "Los 12  ·  Mann, 44", price = "3.100 TSC",
                        text = "Hat unsere Kameras selbst montiert. Wollte danach aussteigen. Nieren bereits anderweitig vergeben.",
                        comments = "doc_m: was kostet der rest"
                    }
                }
            },
            new Stall
            {
                id = "werkzeug", tab = "Werkzeug", name = "WERKZEUG & DIENSTE", motto = "Gebraucht. Gereinigt nur gegen Aufpreis.",
                listings = new[]
                {
                    new Listing
                    {
                        image = "markt_bestellung", mine = true, title = "Bestellung #4  ·  unterwegs", price = "geliefert bis 03:58",
                        text = "1 Säge, 4 m Folie, Kabelbinder, 1 Schlüssel (nachgemacht, passt). Lieferadresse: 2. OG, die Tür von deinem Foto.",
                        comments = "nachtfalter: er braucht nicht mal klopfen\nelster: klopft er trotzdem. tradition"
                    },
                    new Listing
                    {
                        image = "markt_werkzeug", title = "Set „Hausbesuch“", price = "350 TSC",
                        text = "Alles, was ein Außendienst braucht. Einmal benutzt, Vorbesitzer zufrieden.",
                        comments = "kunde_09: die zange ist der beste teil"
                    },
                    new Listing
                    {
                        image = "kueche", title = "Außendienst, Einzelauftrag", price = "5.000 TSC",
                        text = "Kommt leise. Steht in der Tür und wartet, bis man ihn bemerkt. Aufzeichnung inklusive.",
                        comments = "m_h: 5 von 5. sie hat 40 sekunden nichts gemerkt"
                    }
                }
            }
        };

        string stall = "organe";

        void BuildMarket()
        {
            var current = System.Array.Find(Stalls, s => s.id == stall);
            address.text = "http://p4xk9q2vhn7tsz3r.onion/markt/" + current.id;

            for (int i = 0; i < Stalls.Length; i++)
            {
                var entry = Stalls[i];
                var button = UIFactory.Button(page, entry.tab, entry.id == stall ? UIFactory.Hex("#3d2a1a") : PcTheme.Side,
                    entry.id == stall ? UIFactory.Hex("#e7a445") : PcTheme.Muted, 15, () => { stall = entry.id; Go("markt"); });
                button.name = "Button markt_" + entry.id;
                ((RectTransform)button.transform).Place(0, 1, i * 225, 0, 218, 28);
            }

            var head = UIFactory.Text(page, $"<b>{current.name}</b>   <size=14><color=#8d9bb3>{current.motto}</color></size>", 18, PcTheme.Text);
            head.rectTransform.Place(0, 1, 2, -34, 890, 24);

            var list = UIFactory.ScrollList(page, out var root, 10, 10);
            root.Stretch(0, 0, 62, 0);
            foreach (var listing in current.listings) AddListing(list, listing);
            GameEvents.Raise("netPage", "markt_" + current.id);
        }

        void AddListing(Transform list, Listing listing)
        {
            var row = UIFactory.Panel("Listing", list, listing.mine ? UIFactory.Hex("#35161b") : PcTheme.Card, false).Rounded(8);
            UIFactory.Height(row, 196);

            var shot = UIFactory.Rect("Bild", row.transform).Place(0, 0.5f, 8, 0, 288, 180).gameObject.AddComponent<RawImage>();
            shot.texture = ProceduralImages.Get(listing.image);

            var text = UIFactory.Text(row.transform,
                $"<color={(listing.mine ? "#ff6a5e" : "#e0626a")}><b>{listing.title}</b></color>\n" +
                $"<size=15><color=#e7a445>{listing.price}</color>\n{listing.text}\n<color=#8d9bb3><i>{listing.comments}</i></color></size>",
                18, PcTheme.Text, TextAlignmentOptions.TopLeft);
            text.rectTransform.Stretch(308, 10, 8, listing.mine ? 36 : 6);

            if (!listing.mine) return;
            var button = UIFactory.Button(row.transform, "Angebot melden", PcTheme.Button, PcTheme.Text, 14, Report);
            button.name = "Button melden";
            ((RectTransform)button.transform).Place(1, 0, -10, 8, 150, 26);
            if (Story.HasFlag(Reported)) Answer(row.transform, button);
        }

        void Report()
        {
            if (Story.HasFlag(Reported)) return;
            Story.SetFlag(Reported);
            Say("kunde_09", "HAHA er hat auf melden gedrückt");
            Say("nachtfalter", "danke für die " + ReportBonus);
            GameEvents.Raise("netPage", "markt_melden");
            Go("markt");
        }

        static void Answer(Transform row, Button button)
        {
            button.gameObject.SetActive(false);
            var reply = UIFactory.Text(row, $"Danke, Platz 4. Deine Meldung liegt beim Außendienst. +{ReportBonus} TSC aufs Gebot.",
                14, UIFactory.Hex("#ff6a5e"), TextAlignmentOptions.BottomRight);
            reply.rectTransform.Stretch(308, 10, 160, 8);
        }
    }
}
