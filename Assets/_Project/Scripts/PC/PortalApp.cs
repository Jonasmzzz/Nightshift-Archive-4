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
        bool uploading;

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

        void Refresh()
        {
            if (uploading) return;
            UIFactory.Clear(list);

            foreach (var assignment in os.Story.Files.assignments)
            {
                if (!string.IsNullOrEmpty(assignment.requiredFlag) && !os.Story.HasFlag(assignment.requiredFlag))
                {
                    Line("<color=#8d9bb3>Kein offener Auftrag. Bitte prüfen Sie Ihre E-Mails.</color>", 40);
                    continue;
                }

                int done = assignment.files.Count(os.Marks.ContainsKey);
                Line($"<size=25><b>{assignment.title}</b></size>   <color=#8d9bb3>{done} / {assignment.files.Length} eingestuft</color>", 38);

                var track = UIFactory.Panel("Progress", list, PcTheme.Card, false).Rounded(4);
                UIFactory.Height(track, 9);
                var fill = UIFactory.Panel("Fill", track.transform, PcTheme.Good, false).Rounded(4);
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(done / (float)Mathf.Max(1, assignment.files.Length), 1);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                fill.enabled = done > 0;

                if (os.UploadedAssignments.Contains(assignment.id))
                {
                    Line("<color=#7fd8a0>Übertragen. Vielen Dank für Ihre Sorgfalt.</color>", 40);
                    continue;
                }

                foreach (var id in assignment.files) Row(id);

                string assignmentId = assignment.id;
                bool ready = done == assignment.files.Length;
                var upload = UIFactory.Button(list, ready ? "Akten hochladen" : "Erst alle Dateien einstufen",
                    ready ? PcTheme.Accent : PcTheme.Button, Color.white, 21, null);
                upload.interactable = ready;
                UIFactory.Height(upload, 54);
                upload.onClick.AddListener(() => os.StartCoroutine(Upload(upload, assignmentId)));
            }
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

        IEnumerator Upload(Button button, string assignmentId)
        {
            uploading = true;
            button.interactable = false;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            for (int percent = 0; percent <= 100; percent += 4)
            {
                if (label != null) label.text = $"Übertrage … {percent} %";
                yield return new WaitForSeconds(0.09f);
            }
            uploading = false;
            os.CompleteUpload(assignmentId);
        }
    }
}
