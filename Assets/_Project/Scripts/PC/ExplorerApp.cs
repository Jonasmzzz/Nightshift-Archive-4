using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Datei-Explorer mit Ordnerbaum und Passwortschutz.</summary>
    public class ExplorerApp
    {
        readonly DesktopOS os;
        RectTransform tree, list;
        TextMeshProUGUI path;
        string current = "archiv_04";

        public ExplorerApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow("explorer", "Dateien", 980, 580, out bool created, UISprites.Folder, "#e0a23c");
            if (!created) return;

            var side = UIFactory.Panel("Side", window.Content, PcTheme.Side);
            side.rectTransform.anchorMin = Vector2.zero;
            side.rectTransform.anchorMax = new Vector2(0, 1);
            side.rectTransform.pivot = new Vector2(0, 0.5f);
            side.rectTransform.sizeDelta = new Vector2(268, 0);
            var caption = PcTheme.Line(side.transform, "LAUFWERK T:", 14, PcTheme.Muted);
            caption.rectTransform.Place(0, 1, 18, -10, 220, 22);
            caption.characterSpacing = 8;
            tree = UIFactory.ScrollList(side.transform, out var treeRoot, 4, 8);
            treeRoot.Stretch(0, 0, 36, 0);

            var pathBar = UIFactory.Panel("Path", window.Content, PcTheme.Card, false).Rounded(9);
            pathBar.rectTransform.Place(0, 1, 282, -10, 686, 36);
            path = PcTheme.Line(pathBar.transform, "", 17, PcTheme.Text);
            path.rectTransform.Stretch(14, 14, 0, 0);

            var head = UIFactory.Rect("Head", window.Content).Place(0, 1, 282, -52, 686, 24);
            Column(head, "Name", 62, 300, 14, PcTheme.Muted);
            Column(head, "Geändert", 410, 150, 14, PcTheme.Muted);
            Column(head, "Größe", 570, 90, 14, PcTheme.Muted);

            list = UIFactory.ScrollList(window.Content, out var listRoot, 4, 6);
            listRoot.Stretch(276, 6, 76, 4);

            os.Changed += Refresh;
            window.Closed += () => os.Changed -= Refresh;
            Refresh();
        }

        FolderData Folder(string id) => System.Array.Find(os.Story.Files.folders, f => f.id == id);

        bool IsLocked(FolderData f) => !string.IsNullOrEmpty(f.password) && !os.UnlockedFolders.Contains(f.id);

        void Refresh()
        {
            // Ein gelöschter Ordner darf nicht offen bleiben.
            var open = Folder(current);
            if (open == null || !os.IsVisible(open)) current = "archiv_04";
            UIFactory.Clear(tree);
            AddBranch("", 0);
            ShowFolder();
        }

        void AddBranch(string parent, int depth)
        {
            foreach (var folder in os.Story.Files.folders.Where(f => (f.parent ?? "") == parent && os.IsVisible(f)))
            {
                var f = folder;
                bool locked = IsLocked(f);
                var color = f.id == current ? PcTheme.CardActive : new Color(1, 1, 1, 0.03f);
                var button = UIFactory.Button(tree, "", color, Color.white, 17, () => Select(f));
                button.name = "Button " + f.name;
                UIFactory.Height(button, 42);

                float indent = 14 + depth * 20;
                var icon = UIFactory.Icon(button.transform, locked ? UISprites.Lock : UISprites.Folder,
                    locked ? PcTheme.Warn : UIFactory.Hex("#e0a23c"), 24);
                icon.rectTransform.Place(0, 0.5f, indent, 0, 24, 24);
                Column(button.transform, f.name, indent + 34, 250 - indent - 34, 18, locked ? PcTheme.Warn : PcTheme.Text);
                if (!locked) AddBranch(f.id, depth + 1);
            }
        }

        void Select(FolderData folder)
        {
            if (IsLocked(folder))
            {
                AskPassword(folder);
                GameEvents.Raise("folderLocked", folder.id);
                return;
            }
            current = folder.id;
            Refresh();
        }

        void ShowFolder()
        {
            UIFactory.Clear(list);
            var folder = Folder(current);
            var parent = folder != null && !string.IsNullOrEmpty(folder.parent) ? Folder(folder.parent) : null;
            path.text = "T:  ›  " + (parent != null ? parent.name + "  ›  " : "") + (folder != null ? folder.name : "");

            var files = os.Story.Files.files.Where(f => f.folder == current && os.IsVisible(f)).ToArray();
            foreach (var file in files)
            {
                var data = file;
                var row = UIFactory.Button(list, "", PcTheme.Card, Color.white, 17, () => os.OpenFile(data.id));
                row.name = "Button " + data.name;
                UIFactory.Height(row, 48);

                Sprite icon = data.type == "image" ? UISprites.Image : data.type == "video" ? UISprites.Video : UISprites.Document;
                string tint = data.type == "image" ? "#3b9079" : data.type == "video" ? "#8a5fc0"
                    : data.type == "log" ? "#c1663f" : "#3f6fa8";
                var tile = PcTheme.Tile(row.transform, icon, UIFactory.Hex(tint), 32);
                tile.rectTransform.Place(0, 0.5f, 12, 0, 32, 32);

                bool seen = os.OpenedFiles.Contains(data.id);
                var name = Column(row.transform, data.name, 56, 340, 19, seen ? PcTheme.Muted : PcTheme.Text);
                if (!seen) name.fontStyle = FontStyles.Bold;
                Column(row.transform, data.date, 404, 150, 16, PcTheme.Muted);
                Column(row.transform, data.size, 564, 80, 16, PcTheme.Muted);

                if (!os.Marks.ContainsKey(data.id)) continue;
                var mark = UIFactory.Panel("Mark", row.transform, PcTheme.Good, false);
                mark.sprite = UISprites.Circle;
                mark.rectTransform.Place(1, 0.5f, -12, 0, 12, 12);
            }

            if (files.Length == 0)
                UIFactory.Height(UIFactory.Text(list, "Dieser Ordner ist leer.", 18, PcTheme.Muted,
                    TextAlignmentOptions.Center), 60);
        }

        static TextMeshProUGUI Column(Transform row, string text, float x, float width, float size, Color color)
        {
            var t = PcTheme.Line(row, text, size, color);
            t.rectTransform.Place(0, 0.5f, x, 0, width, 34);
            return t;
        }

        void AskPassword(FolderData folder)
        {
            var box = os.OpenModal(540, 340);

            var tile = PcTheme.Tile(box, UISprites.Lock, PcTheme.Warn, 64);
            tile.rectTransform.Place(0.5f, 1, 0, -22, 64, 64);

            var title = UIFactory.Text(box, $"<b>{folder.name}</b> ist geschützt", 23, PcTheme.Text, TextAlignmentOptions.Center);
            title.rectTransform.Place(0.5f, 1, 0, -98, 480, 34);

            var input = UIFactory.InputField(box, "Passwort eingeben", 22);
            ((RectTransform)input.transform).Place(0.5f, 1, 0, -146, 440, 52);
            input.contentType = TMP_InputField.ContentType.Password;
            input.characterLimit = 24;

            if (!string.IsNullOrEmpty(folder.hint))
            {
                var hint = UIFactory.Text(box, "Hinweis: " + folder.hint, 17, PcTheme.Text, TextAlignmentOptions.Center);
                hint.rectTransform.Place(0.5f, 1, 0, -204, 480, 24);
            }

            var error = UIFactory.Text(box, "", 16, PcTheme.Bad, TextAlignmentOptions.Center);
            error.rectTransform.Place(0.5f, 1, 0, -230, 480, 26);

            void Submit()
            {
                if (os.TryUnlock(folder, input.text))
                {
                    os.CloseModal();
                    Select(folder);
                    return;
                }
                error.text = os.LockReason(folder) ?? "Falsches Passwort. Der Versuch wurde protokolliert.";
                input.text = "";
                input.ActivateInputField();
            }

            input.onValueChanged.AddListener(v => AudioManager.Play("key", 0.6f, Random.Range(0.85f, 1.15f)));
            input.onSubmit.AddListener(v => Submit());

            var ok = UIFactory.Button(box, "Öffnen", PcTheme.Accent, Color.white, 20, Submit);
            ((RectTransform)ok.transform).Place(0.5f, 0, 113, 30, 214, 50);
            var cancel = UIFactory.Button(box, "Abbrechen", PcTheme.Button, PcTheme.Text, 20, os.CloseModal);
            ((RectTransform)cancel.transform).Place(0.5f, 0, -113, 30, 214, 50);
            input.ActivateInputField();
        }
    }
}
