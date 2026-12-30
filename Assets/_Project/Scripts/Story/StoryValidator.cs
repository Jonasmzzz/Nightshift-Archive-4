using System.Collections.Generic;
using System.Linq;

namespace Nachtschicht
{
    /// <summary>Findet Tippfehler in den JSON-Dateien: Verweise auf IDs, die es nicht gibt.</summary>
    public static class StoryValidator
    {
        static readonly string[] ActionTypes =
        {
            "wait", "setFlag", "clearFlag", "setAct", "setTime", "countdown", "auction", "mail", "chat", "cancelChats", "sound",
            "loop", "music", "stairlight", "thought", "objective", "toast", "flicker", "vibrate", "checkpoint", "sysalert", "fade", "lock", "ending", "jumpscare", "removeItem", "warp"
        };

        // Flags, die der Code selbst setzt (nicht story.json oder chats.json).
        static readonly string[] CodeFlags =
        {
            "doorLocked", "hidden", "fled", "cameraCovered", "misfiled", "uploadedEvidence", "sentInternal",
            "imTreppenhaus", "manClose", "auktionVerstrichen",
            "hat_schluessel", "hat_autoschluessel", "hat_festplatte", "hausmeisterOffen", "kameraSteht", "kameraDaheim",
            "halleNah",
            // Haus Waldruh: Türen, Rätsel und Benutzen-Punkte (siehe ApartmentBuilder.Waldruh)
            "torOffen", "haustuerWald", "kellerOffen", "uhrGestellt", "spiegelOffen", "regieOffen", "imHaus", "inRegie",
            "hausStrom", "bandGehoert", "tasseVerschoben", "auktionEntschieden", "auktionAbgelehnt", "platz5",
            "platz5_neu", "platz5_mutter", "platz5_tobi", "fuenfBefreit",
            "ausgang_sendeturm", "ausgang_ueberfahrt", "ausgang_kino",
            "tuer_4", "cleanerDa", "cleanerNah",
            // Nur noch von den alten Textenden abgefragt; die fliegen mit den Endkapiteln raus.
            "fuenfGewarnt",
            // Sendeturm (ApartmentBuilder.Sendeturm)
            "turmSeil", "turmSpuren", "turmAmTor", "turmTor", "tankVoll", "turmStrom", "band188Gehoert", "band199Gehoert",
            "band212Gehoert", "spindOffen", "mast1", "mast2", "mast3", "imStudio", "studioZu", "turmEnde",
            "hat_brecheisen", "hat_kanister1", "hat_kanister2", "hat_band188", "hat_band199", "hat_band212",
            // Überfahrt (ApartmentBuilder.Schiff)
            "schiffFenster", "schiffTuer", "schiffDeck", "schiffLuke", "schiffA", "schiffB", "schiffC", "schiffMaschine",
            "maschineAus", "schiffBruecke", "funkRaus", "schiffSprung", "hat_handrad",
            "hat_bolzenschneider", "hat_taschenlampe", "hat_kellerschluessel", "hat_kassette", "hat_zimmerschluessel",
            // Kino (ApartmentBuilder.Kino)
            "kinoGarderobe", "kinoSpind", "kinoRunter", "kinoLuke", "kinoHoch", "kinoKasse", "kinoRauf", "kinoRollen",
            "filmLaeuft", "kinoBieter", "kinoLive", "hat_rolle_bieter", "kinoGarderobentuer", "kinoBuehnentuer",
            "kinoBuerotuer"
        };

        public static List<string> Check(StoryFile story, FileSystemData fs, MailFile mails, ChatFile chats)
        {
            var problems = new List<string>();
            var mailIds = new HashSet<string>(mails.mails.Select(m => m.id));
            var chatIds = new HashSet<string>(chats.conversations.Select(c => c.id));
            var contactIds = new HashSet<string>(chats.contacts.Select(c => c.id));
            var folderIds = new HashSet<string>(fs.folders.Select(f => f.id));
            var fileIds = new HashSet<string>(fs.files.Select(f => f.id));

            foreach (var group in story.events.GroupBy(e => e.id).Where(g => g.Count() > 1))
                problems.Add($"Ereignis-ID '{group.Key}' ist doppelt.");

            foreach (var e in story.events)
            foreach (var a in e.actions)
            {
                if (!ActionTypes.Contains(a.type)) problems.Add($"'{e.id}': unbekannte Aktion '{a.type}'.");
                if (a.type == "mail" && !mailIds.Contains(a.id)) problems.Add($"'{e.id}': Mail '{a.id}' fehlt.");
                if (a.type == "chat" && !chatIds.Contains(a.id)) problems.Add($"'{e.id}': Chat '{a.id}' fehlt.");
                if (a.type == "cancelChats" && !contactIds.Contains(a.id))
                    problems.Add($"'{e.id}': Kontakt '{a.id}' fehlt.");
                if (a.type == "music" && a.id != "tension" && a.id != "dread" && a.id != "panic" && a.id != "off")
                    problems.Add($"'{e.id}': Musik '{a.id}' gibt es nicht.");
                if (a.type == "ending" && !story.endings.Any(x => x.id == a.id))
                    problems.Add($"'{e.id}': Ende '{a.id}' fehlt.");
            }

            foreach (var file in fs.files)
                if (!folderIds.Contains(file.folder)) problems.Add($"Datei '{file.id}': Ordner '{file.folder}' fehlt.");

            foreach (var assignment in fs.assignments)
            foreach (var id in assignment.files)
                if (!fileIds.Contains(id)) problems.Add($"Auftrag '{assignment.id}': Datei '{id}' fehlt.");

            foreach (var c in chats.conversations)
            {
                if (!contactIds.Contains(c.contact)) problems.Add($"Chat '{c.id}': Kontakt '{c.contact}' fehlt.");
                var nodes = new HashSet<string>(c.nodes.Select(n => n.id));
                foreach (var n in c.nodes)
                {
                    if (!string.IsNullOrEmpty(n.next) && !nodes.Contains(n.next))
                        problems.Add($"Chat '{c.id}/{n.id}': Ziel '{n.next}' fehlt.");
                    foreach (var r in n.replies)
                        if (!string.IsNullOrEmpty(r.next) && !nodes.Contains(r.next))
                            problems.Add($"Chat '{c.id}/{n.id}': Ziel '{r.next}' fehlt.");
                }
            }
            CheckFlags(story, fs, chats, problems);
            CheckEnglish(story, fs, mails, chats, problems);
            return problems;
        }

