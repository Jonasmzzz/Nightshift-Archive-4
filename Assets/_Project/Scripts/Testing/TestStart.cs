#if UNITY_EDITOR
// Nur im Unity-Editor: Diese Datei ist im fertigen Spiel nicht enthalten.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Testmenü "Start wählen". Spielt die Geschichte bis zur gewählten Stelle im Schnelldurchlauf nach
    /// (Flags, Mails, Chats, markierte Dateien) und baut daraus einen Spielstand. Das Ereignis an der
    /// Stelle selbst läuft dann ganz normal ab. Ändert sich story.json, ändern sich die Startpunkte mit.
    /// </summary>
    public static class TestStart
    {
        public static readonly string[] Names =
        {
            "Akt 1 · Schichtbeginn",
            "Akt 1 · Das Klopfen",
            "Akt 2 · Die neue Datei",
            "Akt 2 · Der Nachlass (Stapel 05)",
            "Akt 3 · Unbekannte Nummer",
            "Akt 3 · Stromausfall",
            "Akt 3 · _system_backup ist offen",
            "Aufbruch · Der Hausmeister",
            "Aufbruch · Die Fahrt",
            "Waldruh · Am Gatter",
            "Waldruh · Im Haus",
            "Waldruh · Strom ist da",
            "Waldruh · Obergeschoss",
            "Waldruh · Die Regie",
            "Waldruh · Abriegelung",
            "Sendeturm · Ankunft",
            "Sendeturm · Strom läuft",
            "Sendeturm · Die Jagd",
            "Überfahrt · Aufwachen",
            "Überfahrt · An Deck",
            "Überfahrt · Laderaum",
            "Überfahrt · Maschinenraum",
            "Überfahrt · Brücke",
            "Kino · Abholung",
            "Kino · Bühne",
            "Kino · Garderobe",
            "Kino · Unterbühne",
            "Kino · Foyer",
            "Kino · Vorführraum"
        };

        /// <summary>null = ganz normaler Schichtbeginn.</summary>
        public static SaveData Build(int index)
        {
            if (index <= 0) return null;
            var run = new Run();

            run.Event("intro");
            run.ReadMail("chef_auftrag");
            run.Event("auftrag_gelesen");
            run.Mark("strand", "rechnung", "geburtstag");
            run.Event("zwischenstand");
            run.Mark("rezept");
            if (index == 1) return run.Live("klopfen");

            run.Event("klopfen");
            run.Event("spion_nachgesehen");
            run.Event("zurueck_zum_platz");
            run.Event("chef_fragt");
            run.Event("chef_beantwortet_offen");
            run.Event("chef_erledigt");
            run.Mark("clip", "strasse");
            run.Upload("batch_04");
            run.Event("stapel_hochgeladen");
            run.Event("finale_a");
            if (index == 2) return run.Live("neue_datei");

            run.Event("neue_datei");
            run.Open("flur_foto");
            run.Event("enthuellung");
            run.Event("tuer_nachgesehen");
            run.Event("foto_geloescht");
            if (index == 3) return run.Live("stapel05_kommt");

            run.Event("stapel05_kommt");
            run.Mark("w_zelt", "w_packliste", "w_mama", "w_clip");
            run.Event("strassenclip");
            run.Event("tobi_recherche");
            run.Upload("batch_05");
            run.Event("stapel05_hochgeladen");
            run.Event("akt2_ende");
            if (index == 4) return run.Live("akt3_start");

            run.Event("akt3_start");
            run.Event("tobi_hinweis");
            run.Event("name_bekannt");
            if (index == 5) return run.Live("stromausfall");

            run.Event("stromausfall");
            run.Event("strom_zurueck");
            run.Flag("powerOut", false);
            run.Flag("visitorComing", false);
            run.Unlock("system_backup");
            run.Flag(JumpscareDirector.LurkFlag("treppe"), false);
            if (index == 6) return run.Live("backup_offen");

            run.Event("backup_offen");
            run.Event("netz_live");
            run.Event("unbekannt_zurueck");
            run.Event("schluessel_da");
            run.Give("kamera");
            if (index == 7) return run.Live("fahrt_start");

            run.Event("fahrt_start");
            run.Event("fahrt_briefkasten");
            run.Give("schluessel");
            run.Flag("hausmeisterOffen", true);
            run.Event("fahrt_raum");
            run.Event("fahrt_adresse");
            run.Give("autoschluessel");
            run.Event("fahrt_bereit_b");
            run.Flag("abfahrtBereit", true);
            if (index == 8) return run.Live("fahrt_zum_auto");

            // Haus Waldruh: Standorte relativ zu ApartmentBuilder.WaldruhOrigin (800, 0, 0).
            run.Stand(800.4f, 0.03f, -13.4f, 0);
            if (index == 9) return run.Live("waldruh_ankunft");

            run.Event("waldruh_ankunft");
            run.Give("bolzenschneider");
            run.Flag("torOffen", true);
            run.Flag("haustuerWald", true);
            run.Flag("imHaus", true);
            run.Give("taschenlampe");
            run.Stand(800f, 0.03f, 2f, 0);
            if (index == 10) return run.Live("waldruh_drin");

            run.Event("waldruh_drin");
            run.Flag("uhrGestellt", true);
            run.Give("kellerschluessel");
            run.Flag("kellerOffen", true);
            run.Flag("hausStrom", true);
            run.Stand(797f, 0.03f, 8f, -90);
            if (index == 11) return run.Live("waldruh_strom");

            run.Event("waldruh_strom");
            run.Flag("bandGehoert", true);
            run.Flag("spiegelOffen", true);
            run.Stand(791.8f, 3.22f, 3.25f, 90);
            if (index == 12) return run.Live("waldruh_spiegel");

            run.Event("waldruh_spiegel");
            run.Flag("regieOffen", true);
            run.Flag("inRegie", true);
            run.Give("zimmerschluessel");
            run.Flag("tasseVerschoben", true);
            run.Stand(804.8f, 3.22f, 3.25f, 90);
            if (index == 13) return run.Live("waldruh_regie");

            run.Event("waldruh_regie");
            run.Flag("auktionEntschieden", true);
            run.Flag("platz5", true);
            run.Flag("platz5_neu", true);
            run.Flag("fuenfImHaus", true);
            run.Flag("abriegelung", true);
            run.Stand(800f, 3.22f, 3.25f, -90);
            if (index == 14) return run.Live("waldruh_abriegelung");

            if (index >= 23)
            {
                run.Event("waldruh_abriegelung");
                return Kino(run, index - 23);
            }

            if (index >= 18)
            {
                run.Event("waldruh_abriegelung");
                return Ship(run, index - 18);
            }

            // Sendeturm: Standorte relativ zu ApartmentBuilder.TowerOrigin (1600, 0, 0).
            run.Event("waldruh_abriegelung");
            run.Flag("ausgang_sendeturm", true);
            run.Event("waldruh_raus_sendeturm");
            run.Stand(1600f, 0.03f, 2.4f, 0);
            if (index == 15) return run.Live("turm_ankunft");

            run.Event("turm_ankunft");
            foreach (var flag in new[] { "turmSeil", "turmSpuren", "turmAmTor", "turmTor", "tankVoll", "turmStrom",
                         "hat_brecheisen", "hat_kanister1", "hat_kanister2" })
                run.Flag(flag, true);
            run.Stand(1597.5f, 0.03f, 86f, -90);
            if (index == 16) return run.Live("turm_licht");

            run.Event("turm_licht");
            foreach (var flag in new[] { "band188Gehoert", "band199Gehoert", "band212Gehoert", "spindOffen",
                         "hat_band188", "hat_band199", "hat_band212" })
                run.Flag(flag, true);
            run.Stand(1591.8f, 0.03f, 97.6f, 0);
            return run.Live("turm_band3");
        }

        /// <summary>Die Überfahrt; Standorte relativ zu ApartmentBuilder.ShipOrigin (3200, 0, 0).</summary>
        static SaveData Ship(Run run, int step)
        {
            void Flags(params string[] flags)
            {
                foreach (var flag in flags) run.Flag(flag, true);
            }

            Flags("ausgang_ueberfahrt");
            run.Event("waldruh_raus_ueberfahrt");
            run.Stand(3200f, 0.03f, 2.7f, 180);
            if (step == 0) return run.Live("schiff_ankunft");

            run.Event("schiff_ankunft");
            Flags("schiffTasse", "schiffFenster", "schiffTuer");
            run.Stand(3200.8f, 0.03f, 4.4f, 0);
            if (step == 1) return run.Live("schiff_tuer_offen");

            run.Event("schiff_tuer_offen");
            Flags("schiffDeck", "hat_handrad", "schiffLuke");
            if (step == 2) return run.Live("schiff_luke_offen");

            run.Event("schiff_luke_offen");
            Flags("schiffA", "schiffB", "schiffC", "schiffBefreit", "schiffMaschine");
            if (step == 3) return run.Live("schiff_zur_maschine");

            run.Event("schiff_zur_maschine");
            Flags("maschineAus", "schiffBruecke");
            return run.Live("schiff_zur_bruecke");
        }

        /// <summary>Das Kino; Standorte relativ zu ApartmentBuilder.KinoOrigin (4800, 0, 0).</summary>
        static SaveData Kino(Run run, int step)
        {
            void Flags(params string[] flags)
            {
                foreach (var flag in flags) run.Flag(flag, true);
            }

            Flags("ausgang_kino");
            if (step == 0) return run.Live("waldruh_raus_kino");

            run.Event("waldruh_raus_kino");
            run.Stand(4800f, 0.03f, 16f, 180);
            if (step == 1) return run.Live("kino_ankunft");

            run.Event("kino_ankunft");
            Flags("kinoGarderobentuer", "kinoGarderobe");
            run.Stand(4812f, 0.03f, 15f, 90);
            if (step == 2) return run.Live("kino_in_der_garderobe");

            run.Event("kino_in_der_garderobe");
            run.Give("rolle_kueche");
            Flags("kinoSpind", "kinoBuehnentuer", "kinoRunter");
            run.Stand(4816f, 0.03f, 10.2f, 180);
            if (step == 3) return run.Live("kino_nach_unten");

            run.Event("kino_nach_unten");
            run.Give("rolle_handys");
            Flags("kinoLuke", "kinoHoch");
            run.Stand(4803.6f, -39.97f, 20.6f, 0);
            if (step == 4) return run.Live("kino_ins_foyer");

            run.Event("kino_ins_foyer");
            run.Give("rolle_platz4");
            run.Give("rolle_bieter");
            Flags("kinoKasse", "kinoBuerotuer", "kinoRauf");
            run.Stand(4807.6f, 20.03f, 1.6f, 180);
            return run.Live("kino_in_den_vorfuehrraum");
        }

        /// <summary>Der nachgespielte Durchlauf.</summary>
        class Run
        {
            readonly StoryDirector story = StoryDirector.Instance;
            readonly SaveData data = new SaveData();
            float minutes;

            /// <summary>Antworten, die nicht die erste sein sollen.</summary>
            static readonly Dictionary<string, int> Choices = new Dictionary<string, int>
            {
                { "tobi_winter", 1 }, { "unknown_2", 1 }
            };

            string Time => $"{(int)(minutes / 60) % 24:00}:{(int)minutes % 60:00}";

            public void Flag(string flag, bool on)
            {
                if (!on) data.story.flags.Remove(flag);
                else if (!data.story.flags.Contains(flag)) data.story.flags.Add(flag);
            }

            bool Met(string[] conditions)
            {
                if (conditions == null) return true;
                foreach (var c in conditions)
                {
                    if (string.IsNullOrEmpty(c)) continue;
                    bool negated = c[0] == '!';
                    if (data.story.flags.Contains(negated ? c.Substring(1) : c) == negated) return false;
                }
                return true;
            }

            static StoryEvent Find(StoryDirector story, string id)
            {
                var e = Array.Find(story.Story.events, x => x.id == id);
                if (e == null) Debug.LogWarning("[Teststart] Ereignis fehlt: " + id);
                return e;
            }

            /// <summary>Wendet ein Ereignis sofort an, ohne Wartezeiten, Töne und Meldungen.</summary>
            public void Event(string id)
            {
                var e = Find(story, id);
                if (e == null) return;
                data.story.fired.Add(id);
                minutes += 3;
                foreach (var a in e.actions)
                {
                    if (!Met(a.conditions)) continue;
                    switch (a.type)
                    {
                        case "setFlag": Flag(a.id, true); break;
                        case "clearFlag": Flag(a.id, false); break;
                        case "setAct": data.story.act = (int)a.value; break;
                        case "setTime": minutes = Mathf.Max(minutes, a.value); break;
                        case "countdown": data.story.countdown = a.value; break;
                        case "objective": data.story.objective = a.text; break;
                        case "removeItem": data.world.items.Remove(a.id); break;
                        case "mail": Mail(a.id); break;
                        case "chat": Chat(a.id); break;
                        case "loop": Loop(a.id, a.value); break;
                        case "jumpscare":
                            if (JumpscareDirector.IsTrap(a.id)) Flag(JumpscareDirector.LurkFlag(a.id), true);
                            break;
                    }
                }
            }

            Vector3? standing;
            float facing;

            /// <summary>Stehend an einer festen Stelle beginnen statt am Schreibtisch.</summary>
            public void Stand(float x, float y, float z, float yaw)
            {
                standing = new Vector3(x, y, z);
                facing = yaw;
            }

            /// <summary>Hier beginnt das Spiel: Dieses Ereignis läuft wirklich ab.</summary>
            public SaveData Live(string id)
            {
                var e = Find(story, id);
                if (e != null)
                {
                    data.story.fired.Add(id);
                    var start = new RunningSave { id = id };
                    // Beim Testen nicht lange auf den Anfang warten.
                    if (e.actions.Length > 0 && e.actions[0].type == "wait") start.wait = Mathf.Min(e.actions[0].value, 4f);
                    data.story.running.Add(start);
                }
                data.story.minutes = minutes;
                if (data.story.act < 1) data.story.act = 1;
                World();
                return data;
            }

            void World()
            {
                var world = data.world;
                var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
                world.position = standing ?? player.transform.position;
                world.yaw = standing.HasValue ? facing : player.Yaw;
                world.seated = !standing.HasValue;
                foreach (var s in UnityEngine.Object.FindObjectsByType<LightSwitch>())
                    if (s.isOn) world.lightsOn.Add(s.lightName);
                foreach (var door in UnityEngine.Object.FindObjectsByType<FrontDoor>())
                    world.doorLocked = door.locked;
                data.phone.battery = 61;
            }

            void Loop(string id, float volume)
            {
                data.story.loops.RemoveAll(l => l.id == id);
                if (volume > 0) data.story.loops.Add(new LoopSave { id = id, volume = volume });
            }

            void Mail(string id)
            {
                if (data.desktop.inbox.Exists(m => m.id == id)) return;
                // Ältere Post ist gelesen; nur was gerade erst kam, leuchtet noch.
                foreach (var old in data.desktop.inbox) old.read = true;
                data.desktop.inbox.Insert(0, new MailSave { id = id, time = Time });
            }

            public void ReadMail(string id)
            {
                var mail = data.desktop.inbox.Find(m => m.id == id);
                if (mail != null) mail.read = true;
            }

            public void Open(string file)
            {
                if (!data.desktop.opened.Contains(file)) data.desktop.opened.Add(file);
            }

            public void Mark(params string[] files)
            {
                foreach (var id in files)
                {
                    Open(id);
                    var file = Array.Find(story.Files.files, f => f.id == id);
                    if (file != null) data.desktop.marks.Add(new MarkSave { file = id, category = file.category });
                }
            }

            /// <summary>Etwas in die Leiste legen, samt dem Flag, dass es eingesammelt ist.</summary>
            public void Give(string item)
            {
                if (!data.world.items.Contains(item)) data.world.items.Add(item);
                if (item != OwnCamera.Item) Flag(Pickup.Flag(item), true);
            }

            public void Upload(string assignment) => data.desktop.uploaded.Add(assignment);

            public void Unlock(string folder)
            {
                data.desktop.unlocked.Add(folder);
                Flag("unlocked_" + folder, true);
            }

            /// <summary>Ein Gespräch komplett nachspielen, samt eigener Antworten und deren Flags.</summary>
            void Chat(string id)
            {
                var conversation = Array.Find(story.Chats.conversations, c => c.id == id);
                if (conversation == null || data.phone.started.Contains(id) || conversation.nodes.Length == 0) return;
                data.phone.started.Add(id);

                var thread = data.phone.threads.Find(t => t.contact == conversation.contact);
                if (thread == null)
                {
                    thread = new ThreadSave { contact = conversation.contact };
                    data.phone.threads.Add(thread);
                }
                thread.lastActivity = ++data.phone.activity;

                var node = conversation.nodes[0];
                for (int guard = 0; node != null && guard < 20; guard++)
                {
                    foreach (var line in node.lines)
                        thread.messages.Add(new MessageSave { text = line.text, time = Time });
                    var next = node.next;
                    if (node.replies.Length > 0)
                    {
                        int pick = Choices.TryGetValue(id, out var wanted) ? Mathf.Min(wanted, node.replies.Length - 1) : 0;
                        var reply = node.replies[pick];
                        thread.messages.Add(new MessageSave { text = reply.text, own = true, time = Time });
                        if (reply.flags != null)
                            foreach (var flag in reply.flags) Flag(flag, true);
                        next = reply.next;
                    }
                    node = string.IsNullOrEmpty(next) ? null : Array.Find(conversation.nodes, n => n.id == next);
                }
            }
        }
    }
}
#endif
