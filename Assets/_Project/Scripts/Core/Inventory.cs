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
        public const int Slots = 8;

        public class Item
        {
            public string id, name, icon, color;
        }

        public static readonly Item[] Items =
        {
            new Item { id = "schluessel", name = "Hausschlüssel", icon = "housekey", color = "#b5852f" },
            new Item { id = "kamera", name = "Kamera", icon = "camera", color = "#a8433c" },
            new Item { id = "autoschluessel", name = "Autoschlüssel", icon = "car", color = "#3f86d8" },
            new Item { id = "festplatte", name = "Festplatte", icon = "disk", color = "#3f9d6a" },
            // Haus Waldruh
            new Item { id = "bolzenschneider", name = "Bolzenschneider", icon = "lock", color = "#a8433c" },
            new Item { id = "taschenlampe", name = "Taschenlampe", icon = "signal", color = "#d8b23f" },
            new Item { id = "kellerschluessel", name = "Kellerschlüssel", icon = "key", color = "#8c8f96" },
            new Item { id = "sicherung1", name = "Sicherung", icon = "disk", color = "#c06a3a" },
            new Item { id = "sicherung2", name = "Sicherung", icon = "disk", color = "#c06a3a" },
            new Item { id = "sicherung3", name = "Sicherung", icon = "disk", color = "#c06a3a" },
            new Item { id = "kassette", name = "Kassette", icon = "video", color = "#7a5fc0" },
            new Item { id = "zimmerschluessel", name = "Kleiner Schlüssel", icon = "housekey", color = "#c8a860" },
            // Sendeturm
            new Item { id = "brecheisen", name = "Brecheisen", icon = "lock", color = "#7d8288" },
            new Item { id = "kanister1", name = "Dieselkanister", icon = "disk", color = "#9a2f28" },
            new Item { id = "kanister2", name = "Dieselkanister", icon = "disk", color = "#9a2f28" },
            new Item { id = "band188", name = "Band 188", icon = "video", color = "#7a5fc0" },
            new Item { id = "band199", name = "Band 199", icon = "video", color = "#7a5fc0" },
            new Item { id = "band212", name = "Band 212", icon = "video", color = "#7a5fc0" }
        };

        public static Inventory Instance { get; private set; }

        static readonly Color Idle = new Color(0.05f, 0.065f, 0.09f, 0.72f);
        static readonly Color Active = new Color(0.93f, 0.66f, 0.36f, 0.92f);

        readonly List<string> items = new List<string>();
        string held = "";
        CanvasGroup group;
        TextMeshProUGUI label;
        readonly Image[] boxes = new Image[Slots], icons = new Image[Slots];
        bool dirty = true;

        static Item Find(string id) => Array.Find(Items, x => x.id == id);

        public bool Has(string id) => items.Contains(id);

        public bool Holding(string id) => held == id;

        /// <summary>Auf welcher Taste der Gegenstand liegt (1 bis 8), 0 = nicht dabei.</summary>
        public int SlotOf(string id) => items.IndexOf(id) + 1;

        void Awake()
        {
            Instance = this;
            var canvas = UIFactory.OverlayCanvas("Inventar Canvas", 11, transform).transform;
            var bar = UIFactory.Rect("Leiste", canvas).Place(0.5f, 0, 0, 18, Slots * 70, 96);
            group = bar.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;

            for (int i = 0; i < Slots; i++)
            {
                boxes[i] = UIFactory.Panel("Fach " + (i + 1), bar, Idle, false).Rounded(12);
                boxes[i].rectTransform.Place(0, 0, 4 + i * 70, 0, 62, 62);
                icons[i] = UIFactory.Panel("Symbol", boxes[i].transform, Color.white, false);
                icons[i].rectTransform.Place(0.5f, 0.5f, 0, 0, 38, 38);
                icons[i].preserveAspect = true;
                var number = UIFactory.Text(boxes[i].transform, (i + 1).ToString(), 13, new Color(1, 1, 1, 0.55f),
                    TextAlignmentOptions.TopLeft);
                number.rectTransform.Stretch(6, 0, 3, 0);
            }

            label = UIFactory.Text(bar, "", 18, new Color(0.96f, 0.93f, 0.85f), TextAlignmentOptions.Center);
            label.rectTransform.Place(0.5f, 0, 0, 66, 420, 26);
        }

        public void Add(string id)
        {
            var item = Find(id);
            if (item == null || Has(id) || items.Count >= Slots) return;
            items.Add(id);
            dirty = true;
            AudioManager.Play("keys", 0.35f, 1.3f);
            HUD.Instance.Toast($"<b>Eingesteckt</b>\n{item.name}  ·  Taste {SlotOf(id)}");
        }

        public void Remove(string id)
        {
            if (!items.Remove(id)) return;
            if (held == id) held = "";
            dirty = true;
        }

        /// <summary>Fach wählen; nochmal dasselbe steckt den Gegenstand wieder weg.</summary>
        public void Select(int slot)
        {
            if (slot < 0 || slot >= items.Count) return;
            held = held == items[slot] ? "" : items[slot];
            dirty = true;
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
            dirty = true;
        }

        static bool Free => !GameState.Blocked && !GameState.Ended && !GameState.Locked && !GameState.Seated
                            && !GameState.PhoneOpen && !GameState.Overlay && !GameState.Hidden && !GameState.Driving
                            && !GameState.Scare && !GameState.Puzzle;

        void Update()
        {
            var story = StoryDirector.Instance;
            bool show = Free && items.Count > 0 && story != null && story.Running;
            group.alpha = show ? 1 : 0;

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
                    int now = items.IndexOf(held), count = items.Count + 1;
                    int next = ((now + 1 + (wheel < 0 ? 1 : -1)) % count + count) % count - 1;
                    held = next < 0 ? "" : items[next];
                    dirty = true;
                }
            }

            if (!dirty) return;
            dirty = false;
            for (int i = 0; i < Slots; i++)
            {
                var item = i < items.Count ? Find(items[i]) : null;
                icons[i].enabled = item != null;
                if (item != null) icons[i].sprite = UiArt.Icon(item.icon);
                bool active = item != null && item.id == held;
                boxes[i].color = active ? Active : Idle;
                icons[i].color = item == null ? Color.white : active ? new Color(0.1f, 0.07f, 0.03f) : UIFactory.Hex(item.color);
            }
            var holding = Find(held);
            label.text = holding != null ? holding.name : "";
        }
    }
}
