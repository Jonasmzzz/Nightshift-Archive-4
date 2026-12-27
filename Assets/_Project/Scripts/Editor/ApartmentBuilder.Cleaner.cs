using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Haus Waldruh: der Cleaner mit seinem Wegenetz, die Verstecke und die Rekorder zum Speichern.
    /// Alle Maße relativ zu WaldruhOrigin, wie in ApartmentBuilder.Waldruh.cs.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static int hideCount;

        static void Hide(FirstPersonController player, BoxCollider cover, string prompt, Vector3 eye, float yaw, bool low = false)
        {
            var view = Group("Blick", cover.transform);
            view.SetPositionAndRotation(eye, Quaternion.Euler(low ? 2f : 4f, yaw, 0));
            var spot = cover.gameObject.AddComponent<HideSpot>();
            spot.id = "versteck_haus_" + ++hideCount;
            spot.thoughts = new string[0];
            spot.player = player;
            spot.view = view;
            spot.free = true;
            spot.hidePrompt = prompt;
            spot.low = low;
        }

        /// <summary>Schrank an der Wand; "yaw" zeigt, wohin seine Türen schauen.</summary>
        static void Wardrobe(FirstPersonController player, string model, Vector3 at, float yaw)
        {
            var cover = Solid(house, Prop(model, house, at, yaw, 2.1f));
            var bounds = cover.bounds;
            var facing = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float depth = Mathf.Abs(facing.x) > 0.5f ? bounds.extents.x : bounds.extents.z;
            var eye = new Vector3(bounds.center.x, at.y + 1.45f, bounds.center.z) + facing * (depth + 0.03f);
            Hide(player, cover, "Im Schrank verstecken", eye, yaw);
        }

        static void Bed(FirstPersonController player, BoxCollider cover, float yaw)
        {
            var bounds = cover.bounds;
            var facing = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            float depth = Mathf.Abs(facing.x) > 0.5f ? bounds.extents.x : bounds.extents.z;
            var eye = new Vector3(bounds.center.x, bounds.min.y + 0.24f, bounds.center.z) + facing * (depth + 0.03f);
            Hide(player, cover, "Unter das Bett kriechen", eye, yaw, true);
        }

        static void Recorder(Vector3 top)
        {
            var at = top - WaldruhOrigin;
            Slab("Rekordertisch", at.x - 0.25f, at.x + 0.25f, at.y - 0.06f, at.y, at.z - 0.22f, at.z + 0.22f, wrPanel);
            Slab("Fuss", at.x - 0.04f, at.x + 0.04f, at.y - 0.72f, at.y - 0.06f, at.z - 0.04f, at.z + 0.04f, wrPanel, false);
            var model = Prop("portable_cassette_player", house, top, -90, 0.34f);
            var deck = new GameObject("Speicher-Rekorder");
            deck.transform.SetParent(house, true);
            deck.transform.position = BoundsOf(model).center;
            Aim(deck, new Vector3(0.36f, 0.26f, 0.4f));
            deck.AddComponent<SaveRecorder>();
            var lamp = Mat("Waldruh_Rekorderlicht", "#ff5a3c", emission: new Color(3f, 0.5f, 0.25f));
            Box("Laempchen", house, top + new Vector3(0.14f, 0.012f, 0.16f), new Vector3(0.025f, 0.02f, 0.025f), lamp, false, 0.008f);
            Glow(house, top + Vector3.up * 0.3f, "#ff6a48", 0.35f, 1.3f);
        }

        /// <summary>Verstecke und Rekorder. Die Betten kommen aus BuildUpperFloor.</summary>
        static void BuildHidingAndSaving(FirstPersonController player, BoxCollider[] beds, BoxCollider dayBed)
        {
            hideCount = 0;
            Wardrobe(player, "GothicCabinet_01", W(2.42f, 0, 4.65f), -90);    // Empfang
            Wardrobe(player, "GothicCabinet_01", W(-2.42f, 0, 8.5f), 90);    // Flur
            Wardrobe(player, "GothicCabinet_01", W(-8.42f, Cellar, 11.5f), 90); // Keller

            // Speisesaal: hinter dem Kachelofen
            Slab("Kachelofen", -8.5f, -7.5f, 0, 1.9f, 12.4f, 13.15f, wrTiles);
            Slab("Ofensims", -8.56f, -7.44f, 1.9f, 1.98f, 12.34f, 13.21f, wrPanel, false);
            Box("Ofentuer", house, W(-8f, 0.45f, 12.39f), new Vector3(0.34f, 0.3f, 0.03f), black, false, 0.01f);
            var stove = house.GetComponentsInChildren<BoxCollider>().Last(c => c.name == "Kachelofen");
            Hide(player, stove, "Hinter den Ofen", W(-7.42f, 1.15f, 13.4f), 150);

            foreach (var bed in beds) Bed(player, bed, 180);
            Bed(player, dayBed, 90);

            Recorder(W(-2.6f, 0.76f, 4.2f));            // Empfang
            Recorder(W(-8.6f, Cellar + 0.76f, 5.2f));   // Keller
            Recorder(W(-6f, Upper + 0.76f, 2.25f));     // Flur oben
        }

        static void BuildCleaner(FirstPersonController player, Light torch)
        {
            var names = new List<string>();
            var nodes = new List<Vector3>();
            var links = new List<Cleaner.Link>();

            void N(string name, float x, float y, float z)
            {
                names.Add(name);
                nodes.Add(W(x, y, z));
            }

            void L(string a, string b, string requires = "", bool unseen = false) =>
                links.Add(new Cleaner.Link { a = names.IndexOf(a), b = names.IndexOf(b), requires = requires, unseen = unseen });

            void Chain(params string[] path)
            {
                for (int i = 1; i < path.Length; i++) L(path[i - 1], path[i]);
            }

            // Empfang und Flur
            N("entry", 0, 0, 1.2f); N("mid", 0, 0, 3f); N("north", 0.2f, 0, 5.6f); N("arch", 0, 0, 7f);
            N("westdoor", -2.2f, 0, 3f); N("eastdoor", 2.2f, 0, 3f);
            N("hall", 0, 0, 9f); N("hallNorth", -0.5f, 0, 11.5f); N("back", -0.7f, 0, 13.1f);
            N("side", 1f, 0, 7.55f); N("cellarDoor", 2.3f, 0, 7.5f);
            Chain("entry", "mid", "north", "arch", "hall", "hallNorth", "back");
            Chain("westdoor", "mid", "eastdoor");
            Chain("arch", "side", "cellarDoor");

            // Speisesaal
            N("dIn", -3.8f, 0, 3f); N("dSouth", -4.2f, 0, 1.2f); N("dSouthWest", -7.9f, 0, 2.6f); N("dWest", -8.1f, 0, 5.9f);
            N("dMid", -4.5f, 0, 5.9f); N("dDeck", -4.6f, 0, 9f); N("dNorthWest", -7.9f, 0, 10.2f); N("dNorth", -5.4f, 0, 12f);
            Chain("westdoor", "dIn", "dSouth", "dSouthWest", "dWest", "dMid", "dIn");
            Chain("dMid", "dDeck", "dNorth", "dNorthWest", "dWest");
            L("dDeck", "dNorthWest");

            // Küche und Waschraum
            N("kIn", 3.8f, 0, 3f); N("kSouth", 4.6f, 0, 1.4f); N("kSouthEast", 7.2f, 0, 1.6f); N("kNorthEast", 7.2f, 0, 4.8f);
            N("kNorth", 4.5f, 0, 4.8f);
            Chain("eastdoor", "kIn", "kSouth", "kSouthEast", "kNorthEast", "kNorth", "kIn");
            N("wIn", 3.8f, 0, 7.55f); N("wMid", 5.5f, 0, 8.8f); N("wNorthEast", 6.6f, 0, 11.6f); N("wNorth", 4.6f, 0, 11.4f);
            Chain("side", "wIn", "wMid", "wNorthEast", "wNorth", "wMid");

            // Keller
            N("stairTop", 2.3f, 0, 8.6f); N("stairFoot", 2.3f, Cellar, 12.6f); N("cellarFoot", 2.3f, Cellar, 13.35f);
            N("cPass", 0.4f, Cellar, 12.7f); N("cNorth", -3f, Cellar, 11f); N("cNorthWest", -6.2f, Cellar, 11.2f);
            N("cWest", -6f, Cellar, 7f); N("cSouthWest", -6f, Cellar, 3f); N("cSouth", -2f, Cellar, 2.8f); N("cEast", -0.8f, Cellar, 6.6f);
            L("cellarDoor", "stairTop", "kellerOffen");
            Chain("stairTop", "stairFoot", "cellarFoot", "cPass", "cNorth", "cNorthWest", "cWest", "cSouthWest", "cSouth", "cEast", "cPass");

            // Obergeschoss: nach oben kommt er ungesehen (im Empfang steht seine Leiter)
            N("u2", -7.5f, Upper, 3.25f); N("u3", -4.5f, Upper, 3.25f); N("u1", -1.5f, Upper, 3.25f); N("u4", 1.5f, Upper, 3.25f);
            N("u5", 4.5f, Upper, 3.25f);
            Chain("u2", "u3", "u1", "u4", "u5");
            L("north", "u4", "", true);
            foreach (var (door, room, x, z, flag) in new[]
                     {
                         ("u2", "r2", -7.5f, 5.8f, "tuer_2"), ("u3", "r3", -4.5f, 5.8f, "tuer_3"), ("u1", "r1", -1.5f, 5.8f, "tuer_1"),
                         ("u4", "r4", 1.6f, 5.4f, "tuer_4"), ("u5", "r5", 4.5f, 5.8f, "tuer_5")
                     })
            {
                N(room, x, Upper, z);
                L(door, room, flag);
            }

            var group = Group("Cleaner", house);
            var holder = Character(group, Figur.Aussendienst, nodes[0], 0);
            var model = holder.GetChild(0);
            var cleaner = group.gameObject.AddComponent<Cleaner>();
            cleaner.player = player;
            cleaner.figure = holder;
            cleaner.model = model.gameObject;
            cleaner.hips = model.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01");
            cleaner.idle = Motion("m_idle_neutral_01");
            cleaner.walk = Motion("m_walk_neutral");
            cleaner.run = Motion("m_run_fast_01");
            cleaner.torch = torch;
            cleaner.nodes = nodes.ToArray();
            cleaner.links = links.ToArray();
            cleaner.entrance = names.IndexOf("entry");
            cleaner.cellar = names.IndexOf("cellarFoot");
            // Spiegelgang und Regie betritt er nie.
            cleaner.safe = new[]
            {
                Area(-10.8f, -9.05f, -0.2f, 6.4f, 1.8f, 12.2f),
                Area(6.05f, 9.1f, Upper - 0.1f, 6.2f, 0f, 9f)
            };
            // Ein schwacher Schimmer, damit man das Gesicht im Dunkeln ahnt.
            Glow(holder, holder.position + new Vector3(0, 1.65f, 0.45f), "#93a4c8", 0.3f, 1.4f);
        }

        static Bounds Area(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(W(x0, y0, z0), W(x1, y1, z1));
            return bounds;
        }
    }
}
