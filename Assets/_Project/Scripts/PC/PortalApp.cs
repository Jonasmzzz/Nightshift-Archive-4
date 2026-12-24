using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Intranet-Portal: geöffnete Akten einstufen und den Stapel hochladen (Kernaufgabe).</summary>
    public class PortalApp
    {
        static readonly (string id, string label, string color)[] Categories =
        {
            ("unbedenklich", "Unbedenklich", "#3d7a50"),
            ("privat", "Privat", "#3d628a"),
            ("auffaellig", "Auffällig", "#96552f")
        };

        readonly DesktopOS os;
        RectTransform list;
        TextMeshProUGUI progress;
        bool uploading;
        int percent;

        public PortalApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow("portal", "Aktenportal  ·  intranet.tiefenspeicher", 980, 600, out bool created,
                UISprites.Upload, "#36a271");
            if (!created) return;

            list = UIFactory.ScrollList(window.Content, out var root, 7, 18);
            root.Stretch();
            os.Changed += Refresh;
            window.Closed += () => os.Changed -= Refresh;
            Refresh();
        }

        bool Visible(AssignmentData a) => string.IsNullOrEmpty(a.requiredFlag) || os.Story.HasFlag(a.requiredFlag);

        void Refresh()
        {
            if (list == null) return;
            UIFactory.Clear(list);
            progress = null;

            if (uploading)
            {
                progress = UIFactory.Text(list, $"Übertrage … {percent} %", 24, Color.white, TextAlignmentOptions.Center);
                UIFactory.Height(progress, 200);
                return;
            }

            // Neuester Auftrag zuerst.
            var open = os.Story.Files.assignments.Where(Visible).Reverse().ToArray();
            if (open.Length == 0)
                Line("<color=#8d9bb3>Kein offener Auftrag. Bitte prüfen Sie Ihre E-Mails.</color>", 40);
            foreach (var assignment in open)
            {
                if (assignment.kind == "evidence") Evidence(assignment);
                else Batch(assignment);
            }
        }

        void Batch(AssignmentData assignment)
        {
            int done = assignment.files.Count(os.Marks.ContainsKey);
            Line($"<size=25><b>{assignment.title}</b></size>   <color=#8d9bb3>{done} / {assignment.files.Length} eingestuft</color>", 38);

            if (os.UploadedAssignments.Contains(assignment.id))
            {
                Line("<color=#7fd8a0>Übertragen. Vielen Dank für Ihre Sorgfalt.</color>", 40);
                return;
            }

            var track = UIFactory.Panel("Progress", list, PcTheme.Card, false).Rounded(4);
            UIFactory.Height(track, 9);
            var fill = UIFactory.Panel("Fill", track.transform, PcTheme.Good, false).Rounded(4);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(done / (float)Mathf.Max(1, assignment.files.Length), 1);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.enabled = done > 0;

            foreach (var id in assignment.files) Row(id);

            string assignmentId = assignment.id;
            bool ready = done == assignment.files.Length;
            var upload = UIFactory.Button(list, ready ? "Akten hochladen" : "Erst alle Dateien einstufen",
                ready ? PcTheme.Accent : PcTheme.Button, Color.white, 21, null);
            upload.name = "Button Upload " + assignmentId;
            upload.interactable = ready;
            UIFactory.Height(upload, 54);
            upload.onClick.AddListener(() => Send(assignmentId, 9f, () => os.CompleteUpload(assignmentId)));
        }

        /// <summary>Die Beweise aus _system_backup: an die Firma zurück oder an eine Stelle außerhalb.</summary>
        void Evidence(AssignmentData assignment)
        {
            Line($"<size=25><b>{assignment.title}</b></size>", 38);
            if (os.Story.HasFlag("uploadedEvidence"))
            {
                Line("<color=#7fd8a0>Übertragen an die Meldestelle. Eingang bestätigt.</color>", 40);
                return;
            }
            if (os.Story.HasFlag("sentInternal"))
            {
                Line("<color=#7fd8a0>An Tiefenspeicher übertragen. Vielen Dank.</color>", 40);
                return;
            }
            if (!os.Story.HasFlag("backupOpen"))
            {
                Line("<color=#8d9bb3>Keine Daten. _system_backup ist gesperrt.</color>", 40);
                return;
            }

            var names = assignment.files.Select(os.FindFile).Where(f => f != null).Select(f => f.name);
            Line($"<color=#8d9bb3>{string.Join("  ·  ", names)}</color>", 76);

            bool knows = os.Story.HasFlag("knowsRecipient");
            var extern_ = UIFactory.Button(list, knows ? "An Meldestelle Cybercrime senden (extern)" : "Externer Empfänger: Adresse fehlt",
                knows ? PcTheme.Accent : PcTheme.Button, Color.white, 21, () => Send(assignment.id, 22f, () =>
                {
                    os.Story.SetFlag("uploadedEvidence");
                    GameEvents.Raise("evidenceSent", "extern");
                }));
            extern_.name = "Button Extern";
            extern_.interactable = knows;
            UIFactory.Height(extern_, 54);

            var intern = UIFactory.Button(list, "An Tiefenspeicher senden (intern)", PcTheme.Button, PcTheme.Muted, 19,
                () => Send(assignment.id, 4f, () =>
                {
                    os.Story.SetFlag("sentInternal");
                    GameEvents.Raise("evidenceSent", "intern");
                }));
            intern.name = "Button Intern";
            UIFactory.Height(intern, 44);
        }

        void Line(string text, float height) =>
            UIFactory.Height(UIFactory.Text(list, text, 18, Color.white, TextAlignmentOptions.MidlineLeft), height);

        void Row(string fileId)
        {
            var file = os.FindFile(fileId);
            var row = UIFactory.Panel("Row", list, PcTheme.Card).Rounded(10);
            UIFactory.Height(row, 54);

            var name = PcTheme.Line(row.transform, file.name, 19, PcTheme.Text);
            name.rectTransform.Place(0, 0.5f, 18, 0, 380, 36);

            if (!os.OpenedFiles.Contains(fileId))
            {
                var open = UIFactory.Button(row.transform, "Zuerst ansehen", PcTheme.Button, PcTheme.Muted, 17,
                    () => os.OpenFile(fileId));
                ((RectTransform)open.transform).Place(1, 0.5f, -10, 0, 470, 38);
                return;
            }

            os.Marks.TryGetValue(fileId, out var chosen);
            for (int i = 0; i < Categories.Length; i++)
            {
                var category = Categories[i];
                bool active = chosen == category.id;
                var button = UIFactory.Button(row.transform, (active ? "● " : "") + category.label,
                    active ? UIFactory.Hex(category.color) : PcTheme.Button, active ? Color.white : PcTheme.Muted, 17,
                    () => os.Mark(fileId, category.id));
                ((RectTransform)button.transform).Place(1, 0.5f, -10 - (Categories.Length - 1 - i) * 160, 0, 154, 38);
            }
        }

        void Send(string assignmentId, float seconds, System.Action done)
        {
            if (uploading) return;
            os.StartCoroutine(Upload(seconds, done));
        }

        IEnumerator Upload(float seconds, System.Action done)
        {
            uploading = true;
            percent = 0;
            Refresh();
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (PowerController.Out) // Stromausfall: Übertragung abgebrochen
                {
                    uploading = false;
                    Refresh();
                    HUD.Instance.Toast("<b>Übertragung abgebrochen</b>\nKein Strom.");
                    yield break;
                }
                percent = (int)(t / seconds * 100);
                if (progress != null) progress.text = $"Übertrage … {percent} %";
                yield return null;
            }
            uploading = false;
            done();
            os.NotifyChanged();
        }
    }
}
