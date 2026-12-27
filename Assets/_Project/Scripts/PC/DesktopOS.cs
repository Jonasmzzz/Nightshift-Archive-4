using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Das simulierte Betriebssystem auf dem Monitor: Desktop, Taskleiste, Fenster und der
    /// Zustand des Archivs. Die einzelnen Programme stehen in ExplorerApp, MailApp, PortalApp, ViewerApp.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster))]
    public class DesktopOS : MonoBehaviour
    {
        public class InboxMail
        {
            public MailData data;
            public string time;
            public bool read;
        }

        public static DesktopOS Instance { get; private set; }

        public readonly List<InboxMail> Inbox = new List<InboxMail>();
        public readonly HashSet<string> OpenedFiles = new HashSet<string>();
        public readonly Dictionary<string, string> Marks = new Dictionary<string, string>();
        public readonly HashSet<string> UnlockedFolders = new HashSet<string>();
        public readonly HashSet<string> UploadedAssignments = new HashSet<string>();

        /// <summary>Wird ausgelöst, wenn sich Dateien, Mails oder Markierungen ändern.</summary>
        public event Action Changed;

        ExplorerApp explorer;
        MailApp mail;
        PortalApp portal;
        ViewerApp viewer;
        CameraApp cameras;
        GameObject cameraIcon, netIcon, hackIcon;
        readonly List<RectTransform> icons = new List<RectTransform>();   // in der Reihenfolge, in der sie dazukommen
        const int IconRows = 4;
        NetApp net;
        MinerApp miner;
        HackApp hack;
        ArcadeApp arcade;

        /// <summary>Spielgeld, Miner und Einkäufe.</summary>
        public readonly Wallet Wallet = new Wallet();

        /// <summary>Bis zu dieser Spielzeit zeigen die Kameras, wo er ist.</summary>
        public float TrackUntil { get; set; }

        float autoLightAt, fanVolume;

        readonly List<DesktopWindow> windows = new List<DesktopWindow>();
        readonly Dictionary<string, Button> taskButtons = new Dictionary<string, Button>();
        RectTransform windowLayer, taskBar, modal;
        TextMeshProUGUI clock, mailCount;
        GameObject mailBadge, scanlines;
        GraphicRaycaster raycaster;
        int cascade;
        bool powerOff;

        public StoryDirector Story => StoryDirector.Instance;

        void Awake()
        {
            Instance = this;
            raycaster = GetComponent<GraphicRaycaster>();
        }

        void Start()
        {
            UiFont.Use(gameObject);
            explorer = new ExplorerApp(this);
            mail = new MailApp(this);
            portal = new PortalApp(this);
            viewer = new ViewerApp(this);
            cameras = new CameraApp(this);
            net = new NetApp(this);
            miner = new MinerApp(this);
            hack = new HackApp(this);
            arcade = new ArcadeApp(this);
            Build();
            if (Stalker.Instance != null) Stalker.Instance.Moved += OnStalkerMoved;

            Story.RegisterAction("mail", a => DeliverMail(a.id));
            Story.FlagsChanged += NotifyChanged;
            InputRouter.RegisterBack(50, () =>
            {
                if (modal == null) return false;
                CloseModal();
                return true;
            });
        }

        void OnDestroy()
        {
            if (Stalker.Instance != null) Stalker.Instance.Moved -= OnStalkerMoved;
        }

        /// <summary>Er ist irgendwo aufgetaucht: Alarm und Automatik aus dem Shop.</summary>
        void OnStalkerMoved(int feed)
        {
            if (Stalker.Instance.Stage != feed + 1) return;   // er ist dort gerade weggegangen
            if (Wallet.Has("alarm") && !powerOff)
            {
                AudioManager.Play("notify", 0.8f);
                HUD.Instance.Toast($"<b>Bewegungsalarm</b>\nKamera {feed + 1}");
            }
            if (Stalker.Instance.Stage == 3 && Wallet.charges > 0 && !powerOff) autoLightAt = Time.time + 3f;
        }

        /// <summary>Das Mining läuft weiter, auch wenn das Fenster zu ist.</summary>
        void RunApps()
        {
            bool on = !powerOff && !GameState.Blocked && !GameState.Ended && !GameState.Locked && Story.Running;
            if (on && Wallet.Tick(Time.deltaTime))
            {
                AudioManager.Play("alarm", 0.4f);
                HUD.Instance.Toast("<b>Rechner überhitzt</b>\nDer Miner hat abgeschaltet.");
            }
            float volume = on && Wallet.mining ? 0.55f : 0;
            if (!Mathf.Approximately(volume, fanVolume))
            {
                fanVolume = volume;
                AudioManager.Instance.SetLoop("miner_fan", volume, 1.2f);
            }
            if (autoLightAt > 0 && Time.time >= autoLightAt)
            {
                autoLightAt = 0;
                if (on && Wallet.charges > 0 && Stalker.Instance.Stage == 3)
                {
                    Wallet.charges--;
                    Stalker.Instance.Light(2);
                }
            }
        }

        /// <summary>Darf ein Programm gerade Tasten annehmen? Nur das vorderste Fenster, ohne Dialog und Handy.</summary>
        public bool Usable(Transform inWindow)
        {
            var window = inWindow.GetComponentInParent<DesktopWindow>();
            return window != null && raycaster.enabled && modal == null && !GameState.PhoneOpen && !GameState.TextEntry
                && window.transform.GetSiblingIndex() == window.transform.parent.childCount - 1;
        }

        void Update()
        {
            RunApps();
            raycaster.enabled = GameState.Seated && !GameState.Blocked && !GameState.Ended && !powerOff && !GameState.Locked && !GameState.Scare;
            clock.text = $"<b>{Story.TimeString}</b>\n<size=13><color=#8d9bb3>24.12.</color></size>";
            scanlines.SetActive(GameSettings.Scanlines.On);

            var field = modal != null ? modal.GetComponentInChildren<TMP_InputField>() : null;
            GameState.TextEntry = GameState.Seated && field != null && field.isFocused;
        }

        /// <summary>Stromausfall: Bildschirm bleibt schwarz.</summary>
        public void PowerOff()
        {
            powerOff = true;
            GetComponent<Canvas>().enabled = false;
            raycaster.enabled = false;
        }

        public void PowerOn()
        {
            powerOff = false;
            GetComponent<Canvas>().enabled = true;
        }

        /// <summary>Rote Systemmeldung über dem Desktop.</summary>
        public void ShowAlert(string text)
        {
            var box = OpenModal(660, 330);
            var tile = PcTheme.Tile(box, UISprites.Lock, PcTheme.Bad, 64);
            tile.rectTransform.Place(0.5f, 1, 0, -22, 64, 64);
            var body = UIFactory.Text(box, text, 21, PcTheme.Text, TextAlignmentOptions.Center);
            body.rectTransform.Place(0.5f, 1, 0, -100, 600, 130);
            var ok = UIFactory.Button(box, "Verstanden", PcTheme.Accent, Color.white, 20, CloseModal);
            ((RectTransform)ok.transform).Place(0.5f, 0, 0, 26, 240, 50);
            AudioManager.Play("alarm", 0.7f);
        }

        public void NotifyChanged()
        {
            // Fenster von Dateien schließen, die inzwischen gelöscht wurden.
            foreach (var w in windows.ToArray())
            {
                if (!w.Key.StartsWith("file_")) continue;
                var file = FindFile(w.Key.Substring(5));
                if (file != null && !IsVisible(file)) w.Close();
            }
            cameraIcon.SetActive(Story.HasFlag("cameras") || Story.HasFlag("act2"));
            // Ältere Spielstände haben das Flag "netz" nicht immer: Wer schon weiter ist, braucht das Symbol trotzdem.
            netIcon.SetActive(Story.HasFlag("netz") || Story.HasFlag("unknownBack") || Story.HasFlag("auktionStart") || Story.HasFlag("act4"));
            hackIcon.SetActive(Story.HasFlag("act2"));
            ArrangeIcons();
            if (Story.HasFlag("act2") && Story.Running && Wallet.Owned.Add("hack_seen"))
                HUD.Instance.Toast("<b>Neues Programm</b>\nHack-Tool. Das war vorher nicht da.");
            Changed?.Invoke();
            int unread = Inbox.Count(m => !m.read);
            mailBadge.SetActive(unread > 0);
            mailCount.text = unread.ToString();
        }

        // ---- Aufbau ----

        void Build()
        {
            var root = (RectTransform)transform;

            var wallpaper = UIFactory.Rect("Wallpaper", root).Stretch().gameObject.AddComponent<RawImage>();
            var photo = UiArt.Wallpaper("desktop");
            wallpaper.texture = photo != null ? photo : Wallpaper();

            var brand = UIFactory.Text(wallpaper.transform, "<b>VEXMOOR</b>\n<size=18>Archivsystem 2.4  ·  Arbeitsplatz 4</size>",
                34, new Color(1, 1, 1, 0.16f), TextAlignmentOptions.BottomRight);
            brand.rectTransform.Place(1, 0, -34, 74, 620, 90);
            brand.characterSpacing = 6;

            AddIcon(root, UISprites.Folder, "#f2b447", "Dateien", () => explorer.Open());
            var mailTile = AddIcon(root, UISprites.Mail, "#4b9bf0", "Mail", () => mail.Open());
            AddIcon(root, UISprites.Upload, "#3fbd84", "Portal", () => portal.Open());
            AddIcon(root, UISprites.Coin, "#d99a2b", "Miner", () => miner.Open());
            AddIcon(root, UISprites.Blocks, "#7a63d6", "Spiele", () => arcade.Open());
            // Ab hier Programme, die erst später auftauchen.
            cameraIcon = AddIcon(root, UISprites.Camera, "#d1564c", "Kameras", () => cameras.Open()).transform.parent.gameObject;
            cameraIcon.SetActive(false);
            hackIcon = AddIcon(root, UISprites.Key, "#1f8a4a", "Hack-Tool", () => hack.Open()).transform.parent.gameObject;
            hackIcon.SetActive(false);
            // Dieses Symbol hat niemand selbst angelegt.
            netIcon = AddIcon(root, UISprites.Darknet, "#8c2429", "Darknet", () => net.Open()).transform.parent.gameObject;
            netIcon.SetActive(false);
            ArrangeIcons();

            var badge = UIFactory.Panel("Badge", mailTile.transform, PcTheme.Bad, false);
            badge.sprite = UISprites.Circle;
            badge.rectTransform.Place(1, 1, 8, 8, 30, 30);
            mailCount = UIFactory.Text(badge.transform, "", 17, Color.white, TextAlignmentOptions.Center);
            mailCount.rectTransform.Stretch();
            mailBadge = badge.gameObject;
            mailBadge.SetActive(false);

            windowLayer = UIFactory.Rect("Windows", root).Stretch(0, 0, 0, 56);

            var bar = UIFactory.Panel("Taskbar", root, new Color(0.05f, 0.07f, 0.11f, 0.94f));
            bar.rectTransform.anchorMin = Vector2.zero;
            bar.rectTransform.anchorMax = new Vector2(1, 0);
            bar.rectTransform.pivot = new Vector2(0.5f, 0);
            bar.rectTransform.sizeDelta = new Vector2(0, 56);

            var edge = UIFactory.Panel("Edge", bar.transform, new Color(1, 1, 1, 0.08f), false);
            edge.rectTransform.anchorMin = new Vector2(0, 1);
            edge.rectTransform.anchorMax = Vector2.one;
            edge.rectTransform.pivot = new Vector2(0.5f, 1);
            edge.rectTransform.sizeDelta = new Vector2(0, 1.5f);

            var start = UIFactory.Panel("Start", bar.transform, PcTheme.Button, false).Rounded(10);
            start.rectTransform.Place(0, 0.5f, 12, 0, 122, 40);
            var logo = UIFactory.Panel("Logo", start.transform, PcTheme.Accent, false).Rounded(3);
            logo.rectTransform.Place(0, 0.5f, 21, 0, 15, 15);
            logo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            logo.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var startText = UIFactory.Text(start.transform, "<b>VEX·OS</b>", 19, PcTheme.Text, TextAlignmentOptions.MidlineLeft);
            startText.rectTransform.Stretch(40, 4, 0, 0);

            taskBar = UIFactory.Rect("Tasks", bar.transform).Stretch(146, 210, 8, 8);
            var layout = taskBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;

            var sound = UIFactory.Icon(bar.transform, UISprites.Speaker, PcTheme.Muted, 24);
            sound.rectTransform.Place(1, 0.5f, -118, 0, 24, 24);
            var wifi = UIFactory.Icon(bar.transform, UISprites.Wifi, PcTheme.Muted, 24);
            wifi.rectTransform.Place(1, 0.5f, -152, 0, 24, 24);
            clock = UIFactory.Text(bar.transform, "00:00", 19, Color.white, TextAlignmentOptions.MidlineRight);
            clock.rectTransform.Place(1, 0.5f, -18, 0, 90, 48);

            // Scanlines über allem; fängt keine Klicks ab.
            var scan = UIFactory.Rect("Scanlines", root).Stretch().gameObject.AddComponent<RawImage>();
            scan.texture = ScanlineTexture();
            scan.uvRect = new Rect(0, 0, 1, 180);
            scan.raycastTarget = false;
            scanlines = scan.gameObject;
        }

        /// <summary>Nachtblauer Verlauf mit zwei weichen Lichtflecken.</summary>
        static Texture2D Wallpaper()
        {
            const int w = 320, h = 180;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            var low = UIFactory.Hex("#0d1626");
            var high = UIFactory.Hex("#1c2c4a");
            var glowA = UIFactory.Hex("#2b6f8f");
            var glowB = UIFactory.Hex("#4a3a78");
            var random = new System.Random(7);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                var c = Color.Lerp(low, high, (u * 0.6f + v) * 0.6f);
                c = Color.Lerp(c, glowA, Mathf.Exp(-((u - 0.82f) * (u - 0.82f) + (v - 0.25f) * (v - 0.25f)) * 9f) * 0.55f);
                c = Color.Lerp(c, glowB, Mathf.Exp(-((u - 0.45f) * (u - 0.45f) + (v - 0.95f) * (v - 0.95f)) * 7f) * 0.5f);
                c += Color.white * ((random.Next(100) - 50) * 0.00008f); // verhindert Farbstufen
                pixels[y * w + x] = c;
            }
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        static Texture2D ScanlineTexture()
        {
            var t = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            t.SetPixels32(new[]
            {
                new Color32(0, 0, 0, 22), new Color32(0, 0, 0, 22),
                new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0)
            });
            t.Apply();
            return t;
        }

        Image AddIcon(RectTransform root, Sprite icon, string color, string label, Action open)
        {
            var holder = UIFactory.Panel("Icon " + label, root, new Color(1, 1, 1, 0.001f));
            holder.rectTransform.Place(0, 1, 28, -28, 124, 118);
            icons.Add(holder.rectTransform);
            var button = holder.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                AudioManager.Play("click");
                open();
            });

            // Beim Überfahren leuchtet ein Feld hinter dem Symbol auf.
            var hover = UIFactory.Panel("Hover", holder.transform, Color.white, false).Rounded(12);
            hover.rectTransform.Stretch(-2, -2, -8, -4);
            button.targetGraphic = hover;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color(1, 1, 1, 0);
            colors.highlightedColor = new Color(1, 1, 1, 0.12f);
            colors.pressedColor = new Color(1, 1, 1, 0.22f);
            button.colors = colors;

            var tile = PcTheme.Tile(holder.transform, icon, UIFactory.Hex(color), 78);
            tile.rectTransform.Place(0.5f, 1, 0, -2, 78, 78);
            tile.raycastTarget = true;
            UIFactory.DropShadow(tile.rectTransform, 14, 6, 0.6f);

            var under = UIFactory.Text(holder.transform, label, 19, new Color(0, 0, 0, 0.85f), TextAlignmentOptions.Center);
            under.rectTransform.Place(0.5f, 0, 1.5f, 2, 150, 28);
            var text = UIFactory.Text(holder.transform, label, 19, Color.white, TextAlignmentOptions.Center);
            text.rectTransform.Place(0.5f, 0, 0, 4, 150, 28);
            return tile;
        }

        /// <summary>Sichtbare Symbole lückenlos setzen: erst nach unten, dann in die nächste Spalte.</summary>
        void ArrangeIcons()
        {
            int slot = 0;
            foreach (var icon in icons)
            {
                if (!icon.gameObject.activeSelf) continue;
                icon.anchoredPosition = new Vector2(28 + slot / IconRows * 140, -28 - slot % IconRows * 132);
                slot++;
            }
        }

        // ---- Fenster ----

        /// <summary>Öffnet ein Fenster oder holt das vorhandene mit demselben Schlüssel nach vorn.</summary>
        public DesktopWindow OpenWindow(string key, string title, float width, float height, out bool created,
            Sprite icon = null, string iconColor = "#3f86d8")
        {
            var existing = windows.Find(w => w.Key == key);
            created = existing == null;
            if (!created)
            {
                existing.Focus();
                return existing;
            }

            var frame = UIFactory.Panel("Window " + key, windowLayer, PcTheme.Window).Rounded(14);
            var rt = frame.rectTransform;
            rt.Place(0.5f, 0.5f, 0, 0, width, height);
            int step = cascade++ % 4;
            // Große Fenster dürfen nicht unter die Taskleiste rutschen.
            rt.anchoredPosition = new Vector2(50 + step * 22, Mathf.Max(-step * 12, height * 0.5f - 296));
            UIFactory.DropShadow(rt, 36, 12, 0.7f);
            var outline = frame.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.62f, 0.72f, 0.9f, 0.22f);
            outline.effectDistance = new Vector2(1.4f, 1.4f);

            var window = frame.gameObject.AddComponent<DesktopWindow>();
            window.Key = key;

            var titleBar = UIFactory.Panel("Title", rt, PcTheme.TitleBar).Rounded(14);
            titleBar.rectTransform.anchorMin = new Vector2(0, 1);
            titleBar.rectTransform.anchorMax = Vector2.one;
            titleBar.rectTransform.pivot = new Vector2(0.5f, 1);
            titleBar.rectTransform.offsetMin = new Vector2(0, -48);
            titleBar.rectTransform.offsetMax = Vector2.zero;
            titleBar.gameObject.AddComponent<WindowDragHandle>().window = rt;

            var tile = PcTheme.Tile(titleBar.transform, icon != null ? icon : UISprites.Document, UIFactory.Hex(iconColor), 30);
            tile.rectTransform.Place(0, 0.5f, 10, 0, 30, 30);
            var label = PcTheme.Line(titleBar.transform, title, 20, PcTheme.Text);
            label.rectTransform.Stretch(50, 56, 0, 0);
            label.fontStyle = FontStyles.Bold;

            var close = UIFactory.Button(titleBar.transform, "", Color.white, Color.white, 18, window.Close);
            close.name = "Button Close";
            var tint = close.colors; // rot, sobald man darüber ist
            tint.normalColor = tint.selectedColor = PcTheme.Button;
            tint.highlightedColor = PcTheme.Bad;
            tint.pressedColor = PcTheme.Bad * 0.8f;
            close.colors = tint;
            ((RectTransform)close.transform).Place(1, 0.5f, -8, 0, 34, 34);
            UIFactory.Icon(close.transform, UISprites.Close, PcTheme.Text, 16);

            var body = UIFactory.Rect("Content", rt).Stretch(0, 0, 48, 6);
            window.Content = body;

            windows.Add(window);
            var task = UIFactory.Button(taskBar, title, PcTheme.Card, PcTheme.Text, 16, window.Focus);
            var le = task.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 190;
            var taskText = task.GetComponentInChildren<TextMeshProUGUI>();
            taskText.textWrappingMode = TextWrappingModes.NoWrap;
            taskText.overflowMode = TextOverflowModes.Ellipsis;
            var line = UIFactory.Panel("Line", task.transform, PcTheme.Accent, false).Rounded(2);
            line.rectTransform.Place(0.5f, 0, 0, 1, 70, 4);
            taskButtons[key] = task;

            window.Closed += () =>
            {
                windows.Remove(window);
                if (taskButtons.TryGetValue(key, out var b) && b != null) Destroy(b.gameObject);
                taskButtons.Remove(key);
            };
            return window;
        }

        public bool IsWindowOpen(string key) => windows.Exists(w => w.Key == key);

        public void CloseAllWindows()
        {
            foreach (var w in windows.ToArray()) w.Close();
        }

        // ---- Modaler Dialog ----

        public RectTransform OpenModal(float width, float height)
        {
            CloseModal();
            var shade = UIFactory.Panel("Modal", transform, new Color(0.01f, 0.02f, 0.05f, 0.72f));
            shade.rectTransform.Stretch(0, 0, 0, 0);
            modal = shade.rectTransform;
            scanlines.transform.SetAsLastSibling();
            var box = UIFactory.Panel("Box", modal, PcTheme.TitleBar).Rounded(18);
            box.rectTransform.Place(0.5f, 0.5f, 0, 0, width, height);
            UIFactory.DropShadow(box.rectTransform, 40, 14, 0.8f);
            return box.rectTransform;
        }

        public void CloseModal()
        {
            if (modal == null) return;
            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal = null;
            GameState.TextEntry = false;
        }

        // ---- Spielstand ----

        public void Capture(DesktopSave save)
        {
            foreach (var m in Inbox) save.inbox.Add(new MailSave { id = m.data.id, time = m.time, read = m.read });
            save.opened.AddRange(OpenedFiles);
            foreach (var pair in Marks) save.marks.Add(new MarkSave { file = pair.Key, category = pair.Value });
            save.unlocked.AddRange(UnlockedFolders);
            save.uploaded.AddRange(UploadedAssignments);
            Wallet.Capture(save);
        }

        /// <summary>Ohne Töne, Meldungen und Story-Signale.</summary>
        public void Restore(DesktopSave save)
        {
            Inbox.Clear();
            foreach (var m in save.inbox)
            {
                var data = Array.Find(Story.Mails.mails, x => x.id == m.id);
                if (data != null) Inbox.Add(new InboxMail { data = data, time = m.time, read = m.read });
            }
            OpenedFiles.UnionWith(save.opened);
            foreach (var m in save.marks) Marks[m.file] = m.category;
            UnlockedFolders.UnionWith(save.unlocked);
            UploadedAssignments.UnionWith(save.uploaded);
            Wallet.Restore(save);
            NotifyChanged();
        }

        // ---- Archiv und Mail ----

        public void DeliverMail(string id)
        {
            var data = Array.Find(Story.Mails.mails, m => m.id == id);
            if (data == null || Inbox.Any(m => m.data.id == id)) return;
            Inbox.Insert(0, new InboxMail { data = data, time = Story.TimeString });
            AudioManager.Play("mail", 0.6f);
            HUD.Instance.Toast($"<b>Neue E-Mail</b>\n{data.subject}");
            NotifyChanged();
        }

        public void ReadMail(string id)
        {
            var item = Inbox.Find(m => m.data.id == id);
            if (item == null) return;
            item.read = true;
            NotifyChanged();
            GameEvents.Raise("mailOpened", id);
        }

        bool Shown(string requiredFlag, string hiddenFlag) =>
            (string.IsNullOrEmpty(requiredFlag) || Story.HasFlag(requiredFlag))
            && (string.IsNullOrEmpty(hiddenFlag) || !Story.HasFlag(hiddenFlag));

        public bool IsVisible(FileData file) => Shown(file.requiredFlag, file.hiddenFlag);

        public bool IsVisible(FolderData folder) => Shown(folder.requiredFlag, folder.hiddenFlag);

        /// <summary>Warum ein Ordner auch mit richtigem Passwort noch zu bleibt (sonst null).</summary>
        public string LockReason(FolderData folder) =>
            !string.IsNullOrEmpty(folder.unlockFlag) && !Story.HasFlag(folder.unlockFlag)
                ? "Von der Sitzungsleitung gesperrt. Der Versuch wurde protokolliert."
                : null;

        public FileData FindFile(string id) => Array.Find(Story.Files.files, f => f.id == id);

        public void OpenFile(string id)
        {
            var file = FindFile(id);
            if (file == null || !IsVisible(file)) return;
            viewer.Open(file);
            bool first = OpenedFiles.Add(id);
            if (first) NotifyChanged();
            GameEvents.Raise("fileOpened", id);
        }

        public bool TryUnlock(FolderData folder, string password)
        {
            if (LockReason(folder) != null)
            {
                AudioManager.Play("error", 0.5f);
                return false;
            }
            if (!Array.Exists(folder.password.Split('|'), p => string.Equals(password.Trim(), p, StringComparison.OrdinalIgnoreCase)))
            {
                AudioManager.Play("error", 0.5f);
                GameEvents.Raise("passwordWrong", folder.id);
                return false;
            }
            UnlockedFolders.Add(folder.id);
            Story.SetFlag("unlocked_" + folder.id);
            GameEvents.Raise("folderUnlocked", folder.id);
            NotifyChanged();
            return true;
        }

        public void Mark(string fileId, string category)
        {
            var file = FindFile(fileId);
            if (file == null || !OpenedFiles.Contains(fileId)) return;
            bool isNew = !Marks.ContainsKey(fileId);
            Marks[fileId] = category;
            if (!string.IsNullOrEmpty(file.category) && file.category != category) Story.SetFlag("misfiled");
            NotifyChanged();
            GameEvents.Raise("marked", fileId);
            if (isNew) GameEvents.Raise("markedCount", Marks.Count.ToString());
        }

        public void CompleteUpload(string assignmentId)
        {
            if (!UploadedAssignments.Add(assignmentId)) return;
            NotifyChanged();
            GameEvents.Raise("batchUploaded", assignmentId);
        }
    }
}
