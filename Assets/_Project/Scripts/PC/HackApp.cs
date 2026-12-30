using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// "Hack-Tool": ein erfundenes Werkzeug des Vorgängers. Man zieht Feld für Feld eine Spur durch ein Netz,
    /// holt die Schlüssel in der richtigen Reihenfolge und erreicht den Ausgang. Die Spur darf sich nicht kreuzen,
    /// und von hinten frisst sich die Rückverfolgung an ihr entlang. Wer erwischt wird, bekommt früher Besuch.
    /// </summary>
    public class HackApp
    {
        public const string Key = "hack";

        readonly DesktopOS os;

        public HackApp(DesktopOS os) => this.os = os;

        public void Open()
        {
            var window = os.OpenWindow(Key, "Hack-Tool", 620, 590, out bool created, UISprites.Key, "#1d6b3a");
            if (created) window.Content.gameObject.AddComponent<HackView>().Build(os);
        }
    }

    public class HackView : MonoBehaviour
    {
        class Target
        {
            public string id, name, text, needs, once;
            public int width, height, length, keys, walls, guards;
            public float grace, step;
        }

        static readonly Target[] Targets =
        {
            new Target { id = "wallet", name = "Wallet eines Bieters",
                text = "Jemand, der bei Vexmoor mitbietet. Er wird es kaum melden. Beute: 120 mBTC, höchstens dreimal.",
                width = 10, height = 7, length = 22, keys = 3, walls = 16, guards = 0, grace = 4f, step = 0.62f },
            new Target { id = "ortung", name = "Sein Telefon", needs = "act2Door",
                text = "Neunzig Sekunden lang verraten dir die Kameras, wo er gerade ist.",
                width = 11, height = 8, length = 28, keys = 3, walls = 20, guards = 1, grace = 3.5f, step = 0.55f },
            new Target { id = "postfach", name = "Kesslers Postfach", needs = "act2", once = "hack_postfach",
                text = "Was schreibt er, wenn du nicht dabei bist?",
                width = 12, height = 8, length = 36, keys = 5, walls = 22, guards = 2, grace = 3.5f, step = 0.5f },
        };

        class Card
        {
            public Target target;
            public RectTransform rect;
            public Button button;
            public TextMeshProUGUI label;
        }

        class Guard
        {
            public Vector2Int at;
            public int direction = 1, x, top, bottom;
        }

        const float Cell = 46f;
        static readonly Color Back = UIFactory.Hex("#020b06");
        static readonly Color Empty = UIFactory.Hex("#0a2113");
        static readonly Color Wall = UIFactory.Hex("#4b5650");
        static readonly Color Trail = UIFactory.Hex("#1fae52");
        static readonly Color Head = UIFactory.Hex("#c9ffd6");
        static readonly Color Traced = UIFactory.Hex("#7a1f1c");
        static readonly Color Tracer = UIFactory.Hex("#ff3b30");
        static readonly Color Ice = UIFactory.Hex("#ff9a2e");
        static readonly Color Green = UIFactory.Hex("#4dff88");
        static readonly Color Dim = UIFactory.Hex("#2f7a4a");

        DesktopOS os;
        GameObject listPage, netPage;
        RectTransform grid;
        TextMeshProUGUI status, head, info;
        readonly List<Card> cards = new List<Card>();

        Target current;
        Image[,] cells;
        TextMeshProUGUI[,] marks;
        bool[,] wall;
        readonly List<Vector2Int> trail = new List<Vector2Int>();
        readonly List<Vector2Int> keys = new List<Vector2Int>();
        readonly List<Guard> guards = new List<Guard>();
        Vector2Int exit;
        int got, traced;
        bool started;
        float grace, freeze, timer, guardTimer;
        static float lockedUntil;
        static bool traceLock;   // gesperrt, weil man erwischt wurde (sonst: nach einem Treffer)

        const int Wallets = 3;   // so viele Bieter lassen sich ausnehmen
        const float Rest = 90f;  // Pause nach jedem gelungenen Zugriff

        int WalletsLeft
        {
            get
            {
                int left = Wallets;
                for (int i = 1; i <= Wallets; i++)
                    if (os.Wallet.Owned.Contains("hack_wallet_" + i)) left--;
                return left;
            }
        }

        public void Build(DesktopOS system)
        {
            os = system;
            var content = (RectTransform)transform;

            var list = UIFactory.Rect("Liste", content).Stretch();
            listPage = list.gameObject;
            status = UIFactory.Text(list, "", 16, PcTheme.Muted, TextAlignmentOptions.Center);
            status.rectTransform.Place(0.5f, 1, 0, -12, 560, 44);
            foreach (var target in Targets)
            {
                var goal = target;
                var card = UIFactory.Panel("Ziel " + goal.id, list, PcTheme.Card, false).Rounded(10);
                var title = PcTheme.Line(card.transform, $"<b>{goal.name}</b>", 18, PcTheme.Text);
                title.rectTransform.Place(0, 1, 16, -10, 400, 26);
                var text = UIFactory.Text(card.transform, goal.text, 14, PcTheme.Muted);
                text.rectTransform.Place(0, 1, 16, -40, 410, 46);
                var button = UIFactory.Button(card.transform, "Angreifen", PcTheme.Button, PcTheme.Text, 16, () => Begin(goal));
                button.name = "Button Angreifen " + goal.id;
                ((RectTransform)button.transform).Place(1, 0.5f, -14, 0, 132, 42);
                cards.Add(new Card
                {
                    target = goal, rect = card.rectTransform, button = button,
                    label = button.GetComponentInChildren<TextMeshProUGUI>()
                });
            }

            var page = UIFactory.Panel("Netz", content, Back, false);
            page.rectTransform.Stretch(4, 4, 0, 0);
            netPage = page.gameObject;
            head = UIFactory.Text(page.transform, "", 17, Green, TextAlignmentOptions.Center);
            head.rectTransform.Place(0.5f, 1, 0, -8, 590, 50);
            grid = UIFactory.Rect("Gitter", page.transform).Place(0.5f, 1, 0, -64, 552, 368);
            info = UIFactory.Text(page.transform, "", 15, Dim, TextAlignmentOptions.Center);
            info.rectTransform.Place(0.5f, 1, 0, -438, 590, 40);
            var quit = UIFactory.Button(page.transform, "Trennen", UIFactory.Hex("#0e3a1f"), Green, 15, Disconnect);
            quit.name = "Button Abbrechen";
            ((RectTransform)quit.transform).Place(0.5f, 0, 0, 8, 150, 34);

            ShowList();
        }

        void ShowList()
        {
            current = null;
            listPage.SetActive(true);
            netPage.SetActive(false);
        }

        /// <summary>Wer erst trennt, wenn die Verfolgung schon läuft, muss genauso warten.</summary>
        void Disconnect()
        {
            Cooldown();
            ShowList();
        }

        void Cooldown()
        {
            if (current != null && traced >= 0) Block(30f, true);
        }

        static void Block(float seconds, bool trace)
        {
            lockedUntil = Mathf.Max(lockedUntil, Time.time + seconds);
            traceLock = trace;
        }

        // Fenster zugemacht zählt wie getrennt.
        void OnDestroy() => Cooldown();

        void Begin(Target target)
        {
            if (Time.time < lockedUntil) return;
            current = target;
            got = 0;
            traced = -1;
            started = false;
            grace = target.grace;
            freeze = timer = guardTimer = 0;
            listPage.SetActive(false);
            netPage.SetActive(true);
            Generate(target);
            BuildGrid(target);
            Draw();
        }

        // ---- Netz erzeugen ----

        static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        /// <summary>
        /// Erst wird ein Weg gewürfelt, der sich nicht kreuzt. Schlüssel und Ausgang liegen auf ihm,
        /// Sperren nur daneben: So ist jedes Netz lösbar.
        /// </summary>
        void Generate(Target t)
        {
            var path = new List<Vector2Int>();
            for (int attempt = 0; attempt < 400 && path.Count < t.length; attempt++)
            {
                path.Clear();
                path.Add(new Vector2Int(0, Random.Range(0, t.height)));
                var last = Vector2Int.right;
                while (path.Count < t.length)
                {
                    var options = new List<Vector2Int>();
                    foreach (var d in Directions)
                    {
                        var next = path[path.Count - 1] + d;
                        if (next.x < 0 || next.y < 0 || next.x >= t.width || next.y >= t.height || path.Contains(next)) continue;
                        options.Add(d);
                        if (d == last) options.Add(d);   // lieber geradeaus, sonst wird es ein Knäuel
                    }
                    if (options.Count == 0) break;
                    last = options[Random.Range(0, options.Count)];
                    path.Add(path[path.Count - 1] + last);
                }
            }

            trail.Clear();
            trail.Add(path[0]);
            exit = path[path.Count - 1];
            keys.Clear();
            for (int i = 1; i <= t.keys; i++) keys.Add(path[i * (path.Count - 1) / (t.keys + 1)]);

            wall = new bool[t.width, t.height];
            var free = new List<Vector2Int>();
            for (int x = 0; x < t.width; x++)
            for (int y = 0; y < t.height; y++)
                if (!path.Contains(new Vector2Int(x, y))) free.Add(new Vector2Int(x, y));
            for (int i = 0; i < t.walls && free.Count > 0; i++)
            {
                int pick = Random.Range(0, free.Count);
                wall[free[pick].x, free[pick].y] = true;
                free.RemoveAt(pick);
            }

            guards.Clear();
            var columns = new List<int>();
            for (int x = 2; x < t.width - 1; x++) columns.Add(x);
            while (guards.Count < t.guards && columns.Count > 0)
            {
                int pick = Random.Range(0, columns.Count), x = columns[pick];
                columns.RemoveAt(pick);
                // Längstes freies Stück der Spalte, ohne Start und Ausgang.
                int best = 0, from = 0, run = 0;
                for (int y = 0; y < t.height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    run = !wall[x, y] && cell != exit && cell != path[0] ? run + 1 : 0;
                    if (run > best) { best = run; from = y - run + 1; }
                }
                if (best < 3) continue;
                guards.Add(new Guard { x = x, top = from, bottom = from + best - 1, at = new Vector2Int(x, from) });
            }
        }

        void BuildGrid(Target t)
        {
            foreach (Transform child in grid) Destroy(child.gameObject);
            cells = new Image[t.width, t.height];
            marks = new TextMeshProUGUI[t.width, t.height];
            float left = (552 - t.width * Cell) * 0.5f, top = (368 - t.height * Cell) * 0.5f;
            for (int x = 0; x < t.width; x++)
            for (int y = 0; y < t.height; y++)
            {
                var spot = new Vector2Int(x, y);
                var cell = UIFactory.Panel($"Feld {x} {y}", grid, Empty).Rounded(5);
                cell.rectTransform.Place(0, 1, left + x * Cell, -top - y * Cell, Cell - 3, Cell - 3);
                var button = cell.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Move(spot - trail[trail.Count - 1]));
                var mark = UIFactory.Text(cell.transform, "", 22, Green, TextAlignmentOptions.Center);
                mark.rectTransform.Stretch();
                mark.fontStyle = FontStyles.Bold;
                cells[x, y] = cell;
                marks[x, y] = mark;
            }
        }

        // ---- Spielen ----

        void Move(Vector2Int direction)
        {
            if (current == null || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1) return;
            var to = trail[trail.Count - 1] + direction;
            if (to.x < 0 || to.y < 0 || to.x >= current.width || to.y >= current.height || wall[to.x, to.y]) return;

            if (trail.Count > 1 && to == trail[trail.Count - 2])
            {
                // Einen Schritt zurück: man kommt der Verfolgung entgegen.
                trail.RemoveAt(trail.Count - 1);
                AudioManager.Play("key", 0.3f);
                if (traced >= trail.Count - 1) Lose();
                else Draw();
                return;
            }
            if (trail.Contains(to)) return;
            int key = keys.IndexOf(to);
            if (key > got || to == exit && got < keys.Count)
            {
                AudioManager.Play("error", 0.25f);
                return;
            }

            started = true;
            trail.Add(to);
            AudioManager.Play("key", 0.3f);
            if (key == got)
            {
                got++;
                freeze = 1.2f;   // ein Schlüssel hält die Verfolgung kurz auf
                AudioManager.Play("coin", 0.5f, 1f + got * 0.08f);
            }
            if (to == exit) Win();
            else if (Caught()) Lose();
            else Draw();
        }

        bool Caught() => guards.Exists(g => g.at == trail[trail.Count - 1]);

        void Win()
        {
            var target = current;
            ShowList();
            AudioManager.Play("coin", 0.7f);
            if (!string.IsNullOrEmpty(target.once)) os.Wallet.Owned.Add(target.once);
            Block(Rest, false);
            if (target.id == "wallet")
            {
                int left = WalletsLeft - 1;
                os.Wallet.Owned.Add("hack_wallet_" + (Wallets - left));
                os.Wallet.Earn(120);
                HUD.Instance.Toast($"<b>Zugriff</b>\n120 mBTC übertragen.\nWallets übrig: {left}");
            }
            else if (target.id == "ortung")
            {
                os.TrackUntil = Time.time + 90f;
                HUD.Instance.Toast("<b>Ortung läuft</b>\nSieh in die Kameras.");
            }
            else os.DeliverMail("kessler_intern");
        }

        void Lose()
        {
            ShowList();
            Block(30f, true);
            AudioManager.Play("error", 0.7f);
            bool coming = Stalker.Instance != null && Stalker.Instance.Hurry();
            HUD.Instance.Think(coming
                ? "Zurückverfolgt. Er weiß, dass ich wach bin. Die Kameras!"
                : "Die Verbindung wurde zurückverfolgt. Lieber kurz warten.", 5f);
        }

        void Draw()
        {
            for (int x = 0; x < current.width; x++)
            for (int y = 0; y < current.height; y++)
            {
                var spot = new Vector2Int(x, y);
                int index = trail.IndexOf(spot), key = keys.IndexOf(spot);
                var color = wall[x, y] ? Wall : Empty;
                string mark = wall[x, y] ? "■" : "·";
                var ink = wall[x, y] ? Back : Dim;
                if (index >= 0)
                {
                    color = index < traced ? Traced : index == traced ? Tracer : index == trail.Count - 1 ? Head : Trail;
                    mark = "";
                }
                if (key >= got && key >= 0)
                {
                    mark = (key + 1).ToString();
                    ink = key == got ? Green : Dim;
                }
                if (spot == exit)
                {
                    mark = "►";
                    ink = got == keys.Count ? Head : Dim;
                }
                if (guards.Exists(g => g.at == spot))
                {
                    color = Ice;
                    mark = "×";
                    ink = Color.black;
                }
                cells[x, y].color = color;
                marks[x, y].text = mark;
                marks[x, y].color = ink;
            }
        }

        void Update()
        {
            if (current == null)
            {
                float wait = lockedUntil - Time.time;
                status.text = wait <= 0 ? "Wer erwischt wird, ist zurückverfolgt."
                    : traceLock ? $"Zurückverfolgt. Neue Verbindung in {Mathf.CeilToInt(wait)} Sekunden."
                    : $"Die Leitung muss abkühlen. Neue Verbindung in {Mathf.CeilToInt(wait)} Sekunden.";

                float y = -64;
                foreach (var card in cards)
                {
                    var target = card.target;
                    bool offered = string.IsNullOrEmpty(target.needs) || os.Story.HasFlag(target.needs);
                    card.rect.gameObject.SetActive(offered);
                    if (!offered) continue;
                    card.rect.Place(0.5f, 1, 0, y, 580, 94);
                    y -= 102;
                    bool done = !string.IsNullOrEmpty(target.once) && os.Wallet.Has(target.once)
                        || target.id == "wallet" && WalletsLeft <= 0;
                    card.button.interactable = !done && wait <= 0;
                    card.label.text = done ? "Erledigt" : "Angreifen";
                }
                return;
            }

            head.text = $"<b>> {current.name.ToUpper()}</b>\nSchlüssel {got}/{keys.Count}" +
                (got == keys.Count ? "   ·   Ausgang offen ►" : $"   ·   als Nächstes die {got + 1}");
            info.text = !started ? "Pfeiltasten oder WASD. Schlüssel der Reihe nach, dann ►.\nSpur nicht kreuzen" + (guards.Count > 0 ? ", Wächter × meiden." : ".")
                : grace > 0 ? $"Rückverfolgung beginnt in {grace:0.0} s"
                : "<color=#ff5a4d>Du wirst zurückverfolgt. Nicht stehen bleiben.</color>";

            // Ist man aufgestanden oder liegt etwas davor, steht auch das Netz still.
            if (!os.Usable(transform)) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(Vector2Int.down);
                else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(Vector2Int.up);
                else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Move(Vector2Int.left);
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Move(Vector2Int.right);
            }
            if (current == null || !started) return;

            bool changed = false;
            guardTimer += Time.deltaTime;
            if (guardTimer >= 0.5f)
            {
                guardTimer = 0;
                foreach (var g in guards)
                {
                    if (g.at.y + g.direction > g.bottom || g.at.y + g.direction < g.top) g.direction = -g.direction;
                    g.at = new Vector2Int(g.x, g.at.y + g.direction);
                }
                if (Caught())
                {
                    Lose();
                    return;
                }
                changed = true;
            }

            if (grace > 0) grace -= Time.deltaTime;
            else if (freeze > 0) freeze -= Time.deltaTime;
            else
            {
                timer += Time.deltaTime;
                float step = current.step * (os.Wallet.Has("woerterbuch") ? 1.45f : 1f);
                if (timer >= step)
                {
                    timer = 0;
                    traced++;
                    if (traced >= trail.Count - 1)
                    {
                        Lose();
                        return;
                    }
                    changed = true;
                }
            }
            if (changed) Draw();
        }
    }
}
