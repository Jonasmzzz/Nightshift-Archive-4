using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Fotos der Marktseiten im "Darknet": Angebote auf Tischen und Gestalten vor der Wand, mit derselben
    /// billigen Kamera wie die Tatortfotos. Alles erfunden.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static void ShootMarket(System.Action<string, Texture2D> add)
        {
            add("markt_niere", ShootCooler());
            add("markt_glas", ShootJars());
            add("markt_flaschen", ShootBottles());
            add("markt_tee", ShootMug());
            add("markt_los11", ShootLot(Figur.Brandt, "11", 41, "14.12.  04:02"));
            add("markt_los12", ShootLot(Figur.Demir, "12", 42, "19.12.  03:37"));
            add("markt_los13", ShootLot(Figur.Verfolger, "13", 43, "24.12.  02:19"));
            add("markt_werkzeug", ShootKit());
            add("markt_bestellung", ShootParcel());
        }

        // ================= Bausteine =================

        /// <summary>Unregelmäßiger Klumpen: eine verbeulte, auf Wunsch gekrümmte Kugel.</summary>
        static GameObject Lump(Transform parent, string name, Vector3 at, Vector3 radius, Material material, int seed,
            float rough = 0.14f, float bend = 0)
        {
            const int rows = 18, columns = 28;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float v = y / (float)rows * Mathf.PI, u = x / (float)columns * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(v) * Mathf.Cos(u), -Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u));
                float bump = 1f + (Mathf.PerlinNoise(d.x * 2.3f + d.y * 1.7f + seed * 3.1f, d.z * 2.3f - d.y + seed) - 0.5f) * rough * 4f;
                var p = Vector3.Scale(d, radius) * bump;
                p.z += bend * (p.x * p.x) / Mathf.Max(0.0001f, radius.x);
                vertices.Add(p);
                uvs.Add(new Vector2(x / (float)columns, y / (float)rows));
            }
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                int i = y * (columns + 1) + x;
                triangles.AddRange(new[] { i, i + columns + 1, i + columns + 2, i, i + columns + 2, i + 1 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return Shape(name, parent, at, MeshFactory.Save(mesh), material);
        }

        static Material Glass(string name, Color colour)
        {
            var m = Mat(name, "#ffffff", 0.96f, transparent: true);
            m.SetColor("_BaseColor", colour);
            return m;
        }

        /// <summary>Tischfläche mit Dreck; darauf werden die Angebote fotografiert.</summary>
        static Transform Table(Material top, int seed)
        {
            var set = Group("Tatort");
            var o = CrimeOrigin;
            Box("Tisch", set, o + new Vector3(0, -0.05f, 0), new Vector3(2.6f, 0.1f, 1.8f), top, false);
            var random = new System.Random(seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 6; i++)
                OnFloor(set, "dreck", o + new Vector3(Next(-0.8f, 0.8f), 0, Next(-0.5f, 0.6f)), Next(0.4f, 0.9f), Next(0, 360),
                    0.001f + i * 0.0002f, 0.3f);
            return set;
        }

        static void Label(Transform set, string texture, Vector3 at, Vector2 size, Quaternion rotation) =>
            Decal(set, texture, at, size, rotation, 0.15f);

        // ================= Aufnahmen =================

        static Texture2D ShootCooler()
        {
            var set = Table(kRust, 51);
            var o = CrimeOrigin;
            var plastic = Mat("Markt_Box", "#aab6bd", 0.55f);
            void Wall(Vector3 centre, Vector3 size) => Box("Box", set, o + centre, size, plastic, false, 0.015f);
            Wall(new Vector3(0, 0.012f, 0), new Vector3(0.62f, 0.024f, 0.4f));
            Wall(new Vector3(0, 0.1f, 0.21f), new Vector3(0.66f, 0.2f, 0.03f));
            Wall(new Vector3(0, 0.1f, -0.21f), new Vector3(0.66f, 0.2f, 0.03f));
            Wall(new Vector3(-0.32f, 0.1f, 0), new Vector3(0.03f, 0.2f, 0.42f));
            Wall(new Vector3(0.32f, 0.1f, 0), new Vector3(0.03f, 0.2f, 0.42f));
            Box("Deckel", set, o + new Vector3(0.62f, 0.03f, 0.1f), new Vector3(0.64f, 0.05f, 0.42f), plastic, false, 0.02f)
                .transform.rotation = Quaternion.Euler(0, 24, 0);

            var ice = Glass("Markt_Eis", new Color(0.75f, 0.86f, 0.95f, 0.45f));
            var random = new System.Random(7);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 110; i++)
                Box("Eis", set, o + new Vector3(Next(-0.28f, 0.28f), Next(0.035f, 0.1f), Next(-0.18f, 0.18f)),
                    Vector3.one * Next(0.03f, 0.055f), ice, false, 0.01f).transform.rotation = Quaternion.Euler(Next(0, 90), Next(0, 90), Next(0, 90));

            var bag = Glass("Markt_Beutel", new Color(0.8f, 0.85f, 0.9f, 0.07f));
            var organ = Mat("Markt_Organ", "#6e1a1c", 0.72f);
            foreach (var (x, seed, turn) in new[] { (-0.13f, 2, 20f), (0.13f, 5, -35f) })
            {
                var at = o + new Vector3(x, 0.145f, seed == 2 ? 0.01f : -0.02f);
                var kidney = Lump(set, "Niere", at, new Vector3(0.095f, 0.042f, 0.055f), organ, seed, 0.06f, 0.5f);
                kidney.transform.rotation = Quaternion.Euler(0, turn, 0);
                Shape("Gefaess", set, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(at, at + new Vector3(0.02f, 0.02f, -0.06f),
                    at + new Vector3(0.07f, 0, -0.07f), at + new Vector3(0.08f, -0.02f, -0.12f), 10), 0.008f), kGore);
                Lump(set, "Beutel", at, new Vector3(0.135f, 0.062f, 0.11f), bag, seed + 9, 0.09f).transform.rotation = Quaternion.Euler(0, turn, 0);
            }
            OnFloor(set, "blut_lache", o + new Vector3(0, 0, 0), 0.34f, 40, 0.03f);
            OnFloor(set, "blut_spritzer", o + new Vector3(-0.45f, 0, -0.15f), 0.7f, 130, 0.006f);
            OnFloor(set, "blut_hand", o + new Vector3(0.5f, 0.05f, 0.1f), 0.2f, -30, 0.012f);
            Label(set, "karte_12", o + new Vector3(-0.47f, 0.008f, 0.16f), new Vector2(0.17f, 0.13f), Quaternion.Euler(90, -18, 0));
            Cleaver(set, o + new Vector3(-0.48f, 0.008f, -0.18f), 70);

            return Blitz("markt_niere", set, o + new Vector3(0.12f, 0.85f, -0.66f), o + new Vector3(0.02f, 0.08f, 0), 52, "22.12.  03:05",
                roll: -8, shake: new Vector2(1.6f, 0.8f), power: 0.75f);
        }

        static Texture2D ShootJars()
        {
            var set = Table(kRust, 52);
            var o = CrimeOrigin;
            var glass = Glass("Markt_Glas", new Color(0.8f, 0.9f, 0.85f, 0.06f));
            var liquid = Glass("Markt_Lake", new Color(0.55f, 0.48f, 0.2f, 0.09f));
            var random = new System.Random(8);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            void Jar(Vector3 at, float radius, float height)
            {
                Rod("Lake", set, at + Vector3.up * 0.006f, radius * 0.93f, height * 0.82f, liquid);
                Rod("Glas", set, at, radius, height, glass);
                Rod("Deckel", set, at + Vector3.up * height, radius * 1.04f, 0.025f, kIron);
            }

            var heart = o + new Vector3(-0.17f, 0.12f, 0.02f);
            Lump(set, "Herz", heart, new Vector3(0.068f, 0.086f, 0.062f), Mat("Markt_Organ", "#6e1a1c", 0.72f), 4, 0.13f);
            foreach (var (x, z) in new[] { (-0.02f, 0.01f), (0.025f, -0.01f) })
                Shape("Ader", set, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(heart + new Vector3(x, 0.05f, z),
                    heart + new Vector3(x * 2, 0.09f, z), heart + new Vector3(x * 3, 0.095f, z * 2), heart + new Vector3(x * 3.5f, 0.07f, z * 3), 10), 0.011f), kGore);
            Jar(o + new Vector3(-0.17f, 0, 0.02f), 0.11f, 0.26f);

            var white = Mat("Markt_Auge", "#cfc6b8", 0.85f);
            var iris = Mat("Markt_Iris", "#3a2210", 0.9f);
            var black0 = Mat("Markt_Pupille", "#020202", 0.95f);
            foreach (var (offset, turn) in new[] { (new Vector3(-0.022f, 0.038f, -0.01f), -12f), (new Vector3(0.028f, 0.07f, 0.015f), 20f) })
            {
                var eye = o + new Vector3(0.14f, 0, -0.02f) + offset;
                var look = Quaternion.Euler(30, turn, 0); // zur Linse, leicht nach oben
                Lump(set, "Auge", eye, Vector3.one * 0.027f, white, 1, 0.01f);
                Lump(set, "Iris", eye + look * new Vector3(0, 0, -0.026f), new Vector3(0.013f, 0.013f, 0.006f), iris, 1, 0).transform.rotation = look;
                Lump(set, "Pupille", eye + look * new Vector3(0, 0, -0.032f), new Vector3(0.006f, 0.006f, 0.003f), black0, 1, 0).transform.rotation = look;
                Shape("Nerv", set, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(eye + look * new Vector3(0, 0, 0.024f),
                    eye + new Vector3(0.02f, -0.01f, 0.04f), eye + new Vector3(-0.02f, -0.03f, 0.05f), eye + new Vector3(0.01f, -0.035f, 0.035f), 10), 0.005f), kGore);
            }
            Jar(o + new Vector3(0.14f, 0, -0.02f), 0.09f, 0.17f);

            Label(set, "karte_11", o + new Vector3(-0.17f, 0.09f, -0.095f), new Vector2(0.085f, 0.064f), Quaternion.identity);
            OnFloor(set, "blut_spritzer", o + new Vector3(0, 0, -0.1f), 0.9f, 60, 0.004f);
            OnFloor(set, "blut_hand", o + new Vector3(0.36f, 0, -0.14f), 0.18f, 25, 0.006f);
            for (int i = 0; i < 5; i++) Tooth(set, o + new Vector3(Next(-0.04f, 0.1f), 0.004f, Next(-0.22f, -0.15f)), i);
            Pliers(set, o + new Vector3(0.3f, 0.004f, -0.05f), 150);

            return Blitz("markt_glas", set, o + new Vector3(0.06f, 0.42f, -0.66f), o + new Vector3(0, 0.09f, 0), 46, "18.12.  01:12",
                roll: 6, shake: new Vector2(-1.2f, 0.9f), power: 0.95f);
        }

        static Texture2D ShootBottles()
        {
            var set = Table(wood, 53);
            var o = CrimeOrigin;
            Box("Wand", set, o + new Vector3(0, 0.6f, 0.45f), new Vector3(2.6f, 1.4f, 0.08f), kTiles, false);
            var brown = Mat("Markt_Braunglas", "#2b1304", 0.93f);
            var cap = Mat("Markt_Kappe", "#141414", 0.5f);
            Mesh body = MeshFactory.Lathe("flasche", new[]
            {
                new Vector2(0, 0), new Vector2(0.052f, 0.003f), new Vector2(0.055f, 0.015f), new Vector2(0.055f, 0.14f),
                new Vector2(0.046f, 0.165f), new Vector2(0.02f, 0.182f), new Vector2(0.019f, 0.21f), new Vector2(0, 0.212f)
            }, 28);
            void Bottle(float x, float z, float size, string label)
            {
                var at = o + new Vector3(x, 0, z);
                Shape("Flasche", set, at, body, brown).transform.localScale = Vector3.one * size;
                Rod("Kappe", set, at + Vector3.up * 0.208f * size, 0.022f * size, 0.028f * size, cap);
                if (label != null)
                    Label(set, label, at + new Vector3(0, 0.08f * size, -0.057f * size), new Vector2(0.096f, 0.062f) * size, Quaternion.identity);
            }
            Bottle(-0.22f, 0.02f, 1.1f, "etikett_still");
            Bottle(0, -0.04f, 1.35f, "etikett_9");
            Bottle(0.21f, 0.03f, 1.05f, "etikett_wach");
            Bottle(0.34f, 0.17f, 0.85f, null);
            Bottle(-0.37f, 0.18f, 0.75f, null);

            // Spritze
            var syringe = o + new Vector3(-0.02f, 0.016f, -0.25f);
            var glass = Glass("Markt_Spritze", new Color(0.85f, 0.9f, 0.95f, 0.3f));
            Rod("Zylinder", set, syringe, 0.014f, 0.13f, glass).transform.rotation = Quaternion.Euler(0, 0, -90);
            Rod("Kolben", set, syringe + Vector3.left * 0.05f, 0.005f, 0.08f, chrome).transform.rotation = Quaternion.Euler(0, 0, -90);
            Box("Griff", set, syringe + Vector3.left * 0.052f, new Vector3(0.006f, 0.006f, 0.042f), chrome, false, 0.002f);
            Shape("Nadel", set, Vector3.zero, MeshFactory.Tube(new[] { syringe + Vector3.right * 0.13f, syringe + Vector3.right * 0.21f }, 0.0016f, 5), chrome);
            OnFloor(set, "blut_spritzer", o + new Vector3(0.22f, 0, -0.26f), 0.3f, 10, 0.005f);
            var powder = Mat("Markt_Pulver", "#cfccc4", 0.02f);
            Lump(set, "Pulver", o + new Vector3(-0.27f, 0.002f, -0.2f), new Vector3(0.07f, 0.014f, 0.05f), powder, 6, 0.2f);
            var random = new System.Random(9);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 26; i++)
                Box("Tablette", set, o + new Vector3(Next(0.08f, 0.42f), 0.006f, Next(-0.2f, -0.08f)), new Vector3(0.018f, 0.008f, 0.011f), powder, false, 0.004f)
                    .transform.rotation = Quaternion.Euler(0, Next(0, 360), 0);

            return Blitz("markt_flaschen", set, o + new Vector3(0.1f, 0.48f, -0.86f), o + new Vector3(0, 0.1f, -0.04f), 46, "11.12.  00:48",
                roll: -5, shake: new Vector2(1.3f, 0.7f), power: 0.55f);
        }

        static Texture2D ShootMug()
        {
            var set = Table(wood, 54);
            var o = CrimeOrigin;
            Rod("Tasse", set, o, 0.05f, 0.11f, mugRed);
            Rod("Kaffee", set, o + Vector3.up * 0.1f, 0.043f, 0.012f, coffee);
            Shape("Henkel", set, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(o + new Vector3(0.048f, 0.09f, 0), o + new Vector3(0.095f, 0.095f, 0),
                o + new Vector3(0.095f, 0.025f, 0), o + new Vector3(0.048f, 0.03f, 0), 14), 0.009f), mugRed);
            Box("Tastatur", set, o + new Vector3(-0.36f, 0.012f, -0.02f), new Vector3(0.45f, 0.024f, 0.17f), dark, false, 0.006f);
            for (int row = 0; row < 4; row++)
            for (int key = 0; key < 12; key++)
                Box("Taste", set, o + new Vector3(-0.56f + key * 0.036f, 0.028f, -0.078f + row * 0.038f), new Vector3(0.028f, 0.01f, 0.028f), black, false, 0.004f);
            // Die Hand, die etwas hineingibt, ist schon weg; das Fläschchen nicht.
            var brown = Mat("Markt_Braunglas", "#2b1304", 0.93f);
            Rod("Flaeschchen", set, o + new Vector3(0.17f, 0.02f, -0.05f), 0.02f, 0.085f, brown).transform.rotation = Quaternion.Euler(0, 25, 78);
            Label(set, "etikett_wach", o + new Vector3(0.14f, 0.043f, -0.07f), new Vector2(0.05f, 0.032f), Quaternion.Euler(70, -20, 0));
            var powder = Mat("Markt_Pulver", "#cfccc4", 0.02f);
            Lump(set, "Pulver", o + new Vector3(0.075f, 0.001f, -0.09f), new Vector3(0.035f, 0.006f, 0.028f), powder, 3, 0.25f);
            Label(set, "etikett_4", o + new Vector3(0.14f, 0.003f, 0.12f), new Vector2(0.13f, 0.082f), Quaternion.Euler(90, 14, 0));

            return Blitz("markt_tee", set, o + new Vector3(0.06f, 0.52f, -0.42f), o + new Vector3(-0.02f, 0.04f, 0), 46, "24.12.  23:40",
                roll: 9, shake: new Vector2(2.2f, 1.1f), power: 0.55f, finger: true);
        }

        /// <summary>Jemand mit Sack über dem Kopf und Nummer vor der Brust.</summary>
        static Texture2D ShootLot(Figur who, string number, int seed, string date)
        {
            var set = Room(kFloor, kWall, seed, 0.6f);
            var o = CrimeOrigin;
            // Maßstriche wie auf einem Amt.
            var mark = Mat("Tatort_Kratzer", "#1c1a17", 0.05f);
            for (int i = 0; i < 14; i++)
                Box("Mass", set, o + new Vector3(-0.55f - (i % 5 == 0 ? 0.05f : 0), 0.7f + i * 0.1f, 0.59f),
                    new Vector3(i % 5 == 0 ? 0.3f : 0.2f, 0.008f, 0.002f), mark, false, 0.001f);

            var figure = who == Figur.Verfolger
                ? Character(set, who, o, 180)
                : Person(set, who, "heil", who == Figur.Demir || who == Figur.Brandt ? "tot" : "heil", o, 180);
            foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
            {
                Bend(figure, side + " UpperArm", Vector3.right, -16);
                Bend(figure, side + " Forearm", Vector3.right, -62);
                Bend(figure, side + " Forearm", Vector3.up, sign * 34);
            }
            Bend(figure, "Head", Vector3.right, 16);
            Bend(figure, "Head", Vector3.forward, seed % 2 == 0 ? 11 : -9);

            var burlap = Mat("Markt_Sack", "#5a4a30", 0.04f);
            Bone(figure, "Head").localScale = Vector3.one * 0.55f;
            var head = Bone(figure, "Head").position + Vector3.up * 0.06f;
            Lump(set, "Sack", head, new Vector3(0.14f, 0.18f, 0.15f), burlap, seed, 0.06f);
            var neck = Bone(figure, "Neck").position;
            Lump(set, "Zipfel", neck + new Vector3(0, 0.03f, -0.01f), new Vector3(0.12f, 0.06f, 0.11f), burlap, seed + 1, 0.16f);
            Rope(set, neck + Vector3.up * 0.015f, 0.09f, 0.085f, 2);
            Decal(set, "blut_spritzer", head + new Vector3(0.02f, -0.02f, -0.155f), new Vector2(0.2f, 0.2f), Quaternion.identity, 0.2f);

            var hands = (Bone(figure, "L Hand").position + Bone(figure, "R Hand").position) / 2f;
            Label(set, "karte_" + number, hands + new Vector3(0, 0.02f, -0.19f), new Vector2(0.32f, 0.24f), Quaternion.Euler(-5, 0, seed % 2 == 0 ? 4 : -6));
            foreach (var side in new[] { "L", "R" })
                Rope(set, Bone(figure, side + " Hand").position + new Vector3(0, -0.05f, 0.03f), 0.045f, 0.045f, 2);

            return Blitz("markt_los" + number, set, o + new Vector3(0.14f, 1.4f, -1.45f), o + new Vector3(-0.02f, 1.24f, 0), 48, date,
                roll: seed % 2 == 0 ? 5 : -6, shake: new Vector2(1.5f, 0.8f), power: 0.7f);
        }

        static Texture2D ShootKit()
        {
            var set = Table(kFloor, 55);
            var o = CrimeOrigin;
            var cloth = Mat("Markt_Decke", "#2c2b25", 0.03f);
            Shape("Decke", set, o + new Vector3(0, 0.008f, 0), MeshFactory.RoundedBox(new Vector3(1.25f, 0.016f, 0.8f), 0.008f, 3, 30, 0.035f), cloth);
            Flat("handsaw_wood", set, o + new Vector3(-0.3f, 0.028f, 0.15f), 12);
            Flat("crowbar_01", set, o + new Vector3(0.08f, 0.028f, -0.26f), 5);
            Cleaver(set, o + new Vector3(0.3f, 0.03f, 0.18f), 168);
            Pliers(set, o + new Vector3(-0.3f, 0.03f, -0.12f), 24);
            // Messer
            foreach (var (z, length) in new[] { (0.03f, 0.19f), (-0.07f, 0.13f) })
            {
                Box("Klinge", set, o + new Vector3(0.12f + length / 2, 0.028f, z), new Vector3(length, 0.004f, 0.026f), chrome, false, 0.001f);
                Box("Heft", set, o + new Vector3(0.06f, 0.032f, z), new Vector3(0.12f, 0.022f, 0.03f), black, false, 0.008f);
            }
            // Kabelbinder
            for (int i = 0; i < 7; i++)
            {
                var from = o + new Vector3(-0.08f + i * 0.022f, 0.03f + i * 0.0005f, 0.02f);
                Shape("Binder", set, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(from, from + new Vector3(0.015f, 0, 0.09f),
                    from + new Vector3(-0.015f, 0, 0.18f), from + new Vector3(0.01f, 0, 0.27f), 12), 0.0038f, 5), black);
            }
            // Rolle Klebeband
            var roll = new Vector3[33];
            for (int i = 0; i < roll.Length; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                roll[i] = o + new Vector3(0.43f + Mathf.Cos(a) * 0.07f, 0.05f, -0.1f + Mathf.Sin(a) * 0.07f);
            }
            Shape("Rolle", set, Vector3.zero, MeshFactory.Tube(roll, 0.028f, 12), kSkinTape);
            OnFloor(set, "blut_spritzer", o + new Vector3(0.1f, 0, 0), 0.9f, 300, 0.035f);
            OnFloor(set, "blut_hand", o + new Vector3(-0.45f, 0, -0.22f), 0.22f, 40, 0.037f);

            return Blitz("markt_werkzeug", set, o + new Vector3(0.04f, 0.98f, -0.55f), o + new Vector3(0, 0, -0.01f), 52, "07.12.  02:55",
                roll: 7, shake: new Vector2(1.0f, 1.4f), power: 0.8f, finger: true);
        }

        static Texture2D ShootParcel()
        {
            var set = Room(floor, wall, 56, 0.55f, filthy: false);
            var o = CrimeOrigin;
            var paint = Mat("Kulisse_Tuer", "#6b4f3c", 0.35f);
            Box("Tuer", set, o + new Vector3(0, 1.05f, 0.52f), new Vector3(1.0f, 2.1f, 0.05f), paint, false);
            foreach (float x in new[] { -0.55f, 0.55f })
                Box("Zarge", set, o + new Vector3(x, 1.08f, 0.5f), new Vector3(0.1f, 2.18f, 0.06f), trim, false);
            Box("Klinke", set, o + new Vector3(0.36f, 1.0f, 0.46f), new Vector3(0.14f, 0.025f, 0.035f), chrome, false, 0.01f);
            Box("Matte", set, o + new Vector3(0, 0.008f, 0.16f), new Vector3(0.9f, 0.016f, 0.55f), kStone, false, 0.006f);

            var bag = Mat("Markt_Tasche", "#14161a", 0.22f);
            var centre = o + new Vector3(-0.04f, 0, 0.12f);
            Shape("Boden", set, centre + Vector3.up * 0.07f, MeshFactory.RoundedBox(new Vector3(0.66f, 0.14f, 0.3f), 0.06f, 3, 16, 0.03f), bag);
            Shape("Rand", set, centre + new Vector3(0, 0.14f, 0.15f), MeshFactory.RoundedBox(new Vector3(0.64f, 0.09f, 0.04f), 0.018f, 3, 14, 0.035f), bag);
            var foil = Glass("Markt_Folie", new Color(0.7f, 0.78f, 0.85f, 0.35f));
            Rod("Folie", set, centre + new Vector3(-0.27f, 0.17f, -0.05f), 0.055f, 0.44f, foil).transform.rotation = Quaternion.Euler(0, 6, -90);
            Flat("handsaw_wood", set, centre + new Vector3(0.02f, 0.15f, 0.06f), 170);
            for (int i = 0; i < 5; i++)
                Box("Binder", set, centre + new Vector3(0.08f + i * 0.03f, 0.15f, -0.03f), new Vector3(0.006f, 0.006f, 0.24f), black, false, 0.002f)
                    .transform.rotation = Quaternion.Euler(0, i * 5 - 10, 0);

            // Der nachgemachte Schlüssel mit Anhänger.
            var key = o + new Vector3(0.3f, 0.026f, -0.12f);
            var bow = new Vector3[25];
            for (int i = 0; i < bow.Length; i++)
                bow[i] = key + new Vector3(Mathf.Cos(i / 24f * Mathf.PI * 2f) * 0.028f, 0, Mathf.Sin(i / 24f * Mathf.PI * 2f) * 0.028f);
            Shape("Ring", set, Vector3.zero, MeshFactory.Tube(bow, 0.005f), chrome);
            Box("Bart", set, key + new Vector3(0.08f, 0, 0), new Vector3(0.11f, 0.008f, 0.016f), chrome, false, 0.003f);
            Box("Zahn", set, key + new Vector3(0.118f, 0, -0.016f), new Vector3(0.018f, 0.008f, 0.022f), chrome, false, 0.003f);
            Label(set, "etikett_4", o + new Vector3(0.19f, 0.022f, -0.14f), new Vector2(0.14f, 0.09f), Quaternion.Euler(90, -12, 0));
            OnFloor(set, "blut_fuss", o + new Vector3(0.3f, 0, -0.55f), 0.8f, 15, 0.004f);

            return Blitz("markt_bestellung", set, o + new Vector3(0.2f, 1.0f, -0.85f), o + new Vector3(0.02f, 0.14f, 0.12f), 50, "24.12.  02:31",
                roll: -9, shake: new Vector2(2.4f, 1.0f), power: 0.8f);
        }
    }
}
