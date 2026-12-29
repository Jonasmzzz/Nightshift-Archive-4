using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Das Smartphone: Kontaktliste, Chatverlauf, verzweigte Gespräche aus chats.json.</summary>
    public class PhoneController : MonoBehaviour
    {
        class Message
        {
            public string text;
            public bool own;
            public string time;
        }

        class Thread
        {
            public ContactData contact;
            public readonly List<Message> messages = new List<Message>();
            public readonly Queue<ConversationData> queue = new Queue<ConversationData>();
            public int unread;
            public bool typing, running;
            public Coroutine routine;
            public ChatReply[] pending;
            public ChatReply choice;
            public int lastActivity;
            public ConversationData conversation;  // läuft gerade
            public ChatNode node;
            public int line;                       // schon angekommene Zeilen des Knotens
        }

        public static PhoneController Instance { get; private set; }

        const float Width = 470, Height = 960;
        const float TopBar = 132, BottomBar = 34;
        // Damit einen das Handy nicht überrollt: Es schreibt immer nur einer, zwischen zwei Kontakten
        // ist kurz Ruhe, und ein Schwung Nachrichten meldet sich nur einmal mit Ton.
        const float QuietBetweenContacts = 8f, SameContactAlert = 20f;

        Thread writing;                // tippt gerade
        Thread lastSender, lastAlerted;
        float lastIncoming = -100f, lastAlert = -100f;

        readonly Dictionary<string, Thread> threads = new Dictionary<string, Thread>();
        readonly HashSet<string> started = new HashSet<string>();
        Thread current;
        RectTransform phone, listView, listContent, chatView, chatContent, chatRoot, replyArea;
        ScrollRect chatScroll;
        TextMeshProUGUI statusTime, statusBattery, title, subtitle, badge;
        Image batteryFill, badgeBack;
        RectTransform avatarSlot;
        Button backButton;
        GraphicRaycaster raycaster;
        // Startbildschirm und die kleinen Apps daneben
        RectTransform header, homeView, appView, appContent, notice;
        RawImage wallpaper;
        TextMeshProUGUI homeClock, homeBadge;
        GameObject homeBadgeBack;
        string app = "home";   // home, messages, calls, notes, weather
        float slide, shake, battery = 74;
        int activity;
        bool dirty, scrollDown;

        public int UnreadCount => threads.Values.Sum(t => t.unread);

        StoryDirector Story => StoryDirector.Instance;

        void Awake() => Instance = this;

        void Start()
        {
            foreach (var contact in Story.Chats.contacts)
                threads[contact.id] = new Thread { contact = contact };
            Build();

            Story.RegisterAction("chat", a => StartConversation(a.id));
            Story.RegisterAction("vibrate", a => Vibrate());
            Story.RegisterAction("cancelChats", a => Cancel(a.id));
            InputRouter.RegisterBack(60, () =>
            {
                if (!GameState.PhoneOpen) return false;
                Close();
                return true;
            });
        }

        // ---- Öffnen / Schließen ----

        public void Open()
        {
            if (GameState.PhoneOpen || GameState.Overlay || GameState.Ended || GameState.Blocked || GameState.Locked || GameState.Scare || GameState.Puzzle) return;
            GameState.PhoneOpen = true;
            CursorControl.Set("phone", true);
            AudioManager.Play("click", 0.6f);

            // Direkt in den Chat mit der neuesten ungelesenen oder unbeantworteten Nachricht, sonst zum Start.
            var waiting = threads.Values.Where(t => t.unread > 0).OrderByDescending(t => t.lastActivity).FirstOrDefault()
                          ?? threads.Values.Where(t => t.pending != null).OrderByDescending(t => t.lastActivity).FirstOrDefault();
            current = waiting;
            app = waiting != null ? "messages" : "home";
            if (current != null) current.unread = 0;
            dirty = scrollDown = true;
            GameEvents.Raise("phoneOpened");
        }

        public void Close()
        {
            if (!GameState.PhoneOpen) return;
            GameState.PhoneOpen = false;
            CursorControl.Set("phone", false);
            AudioManager.Play("click", 0.4f);
        }

        public void Vibrate()
        {
            shake = 0.9f;
            var seatDesk = AudioManager.Instance;
            if (seatDesk != null) seatDesk.PlayAtAnchor("vibrate", "desk");
        }

        // ---- Gespräche ----

        public void StartConversation(string id)
        {
            var conversation = Array.Find(Story.Chats.conversations, c => c.id == id);
            if (conversation == null || !started.Add(id)) return;
            var thread = threads[conversation.contact];
            thread.queue.Enqueue(conversation);
            if (!thread.running) thread.routine = StartCoroutine(Run(thread));
        }

        /// <summary>Bricht offene Gespräche mit einem Kontakt ab (unbeantwortete Fragen verfallen).</summary>
        public void Cancel(string contact)
        {
            if (!threads.TryGetValue(contact, out var t)) return;
            if (t.routine != null) StopCoroutine(t.routine);
            if (writing == t) writing = null;
            t.running = t.typing = false;
            t.queue.Clear();
            t.conversation = null;
            t.node = null;
            t.pending = null;
            t.choice = null;
            dirty = true;
        }

        /// <summary>Wählt eine der angebotenen Antworten (Index ab 0).</summary>
        public void Choose(int index)
        {
            if (current?.pending == null || index < 0 || index >= current.pending.Length || current.choice != null) return;
            current.choice = current.pending[index];
        }

        IEnumerator Run(Thread thread)
        {
            // Der Fortschritt steht vollständig im Thread, damit ein Spielstand mitten im Gespräch weiterläuft.
            thread.running = true;
            while (true)
            {
                var node = thread.node;
                if (node == null)
                {
                    var finished = thread.conversation;
                    if (finished != null)
                    {
                        thread.conversation = null;
                        GameEvents.Raise("chatFinished", finished.id);
                    }
                    if (thread.queue.Count == 0) break;
                    thread.conversation = thread.queue.Dequeue();
                    thread.node = thread.conversation.nodes.Length > 0 ? thread.conversation.nodes[0] : null;
                    thread.line = 0;
                    continue;
                }

                while (thread.line < node.lines.Length)
                {
                    var line = node.lines[thread.line];
                    yield return new WaitForSeconds(0.7f);
                    yield return new WaitUntil(() => MayWrite(thread));
                    if (!Watching(thread)) writing = thread;
                    thread.typing = dirty = scrollDown = true;
                    yield return new WaitForSeconds(line.delay);
                    thread.typing = false;
                    if (writing == thread) writing = null;
                    thread.line++;
                    Receive(thread, line.text);
                }

                if (node.replies.Length == 0)
                {
                    GoTo(thread, node.next);
                    continue;
                }

                thread.choice = null;
                thread.pending = node.replies;
                dirty = scrollDown = true;
                yield return new WaitUntil(() => thread.choice != null);

                var reply = thread.choice;
                thread.pending = null;
                thread.choice = null;
                Add(thread, reply.text, true);
                AudioManager.Play("click", 0.7f);
                GoTo(thread, reply.next);
                if (reply.flags != null)
                    foreach (var flag in reply.flags) Story.SetFlag(flag);
                GameEvents.Raise("chatReply", thread.conversation.id);
                yield return new WaitForSeconds(0.8f);
            }
            thread.running = false;
        }

        static void GoTo(Thread thread, string nodeId)
        {
            thread.node = string.IsNullOrEmpty(nodeId) ? null : Array.Find(thread.conversation.nodes, n => n.id == nodeId);
            thread.line = 0;
        }

        // ---- Spielstand ----

        public void Capture(PhoneSave save)
        {
            save.battery = battery;
            save.activity = activity;
            save.started.AddRange(started);
            foreach (var t in threads.Values)
            {
                var saved = new ThreadSave
                {
                    contact = t.contact.id, unread = t.unread, lastActivity = t.lastActivity,
                    conversation = t.conversation?.id, node = t.node?.id, line = t.line
                };
                foreach (var c in t.queue) saved.queue.Add(c.id);
                foreach (var m in t.messages) saved.messages.Add(new MessageSave { text = m.text, own = m.own, time = m.time });
                save.threads.Add(saved);
            }
        }

        public void Restore(PhoneSave save)
        {
            battery = save.battery;
            activity = save.activity;
            started.UnionWith(save.started);
            ConversationData Find(string id) => Array.Find(Story.Chats.conversations, c => c.id == id);

            foreach (var saved in save.threads)
            {
                if (!threads.TryGetValue(saved.contact, out var t)) continue;
                t.unread = saved.unread;
                t.lastActivity = saved.lastActivity;
                foreach (var m in saved.messages)
                    t.messages.Add(new Message { text = m.text, own = m.own, time = m.time });
                foreach (var id in saved.queue)
                    if (Find(id) != null) t.queue.Enqueue(Find(id));

                t.conversation = Find(saved.conversation);
                if (t.conversation != null)
                {
                    t.node = Array.Find(t.conversation.nodes, n => n.id == saved.node);
                    t.line = saved.line;
                }
                if (t.conversation != null || t.queue.Count > 0) t.routine = StartCoroutine(Run(t));
            }
            dirty = true;
        }

        void Add(Thread thread, string text, bool own)
        {
            thread.messages.Add(new Message { text = text, own = own, time = Story.TimeString });
            thread.lastActivity = ++activity;
            dirty = scrollDown = true;
        }

        /// <summary>Den Chat hat man gerade vor sich.</summary>
        bool Watching(Thread thread) => GameState.PhoneOpen && current == thread;

        /// <summary>Wer im offenen Chat liest, wartet nie. Alle anderen kommen nacheinander dran.</summary>
        bool MayWrite(Thread thread) => Watching(thread)
            || writing == null && (lastSender == thread || Time.time - lastIncoming >= QuietBetweenContacts);

        void Receive(Thread thread, string text)
        {
            Add(thread, text, false);
            lastSender = thread;
            lastIncoming = Time.time;
            if (Watching(thread))
            {
                AudioManager.Play("notify", 0.25f);
                return;
            }
            thread.unread++;
            HUD.Instance.Toast($"<b>{thread.contact.name}</b>\n{text}");

            // Weitere Zeilen desselben Schwungs kommen leise: Der Hinweis oben und die Zahl reichen.
            if (lastAlerted == thread && Time.time - lastAlert < SameContactAlert) return;
            lastAlerted = thread;
            lastAlert = Time.time;
            Vibrate();
            AudioManager.Play("notify", 0.45f);
        }

        // ---- Oberfläche ----

        void Build()
        {
            var canvas = UIFactory.OverlayCanvas("Phone Canvas", 20, transform);
            raycaster = canvas.GetComponent<GraphicRaycaster>();

            var hintCard = UIFactory.Panel("Badge", canvas.transform, new Color(0.05f, 0.065f, 0.09f, 0.9f), false).Rounded(12);
            hintCard.rectTransform.Place(1, 0, -32, 24, 270, 48);
            badgeBack = hintCard;
            badge = UIFactory.Text(hintCard.transform, "", 21, Color.white, TextAlignmentOptions.Center);
            badge.rectTransform.Stretch();

            // Gehäuse: Metallrahmen mit Lichtkante, schwarzer Rand, abgerundetes Display.
            var frame = UIFactory.Panel("Phone", canvas.transform, UIFactory.Hex("#262a33")).Rounded(66);
            phone = frame.rectTransform;
            phone.Place(1, 0, -48, -Height - 40, Width, Height);
            UiFont.Use(frame.gameObject);
            UIFactory.DropShadow(phone, 56, 20, 0.75f);
            foreach (var (side, y, h) in new[] { (1f, 170f, 110f), (0f, 200f, 62f), (0f, 122f, 62f) })
            {
                var key = UIFactory.Panel("Key", phone, UIFactory.Hex("#474d5a"), false).Rounded(3);
                key.rectTransform.Place(side, 0.5f, side > 0 ? 5 : -5, y, 6, h);
            }
            var shine = UIFactory.Panel("Shine", phone, UIFactory.Hex("#6c7484"), false).Rounded(65);
            shine.rectTransform.Stretch(1.5f, 1.5f, 1.5f, 1.5f);
            var bezel = UIFactory.Panel("Bezel", phone, UIFactory.Hex("#040506"), false).Rounded(62);
            bezel.rectTransform.Stretch(4, 4, 4, 4);

            var screen = UIFactory.Panel("Screen", phone, UIFactory.Hex("#0b0f17")).Rounded(50);
            screen.rectTransform.Stretch(14, 14, 14, 14);
            screen.gameObject.AddComponent<Mask>();
            var root = screen.rectTransform;

            var picture = UIFactory.Rect("Wallpaper", root).Stretch();
            wallpaper = picture.gameObject.AddComponent<RawImage>();
            wallpaper.texture = UiArt.Wallpaper("handy");
            wallpaper.color = wallpaper.texture != null ? Color.white : UIFactory.Hex("#16223a");
            wallpaper.raycastTarget = false;

            statusTime = UIFactory.Text(root, "", 19, Color.white, TextAlignmentOptions.MidlineLeft);
            statusTime.rectTransform.Place(0, 1, 34, -10, 100, 28);
            statusTime.fontStyle = FontStyles.Bold;

            var island = UIFactory.Panel("Island", root, Color.black, false).Rounded(15);
            island.rectTransform.Place(0.5f, 1, 0, -10, 112, 30);
            var lens = UIFactory.Panel("Lens", island.transform, UIFactory.Hex("#141c2e"), false);
            lens.sprite = UISprites.Circle;
            lens.rectTransform.Place(1, 0.5f, -10, 0, 13, 13);

            var signal = UIFactory.Icon(root, UISprites.Signal, Color.white, 20);
            signal.rectTransform.Place(1, 1, -128, -14, 20, 20);
            var wifi = UIFactory.Icon(root, UISprites.Wifi, Color.white, 21);
            wifi.rectTransform.Place(1, 1, -104, -14, 21, 21);
            var batteryBody = UIFactory.Panel("Battery", root, new Color(1, 1, 1, 0.3f), false).Rounded(5);
            batteryBody.rectTransform.Place(1, 1, -62, -16, 36, 17);
            batteryFill = UIFactory.Panel("Fill", batteryBody.transform, Color.white, false).Rounded(4);
            batteryFill.rectTransform.Place(0, 0.5f, 2, 0, 32, 13);
            statusBattery = UIFactory.Text(root, "", 15, Color.white, TextAlignmentOptions.MidlineLeft);
            statusBattery.rectTransform.Place(1, 1, -12, -11, 46, 28);

            var head = UIFactory.Panel("Header", root, UIFactory.Hex("#141b29"), false);
            header = head.rectTransform;
            header.Place(0.5f, 1, 0, -48, Width - 28, TopBar - 48);
            var line = UIFactory.Panel("Line", header, new Color(1, 1, 1, 0.07f), false);
            line.rectTransform.Place(0.5f, 0, 0, 0, Width - 28, 1.5f);
            backButton = UIFactory.Button(header, "", new Color(1, 1, 1, 0.001f), Color.white, 24, Back);
            backButton.name = "Button Back";
            ((RectTransform)backButton.transform).Place(0, 0.5f, 8, 0, 44, 56);
            UIFactory.Icon(backButton.transform, UISprites.Back, UIFactory.Hex("#6fb1ff"), 24);

            avatarSlot = UIFactory.Rect("Avatar", header).Place(0, 0.5f, 56, 0, 56, 56);
            title = PcTheme.Line(header, "", 25, Color.white);
            title.fontStyle = FontStyles.Bold;
            subtitle = PcTheme.Line(header, "", 16, UIFactory.Hex("#8d9bb3"));

            BuildHome(root);

            listView = UIFactory.Rect("List", root).Stretch(0, 0, TopBar, BottomBar);
            listContent = UIFactory.ScrollList(listView, out var listRoot, 8, 12);
            listRoot.Stretch();

            chatView = UIFactory.Rect("Chat", root).Stretch(0, 0, TopBar, BottomBar);
            chatContent = UIFactory.ScrollList(chatView, out chatRoot, 10, 14);
            chatScroll = chatRoot.GetComponent<ScrollRect>();
            replyArea = UIFactory.Rect("Replies", chatView);

            appView = UIFactory.Rect("App", root).Stretch(0, 0, TopBar, BottomBar);
            appContent = UIFactory.ScrollList(appView, out var appRoot, 10, 14);
            appRoot.Stretch();

            // Der Strich unten führt zum Startbildschirm.
            var area = UIFactory.Panel("Button Home", root, new Color(1, 1, 1, 0.001f));
            area.rectTransform.Place(0.5f, 0, 0, 0, 240, 32);
            var homeButton = area.gameObject.AddComponent<Button>();
            homeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            homeButton.onClick.AddListener(() => Show("home"));
            var bar = UIFactory.Panel("Home", area.transform, new Color(1, 1, 1, 0.6f), false).Rounded(3);
            bar.rectTransform.Place(0.5f, 0, 0, 10, 150, 6);
        }

        // ---- Apps ----

        /// <summary>Wechselt die App; "home" ist der Startbildschirm.</summary>
        void Show(string name)
        {
            app = name;
            current = null;
            dirty = true;
            AudioManager.Play("click", 0.5f);
        }

        /// <summary>Vom Chat zur Liste, von überall sonst zum Start.</summary>
        void Back()
        {
            if (current != null)
            {
                current = null;
                dirty = true;
            }
            else Show("home");
        }

        void BuildHome(RectTransform root)
        {
            homeView = UIFactory.Rect("Start", root).Stretch(0, 0, 48, BottomBar);

            var date = UIFactory.Text(homeView, "Donnerstag, 24. Dezember", 21, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Center);
            date.rectTransform.Place(0.5f, 1, 0, -54, 420, 30);
            homeClock = UIFactory.Text(homeView, "00:00", 124, Color.white, TextAlignmentOptions.Center);
            homeClock.rectTransform.Place(0.5f, 1, 0, -82, 420, 140);
            var rain = UIFactory.Icon(homeView, UISprites.Rain, new Color(1, 1, 1, 0.85f), 30);
            rain.rectTransform.Place(0.5f, 1, -62, -228, 30, 30);
            var sky = UIFactory.Text(homeView, "3°  ·  Regen", 21, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.MidlineLeft);
            sky.rectTransform.Place(0.5f, 1, 38, -228, 150, 30);

            notice = UIFactory.Rect("Meldung", homeView).Place(0.5f, 1, 0, -300, 406, 96);

            var dock = UIFactory.Panel("Dock", homeView, new Color(0.03f, 0.05f, 0.09f, 0.62f), false).Rounded(34);
            dock.rectTransform.Place(0.5f, 0, 0, 14, 420, 136);
            var badge = App(dock.transform, 0, UISprites.Chat, "#35b36b", "Nachrichten", "messages");
            App(dock.transform, 1, UISprites.Phone, "#3d8fe0", "Telefon", "calls");
            App(dock.transform, 2, UISprites.Note, "#e3a93c", "Notizen", "notes");
            App(dock.transform, 3, UISprites.Rain, "#6b6fd6", "Wetter", "weather");

            var dot = UIFactory.Panel("Zahl", badge, PcTheme.Bad, false);
            dot.sprite = UISprites.Circle;
            dot.rectTransform.Place(1, 1, 8, 8, 28, 28);
            homeBadge = UIFactory.Text(dot.transform, "", 16, Color.white, TextAlignmentOptions.Center);
            homeBadge.rectTransform.Stretch();
            homeBadgeBack = dot.gameObject;
        }

        Transform App(Transform dock, int slot, Sprite icon, string color, string label, string name)
        {
            var holder = UIFactory.Panel("Button " + label, dock, new Color(1, 1, 1, 0.001f));
            holder.rectTransform.Place(0, 0.5f, 10 + slot * 100, 0, 100, 124);
            var button = holder.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => Show(name));
            var tile = PcTheme.Tile(holder.transform, icon, UIFactory.Hex(color), 70);
            tile.rectTransform.Place(0.5f, 1, 0, -12, 70, 70);
            var text = UIFactory.Text(holder.transform, label, 15, Color.white, TextAlignmentOptions.Center);
            text.rectTransform.Place(0.5f, 0, 0, 10, 100, 22);
            button.targetGraphic = tile;
            return tile.transform;
        }

        /// <summary>Die neueste ungelesene Nachricht liegt als Karte auf dem Startbildschirm.</summary>
        void ShowHome()
        {
            UIFactory.Clear(notice);
            int unread = UnreadCount;
            homeBadgeBack.SetActive(unread > 0);
            homeBadge.text = unread.ToString();

            var t = threads.Values.Where(x => x.messages.Count > 0).OrderByDescending(x => x.lastActivity).FirstOrDefault();
            if (t == null) return;
            var last = t.messages[t.messages.Count - 1];
            var card = UIFactory.Button(notice, "", new Color(0.09f, 0.12f, 0.19f, 0.88f), Color.white, 18, () =>
            {
                app = "messages";
                current = t;
                t.unread = 0;
                dirty = scrollDown = true;
            });
            card.name = "Button Meldung";
            card.image.Rounded(22);
            ((RectTransform)card.transform).Stretch();
            var avatar = PcTheme.Avatar(card.transform, t.contact.name, 54);
            avatar.rectTransform.Place(0, 0.5f, 16, 0, 54, 54);
            Card(card.transform, t.contact.name, (last.own ? "Du: " : "") + last.text, last.time, 84);
        }

        static void Card(Transform parent, string name, string detail, string time, float left)
        {
            var head = PcTheme.Line(parent, name, 21, Color.white);
            head.rectTransform.Place(0, 0.5f, left, 15, 220, 28);
            head.fontStyle = FontStyles.Bold;
            var text = PcTheme.Line(parent, detail, 17, UIFactory.Hex("#b3bfd4"));
            text.rectTransform.Place(0, 0.5f, left, -16, 300 - (left - 84), 26);
            var when = UIFactory.Text(parent, time, 14, UIFactory.Hex("#8d9bb3"), TextAlignmentOptions.MidlineRight);
            when.rectTransform.Place(1, 0.5f, -16, 15, 90, 24);
        }

        /// <summary>Eine Zeile mit Symbol, Überschrift und Unterzeile.</summary>
        void Entry(Sprite icon, string color, string name, string detail, string time)
        {
            var row = UIFactory.Panel("Eintrag", appContent, UIFactory.Hex("#161f30"), false).Rounded(16);
            UIFactory.Height(row, 84);
            var tile = PcTheme.Tile(row.transform, icon, UIFactory.Hex(color), 48);
            tile.rectTransform.Place(0, 0.5f, 14, 0, 48, 48);
            Card(row.transform, name, detail, time, 76);
        }

        /// <summary>Ein Zettel mit Überschrift und freiem Text.</summary>
        void Sheet(string heading, string body)
        {
            var sheet = UIFactory.Panel("Zettel", appContent, UIFactory.Hex("#161f30"), false).Rounded(18);
            var layout = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 16, 18);
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var head = UIFactory.Text(sheet.transform, "<b>" + heading + "</b>", 19, UIFactory.Hex("#e3a93c"));
            head.raycastTarget = false;
            UIFactory.Text(sheet.transform, body, 20, PcTheme.Text);
        }

        void ShowApp()
        {
            UIFactory.Clear(appContent);
            if (app == "calls")
            {
                Entry(UISprites.Phone, "#d1564c", "Mama", "Verpasst", "gestern");
                Entry(UISprites.Phone, "#35b36b", "Tobi", "Eingehend  ·  14 Min.", "22:40");
                Entry(UISprites.Phone, "#5b667c", "Hausverwaltung", "Ausgehend  ·  keine Antwort", "Mo.");
            }
            else if (app == "notes")
            {
                string task = HUD.Instance.CurrentObjective;
                Sheet("Heute Nacht", string.IsNullOrEmpty(task) ? "Nichts offen." : task);
                Sheet("Einkaufen", "Kaffee\nNudeln\nMüllbeutel\nBatterien");
                Sheet("Nicht vergessen", "Miete bis 3.1.\nSchicht 00:00 bis 04:00, sonst kein Geld.");
            }
            else
            {
                Sheet("Jetzt", "<size=64>3°</size>\nDauerregen, leichter Wind");
                Entry(UISprites.Rain, "#4a6fb0", "01:00", "Regen  ·  3°", "90 %");
                Entry(UISprites.Rain, "#4a6fb0", "02:00", "Starkregen  ·  2°", "100 %");
                Entry(UISprites.Rain, "#4a6fb0", "03:00", "Regen  ·  2°", "85 %");
                Entry(UISprites.Rain, "#4a6fb0", "04:00", "Nieselregen  ·  1°", "60 %");
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && !GameState.TextEntry && !GameState.Blocked)
            {
                if (KeyBinds.Down(KeyBinds.Bind.Phone))
                {
                    if (GameState.PhoneOpen) Close();
                    else Open();
                }
                if (GameState.PhoneOpen)
                {
                    if (kb.digit1Key.wasPressedThisFrame) Choose(0);
                    if (kb.digit2Key.wasPressedThisFrame) Choose(1);
                    if (kb.digit3Key.wasPressedThisFrame) Choose(2);
                }
            }

            // Einblenden von unten, Vibration als leichtes Zittern.
            slide = Mathf.MoveTowards(slide, GameState.PhoneOpen ? 1 : 0, Time.deltaTime * 3.5f);
            shake = Mathf.Max(0, shake - Time.deltaTime);
            float y = Mathf.Lerp(-Height - 40, 40, Mathf.SmoothStep(0, 1, slide));
            float jitter = shake > 0 ? Mathf.Sin(Time.time * 90f) * 5f : 0;
            phone.anchoredPosition = new Vector2(-48 + jitter, y);
            phone.gameObject.SetActive(slide > 0);
            raycaster.enabled = GameState.PhoneOpen && !GameState.Blocked;

            battery = Mathf.Max(5, battery - Time.deltaTime / 90f);
            statusTime.text = Story.TimeString;
            homeClock.text = Story.TimeString;
            statusBattery.text = $"{(int)battery}%";
            batteryFill.rectTransform.sizeDelta = new Vector2(32f * battery / 100f, 13);

            int unread = UnreadCount;
            bool showBadge = !GameState.PhoneOpen && !GameState.Ended && !GameState.Blocked && unread > 0;
            badgeBack.gameObject.SetActive(showBadge);
            if (showBadge) badge.text = $"<b>{KeyBinds.Name(KeyBinds.Bind.Phone)}</b>  Handy  <color=#6fd0ff>({unread} neu)</color>";
            if (GameState.Ended) Close();

            if (GameState.PhoneOpen && current != null) current.unread = 0;
            // Nur aufbauen, solange das Handy sichtbar ist: TextMeshPro kann in inaktiven Objekten nicht messen.
            if (dirty && phone.gameObject.activeSelf) Refresh();
            if (current != null && current.typing)
                subtitle.text = $"<color=#6fe0b8>schreibt{new string('.', 1 + (int)(Time.time * 3) % 3)}</color>";
        }

        void LateUpdate()
        {
            if (!scrollDown || !phone.gameObject.activeSelf) return;
            scrollDown = false;
            Canvas.ForceUpdateCanvases();
            chatScroll.verticalNormalizedPosition = 0;
        }

        void Refresh()
        {
            dirty = false;
            bool home = app == "home";
            bool inChat = app == "messages" && current != null;
            wallpaper.gameObject.SetActive(home);
            homeView.gameObject.SetActive(home);
            header.gameObject.SetActive(!home);
            listView.gameObject.SetActive(app == "messages" && !inChat);
            chatView.gameObject.SetActive(inChat);
            appView.gameObject.SetActive(!home && app != "messages");
            if (home)
            {
                ShowHome();
                return;
            }

            title.text = inChat ? current.contact.name
                : app == "messages" ? "Nachrichten" : app == "calls" ? "Telefon" : app == "notes" ? "Notizen" : "Wetter";
            title.rectTransform.Place(0, 0.5f, inChat ? 124 : 60, inChat ? 12 : 0, 290, 36);
            title.fontSize = inChat ? 25 : 30;
            subtitle.rectTransform.Place(0, 0.5f, 124, -18, 290, 24);
            subtitle.text = inChat ? "online" : "";
            UIFactory.Clear(avatarSlot);
            if (inChat) PcTheme.Avatar(avatarSlot, current.contact.name, 56);

            if (inChat) ShowChat();
            else if (app == "messages") ShowList();
            else ShowApp();
        }

        void ShowList()
        {
            UIFactory.Clear(listContent);
            foreach (var thread in threads.Values.Where(t => t.messages.Count > 0).OrderByDescending(t => t.lastActivity))
            {
                var t = thread;
                var last = t.messages[t.messages.Count - 1];
                var button = UIFactory.Button(listContent, "", UIFactory.Hex("#182235"), Color.white, 19, () =>
                {
                    current = t;
                    t.unread = 0;
                    dirty = scrollDown = true;
                });
                button.name = "Button " + t.contact.name;
                UIFactory.Height(button, 92);

                var avatar = PcTheme.Avatar(button.transform, t.contact.name, 60);
                avatar.rectTransform.Place(0, 0.5f, 14, 0, 60, 60);
                var name = PcTheme.Line(button.transform, t.contact.name, 22, Color.white);
                name.rectTransform.Place(0, 0.5f, 88, 16, 230, 30);
                name.fontStyle = FontStyles.Bold;
                var preview = PcTheme.Line(button.transform, last.text, 17,
                    UIFactory.Hex(t.unread > 0 ? "#e8edf6" : "#8d9bb3"));
                preview.rectTransform.Place(0, 0.5f, 88, -16, 270, 28);
                var time = UIFactory.Text(button.transform, last.time, 15, UIFactory.Hex("#8d9bb3"),
                    TextAlignmentOptions.MidlineRight);
                time.rectTransform.Place(1, 0.5f, -14, 16, 80, 24);

                if (t.unread == 0) continue;
                var count = UIFactory.Panel("Count", button.transform, UIFactory.Hex("#4c9dff"), false);
                count.sprite = UISprites.Circle;
                count.rectTransform.Place(1, 0.5f, -14, -16, 28, 28);
                var number = UIFactory.Text(count.transform, t.unread.ToString(), 16, Color.white, TextAlignmentOptions.Center);
                number.rectTransform.Stretch();
            }
        }

        void ShowChat()
        {
            UIFactory.Clear(chatContent);
            foreach (var message in current.messages) Bubble(message.text, message.own, message.time);
            if (current.typing) Bubble("…", false, "");

            UIFactory.Clear(replyArea);
            var replies = current.pending;
            float height = replies == null ? 0 : replies.Length * 66 + 14;
            replyArea.anchorMin = Vector2.zero;
            replyArea.anchorMax = new Vector2(1, 0);
            replyArea.pivot = new Vector2(0.5f, 0);
            replyArea.sizeDelta = new Vector2(0, height);
            chatRoot.Stretch(0, 0, 0, height);
            if (replies == null) return;

            for (int i = 0; i < replies.Length; i++)
            {
                int index = i;
                var button = UIFactory.Button(replyArea, "", UIFactory.Hex("#1f3454"), Color.white, 19,
                    () => Choose(index));
                button.name = "Button " + replies[i].text;
                button.image.Rounded(18);
                ((RectTransform)button.transform).Place(0.5f, 1, 0, -8 - i * 66, Width - 56, 60);

                var key = UIFactory.Panel("Key", button.transform, UIFactory.Hex("#4c9dff"), false);
                key.sprite = UISprites.Circle;
                key.rectTransform.Place(0, 0.5f, 12, 0, 30, 30);
                var number = UIFactory.Text(key.transform, (i + 1).ToString(), 17, Color.white, TextAlignmentOptions.Center);
                number.rectTransform.Stretch();

                var label = UIFactory.Text(button.transform, replies[i].text, 19, Color.white, TextAlignmentOptions.MidlineLeft);
                label.rectTransform.Stretch(54, 10, 2, 2);
            }
        }

        void Bubble(string text, bool own, string time)
        {
            var row = UIFactory.Rect("Row", chatContent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = own ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var bubble = UIFactory.Panel("Bubble", row, UIFactory.Hex(own ? "#2f78e8" : "#222b3d"), false).Rounded(20);
            var inner = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            inner.padding = new RectOffset(18, 18, 12, 10);
            inner.childControlWidth = inner.childControlHeight = true;
            inner.childForceExpandHeight = false;

            string tint = own ? "#cfe0ff" : "#8d9bb3";
            string content = string.IsNullOrEmpty(time) ? text : $"{text}\n<size=14><color={tint}>{time}</color></size>";
            var label = UIFactory.Text(bubble.transform, content, 22, Color.white);
            float width = Mathf.Min(340, label.GetPreferredValues(content).x + 40);
            var element = bubble.gameObject.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = Mathf.Max(64, width);
            element.flexibleWidth = 0; // sonst zieht das Layout die Blase auf die volle Breite
        }
    }
}
