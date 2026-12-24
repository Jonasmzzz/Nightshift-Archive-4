using System.Collections.Generic;
using System.Linq;

namespace Nachtschicht
{
    /// <summary>Findet Tippfehler in den JSON-Dateien: Verweise auf IDs, die es nicht gibt.</summary>
    public static class StoryValidator
    {
        static readonly string[] ActionTypes =
        {
            "wait", "setFlag", "setAct", "mail", "chat", "sound", "loop", "thought",
            "objective", "toast", "flicker", "vibrate", "blackout", "checkpoint"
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
            return problems;
        }
    }
}
