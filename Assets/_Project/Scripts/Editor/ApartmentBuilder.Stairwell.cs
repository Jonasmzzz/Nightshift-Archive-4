using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Das Treppenhaus des Mehrfamilienhauses: Etagenflur vor der Wohnungstür (2. OG), Treppe über zwei
    /// Stockwerke, Nische auf der halben Treppe, Hausflur mit Briefkästen und Haustür zur Straße.
    /// Die Wohnung liegt nördlich (+Z), das Treppenhaus südlich der Wohnungstür.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        // Höhen der Etagen
        const float Floor2 = 0f, Floor1 = -2.9f, Ground = Walk, StairTop = 2.9f;
        const float Half2 = (Floor2 + Floor1) * 0.5f, Half1 = (Floor1 + Ground) * 0.5f, Bottom = Street;
        // Tiefe: Flurwand zur Wohnung, Ende der Flure, Ende der Läufe, Rückwand
        const float LandingNorth = -4.15f, LandingSouth = -6.2f, FlightEnd = -8.36f, Back = -9.6f;

        static Material stairWall, stairDado, stairStone, stairWood, stairIron, neighbourPaint, stairGlass, stairBulb, stairButton;
        static readonly List<Light> stairLights = new List<Light>();
        static readonly List<Renderer> stairLamps = new List<Renderer>();

        static void BuildStairwell()
        {
            stairLights.Clear();
            stairLamps.Clear();
            var root = Group("Treppenhaus");

            stairWall = AssetLibrary.Surface("Treppenhaus_Wand", "peeling_painted_wall", 2.6f, "#a8cfd2", 0.5f, 1.1f);
            stairDado = AssetLibrary.Surface("Treppenhaus_Sockel", "painted_concrete", 1.8f, "#8e9ca0", 0.9f, 0.9f);
            stairStone = AssetLibrary.Surface("Treppenhaus_Stein", "terrazzo_tiles", 1.1f, "#9ab4d0", 0.95f, 0.7f);
            stairWood = AssetLibrary.Surface("Treppenhaus_Stufe", "walnut_veneer", 0.9f, "#8a6048", 0.9f, 0.6f);
            stairIron = AssetLibrary.Surface("Treppenhaus_Eisen", "rusty_painted_metal", 0.7f, "#3a3d40", 0.9f, 0.8f);
            neighbourPaint = AssetLibrary.Surface("Nachbartuer", "wood_peeling_paint_weathered", 1.5f, "#d0b29a", 0.6f);
            stairGlass = Mat("Treppenfenster", "#1a2436", 0.9f, emission: new Color(0.05f, 0.08f, 0.15f));
            stairBulb = Mat("Treppenlampe", "#cfc8b4", emission: Color.black);
            stairButton = Mat("Treppentaster", "#ff7a2a", emission: new Color(2.4f, 0.75f, 0.15f));

            BuildStairWalls(Group("Waende", root));
            BuildStairs(Group("Treppe", root));
            BuildLandings(Group("Flure", root));
            BuildNiche(Group("Nische", root));
            BuildHouseEntrance(Group("Hausflur", root));
            BuildCaretaker(Group("Hausmeisterraum", root));
            BuildStairLighting(Group("Treppenlicht", root));
            BuildFacade(Group("Eigenes Haus"));
            BuildStreetAccess(Group("Buergersteig"));
            BuildStairProps(Group("Kram", root));
        }

        // ---- Gegenstände (Modelle von Poly Haven) ----

        /// <summary>Modell mit Unterkante auf "floorPoint", nie größer als "maxSize".</summary>
        static GameObject Prop(string id, Transform parent, Vector3 floorPoint, float yaw, float maxSize = 3f)
        {
            var go = Model(id, parent, floorPoint, yaw);
            var bounds = BoundsOf(go);
            float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (longest > maxSize) go.transform.localScale *= maxSize / longest;
            bounds = BoundsOf(go);
            go.transform.position += floorPoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return go;
        }

        /// <summary>An der Wand: die Mitte des Modells liegt auf "center".</summary>
        static GameObject Mounted(string id, Transform parent, Vector3 center, float yaw, float maxSize)
        {
            var go = Prop(id, parent, center, yaw, maxSize);
            go.transform.position += center - BoundsOf(go).center;
            return go;
        }

        static void BuildStairProps(Transform parent)
        {
            // Dein Stockwerk
            Solid(parent, Prop("wooden_crate_02", parent, new Vector3(3.08f, Floor2, -4.5f), 8, 0.6f));
            Prop("cardboard_box_01", parent, BoundsTop(parent, new Vector3(3.08f, Floor2 + 0.45f, -4.5f)), -12, 0.45f);
            Prop("plastic_broom", parent, new Vector3(3.22f, Floor2, -5.95f), 20, 1.4f);
            Prop("wooden_bucket_01", parent, new Vector3(2.85f, Floor2, -5.95f), 0, 0.4f);
            Mounted("utility_box_01", parent, new Vector3(-1.2f, 1.55f, LandingSouth + 0.09f), 0, 0.55f);
            Mounted("hanging_picture_frame_01", parent, new Vector3(3.37f, 1.65f, -4.45f), -90, 0.6f);
            // Erster Stock: Kinderstiefel bei Nowak, Müll bei Haas
            Prop("rubber_boots", parent, new Vector3(3.05f, Floor1, -4.72f), -70, 0.4f);
            Prop("trashbag", parent, new Vector3(-1.3f, Floor1, -4.5f), 30, 0.7f);
            Prop("trashbag", parent, new Vector3(-1.28f, Floor1, -5.95f), -55, 0.55f);
            Mounted("hanging_picture_frame_01", parent, new Vector3(-1.57f, Floor1 + 1.7f, -4.4f), 90, 0.6f);
            // Hausflur: hier steht etwas, das niemandem im Haus gehört
            Solid(parent, Prop("wheelchair_01", parent, new Vector3(2.75f, Ground, -5.75f), -40, 1.15f));
            Mounted("utility_box_01", parent, new Vector3(2.09f, Ground + 1.5f, 0.3f), -90, 0.6f);
            Prop("street_rat", parent, new Vector3(0.75f, Half1, -9.35f), 110, 0.35f);
            Prop("street_rat", parent, new Vector3(2.05f, Ground, -0.9f), -20, 0.3f);
            Prop("trashbag", parent, new Vector3(0.9f, Ground, 1.75f), 70, 0.65f);

            // Rohre in den Ecken, Kabel unter der Decke
            foreach (var at in new[] { new Vector3(3.33f, Bottom, -6.13f), new Vector3(3.27f, Bottom, -6.13f), new Vector3(-1.54f, Bottom, -4.21f) })
                Rod("Rohr", parent, at, 0.022f, StairTop - Bottom, stairIron, 12);
            Cable(parent, new Vector3(-1.2f, 1.82f, LandingSouth + 0.02f), new Vector3(-1.2f, 2.5f, LandingSouth + 0.02f),
                new Vector3(-0.9f, 2.84f, LandingSouth + 0.05f), new Vector3(1.1f, 2.86f, -5.3f), 0.008f);
        }

        /// <summary>Punkt auf der Kiste, damit der Karton darauf nicht schwebt.</summary>
        static Vector3 BoundsTop(Transform parent, Vector3 fallback)
        {
            var crate = parent.Find("wooden_crate_02");
            return crate == null ? fallback : new Vector3(fallback.x, BoundsOf(crate.gameObject).max.y, fallback.z);
        }

        // ---- Hilfen ----

        /// <summary>Quader zwischen zwei Ecken.</summary>
        static GameObject Block(string name, Transform parent, float x0, float x1, float y0, float y1, float z0, float z1,
            Material material, bool collider = true) =>
            Box(name, parent, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, y1 - y0, z1 - z0), material, collider, 0.004f);

        /// <summary>Beschriftung auf einer Fläche; "facing" zeigt zum Betrachter.</summary>
        static void Sign(Transform parent, string content, Vector3 position, Vector3 facing, float size, Color color)
        {
            var text = new GameObject("Schild " + content).AddComponent<TextMeshPro>();
            text.transform.SetParent(parent, true);
            text.rectTransform.sizeDelta = new Vector2(1.2f, 0.3f);
            text.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-facing));
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
        }

        // ---- Wände ----

        static void BuildStairWalls(Transform parent)
        {
            void Outer(float x0, float x1, float y0, float y1, float z0, float z1) =>
                Block("Wand", parent, x0, x1, y0, y1, z0, z1, stairWall);

            // Wand zwischen Wohnung und Treppenhaus. Unten mit Durchgang zum Hausflur, oben mit der Wohnungstür.
            Outer(-1.75f, 0.6f, Bottom, -0.1f, LandingNorth, LandingNorth + 0.15f);
            Outer(2.2f, 3.55f, Bottom, -0.1f, LandingNorth, LandingNorth + 0.15f);
            Outer(0.6f, 2.2f, Ground + 2.5f, -0.1f, LandingNorth, LandingNorth + 0.15f);
            foreach (var (x0, x1, y0) in new[] { (-1.75f, 0.925f, -0.1f), (1.875f, 3.55f, -0.1f), (0.925f, 1.875f, 2.12f) })
            {
                Outer(x0, x1, y0, StairTop, LandingNorth, LandingNorth + 0.075f);
                // Innenseite im Wohnungsflur
                float left = Mathf.Max(x0, 0.8f), right = Mathf.Min(x1, 2f);
                Block("Wand innen", parent, left, right, Mathf.Max(y0, 0f), 2.6f, LandingNorth + 0.075f, LandingNorth + 0.15f, wall);
            }

            // Flur West, unten mit der Tür zum Hausmeisterraum
            Outer(-1.75f, -1.6f, Bottom, StairTop, LandingSouth, CaretakerDoorSouth);
            Outer(-1.75f, -1.6f, Bottom, StairTop, CaretakerDoorNorth, LandingNorth);
            Outer(-1.75f, -1.6f, Bottom, Ground, CaretakerDoorSouth, CaretakerDoorNorth);
            Outer(-1.75f, -1.6f, Ground + 2.15f, StairTop, CaretakerDoorSouth, CaretakerDoorNorth);
            Outer(3.4f, 3.55f, Bottom, StairTop, LandingSouth, LandingNorth);                    // Flur Ost
            Outer(-1.75f, -0.2f, Bottom, StairTop, LandingSouth - 0.15f, LandingSouth);          // Flur Süd links
            Outer(2.4f, 3.55f, Bottom, StairTop, LandingSouth - 0.15f, LandingSouth);            // Flur Süd rechts
            Outer(2.4f, 2.55f, Bottom, StairTop, Back, LandingSouth - 0.15f);                    // Treppenauge Ost
            // Treppenauge West, mit der Nische auf der halben Treppe
            Outer(-0.35f, -0.2f, Bottom, Half2, Back, LandingSouth - 0.15f);
            Outer(-0.35f, -0.2f, Half2 + 2.2f, StairTop, Back, LandingSouth - 0.15f);
            Outer(-0.35f, -0.2f, Half2, Half2 + 2.2f, -8.6f, LandingSouth - 0.15f);
            Outer(-0.35f, 2.55f, Bottom, StairTop, Back - 0.15f, Back);                          // Rückwand
            Block("Decke", parent, -1.75f, 3.55f, StairTop, StairTop + 0.1f, Back - 0.15f, LandingNorth, ceiling);

            // Ölsockel: unten ein dunklerer Anstrich, wie in alten Treppenhäusern.
            foreach (float y in new[] { Floor2, Floor1, Ground })
            {
                void Dado(float x0, float x1, float z0, float z1) =>
                    Block("Sockel", parent, x0, x1, y, y + 1.15f, z0, z1, stairDado, false);
                if (y > Ground + 0.1f) Dado(-1.6f, -1.588f, LandingSouth, LandingNorth);
                else
                {
                    Dado(-1.6f, -1.588f, LandingSouth, CaretakerDoorSouth);
                    Dado(-1.6f, -1.588f, CaretakerDoorNorth, LandingNorth);
                }
                Dado(3.388f, 3.4f, LandingSouth, LandingNorth);
                Dado(-1.6f, -0.2f, LandingSouth, LandingSouth + 0.012f);
                Dado(2.4f, 3.4f, LandingSouth, LandingSouth + 0.012f);
                Dado(-1.6f, y > Ground + 0.1f ? 0.85f : 0.6f, LandingNorth - 0.012f, LandingNorth);
                Dado(y > Ground + 0.1f ? 1.95f : 2.2f, 3.4f, LandingNorth - 0.012f, LandingNorth);
            }

            // Fenster an der Rückwand, je halbe Treppe eines: fahles Licht von draußen.
            foreach (float y in new[] { Half2 + 1.35f, Half1 + 1.35f })
            {
                Block("Fenster", parent, 0.6f, 1.6f, y - 0.45f, y + 0.45f, Back, Back + 0.01f, stairGlass, false);
                foreach (float x in new[] { 0.6f, 1.1f, 1.6f })
                    Block("Sprosse", parent, x - 0.025f, x + 0.025f, y - 0.47f, y + 0.47f, Back, Back + 0.03f, trim, false);
                foreach (float edge in new[] { y - 0.45f, y, y + 0.45f })
                    Block("Sprosse", parent, 0.58f, 1.62f, edge - 0.025f, edge + 0.025f, Back, Back + 0.03f, trim, false);
                PointLight("Mondlicht", parent, new Vector3(1.1f, y, Back + 0.35f), "#5570a8", 0.3f, 2.8f);
            }
        }

        // ---- Treppe ----

        /// <summary>Ein Treppenlauf von oben (zTop, yTop) nach unten (zBottom, yBottom).</summary>
        static void Flight(Transform parent, float x0, float x1, float zTop, float yTop, float zBottom, float yBottom, float railX)
        {
            const int steps = 8;
            float rise = (yTop - yBottom) / steps, run = (zBottom - zTop) / steps;
            float width = x1 - x0, x = (x0 + x1) * 0.5f;
            for (int i = 0; i < steps; i++)
            {
                float top = yTop - rise * (i + 1), z = zTop + run * (i + 0.5f);
                Box("Stufe", parent, new Vector3(x, top - rise * 0.5f, z), new Vector3(width, rise + 0.02f, Mathf.Abs(run)),
                    stairStone, false, 0.006f);
                Box("Tritt", parent, new Vector3(x, top + 0.008f, z), new Vector3(width, 0.03f, Mathf.Abs(run) + 0.02f),
                    stairStone, false, 0.008f);
                Box("Kante", parent, new Vector3(x, top + 0.014f, zTop + run * (i + 1)), new Vector3(width, 0.022f, 0.035f),
                    stairIron, false, 0.008f);
            }

            var from = new Vector3(x, yTop, zTop);
            var to = new Vector3(x, yBottom, zBottom);
            var along = Quaternion.LookRotation(to - from);
            var up = along * Vector3.up;
            float length = Vector3.Distance(from, to);
            var middle = (from + to) * 0.5f;

            // Unsichtbare Rampe zum Laufen (sonst ruckelt es auf jeder Stufe), darunter die schräge Unterseite.
            var ramp = new GameObject("Rampe").AddComponent<BoxCollider>();
            ramp.transform.SetParent(parent, true);
            ramp.transform.SetPositionAndRotation(middle - Vector3.up * (rise * 0.5f) - up * 0.05f, along);
            ramp.size = new Vector3(width, 0.1f, length);
            Box("Untersicht", parent, middle - Vector3.up * (rise + 0.14f), new Vector3(width, 0.14f, length), stairWall,
                false, 0.004f).transform.rotation = along;

            // Geländer an der Innenseite
            Box("Handlauf", parent, new Vector3(railX, middle.y + 0.92f, middle.z), new Vector3(0.05f, 0.05f, length),
                stairWood, false, 0.024f).transform.rotation = along;
            for (int i = 0; i <= steps; i++)
            {
                var at = Vector3.Lerp(from, to, i / (float)steps);
                Box("Stab", parent, new Vector3(railX, at.y + 0.42f, at.z), new Vector3(0.022f, 1f, 0.022f), stairIron, false, 0.008f);
            }
        }

        static void BuildStairs(Transform parent)
        {
            foreach (var (floor, half, lower) in new[] { (Floor2, Half2, Floor1), (Floor1, Half1, Ground) })
            {
                Flight(parent, 1.2f, 2.4f, LandingSouth, floor, FlightEnd, half, 1.16f);
                Flight(parent, -0.2f, 1f, FlightEnd, half, LandingSouth, lower, 1.04f);
                Block("Podest", parent, -0.2f, 2.4f, half - 0.16f, half, Back, FlightEnd, stairStone);
            }

            // Unsichtbare Trennwand zwischen den Läufen, damit niemand in die Lücke fällt.
            var divider = new GameObject("Trennwand").AddComponent<BoxCollider>();
            divider.transform.SetParent(parent, true);
            divider.transform.position = new Vector3(1.1f, (Bottom + StairTop) * 0.5f, (FlightEnd + LandingSouth) * 0.5f);
            divider.size = new Vector3(0.12f, StairTop - Bottom, LandingSouth - FlightEnd);

            // Zum Dachboden: ein Lauf nach oben hinter einem abgeschlossenen Gitter.
            var attic = Group("Dachboden", parent);
            Flight(attic, -0.2f, 1f, FlightEnd, 1.45f, LandingSouth, Floor2, 1.04f);
            Block("Dachbodentuer", attic, -0.15f, 0.95f, 1.45f, 2.85f, FlightEnd - 0.1f, FlightEnd - 0.04f, neighbourPaint);
            var gate = Group("Gitter", attic);
            for (float x = -0.14f; x < 1f; x += 0.12f)
                Block("Stab", gate, x, x + 0.022f, 0f, 2.15f, LandingSouth - 0.04f, LandingSouth - 0.018f, stairIron, false);
            foreach (float y in new[] { 0.12f, 1.05f, 2.1f })
                Block("Strebe", gate, -0.2f, 1f, y, y + 0.035f, LandingSouth - 0.045f, LandingSouth - 0.012f, stairIron, false);
            Block("Schloss", gate, 0.82f, 0.92f, 1f, 1.14f, LandingSouth - 0.02f, LandingSouth + 0.02f, metal, false);
            var lockArea = gate.gameObject.AddComponent<BoxCollider>();
            lockArea.center = new Vector3(0.4f, 1.1f, LandingSouth - 0.03f);
            lockArea.size = new Vector3(1.2f, 2.2f, 0.06f);
            Inspect(gate, "dachboden", "Gitter ansehen", "Zum Dachboden. Abgeschlossen.",
                "Da oben ist es vollkommen dunkel. Irgendetwas knackt.");
        }

        // ---- Flure ----

        static void BuildLandings(Transform parent)
        {
            Block("Boden 2", parent, -1.6f, 3.4f, Floor2 - 0.16f, Floor2, LandingSouth, LandingNorth, stairStone);
            Block("Schwelle", parent, 0.925f, 1.875f, -0.06f, 0.004f, LandingNorth, -4.02f, stairWood);
            Block("Boden 1", parent, -1.6f, 3.4f, Floor1 - 0.16f, Floor1, LandingSouth, LandingNorth, stairStone);
            Block("Boden 0", parent, -1.6f, 3.4f, Ground - 0.1f, Ground, Back, LandingNorth, stairStone);

            var west = Vector3.right;
            var east = Vector3.left;
            var south = Vector3.back;
            NeighbourDoor(parent, new Vector3(-1.6f, Floor2, -5.2f), west, "YILMAZ", "yilmaz",
                "Yilmaz. Unter der Tür ist kein Licht.", "Ich höre einen Fernseher. Oder jemanden, der leise redet.");
            NeighbourDoor(parent, new Vector3(3.4f, Floor2, -5.2f), east, "BRANDT", "brandt",
                "Frau Brandt. Sie ist über die Feiertage bei ihrer Tochter.", "Hat sich der Spion gerade verdunkelt?");
            NeighbourDoor(parent, new Vector3(-1.6f, Floor1, -5.2f), west, "HAAS", "haas", "Haas. Alles still.");
            NeighbourDoor(parent, new Vector3(3.4f, Floor1, -5.2f), east, "NOWAK", "nowak", "Nowak. Vor der Tür stehen Kinderstiefel.");
            NeighbourDoor(parent, new Vector3(1.4f, Floor1, LandingNorth), south, "SEIDEL", "seidel",
                "Seidel. Wohnt direkt unter mir. Ich habe ihn nie gesehen.");

            // Etagenschilder
            var ink = new Color(0.34f, 0.32f, 0.27f);
            foreach (var (label, y) in new[] { ("2. OG", Floor2), ("1. OG", Floor1), ("EG", Ground) })
                Sign(parent, label, new Vector3(-0.9f, y + 2.2f, LandingSouth + 0.02f), Vector3.forward, 1.6f, ink);

            // Außenseite der eigenen Tür
            foreach (float x in new[] { 0.885f, 1.915f })
                Box("Zarge aussen", parent, new Vector3(x, 1.09f, LandingNorth - 0.012f), new Vector3(0.09f, 2.2f, 0.024f), trim, false, 0.008f);
            Box("Zarge aussen", parent, new Vector3(1.4f, 2.16f, LandingNorth - 0.012f), new Vector3(1.12f, 0.09f, 0.024f), trim, false, 0.008f);
            Box("Klingelschild", parent, new Vector3(2.14f, 1.45f, LandingNorth - 0.012f), new Vector3(0.14f, 0.09f, 0.022f), chrome, false, 0.008f);
            Box("Fussmatte", parent, new Vector3(1.4f, 0.008f, -4.45f), new Vector3(0.7f, 0.014f, 0.42f), rug, false, 0.006f);

            var fuses = Group("Sicherung", parent);
            BuildFuseBox(fuses, new Vector3(-0.75f, 1.5f, LandingSouth + 0.02f), -90f);
            Sign(fuses, "Zähler 2. OG links", new Vector3(-0.75f, 1.82f, LandingSouth + 0.02f), Vector3.forward, 0.55f, ink);

            BuildPram(parent, new Vector3(1.8f, Ground, -7.2f));
            BuildStairCamera(parent);
        }

        /// <summary>Verschlossene Tür einer Nachbarwohnung; "out" zeigt von der Wand weg.</summary>
        static void NeighbourDoor(Transform parent, Vector3 foot, Vector3 facing, string name, string id, params string[] thoughts)
        {
            var door = Group("Tuer " + name, parent);
            door.position = foot;
            var side = Vector3.Cross(Vector3.up, facing);

            void Part(string part, float across, float height, float depth, Vector3 size, Material material)
            {
                var turned = new Vector3(Mathf.Abs(side.x) * size.x + Mathf.Abs(facing.x) * size.z, size.y,
                    Mathf.Abs(side.z) * size.x + Mathf.Abs(facing.z) * size.z);
                Box(part, door, foot + side * across + facing * depth + Vector3.up * height, turned, material, false, 0.006f);
            }

            Part("Blatt", 0, 1.05f, 0.022f, new Vector3(0.95f, 2.1f, 0.04f), neighbourPaint);
            foreach (var (y, h) in new[] { (1.72f, 0.46f), (0.56f, 0.7f) })
            foreach (float column in new[] { -0.2f, 0.2f })
            {
                Part("Fuellung", column, y, 0.047f, new Vector3(0.27f, h - 0.08f, 0.012f), neighbourPaint);
                foreach (float edge in new[] { -0.15f, 0.15f })
                    Part("Leiste", column + edge, y, 0.05f, new Vector3(0.028f, h, 0.022f), neighbourPaint);
                foreach (float edge in new[] { -h * 0.5f, h * 0.5f })
                    Part("Leiste", column, y + edge, 0.05f, new Vector3(0.33f, 0.028f, 0.022f), neighbourPaint);
            }
            Part("Briefschlitz", 0, 1.12f, 0.05f, new Vector3(0.28f, 0.06f, 0.012f), metal);
            Part("Schlitz", 0, 1.12f, 0.058f, new Vector3(0.22f, 0.012f, 0.004f), black);
            Part("Beschlag", 0.39f, 1.0f, 0.05f, new Vector3(0.05f, 0.2f, 0.012f), metal);
            Part("Zylinder", 0.39f, 0.93f, 0.062f, new Vector3(0.022f, 0.022f, 0.014f), chrome);
            foreach (float x in new[] { -0.52f, 0.52f }) Part("Zarge", x, 1.08f, 0.03f, new Vector3(0.09f, 2.16f, 0.06f), trim);
            Part("Zarge", 0, 2.16f, 0.03f, new Vector3(1.13f, 0.09f, 0.06f), trim);
            Part("Klinke", 0.34f, 1.02f, 0.07f, new Vector3(0.13f, 0.024f, 0.03f), chrome);
            Part("Spion", 0, 1.55f, 0.055f, new Vector3(0.04f, 0.04f, 0.015f), chrome);
            Part("Namensschild", 0, 1.38f, 0.052f, new Vector3(0.34f, 0.075f, 0.008f), paper);
            Part("Matte", 0, 0.008f, 0.27f, new Vector3(0.68f, 0.014f, 0.4f), rug);
            Sign(door, name, foot + facing * 0.062f + Vector3.up * 1.38f, facing, 0.45f, new Color(0.08f, 0.07f, 0.06f));

            var area = door.gameObject.AddComponent<BoxCollider>();
            area.center = facing * 0.05f + Vector3.up * 1.1f;
            area.size = new Vector3(Mathf.Abs(side.x) * 0.95f + Mathf.Abs(facing.x) * 0.09f, 2.1f,
                Mathf.Abs(side.z) * 0.95f + Mathf.Abs(facing.z) * 0.09f);
            Inspect(door, id, "Tür " + (name == "HAUSMEISTER" ? "Hausmeister" : name[0] + name.Substring(1).ToLower()) + " ansehen",
                thoughts);
        }

        static void BuildPram(Transform parent, Vector3 at)
        {
            var pram = Group("Kinderwagen", parent);
            var cloth = Mat("Kinderwagen", "#2a3244", 0.15f);
            Box("Wanne", pram, at + new Vector3(0, 0.62f, 0), new Vector3(0.45f, 0.3f, 0.82f), cloth, true, 0.1f);
            Box("Verdeck", pram, at + new Vector3(0, 0.86f, -0.24f), new Vector3(0.44f, 0.24f, 0.34f), cloth, false, 0.12f);
            Box("Griff", pram, at + new Vector3(0, 0.98f, 0.55f), new Vector3(0.46f, 0.03f, 0.03f), stairIron, false, 0.014f);
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                Box("Stange", pram, at + new Vector3(x, 0.74f, 0.47f), new Vector3(0.025f, 0.5f, 0.025f), stairIron, false, 0.01f)
                    .transform.rotation = Quaternion.Euler(22, 0, 0);
                foreach (float z in new[] { -0.28f, 0.28f })
                    Rod("Rad", pram, at + new Vector3(x - 0.02f, 0.14f, z), 0.13f, 0.04f, black).transform.rotation = Quaternion.Euler(0, 0, -90);
            }
        }

        /// <summary>„Bildquelle 3 (Treppenhaus)“: eine Linse in der Ecke, die auf die eigene Tür zeigt.</summary>
        static void BuildStairCamera(Transform parent)
        {
            var root = Group("Treppenkamera", parent);
            var at = new Vector3(-1.5f, 2.55f, -6.08f);
            root.position = at;
            var aim = Quaternion.LookRotation(new Vector3(1.4f, 1.2f, LandingNorth) - at);
            Mounted("security_camera_01", root, at, aim.eulerAngles.y, 0.32f);
            Box("Leuchte", root, at + aim * new Vector3(0.03f, 0.02f, 0.13f), Vector3.one * 0.016f,
                Mat("KameraLed", "#ff3a28", unlit: true), false, 0.003f);
            root.gameObject.AddComponent<BoxCollider>().size = Vector3.one * 0.3f;
            Inspect(root, "treppenkamera", "In die Ecke schauen", "Eine kleine Linse. Mit rotem Punkt. Sie zeigt genau auf meine Tür.",
                "Bildquelle 3.");
        }

        // ---- Nische mit dem Umschlag ----

        static void BuildNiche(Transform parent)
        {
            float y = Half2;
            Block("Boden", parent, -1.35f, -0.2f, y - 0.16f, y, Back, -8.6f, stairStone);
            Block("Decke", parent, -1.35f, -0.35f, y + 2.2f, y + 2.3f, Back, -8.6f, stairWall);
            Block("Wand", parent, -1.5f, -1.35f, y - 0.16f, y + 2.3f, Back - 0.15f, -8.45f, stairWall);
            Block("Wand", parent, -1.35f, -0.35f, y - 0.16f, y + 2.3f, Back - 0.15f, Back, stairWall);
            Block("Wand", parent, -1.35f, -0.35f, y - 0.16f, y + 2.3f, -8.6f, -8.45f, stairWall);
            Model("cardboard_box_01", parent, new Vector3(-1.05f, y, -9.3f), 32);

            // Der Umschlag liegt erst dort, wenn die Geschichte so weit ist.
            var holder = Group("Umschlag", parent);
            var envelope = Group("Brief", holder);
            envelope.position = new Vector3(-0.72f, y + 0.012f, -9.12f);
            var kraft = Mat("Umschlag", "#9a7448", 0.1f);
            Box("Huelle", envelope, envelope.position, new Vector3(0.26f, 0.016f, 0.18f), kraft, false, 0.003f)
                .transform.rotation = Quaternion.Euler(0, 24, 0);
            Box("Zettel", envelope, envelope.position + new Vector3(0.09f, 0.011f, 0.05f), new Vector3(0.12f, 0.003f, 0.09f), paper,
                false, 0.001f).transform.rotation = Quaternion.Euler(0, -12, 0);
            envelope.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.45f, 0.2f, 0.4f);
            Inspect(envelope, "umschlag", "Umschlag ansehen",
                "Darin ein Firmenausweis: Rike Winter, Vexmoor, Platz 4.",
                "Auf der Rückseite, hastig: „Er hat einen Schlüssel. Riegel vor. Immer.“",
                "Und ein Foto von diesem Haus. Mein Fenster ist eingekreist.");
            var show = holder.gameObject.AddComponent<FlagObject>();
            show.flag = "umschlag";
            show.target = envelope.gameObject;
            envelope.gameObject.SetActive(false);
        }

        // ---- Hausflur und Haustür ----

        static void BuildHouseEntrance(Transform parent)
        {
            const float south = LandingNorth, north = 2.34f;
            float top = Ground + 2.6f;
            Block("Boden", parent, 0.6f, 2.2f, Ground - 0.1f, Ground, south, 2.45f, stairStone);
            Block("Decke", parent, 0.6f, 2.2f, top, top + 0.1f, south, north, ceiling);
            Block("Wand West", parent, 0.45f, 0.6f, Ground, top, south + 0.15f, north, stairWall);
            Block("Wand Ost", parent, 2.2f, 2.35f, Ground, top, south + 0.15f, north, stairWall);
            Block("Sockel", parent, 0.6f, 0.612f, Ground, Ground + 1.15f, south + 0.15f, north, stairDado, false);
            Block("Sockel", parent, 2.188f, 2.2f, Ground, Ground + 1.15f, south + 0.15f, north, stairDado, false);
            foreach (var (x0, x1) in new[] { (0.6f, 0.85f), (1.95f, 2.2f) })
                Block("Stirnwand", parent, x0, x1, Ground, top, north - 0.06f, north + 0.02f, stairWall);
            Block("Sturz", parent, 0.85f, 1.95f, Ground + 2.3f, top, north - 0.06f, north + 0.02f, stairWall);

            // Briefkästen
            var boxes = Group("Briefkaesten", parent);
            var tin = Mat("Briefkasten", "#43474f", 0.6f, metallic: 0.65f);
            var names = new[] { "Yilmaz", "Brandt", "Haas", "Nowak", "Seidel", "Winter", "Kurz", "—" };
            for (int i = 0; i < names.Length; i++)
            {
                var at = new Vector3(0.68f, Ground + 1.5f - i / 4 * 0.24f, -1.9f + i % 4 * 0.34f);
                Block("Fach", boxes, at.x - 0.08f, at.x, at.y - 0.11f, at.y + 0.11f, at.z - 0.16f, at.z + 0.16f, tin, false);
                Block("Schlitz", boxes, at.x, at.x + 0.004f, at.y + 0.04f, at.y + 0.055f, at.z - 0.11f, at.z + 0.11f, black, false);
                Sign(boxes, names[i], at + new Vector3(0.006f, -0.045f, 0), Vector3.right, 0.35f, new Color(0.05f, 0.05f, 0.05f));
            }
            var area = boxes.gameObject.AddComponent<BoxCollider>();
            area.center = new Vector3(0.66f, Ground + 1.38f, -1.39f);
            area.size = new Vector3(0.12f, 0.5f, 1.4f);
            Inspect(boxes, "briefkasten", "Briefkästen ansehen", "Meiner ist leer.",
                "An einem steht noch „Winter“. Ein Haus weiter wohnt niemand mit dem Namen. Hier auch nicht.");

            // Haustür: Angel rechts, geht nach innen auf.
            var hinge = Group("Haustuer", parent);
            hinge.position = new Vector3(1.95f, Ground, 2.3f);
            var paint = AssetLibrary.Surface("Haustuer", "wood_peeling_paint_weathered", 1.4f, "#b89478", 0.7f);
            var slab = Block("Blatt", hinge, 0.855f, 1.945f, Ground + 0.01f, Ground + 2.29f, 2.27f, 2.33f, paint);
            var pane = Mat("Haustuerglas", "#0b111c", 0.92f, emission: new Color(0.008f, 0.014f, 0.03f));
            Block("Glas", hinge, 1.05f, 1.75f, Ground + 1.35f, Ground + 2.05f, 2.262f, 2.338f, pane, false);
            Block("Sprosse", hinge, 1.385f, 1.415f, Ground + 1.35f, Ground + 2.05f, 2.25f, 2.35f, paint, false);
            Block("Sprosse", hinge, 1.05f, 1.75f, Ground + 1.685f, Ground + 1.715f, 2.25f, 2.35f, paint, false);
            foreach (float z in new[] { 2.255f, 2.345f })
                Block("Griff", hinge, 0.95f, 1.02f, Ground + 0.98f, Ground + 1.16f, z - 0.012f, z + 0.012f, chrome, false);
            var swing = hinge.gameObject.AddComponent<DoorSwing>();
            swing.openAngle = -92f;
            swing.blocker = slab.GetComponent<Collider>();
            slab.AddComponent<HouseDoor>().swing = swing;
            Block("Notausgang", parent, 1.2f, 1.6f, Ground + 2.36f, Ground + 2.48f, north - 0.085f, north - 0.06f,
                Mat("Notausgang", "#103a1c", emission: new Color(0.1f, 0.9f, 0.35f)), false);
            PointLight("Notlicht", parent, new Vector3(1.4f, Ground + 2.3f, 1.9f), "#6dd18a", 0.3f, 2.6f);
        }

        // ---- Licht ----

        static void BuildStairLighting(Transform parent)
        {
            void Ceiling(Vector3 at, float intensity, float range, bool shadows)
            {
                var lamp = Rod("Lampe", parent, at + Vector3.up * 0.02f, 0.042f, 0.09f, stairBulb, 16);
                var cage = Prop("caged_hanging_light", parent, at + Vector3.down * 0.06f, 0, 0.42f);
                foreach (var part in cage.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
                lamp.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                stairLamps.Add(lamp.GetComponent<Renderer>());
                // Scheinwerfer nach unten: so leuchtet nichts durch die Decke nach oben.
                var light = SpotLight("Licht", parent, at, new Vector3(90, 0, 0), "#ffcf94", intensity, range, 165, shadows);
                light.innerSpotAngle = 100;
                light.enabled = false;
                stairLights.Add(light);
            }

            Ceiling(new Vector3(1.1f, Floor2 + 2.65f, -5.3f), 3.4f, 5f, true);
            Ceiling(new Vector3(1.1f, Floor1 + 2.62f, -5.3f), 3.0f, 4.5f, false);
            Ceiling(new Vector3(1.1f, Ground + 2.62f, -5.3f), 3.0f, 4.5f, false);
            Ceiling(new Vector3(1.4f, Ground + 2.5f, -0.6f), 2.4f, 5f, false);
            // Funzeln auf den halben Treppen
            foreach (float y in new[] { Half2, Half1 })
            {
                var light = PointLight("Licht halbe Treppe", parent, new Vector3(1.1f, y + 2.1f, -9.1f), "#ffcf94", 0.9f, 3.2f);
                light.enabled = false;
                stairLights.Add(light);
            }

            void Button(Vector3 at, Vector3 facing)
            {
                var side = new Vector3(Mathf.Abs(facing.z), 0, Mathf.Abs(facing.x));
                var button = Group("Taster", parent);
                Box("Dose", button, at, side * 0.085f + Vector3.up * 0.085f + new Vector3(Mathf.Abs(facing.x), 0, Mathf.Abs(facing.z)) * 0.02f,
                    trim, false, 0.008f);
                Box("Glimmen", button, at + facing * 0.014f, Vector3.one * 0.022f, stairButton, false, 0.01f);
                var area = button.gameObject.AddComponent<BoxCollider>();
                area.center = at;
                area.size = Vector3.one * 0.18f;
                button.gameObject.AddComponent<StairSwitch>();
            }

            foreach (float y in new[] { Floor2, Floor1, Ground })
                Button(new Vector3(0.5f, y + 1.15f, LandingNorth - 0.012f), Vector3.back);
            Button(new Vector3(-0.35f, Floor2 + 1.15f, LandingSouth + 0.012f), Vector3.forward);
            Button(new Vector3(2.188f, Ground + 1.15f, 1.6f), Vector3.left);

            var timer = parent.gameObject.AddComponent<StairLight>();
            timer.lights = stairLights.ToArray();
            timer.lamps = stairLamps.ToArray();
            timer.doorShimmer = GameObject.Find("Tuerschimmer").GetComponent<Light>();
            timer.doorGap = GameObject.Find("Lichtspalt").GetComponent<Renderer>();
        }

        // ---- Das eigene Haus von außen ----

        static void BuildFacade(Transform parent)
        {
            var plaster = AssetLibrary.Surface("Aussen_EigenesHaus", "red_brick_plaster_patch_02", 2.6f, "#8d7f74", 0.45f, 1.1f);
            const float z0 = 2.36f, z1 = 2.46f, top = 5.8f;
            void Piece(float x0, float x1, float y0, float y1) => Block("Fassade", parent, x0, x1, y0, y1, z0, z1, plaster, false);

            Piece(-27f, -1.75f, Street, top);
            Piece(-1.75f, 0.85f, Street, 0.7f);
            Piece(-1.75f, 0.85f, 2.45f, top);
            Piece(0.85f, 1.15f, Ground + 2.3f, 0.7f);
            Piece(0.85f, 1.15f, 2.45f, top);
            Piece(1.15f, 1.95f, Ground + 2.3f, top);
            Piece(1.95f, 27f, Street, top);

            // Dunkle Fenster der Nachbarn
            var glass = Mat("Aussen_EigenesGlas", "#0a101e", 0.93f, metallic: 0.35f);
            foreach (float y in new[] { Floor1 + 1.55f, 1.55f, 4.3f })
            foreach (float x in new[] { -10.4f, -7.6f, -4.6f, 3.6f, 6.4f, 9.4f })
            {
                Block("Glas", parent, x - 0.65f, x + 0.65f, y - 0.65f, y + 0.65f, z1, z1 + 0.012f, glass, false);
                foreach (float fx in new[] { x - 0.65f, x, x + 0.65f })
                    Block("Rahmen", parent, fx - 0.035f, fx + 0.035f, y - 0.68f, y + 0.68f, z1, z1 + 0.04f, trim, false);
                foreach (float fy in new[] { y - 0.65f, y + 0.65f })
                    Block("Rahmen", parent, x - 0.68f, x + 0.68f, fy - 0.035f, fy + 0.035f, z1, z1 + 0.05f, trim, false);
            }
            // Türumrahmung und Hausnummer
            foreach (float x in new[] { 0.79f, 2.01f })
                Block("Zarge", parent, x - 0.06f, x + 0.06f, Ground, Ground + 2.36f, z1, z1 + 0.05f, trim, false);
            Block("Zarge", parent, 0.73f, 2.07f, Ground + 2.3f, Ground + 2.42f, z1, z1 + 0.05f, trim, false);
            Sign(parent, "17", new Vector3(2.35f, Ground + 1.9f, z1 + 0.015f), Vector3.forward, 2.4f, new Color(0.6f, 0.62f, 0.66f));
        }

        /// <summary>Boden und unsichtbare Grenzen vor der Haustür; wer die Straße erreicht, ist entkommen.</summary>
        static void BuildStreetAccess(Transform parent)
        {
            void Barrier(string name, float x0, float x1, float y0, float y1, float z0, float z1)
            {
                var box = new GameObject(name).AddComponent<BoxCollider>();
                box.transform.SetParent(parent, true);
                box.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
                box.size = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            }

            Barrier("Gehweg", -5f, 8f, Ground - 0.2f, Ground, 2.4f, 4f);
            Barrier("Fahrbahn", -5f, 8f, Street - 0.2f, Street, 4f, 7f);
            Barrier("Grenze Haus links", -5f, 0.85f, Ground, Ground + 3f, 2.34f, 2.46f);
            Barrier("Grenze Haus rechts", 1.95f, 8f, Ground, Ground + 3f, 2.34f, 2.46f);
            Barrier("Grenze West", -5.2f, -5f, Street, Street + 3f, 2.4f, 7f);
            Barrier("Grenze Ost", 8f, 8.2f, Street, Street + 3f, 2.4f, 7f);
            Barrier("Grenze Strasse", -5f, 8f, Street, Street + 3f, 7f, 7.2f);
            Barrier("Laternenmast", 2.4f, 2.6f, Ground, Ground + 3f, 3.55f, 3.75f);
        }

        /// <summary>Bereiche, in denen die Geschichte merkt, wo man steht (braucht den Spieler).</summary>
        static void BuildZones(Transform player)
        {
            var root = Group("Bereiche");
            PlayerZone Zone(string name, string flag, params Bounds[] areas)
            {
                var zone = Group(name, root).gameObject.AddComponent<PlayerZone>();
                zone.player = player;
                zone.flag = flag;
                zone.areas = areas;
                return zone;
            }

            Bounds Area(float x0, float x1, float y0, float y1, float z0, float z1)
            {
                var bounds = new Bounds();
                bounds.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
                return bounds;
            }

            Zone("Im Treppenhaus", "imTreppenhaus",
                Area(-1.8f, 3.6f, Bottom - 0.5f, StairTop, Back - 0.3f, -4.12f),
                Area(0.4f, 2.4f, Bottom - 0.5f, -2.9f, -4.12f, 2.4f));

            var street = Zone("Auf der Strasse", "fled", Area(-5.2f, 8.2f, Street - 1f, Street + 3f, 3.6f, 8f));
            street.requires = "act4";
            street.signal = "flee";
            street.stays = true;

            var near = Zone("Bei ihm", "manClose", new Bounds(StairManSpot + Vector3.up * 0.9f, new Vector3(1.5f, 2f, 1.5f)));
            near.requires = "manOnStairs";
        }

        static readonly Vector3 StairManSpot = new Vector3(1.75f, Half2, -9.1f);

        /// <summary>Er auf der halben Treppe: erscheint nur, wenn die Geschichte es will, und nie vor den Augen.</summary>
        static void BuildStairMan()
        {
            var man = Character(null, Figur.Aussendienst, StairManSpot, 0);
            man.name = "Mann auf der Treppe";
            Breathe(man, 12);
            var appears = man.gameObject.AddComponent<AppearsUnseen>();
            appears.flag = "manOnStairs";
        }
    }
}
