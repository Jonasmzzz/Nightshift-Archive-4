using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Anzeige für Texte, Logs, Bilder und Videos.</summary>
    public class ViewerApp
    {
        readonly DesktopOS os;

        public ViewerApp(DesktopOS os) => this.os = os;

        public void Open(FileData file)
        {
            bool media = file.type == "image" || file.type == "video";
            Sprite icon = file.type == "image" ? UISprites.Image : file.type == "video" ? UISprites.Video : UISprites.Document;
            var window = os.OpenWindow("file_" + file.id, file.name, media ? 700 : 720, media ? 604 : 520,
                out bool created, icon, media ? "#3b9079" : "#3f6fa8");
            if (!created)
            {
                // Schon offen: eine verschlüsselte Datei neu aufbauen, falls inzwischen ein Schlüssel da ist.
                if (string.IsNullOrEmpty(file.decrypted)) return;
                UIFactory.Clear(window.Content);
            }

            if (media) BuildMedia(window.Content, file);
            else BuildText(window.Content, file);
        }

        bool Met(string flag) => os.Story.Met(new[] { flag });

        void BuildText(RectTransform content, FileData file)
        {
            bool encrypted = !string.IsNullOrEmpty(file.decrypted);
            bool decoded = encrypted && os.Story.HasFlag("decrypted_" + file.id);
            var paper = UIFactory.Panel("Paper", content, PcTheme.Side, false).Rounded(10);
            paper.rectTransform.Stretch(12, 12, 12, 6);
            var list = UIFactory.ScrollList(paper.transform, out var root, 8, 22);
            root.Stretch();
            var body = decoded ? file.decrypted : file.text;
            if (file.extras != null)
                foreach (var extra in file.extras)
                    if (Met(extra.flag)) body += "\n" + extra.text;

            if (encrypted && !decoded && os.Story.HasFlag(file.decryptFlag))
            {
                var decode = UIFactory.Button(list, "Mit Schlüssel entschlüsseln", PcTheme.Accent, Color.white, 19, () =>
                {
                    os.Story.SetFlag("decrypted_" + file.id);
                    os.Story.SetFlag(file.grants);
                    AudioManager.Play("mail", 0.5f);
                    UIFactory.Clear(content);
                    BuildText(content, file);
                    GameEvents.Raise("decrypted", file.id);
                });
                UIFactory.Height(decode, 46);
            }

            var text = UIFactory.Text(list, body, file.type == "log" ? 17 : 20,
                file.type == "log" ? UIFactory.Hex("#8fe0a8") : UIFactory.Hex("#dbe3f0"));
            text.lineSpacing = 8;
            if (file.type == "log") text.characterSpacing = 4;
        }

        static void BuildMedia(RectTransform content, FileData file)
        {
            var frame = UIFactory.Panel("Frame", content, Color.black, false).Rounded(12);
            frame.rectTransform.Place(0.5f, 1, 0, -12, 660, 412);
            frame.gameObject.AddComponent<Mask>();
            var picture = UIFactory.Rect("Picture", frame.transform).Stretch();
            var raw = picture.gameObject.AddComponent<RawImage>();

            var meta = PcTheme.Line(content, $"{file.date}   ·   {file.size}", 15, PcTheme.Muted);
            meta.rectTransform.Place(0, 1, 22, -434, 400, 24);
            var caption = UIFactory.Text(content, file.text, 18, PcTheme.Text);
            caption.rectTransform.Place(0.5f, 1, 0, -462, 660, 80);

            if (file.type != "video")
            {
                raw.texture = ProceduralImages.Get(file.image);
                return;
            }

            var view = picture.gameObject.AddComponent<VideoClipView>();
            view.imageKey = file.image;
            if (file.fps > 0) view.fps = file.fps;
            view.target = raw;

            var play = UIFactory.Button(content, "Pause", PcTheme.Button, PcTheme.Text, 16, null);
            ((RectTransform)play.transform).Place(1, 1, -22, -430, 110, 32);
            var label = play.GetComponentInChildren<TextMeshProUGUI>();
            play.onClick.AddListener(() =>
            {
                view.playing = !view.playing;
                label.text = view.playing ? "Pause" : "Abspielen";
            });

            view.timecode = UIFactory.Text(content, "00:00", 16, PcTheme.Text, TextAlignmentOptions.MidlineRight);
            view.timecode.rectTransform.Place(1, 1, -146, -430, 160, 32);
        }
    }
}