        /// <summary>Jeder sichtbare Text braucht seine Zeile in Resources/Lang/en.txt.</summary>
        static void CheckEnglish(StoryFile story, FileSystemData fs, MailFile mails, ChatFile chats, List<string> problems)
        {
            var texts = new List<string>();
            texts.AddRange(story.events.SelectMany(e => e.actions)
                .Where(a => a.type == "thought" || a.type == "objective" || a.type == "toast" || a.type == "sysalert")
                .Select(a => a.text));
            texts.AddRange(story.endings.SelectMany(e => e.lines).Select(l => l.text));
            texts.AddRange(mails.mails.SelectMany(m => new[] { m.from, m.subject, m.body }));
            texts.AddRange(chats.contacts.Select(c => c.name));
            foreach (var node in chats.conversations.SelectMany(c => c.nodes))
            {
                texts.AddRange(node.lines.Select(l => l.text));
                texts.AddRange(node.replies.Select(r => r.text));
            }
            texts.AddRange(fs.folders.Select(f => f.name));
            foreach (var file in fs.files)
            {
                texts.AddRange(new[] { file.name, file.date, file.text, file.decrypted });
                texts.AddRange((file.extras ?? new ExtraText[0]).Select(x => x.text));
            }
            texts.AddRange(fs.assignments.Select(a => a.title));

            foreach (var piece in texts.SelectMany(Loc.Untranslated).Distinct())
                problems.Add($"Ohne Englisch: '{piece}'");
        }

        /// <summary>Jedes abgefragte Flag muss auch irgendwo gesetzt werden, sonst bleibt die Handlung stehen.</summary>
        static void CheckFlags(StoryFile story, FileSystemData fs, ChatFile chats, List<string> problems)
        {
            var set = new HashSet<string>(CodeFlags);
            foreach (var a in story.events.SelectMany(e => e.actions))
                if (a.type == "setFlag") set.Add(a.id);
            foreach (var r in chats.conversations.SelectMany(c => c.nodes).SelectMany(n => n.replies))
                if (r.flags != null) set.UnionWith(r.flags);
            foreach (var folder in fs.folders) set.Add("unlocked_" + folder.id);
            foreach (var file in fs.files)
            {
                if (!string.IsNullOrEmpty(file.decrypted)) set.Add("decrypted_" + file.id);
                if (!string.IsNullOrEmpty(file.grants)) set.Add(file.grants);
            }

            void Need(string flag, string where)
            {
                if (string.IsNullOrEmpty(flag)) return;
                var name = flag.TrimStart('!');
                if (!set.Contains(name)) problems.Add($"{where}: Flag '{name}' wird nirgends gesetzt.");
            }

            foreach (var e in story.events)
            {
                if (e.on == "flag") Need(e.target, $"'{e.id}'");
                foreach (var c in e.conditions ?? new string[0]) Need(c, $"'{e.id}'");
                foreach (var a in e.actions)
                foreach (var c in a.conditions ?? new string[0]) Need(c, $"'{e.id}'");
            }
            foreach (var l in story.endings.SelectMany(x => x.lines))
                foreach (var c in l.conditions ?? new string[0]) Need(c, "Ende");
            foreach (var folder in fs.folders)
            {
                Need(folder.unlockFlag, folder.id);
                Need(folder.requiredFlag, folder.id);
                Need(folder.hiddenFlag, folder.id);
            }
            foreach (var file in fs.files)
            {
                Need(file.requiredFlag, file.id);
                Need(file.hiddenFlag, file.id);
                Need(file.decryptFlag, file.id);
                foreach (var extra in file.extras ?? new ExtraText[0]) Need(extra.flag, file.id);
            }
            foreach (var assignment in fs.assignments) Need(assignment.requiredFlag, assignment.id);
        }
    }
}
