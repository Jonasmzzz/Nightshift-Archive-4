using TMPro;
using UnityEditor;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Haus Waldruh, die Ausstattung: Tapeten und Täfelung, Balken, Lampen, Kerzen, Fenster, Bilder, Teppiche.
    /// Alle Stellen relativ zu WaldruhOrigin.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static Material wrRed, wrGreen, wrOchre, wrFlower, wrDado, wrTrim, wrBeam, wrPlaster, wrGold, wrBrass, wrIron;
        static Material wrPorcelain, wrEnamel, wrShade, wrShadeLit, wrBulb, wrFlame, wrWax, wrVelvet, wrLinen, wrNight;
        static Material wrRugRed, wrRugGreen, wrRunner, wrGlint, wrBrick, wrMarble, wrWhite;
        static Transform wrPower, wrDark;
        static TMP_FontAsset wrTyped, wrHand;

        static Material Picture(string name, string file, float smoothness = 0.25f, float meters = 1f, string tint = "#ffffff")
        {
            var m = Mat("Waldruh_" + name, tint, smoothness);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Waldruh/{file}.png"));
            m.SetTextureScale("_BaseMap", Vector2.one / meters);
            return m;
        }

        static void HouseMaterials()
        {
            wrRed = Picture("TapeteRot", "tapete_rot", 0.12f, 1.5f, "#d8c8c0");
            wrGreen = Picture("TapeteGruen", "tapete_gruen", 0.12f, 1.5f, "#d0d8d0");
            wrOchre = Picture("TapeteOcker", "tapete_ocker", 0.12f, 1.5f, "#d8d0c0");
            wrFlower = Picture("TapeteBlume", "tapete_blume", 0.08f, 1.4f, "#c8c2b8");
            wrDado = AssetLibrary.Surface("Waldruh_Taefelung", "walnut_veneer", 1.1f, "#6e5444", 0.55f, 0.6f);
            wrTrim = AssetLibrary.Surface("Waldruh_Leisten", "walnut_veneer", 0.9f, "#4a3628", 0.6f, 0.4f);
            wrBeam = AssetLibrary.Surface("Waldruh_Balken", "weathered_planks", 1.2f, "#3c2e24", 0.15f, 1f);
            wrPlaster = AssetLibrary.Surface("Waldruh_Putz", "white_plaster_02", 2.5f, "#8d8578", 0.15f, 0.8f);
            wrBrick = AssetLibrary.Surface("Waldruh_Ziegel", "red_brick_plaster_patch_02", 2.2f, "#8a7a70", 0.15f, 1.2f);
            wrMarble = AssetLibrary.Surface("Waldruh_Marmor", "marble_tiles", 1.6f, "#8a867e", 0.85f, 0.4f);
            wrVelvet = AssetLibrary.Surface("Waldruh_Samt", "velour_velvet", 0.7f, "#6a2420", 0.2f, 1f);
            wrLinen = AssetLibrary.Surface("Waldruh_Leinen", "wool_boucle", 0.6f, "#8c867a", 0.1f, 0.8f);

            wrGold = Mat("Waldruh_Gold", "#8a6a2c", 0.6f, metallic: 0.85f);
            wrBrass = Mat("Waldruh_Messing", "#a8864a", 0.7f, metallic: 0.9f);
            wrIron = Mat("Waldruh_Eisen", "#1c1b1a", 0.35f, metallic: 0.6f);
            wrPorcelain = Mat("Waldruh_Porzellan", "#cfc9bc", 0.8f);
            wrEnamel = Mat("Waldruh_Emaille", "#b9bcb4", 0.75f);
            wrWhite = Mat("Waldruh_Keramik", "#e4ded0", 0.65f);
            wrShade = Mat("Waldruh_Schirm", "#5a452c", 0.15f);
            wrShadeLit = Mat("Waldruh_SchirmAn", "#8a6a3c", 0.15f, emission: new Color(1.1f, 0.62f, 0.24f));
            wrBulb = Mat("Waldruh_Birne", "#fff0d0", emission: new Color(3f, 2f, 1f));
            wrFlame = Mat("Waldruh_Flamme", "#ffd27a", emission: new Color(6f, 3f, 0.8f));
            wrWax = Mat("Waldruh_Wachs", "#cfc3a2", 0.35f);
            wrNight = Mat("Waldruh_Nachtfenster", "#141f36", 0.9f, emission: new Color(0.035f, 0.065f, 0.14f));
            wrRugRed = Picture("Teppich", "teppich", 0.02f);
            wrRugGreen = Picture("TeppichGruen", "teppich_gruen", 0.02f);
            wrRunner = Picture("Laeufer", "laeufer", 0.02f);
            wrGlint = Mat("Waldruh_Funkeln", "#ffffff", unlit: true);
            wrGlint.SetColor("_BaseColor", new Color(3f, 2.5f, 1.5f));

            wrTyped = FontAsset("SpecialElite-Regular");
            wrHand = FontAsset("PermanentMarker-Regular");
        }

        // ================= Bausteine =================

        /// <summary>Ein Bezugspunkt im Haus mit Drehung. Darin gelten eigene (lokale) Maße.</summary>
        static Transform Anchor(string name, Vector3 at, float yaw, Transform parent = null)
        {
            var t = Group(name, parent != null ? parent : house);
            t.SetPositionAndRotation(W(at.x, at.y, at.z), Quaternion.Euler(0, yaw, 0));
            return t;
        }

        /// <summary>Bezugspunkt innerhalb eines anderen, mit eigenen Maßen.</summary>
        static Transform Child(Transform anchor, string name, Vector3 local)
        {
            var t = new GameObject(name).transform;
            t.SetParent(anchor, false);
            t.localPosition = local;
            return t;
        }

        /// <summary>Quader in den Maßen eines Bezugspunkts.</summary>
        static GameObject Part(Transform anchor, string name, Vector3 local, Vector3 size, Material m,
            float radius = 0.006f, bool collider = false)
        {
            var go = Box(name, anchor, anchor.TransformPoint(local), size, m, collider, radius);
            go.transform.rotation = anchor.rotation;
            return go;
        }

        /// <summary>Zylinder in den Maßen eines Bezugspunkts; "turn" kippt ihn aus der Senkrechten.</summary>
        static GameObject Pin(Transform anchor, string name, Vector3 local, float radius, float length, Material m,
            Vector3 turn = default, int segments = 20)
        {
            var go = Rod(name, anchor, anchor.TransformPoint(local), radius, length, m, segments);
            go.transform.rotation = anchor.rotation * Quaternion.Euler(turn);
            return go;
        }

        /// <summary>Beschriftung in den Maßen eines Bezugspunkts, lesbar von der Seite -Z (mit "flip" von +Z).</summary>
        static TextMeshPro Write(Transform anchor, string content, Vector3 local, float size, Color color, float width,
            TMP_FontAsset font = null, bool flip = false)
        {
            var text = Label(anchor, content, anchor.TransformPoint(local),
                anchor.rotation * Quaternion.Euler(0, flip ? 180 : 0, 0), size, color, width);
            if (font != null) text.font = font;
            return text;
        }

        /// <summary>Unsichtbarer, anklickbarer Bereich eines Rätsels.</summary>
        static void Hit(Transform anchor, CloseView owner, string id, Vector3 local, Vector3 size)
        {
            var go = new GameObject("Teil " + id);
            go.transform.SetParent(anchor, true);
            go.transform.SetPositionAndRotation(anchor.TransformPoint(local), anchor.rotation);
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var part = go.AddComponent<PuzzlePart>();
            part.owner = owner;
            part.id = id;
        }

        // ---- Wände ----

        /// <summary>Flache Verkleidung vor einer Wand, mit Lücken für Öffnungen bis 2,2 m über dem Boden.</summary>
        static void Cover(bool alongX, float face, float dir, float from, float to, float floor, float y0, float y1,
            float depth, Material m, float[] openings)
        {
            void Piece(float a, float b, float low, float high)
            {
                if (b - a < 0.02f || high - low < 0.005f) return;
                float near = Mathf.Min(face, face + dir * depth), far = Mathf.Max(face, face + dir * depth);
                if (alongX) Slab("Verkleidung", a, b, low, high, near, far, m, false);
                else Slab("Verkleidung", near, far, low, high, a, b, m, false);
            }

            float start = from;
            for (int i = 0; openings != null && i < openings.Length; i += 2)
            {
                float a = openings[i] - openings[i + 1] * 0.5f, b = openings[i] + openings[i + 1] * 0.5f;
                Piece(start, a, y0, y1);
                Piece(a, b, Mathf.Max(y0, floor + 2.2f), y1);
                start = b;
            }
            Piece(start, to, y0, y1);
        }

        /// <summary>Eine Wandfläche: unten Täfelung mit Rahmen, oben Tapete, Sockel- und Deckenleiste.</summary>
        static void Face(bool alongX, float face, float dir, float from, float to, float floor, float top, Material paper,
            float dado, float[] openings, Material panel = null)
        {
            panel = panel != null ? panel : wrDado;
            Cover(alongX, face, dir, from, to, floor, floor + dado, top, 0.008f, paper, openings);
            if (dado > 0)
            {
                Cover(alongX, face, dir, from, to, floor, floor, floor + dado, 0.016f, panel, openings);
                Cover(alongX, face, dir, from, to, floor, floor + dado - 0.02f, floor + dado + 0.035f, 0.036f, wrTrim, openings);
                if (panel == wrDado)
                    for (float x = from + 0.42f; x < to - 0.2f; x += 0.78f)
                    {
                        bool free = true;
                        for (int i = 0; openings != null && i < openings.Length; i += 2)
                            if (Mathf.Abs(x - openings[i]) < openings[i + 1] * 0.5f + 0.06f) free = false;
                        if (free) Cover(alongX, face, dir, x - 0.03f, x + 0.03f, floor, floor + 0.13f, floor + dado - 0.02f,
                            0.03f, wrTrim, null);
                    }
            }
            Cover(alongX, face, dir, from, to, floor, floor, floor + 0.13f, 0.034f, wrTrim, openings);
            Cover(alongX, face, dir, from, to, floor, top - 0.09f, top, 0.05f, wrTrim, openings);
        }

        /// <summary>Alle vier Wände eines Raums (Maße = Innenkanten). Öffnungen als Paare (Mitte, Breite).</summary>
        static void Lining(float x0, float x1, float z0, float z1, float floor, float top, Material paper, float dado,
            float[] south = null, float[] north = null, float[] west = null, float[] east = null, Material panel = null)
        {
            Face(true, z0, 1, x0, x1, floor, top, paper, dado, south, panel);
            Face(true, z1, -1, x0, x1, floor, top, paper, dado, north, panel);
            Face(false, x0, 1, z0, z1, floor, top, paper, dado, west, panel);
            Face(false, x1, -1, z0, z1, floor, top, paper, dado, east, panel);
        }

        /// <summary>Deckenbalken quer durch den Raum.</summary>
        static void Beams(float x0, float x1, float z0, float z1, float top, float spacing)
        {
            for (float z = z0 + spacing * 0.5f; z < z1; z += spacing)
                Slab("Balken", x0, x1, top - 0.14f, top, z - 0.08f, z + 0.08f, wrBeam, false);
        }

        /// <summary>Türrahmen auf beiden Seiten einer Öffnung.</summary>
        static void Architrave(bool alongX, float at, float center, float width, float floor)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float face = at + side * 0.1f, out_ = face + side * 0.04f;
                float near = Mathf.Min(face, out_), far = Mathf.Max(face, out_);
                void Bar(float a, float b, float y0, float y1)
                {
                    if (alongX) Slab("Rahmen", a, b, y0, y1, near, far, wrTrim, false);
                    else Slab("Rahmen", near, far, y0, y1, a, b, wrTrim, false);
                }
                Bar(center - width * 0.5f - 0.09f, center - width * 0.5f + 0.005f, floor, floor + 2.2f);
                Bar(center + width * 0.5f - 0.005f, center + width * 0.5f + 0.09f, floor, floor + 2.2f);
                Bar(center - width * 0.5f - 0.13f, center + width * 0.5f + 0.13f, floor + 2.19f, floor + 2.32f);
            }
        }

        // ---- Licht ----

        static Mesh ShadeMesh(float radius, float height) => MeshFactory.Lathe($"schirm{radius:F3}{height:F3}", new[]
        {
            new Vector2(radius, 0), new Vector2(radius * 0.45f, height), new Vector2(0.012f, height + 0.02f),
            new Vector2(0.012f, height), new Vector2(radius * 0.42f, height - 0.012f), new Vector2(radius - 0.012f, 0.004f),
            new Vector2(radius, 0)
        }, 24);

        /// <summary>Schirm, der erst mit dem Strom warm durchscheint, samt Birne und Licht darunter.</summary>
        static void ShadeAndLight(Vector3 at, float radius, float height, float intensity, float range, bool shadows,
            float drop = 0.02f)
        {
            var mesh = ShadeMesh(radius, height);
            Shape("Schirm", wrDark, W(at.x, at.y, at.z), mesh, wrShade);
            Shape("Schirm", wrPower, W(at.x, at.y, at.z), mesh, wrShadeLit);
            Box("Birne", wrPower, W(at.x, at.y + height * 0.3f, at.z), Vector3.one * Mathf.Min(0.07f, radius * 0.5f), wrBulb,
                false, 0.035f);
            if (shadows) DownLight(wrPower, new Vector3(at.x, at.y - drop, at.z), "#ffb870", intensity, range);
            else Glow(wrPower, W(at.x, at.y - drop, at.z), "#ffb870", intensity, range);
        }

        /// <summary>
        /// Licht mit Schatten als breiter Strahler nach unten (eine Schattenkarte statt sechs wie beim Punktlicht),
        /// dazu ein schwacher Schein für die Decke.
        /// </summary>
        static void DownLight(Transform parent, Vector3 at, string hex, float intensity, float range, float angle = 152f)
        {
            var light = SpotLight("Licht", parent, W(at.x, at.y, at.z), new Vector3(90, 0, 0), hex, intensity, range, angle, true);
            light.transform.SetParent(parent, true);
            light.innerSpotAngle = angle * 0.7f;
            Glow(parent, W(at.x, at.y, at.z), hex, intensity * 0.12f, 2f);
        }

        /// <summary>Hängelampe an einer Kette; "ceiling" ist die Stelle an der Decke.</summary>
        static void Pendant(Vector3 ceiling, float drop, float intensity, float range, bool shadows = false, float radius = 0.24f)
        {
            Rod("Kette", house, W(ceiling.x, ceiling.y - drop, ceiling.z), 0.008f, drop, wrIron, 6);
            Rod("Rosette", house, W(ceiling.x, ceiling.y - 0.03f, ceiling.z), 0.06f, 0.03f, wrBrass, 16);
            ShadeAndLight(new Vector3(ceiling.x, ceiling.y - drop - radius * 0.7f, ceiling.z), radius, radius * 0.7f,
                intensity, range, shadows, 0.06f);
        }

        /// <summary>Wandlampe; "facing" zeigt von der Wand weg.</summary>
        static void Sconce(Vector3 wall, Vector3 facing, float intensity = 1.4f)
        {
            var a = Anchor("Wandlampe", wall, Quaternion.LookRotation(facing).eulerAngles.y);
            Part(a, "Platte", new Vector3(0, 0, 0.012f), new Vector3(0.09f, 0.2f, 0.02f), wrBrass, 0.02f);
            Part(a, "Arm", new Vector3(0, -0.02f, 0.07f), new Vector3(0.016f, 0.016f, 0.12f), wrBrass);
            Pin(a, "Fuss", new Vector3(0, -0.02f, 0.13f), 0.012f, 0.07f, wrBrass);
            var shade = a.TransformPoint(new Vector3(0, 0.04f, 0.13f)) - WaldruhOrigin;
            ShadeAndLight(shade, 0.085f, 0.11f, intensity, 4.2f, false, 0.05f);
        }

        /// <summary>Tischlampe; "top" ist die Tischfläche.</summary>
        static void TableLamp(Vector3 top, float intensity = 1.6f, bool shadows = false)
        {
            var foot = MeshFactory.Lathe("lampenfuss", new[]
            {
                new Vector2(0, 0), new Vector2(0.085f, 0), new Vector2(0.075f, 0.025f), new Vector2(0.025f, 0.05f),
                new Vector2(0.05f, 0.12f), new Vector2(0.018f, 0.2f), new Vector2(0.01f, 0.32f), new Vector2(0, 0.32f)
            }, 20);
            Shape("Lampenfuss", house, W(top.x, top.y, top.z), foot, wrBrass);
            ShadeAndLight(new Vector3(top.x, top.y + 0.27f, top.z), 0.15f, 0.16f, intensity, 4.5f, shadows, -0.05f);
        }

        /// <summary>Eine brennende Kerze. "holder" stellt sie auf einen Messingteller.</summary>
        static void CandleAt(Vector3 top, float height = 0.14f, float intensity = 0.55f, bool holder = true,
            float range = 2.4f)
        {
            var group = Group("Kerze", house);
            if (holder) Rod("Teller", group, W(top.x, top.y, top.z), 0.045f, 0.012f, wrBrass, 16);
            Rod("Wachs", group, W(top.x, top.y + 0.01f, top.z), 0.016f, height, wrWax, 10);
            var flame = Shape("Flamme", group, W(top.x, top.y + height + 0.016f, top.z), MeshFactory.Lathe("flamme", new[]
            {
                new Vector2(0, 0), new Vector2(0.009f, 0.01f), new Vector2(0.006f, 0.026f), new Vector2(0, 0.048f)
            }, 8), wrFlame);
            var live = group.gameObject.AddComponent<Candle>();
            live.flame = flame.transform;
            if (intensity > 0)
                live.glow = Glow(group, W(top.x, top.y + height + 0.09f, top.z), "#ff9a48", intensity, range);
        }

        // ---- Schmuck ----

        /// <summary>Gemälde im Goldrahmen; "facing" zeigt von der Wand weg.</summary>
        static Transform Painting(Vector3 center, Vector3 facing, float w, float h, Material art)
        {
            var a = Anchor("Bild", center, Quaternion.LookRotation(facing).eulerAngles.y);
            // Lokal zeigt +Z vom Bild weg in den Raum.
            var canvas = Quad("Leinwand", a, a.TransformPoint(new Vector3(0, 0, 0.018f)), new Vector2(w, h), art,
                a.rotation * Quaternion.Euler(0, 180, 0));
            canvas.GetComponent<Renderer>().receiveShadows = true;
            foreach (float y in new[] { -1f, 1f })
                Part(a, "Leiste", new Vector3(0, y * (h * 0.5f + 0.028f), 0.022f), new Vector3(w + 0.11f, 0.058f, 0.04f), wrGold, 0.014f);
            foreach (float x in new[] { -1f, 1f })
                Part(a, "Leiste", new Vector3(x * (w * 0.5f + 0.028f), 0, 0.022f), new Vector3(0.058f, h, 0.04f), wrGold, 0.014f);
            return a;
        }

        static void Rug(Vector3 center, float width, float length, Material m, float yaw = 0)
        {
            var rug = Quad("Teppich", house, W(center.x, center.y + 0.007f, center.z), new Vector2(width, length), m,
                Quaternion.Euler(90, yaw, 0));
            rug.GetComponent<Renderer>().receiveShadows = true;
        }

        /// <summary>Nachtfenster mit Sprossen, Sims und Samtvorhängen; "facing" zeigt in den Raum.</summary>
        static void WindowAt(Vector3 center, Vector3 facing, float w = 1.3f, float h = 1.2f, bool curtains = true,
            bool moon = true)
        {
            var a = Anchor("Fenster", center, Quaternion.LookRotation(facing).eulerAngles.y);
            Part(a, "Scheibe", new Vector3(0, 0, 0.012f), new Vector3(w, h, 0.014f), wrNight, 0.002f);
            foreach (float y in new[] { -1f, 0f, 1f })
                Part(a, "Sprosse", new Vector3(0, y * h * 0.5f, 0.028f), new Vector3(w + 0.06f, y == 0 ? 0.035f : 0.07f, 0.03f), wrTrim);
            foreach (float x in new[] { -1f, 0f, 1f })
                Part(a, "Sprosse", new Vector3(x * w * 0.5f, 0, 0.028f), new Vector3(x == 0 ? 0.035f : 0.07f, h, 0.03f), wrTrim);
            Part(a, "Sims", new Vector3(0, -h * 0.5f - 0.05f, 0.08f), new Vector3(w + 0.18f, 0.05f, 0.16f), wrTrim, 0.012f);
            if (curtains)
            {
                var folds = MeshFactory.Curtain(0.42f, h + 0.75f, 5, 0.035f, 7);
                foreach (float x in new[] { -1f, 1f })
                    Shape("Vorhang", a, a.TransformPoint(new Vector3(x * (w * 0.5f + 0.14f), -h * 0.5f - 0.52f, 0.11f)), folds,
                        wrVelvet, a.rotation);
                Pin(a, "Stange", new Vector3(-w * 0.5f - 0.38f, h * 0.5f + 0.25f, 0.12f), 0.014f, w + 0.76f, wrBrass,
                    new Vector3(0, 0, -90), 10);
            }
            if (!moon) return;
            var light = SpotLight("Mondlicht", a, a.TransformPoint(new Vector3(0, 0.3f, 0.2f)), Vector3.zero, "#6d8fd0",
                2.2f, 6f, 85, false);
            light.transform.rotation = a.rotation * Quaternion.Euler(38, 0, 0);
        }

        /// <summary>Schrank mit Türen und Knöpfen; vorne ist +Z. Mit Platte zum Abstellen.</summary>
        static Transform Cupboard(string name, Vector3 floor, float yaw, float width, float height, float depth, int doors)
        {
            var a = Anchor(name, floor, yaw);
            Part(a, "Korpus", new Vector3(0, height * 0.5f - 0.02f, 0), new Vector3(width, height - 0.04f, depth), wrDado, 0.01f, true);
            Part(a, "Platte", new Vector3(0, height - 0.02f, 0.01f), new Vector3(width + 0.06f, 0.04f, depth + 0.05f), wrTrim, 0.012f);
            float each = width / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = -width * 0.5f + each * (i + 0.5f);
                Part(a, "Tuer", new Vector3(x, height * 0.46f, depth * 0.5f + 0.006f), new Vector3(each - 0.05f, height * 0.68f, 0.016f), wrTrim, 0.008f);
                Part(a, "Fuellung", new Vector3(x, height * 0.46f, depth * 0.5f + 0.015f), new Vector3(each - 0.14f, height * 0.56f, 0.01f), wrDado, 0.005f);
                Part(a, "Knopf", new Vector3(x + (i % 2 == 0 ? 1 : -1) * (each * 0.5f - 0.09f), height * 0.56f, depth * 0.5f + 0.03f),
                    Vector3.one * 0.035f, wrBrass, 0.017f);
            }
            return a;
        }

        /// <summary>Ein gedecktes Stück Tisch: Teller und Besteck.</summary>
        static void Plate(Vector3 top, float yaw)
        {
            var plate = MeshFactory.Lathe("teller", new[]
            {
                new Vector2(0, 0), new Vector2(0.085f, 0.002f), new Vector2(0.13f, 0.018f), new Vector2(0.124f, 0.022f),
                new Vector2(0.082f, 0.009f), new Vector2(0, 0.008f)
            }, 28);
            Shape("Teller", house, W(top.x, top.y, top.z), plate, wrPorcelain);
            var a = Anchor("Besteck", top, yaw);
            foreach (float x in new[] { -0.17f, 0.17f })
                Part(a, "Besteck", new Vector3(x, 0.004f, 0), new Vector3(0.016f, 0.006f, 0.19f), wrEnamel, 0.003f);
        }

        /// <summary>Ein Blatt Papier mit ein paar Zeilen, an die Wand geheftet oder auf den Tisch gelegt.</summary>
        static Document Note(string id, Vector3 at, Vector3 turn, string prompt, string title, string body,
            TMP_FontAsset font, Transform parent = null)
        {
            var sheet = Box("Zettel " + id, parent != null ? parent : house, W(at.x, at.y, at.z), new Vector3(0.17f, 0.22f, 0.004f),
                paper, false, 0.001f);
            sheet.transform.rotation = Quaternion.Euler(turn);
            for (int i = 0; i < 6; i++)
            {
                var line = Box("Zeile", sheet.transform, sheet.transform.TransformPoint(new Vector3(-0.008f * (i % 3), 0.06f - i * 0.024f, -0.004f)),
                    new Vector3(0.12f - 0.012f * (i % 3), 0.004f, 0.001f), black, false, 0.0004f);
                line.transform.rotation = sheet.transform.rotation;
            }
            Box("Nadel", sheet.transform, sheet.transform.TransformPoint(new Vector3(0, 0.095f, -0.01f)), Vector3.one * 0.018f,
                mugRed, false, 0.009f).transform.rotation = sheet.transform.rotation;
            Aim(sheet, new Vector3(0.2f, 0.26f, 0.06f));
            var doc = sheet.AddComponent<Document>();
            doc.id = id;
            doc.prompt = prompt;
            doc.title = title;
            doc.body = body;
            doc.font = font;
            return doc;
        }

        /// <summary>Vierzackiger Stern über Dingen, die man mitnehmen kann.</summary>
        static void Sparkle(Transform item, Vector3 world)
        {
            var go = Shape("Funkeln", item, world, GlintMesh(), wrGlint);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = Vector3.zero; // Glint lässt es im Spiel aufblitzen
            go.AddComponent<Glint>();
        }

        static Mesh glintMesh;

        static Mesh GlintMesh()
        {
            if (glintMesh != null) return glintMesh;
            var vertices = new Vector3[9];
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f, radius = i % 2 == 0 ? 0.5f : 0.07f;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * radius;
            }
            var triangles = new int[48];
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8 + 1;
                triangles[i * 6] = 0; triangles[i * 6 + 1] = i + 1; triangles[i * 6 + 2] = next;
                triangles[i * 6 + 3] = 0; triangles[i * 6 + 4] = next; triangles[i * 6 + 5] = i + 1;
            }
            var mesh = new Mesh { vertices = vertices, triangles = triangles, uv = new Vector2[9] };
            mesh.RecalculateNormals();
            return glintMesh = MeshFactory.Save(mesh);
        }

        /// <summary>Gezackte Fichte: mehrere Kränze mit unregelmäßigen Spitzen.</summary>
        static Mesh SpruceMesh(int seed)
        {
            var random = new System.Random(seed);
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            const int tiers = 7, points = 13;
            for (int t = 0; t < tiers; t++)
            {
                float k = t / (float)(tiers - 1);
                float low = 0.25f + k * 2.1f, radius = Mathf.Lerp(0.95f, 0.22f, k), height = Mathf.Lerp(0.75f, 0.55f, k);
                int tip = vertices.Count;
                vertices.Add(new Vector3(0, low + height, 0));
                float turn = (float)random.NextDouble() * 6.28f;
                for (int i = 0; i < points * 2; i++)
                {
                    float angle = turn + i * Mathf.PI / points;
                    float reach = radius * (i % 2 == 0 ? 0.8f + (float)random.NextDouble() * 0.45f : 0.5f);
                    float droop = i % 2 == 0 ? -0.1f * (float)random.NextDouble() : 0.12f;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * reach, low + droop, Mathf.Sin(angle) * reach));
                }
                for (int i = 0; i < points * 2; i++)
                    triangles.AddRange(new[] { tip, tip + 1 + (i + 1) % (points * 2), tip + 1 + i });
            }
            // Unterseite mit eigenen Punkten, sonst heben sich die Normalen auf.
            int front = vertices.Count, count = triangles.Count;
            for (int i = 0; i < front; i++) vertices.Add(vertices[i]);
            for (int i = 0; i < count; i += 3)
                triangles.AddRange(new[] { triangles[i] + front, triangles[i + 2] + front, triangles[i + 1] + front });
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return MeshFactory.Save(mesh);
        }
    }
}
