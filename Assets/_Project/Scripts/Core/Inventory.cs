using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Was man bei sich trägt: eine Leiste unten im Bild, Auswahl mit 1 bis 8 oder dem Mausrad.</summary>
    public class Inventory : MonoBehaviour
    {
        /// <summary>So viele Fächer liegen auf Tasten (1 bis 8).</summary>
        public const int Slots = 8;

        public class Item
        {
            /// <summary>"icon" ist zugleich die Sorte: gleiche Sorten teilen sich ein Fach.</summary>
            public string id, name, icon;
        }

        public static readonly Item[] Items =
        {
            new Item { id = "schluessel", name = "Hausschlüssel", icon = "schluessel" },
            new Item { id = "kamera", name = "Kamera", icon = "kamera" },
            new Item { id = "autoschluessel", name = "Autoschlüssel", icon = "autoschluessel" },
            new Item { id = "festplatte", name = "Festplatte", icon = "festplatte" },
            // Haus Waldruh
            new Item { id = "bolzenschneider", name = "Bolzenschneider", icon = "bolzenschneider" },
            new Item { id = "taschenlampe", name = "Taschenlampe", icon = "taschenlampe" },
            new Item { id = "kellerschluessel", name = "Kellerschlüssel", icon = "kellerschluessel" },
            new Item { id = "sicherung1", name = "Sicherung", icon = "sicherung" },
            new Item { id = "sicherung2", name = "Sicherung", icon = "sicherung" },
            new Item { id = "sicherung3", name = "Sicherung", icon = "sicherung" },
            new Item { id = "kassette", name = "Kassette", icon = "kassette" },
            new Item { id = "zimmerschluessel", name = "Kleiner Schlüssel", icon = "zimmerschluessel" },
            // Sendeturm
            new Item { id = "brecheisen", name = "Brecheisen", icon = "brecheisen" },
            new Item { id = "kanister1", name = "Dieselkanister", icon = "kanister" },
            new Item { id = "kanister2", name = "Dieselkanister", icon = "kanister" },
            new Item { id = "band188", name = "Band 188", icon = "band188" },
            new Item { id = "band199", name = "Band 199", icon = "band199" },
            new Item { id = "band212", name = "Band 212", icon = "band212" },
            // Überfahrt
            new Item { id = "handrad", name = "Handrad", icon = "handrad" },
            // Kino
            new Item { id = "kino_garderobe", name = "Garderobenschlüssel", icon = "kellerschluessel" },
            new Item { id = "kino_unterbuehne", name = "Bühnenschlüssel", icon = "schluessel" },
            new Item { id = "kino_buero", name = "Büroschlüssel", icon = "zimmerschluessel" },
            new Item { id = "rolle_kueche", name = "Filmrolle „Küche“", icon = "filmrolle" },
            new Item { id = "rolle_handys", name = "Filmrolle „Zwei Handys“", icon = "filmrolle" },
            new Item { id = "rolle_platz4", name = "Filmrolle „Platz 4“", icon = "filmrolle" },
            new Item { id = "rolle_bieter", name = "Filmrolle „Die Bieter“", icon = "filmrolle" }
        };

        public static Inventory Instance { get; private set; }

        static readonly Color Rim = new Color(1f, 0.95f, 0.85f, 0.13f);
        static readonly Color RimChosen = new Color(0.96f, 0.68f, 0.34f, 1f);
        static readonly Color Back = new Color(0.11f, 0.125f, 0.16f, 0.88f);
        static readonly Color BackChosen = new Color(0.2f, 0.13f, 0.07f, 0.94f);
        const float Size = 80, Pitch = 88;

        /// <summary>Ein Fach auf dem Schirm.</summary>
        class Box
        {
            public RectTransform root;
            public Image rim, back, icon;
            public TextMeshProUGUI number, count;
            public string kind = "";
            public float born = -10, lift;
        }

        readonly List<string> items = new List<string>();
        readonly List<Box> boxes = new List<Box>();
        string held = "", announce = "";
        CanvasGroup group, nameGroup;
        RectTransform bar, namePlate;
        TextMeshProUGUI label;
        bool dirty = true;
        float changed = -10, announced = -10;

        static Item Find(string id) => Array.Find(Items, x => x.id == id);

        static string Kind(string id) => Find(id)?.icon ?? id;

        /// <summary>Die Fächer in der Reihenfolge, in der die Sorten dazugekommen sind.</summary>
        List<string> Kinds()
        {
            var kinds = new List<string>();
            foreach (var id in items)
                if (!kinds.Contains(Kind(id))) kinds.Add(Kind(id));
            return kinds;
        }

        public bool Has(string id) => items.Contains(id);

        public bool Holding(string id) => held == id;

        /// <summary>Sorte dessen, was gerade in der Hand liegt ("" = nichts).</summary>
        public string HeldKind => held == "" ? "" : Kind(held);

        /// <summary>Man steht frei im Raum und hat die Hände für sich.</summary>
        public static bool HandsFree => Free;

        /// <summary>Auf welcher Taste der Gegenstand liegt (1 bis 8), 0 = nicht dabei.</summary>
        public int SlotOf(string id) => Has(id) ? Kinds().IndexOf(Kind(id)) + 1 : 0;

        void Awake()
        {
            Instance = this;
            var canvas = UIFactory.OverlayCanvas("Inventar Canvas", 11, transform).transform;
            bar = UIFactory.Rect("Leiste", canvas).Place(0.5f, 0, 0, 22, Size, Size);
            group = bar.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;

            namePlate = UIFactory.Rect("Name", bar).Place(0.5f, 0, 0, Size + 18, 240, 32);
            nameGroup = namePlate.gameObject.AddComponent<CanvasGroup>();
            nameGroup.alpha = 0;
            var plate = UIFactory.Panel("Schild", namePlate, new Color(0.045f, 0.055f, 0.075f, 0.88f), false).Rounded(10);
            plate.rectTransform.Stretch();
            label = UIFactory.Text(namePlate, "", 18, new Color(0.97f, 0.93f, 0.85f), TextAlignmentOptions.Center);
            label.rectTransform.Stretch();
        }

        Box NewBox()
        {
            var box = new Box { root = UIFactory.Rect("Fach " + (boxes.Count + 1), bar).Place(0.5f, 0, 0, 0, Size, Size) };
            box.rim = UIFactory.Panel("Rand", box.root, Rim, false).Rounded(15);
            box.rim.rectTransform.Stretch();
            box.back = UIFactory.Panel("Grund", box.root, Back, false).Rounded(13);
            box.back.rectTransform.Stretch(2, 2, 2, 2);
            box.icon = UIFactory.Panel("Bild", box.root, Color.white, false);
            box.icon.rectTransform.Place(0.5f, 0.5f, 0, 0, Size - 10, Size - 10);
            box.icon.preserveAspect = true;
            box.number = UIFactory.Text(box.root, "", 14, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.TopLeft);
            box.number.rectTransform.Stretch(8, 0, 5, 0);
            box.count = UIFactory.Text(box.root, "", 18, new Color(1f, 0.87f, 0.62f), TextAlignmentOptions.BottomRight);
            box.count.rectTransform.Stretch(0, 8, 0, 4);
            box.count.fontStyle = FontStyles.Bold;
            boxes.Add(box);
            return box;
        }

        public void Add(string id)
        {
            var item = Find(id);
            if (item == null || Has(id)) return;
            items.Add(id);
            Touch();
            announce = item.name;
            announced = Time.unscaledTime;
            // Geklirrt wird nur bei Schlüsseln.
            if (item.name.Contains("chlüssel")) AudioManager.Play("keys", 0.35f);
            else AudioManager.Play("click", 0.7f);
            int slot = SlotOf(id);
            // Auch das Fach, das schon da war, hüpft: es ist eins mehr darin.
            if (slot <= boxes.Count) boxes[slot - 1].born = Time.unscaledTime;
            string key = slot <= Slots ? $"  ·  Taste {slot}" : "";
            HUD.Instance.Toast($"<b>Eingesteckt</b>\n{item.name}{key}");
        }

        public void Remove(string id)
        {
            if (!items.Remove(id)) return;
            if (held == id) held = "";
            Touch();
        }

        /// <summary>Fach wählen; nochmal dasselbe steckt den Gegenstand wieder weg.</summary>
        public void Select(int slot)
        {
            var kinds = Kinds();
            if (slot < 0 || slot >= kinds.Count) return;
            held = held != "" && Kind(held) == kinds[slot] ? "" : items.Find(x => Kind(x) == kinds[slot]);
            Touch();
            AudioManager.Play("click", 0.5f);
        }

        public void Capture(WorldSave save)
        {
            save.items.AddRange(items);
            save.held = held;
        }

        public void Restore(WorldSave save)
        {
            items.Clear();
            if (save.items != null) items.AddRange(save.items);
            held = save.held ?? "";
            Touch();
        }

        void Touch()
        {
            dirty = true;
            changed = Time.unscaledTime;
        }

        static bool Free => !GameState.Blocked && !GameState.Ended && !GameState.Locked && !GameState.Seated
                            && !GameState.PhoneOpen && !GameState.Overlay && !GameState.Hidden && !GameState.Driving
                            && !GameState.Scare && !GameState.Puzzle;

        void Update()
        {
            var story = StoryDirector.Instance;
            bool show = Free && items.Count > 0 && story != null && story.Running;

            if (show)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    for (int i = 0; i < Slots; i++)
                        if (kb[Key.Digit1 + i].wasPressedThisFrame) Select(i);
                }
                float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
                if (wheel != 0)
                {
                    // Rundherum, mit "nichts in der Hand" dazwischen.
                    var kinds = Kinds();
                    int now = held == "" ? -1 : kinds.IndexOf(Kind(held)), count = kinds.Count + 1;
                    int next = ((now + 1 + (wheel < 0 ? 1 : -1)) % count + count) % count - 1;
                    held = next < 0 ? "" : items.Find(x => Kind(x) == kinds[next]);
                    Touch();
                }
            }

            if (dirty) Layout();
            Animate(show);
        }

        void Layout()
        {
            dirty = false;
            var kinds = Kinds();
            while (boxes.Count < kinds.Count) NewBox();
            for (int i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i];
                bool used = i < kinds.Count;
                box.root.gameObject.SetActive(used);
                if (!used)
                {
                    box.kind = "";
                    continue;
                }
                if (box.kind != kinds[i])
                {
                    box.kind = kinds[i];
                    box.icon.sprite = UiArt.Item(kinds[i]);
                    box.icon.enabled = box.icon.sprite != null;
                }
                box.root.anchoredPosition = new Vector2((i - (kinds.Count - 1) * 0.5f) * Pitch, box.lift);
                box.number.text = i < Slots ? (i + 1).ToString() : "";
                int many = items.FindAll(x => Kind(x) == kinds[i]).Count;
                box.count.text = many > 1 ? "×" + many : "";
            }
        }

        void Animate(bool show)
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            // Nach ein paar Sekunden ohne Änderung tritt die Leiste zurück.
            float wanted = !show ? 0 : held != "" || now - changed < 4f ? 1f : 0.55f;
            group.alpha = show ? Mathf.MoveTowards(group.alpha, wanted, dt * 4f) : 0;

            float chosenAt = 0;
            foreach (var box in boxes)
            {
                if (box.kind == "") continue;
                bool chosen = held != "" && Kind(held) == box.kind;
                box.lift = Mathf.MoveTowards(box.lift, chosen ? 9f : 0f, dt * 90f);
                var at = box.root.anchoredPosition;
                box.root.anchoredPosition = new Vector2(at.x, box.lift);
                box.rim.color = chosen ? RimChosen : Rim;
                box.back.color = chosen ? BackChosen : Back;
                box.icon.color = chosen ? Color.white : new Color(0.95f, 0.95f, 0.96f);
                float pop = Mathf.Clamp01((now - box.born) / 0.35f);
                box.root.localScale = Vector3.one * ((chosen ? 1.06f : 1f) + (1f - pop) * 0.3f);
                if (chosen) chosenAt = at.x;
            }

            // Der Name steht über dem Fach in der Hand, sonst kurz über dem, was neu ist.
            var holding = Find(held);
            string text = holding != null ? holding.name : now - announced < 2.5f ? announce : "";
            float x = chosenAt;
            if (holding == null && text != "")
            {
                var fresh = Array.Find(Items, item => item.name == announce);
                var box = fresh != null ? boxes.Find(b => b.kind == fresh.icon) : null;
                if (box != null) x = box.root.anchoredPosition.x;
            }
            if (text != "")
            {
                label.text = text;
                namePlate.anchoredPosition = new Vector2(x, Size + 18);
                namePlate.sizeDelta = new Vector2(label.preferredWidth + 34, 32);
            }
            nameGroup.alpha = Mathf.MoveTowards(nameGroup.alpha, text != "" ? 1 : 0, dt * 6f);
        }
    }
}
