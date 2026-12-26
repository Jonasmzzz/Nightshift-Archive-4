using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Blick aus dem Fenster: nasse Straße zwei Stockwerke tiefer, Laternen, parkende Autos und
    /// gegenüber ein Wohnhaus mit Nachbarn. Genau ein Fenster brennt.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const float Street = -6.1f;     // die Wohnung liegt im 2. Stock
        const float Across = 12f;       // Vorderkante der Häuser gegenüber
        const float Walk = Street + 0.12f;
        static readonly Color SkyTop = new Color(0.025f, 0.033f, 0.065f);

        static Material outFrame, outGlass, outCurtain, outShutter, outStone, outIron, outRoof, outAsphalt, outPavement,
            outWood, outTyre, outMarking, outBark, outLampGlass;

        static void BuildOutside()
        {
            var outside = Group("Draussen");
            CreateOutsideMaterials();

            var b = new GeometryBatch();
            var random = new System.Random(41);
            BuildStreet(b);
            outDark.Clear();
            BuildHouses(b, random);
            var windows = new List<Vector4>(outDark); // die Häuser quer zählen nicht mit
            BuildStreetThings(b, random);
            BuildLitRoom(outside, b);
            b.Build(outside);

            // Quer stehende Häuser schließen die Straße an beiden Enden ab.
            StreetEnd(outside, random, 90f, -12.5f, 3f);
            StreetEnd(outside, random, -90f, -3f, 12.5f);

            BuildSky(outside);
            BuildStreetLamps(outside);
            BuildStreetLife(outside, windows);
            BuildOutsideLights(outside);
            Rain(outside);
        }

        // ---- Materialien ----

        static Material Plaster(string name, string tint) =>
            AssetLibrary.Surface(name, "painted_plaster_wall", 2.6f, tint, 0.45f, 0.9f);

        static void CreateOutsideMaterials()
        {
            outFrame = Mat("Aussen_Rahmen", "#a9a89f", 0.35f);
            outGlass = Mat("Aussen_Glas", "#0a101e", 0.93f, metallic: 0.35f);
            outCurtain = Mat("Aussen_Gardine", "#4b5262", 0.05f);
            outShutter = Mat("Aussen_Rollladen", "#6d6c66", 0.2f);
            outStone = AssetLibrary.Surface("Aussen_Sockel", "white_plaster_02", 1.6f, "#6c6862", 0.3f, 1.2f);
            outIron = Mat("Aussen_Eisen", "#17191e", 0.55f, metallic: 0.6f);
            outWood = Mat("Aussen_Holztuer", "#3c2418", 0.5f);
            outTyre = Mat("Aussen_Reifen", "#0b0b0d", 0.25f);
            outMarking = Mat("Aussen_Markierung", "#8e8f8c", 0.6f);
            outBark = Mat("Aussen_Rinde", "#2b231d", 0.2f);
            outLampGlass = Mat("Aussen_Laternenglas", "#ffcf8a", emission: new Color(4.5f, 2.6f, 1f));

            // Dachziegel: versetzte Reihen
            outRoof = Mat("Aussen_Dach", "#ffffff", 0.45f);
            outRoof.SetTexture("_BaseMap", Generated("dachziegel", 256, 256, (u, v) =>
            {
                float row = v * 8f;
                float col = u * 8f + ((int)row % 2) * 0.5f;
                float edge = row % 1f < 0.14f || col % 1f < 0.07f ? 0.45f : 0.75f + 0.25f * (row % 1f);
                float n = 0.85f + 0.3f * Mathf.PerlinNoise((int)col * 3.7f, (int)row * 5.1f);
                return new Color(0.23f * edge * n, 0.12f * edge * n, 0.10f * edge * n, 1);
            }, false, true));
            outRoof.SetTextureScale("_BaseMap", Vector2.one / 2.2f);

            // Nasser Asphalt: im Alphakanal steckt der Glanz, Pfützen spiegeln.
            outAsphalt = Wet("Aussen_Asphalt", "asphalt", 6f, (u, v) =>
            {
                float grain = Mathf.PerlinNoise(u * 190f, v * 190f) * 0.6f + Mathf.PerlinNoise(u * 63f, v * 63f) * 0.4f;
                float puddle = Mathf.SmoothStep(0, 1, (Fractal(u, v) - 0.5f) * 3.5f);
                float shade = Mathf.Lerp(0.07f + grain * 0.09f, 0.08f, puddle);
                return new Color(shade, shade * 1.04f, shade * 1.14f, Mathf.Lerp(0.58f + grain * 0.12f, 0.9f, puddle));
            });

            // Gehwegplatten, 0,5 m
            outPavement = Wet("Aussen_Gehweg", "gehweg", 2f, (u, v) =>
            {
                float x = u * 4f, y = v * 4f;
                bool joint = x % 1f < 0.035f || y % 1f < 0.035f;
                float stone = 0.17f + 0.07f * Mathf.PerlinNoise((int)x * 7.3f, (int)y * 4.9f) +
                    0.05f * Mathf.PerlinNoise(u * 80f, v * 80f);
                if (joint) stone = 0.06f;
                float puddle = Mathf.SmoothStep(0, 1, (Fractal(u + 0.37f, v + 0.11f) - 0.52f) * 3.5f);
                return new Color(stone, stone * 1.02f, stone * 1.08f, joint ? 0.3f : Mathf.Lerp(0.5f, 0.9f, puddle));
            });
        }

        /// <summary>Wiederholbares Rauschen (kachelt an den Rändern).</summary>
        static float Fractal(float u, float v)
        {
            float Tiled(float scale, float shift)
            {
                float x = Mathf.Repeat(u, 1f), y = Mathf.Repeat(v, 1f);
                float a = Mathf.PerlinNoise(x * scale + shift, y * scale);
                float b = Mathf.PerlinNoise((x - 1) * scale + shift, y * scale);
                float c = Mathf.PerlinNoise(x * scale + shift, (y - 1) * scale);
                float d = Mathf.PerlinNoise((x - 1) * scale + shift, (y - 1) * scale);
                return Mathf.Lerp(Mathf.Lerp(a, b, x), Mathf.Lerp(c, d, x), y);
            }
            return Tiled(4f, 1.3f) * 0.7f + Tiled(11f, 8.7f) * 0.3f;
        }

        static Material Wet(string name, string texture, float meters, System.Func<float, float, Color> paint)
        {
            var m = Mat(name, "#ffffff", 1f);
            m.SetTexture("_BaseMap", Generated(texture, 512, 512, paint, false, true));
            m.SetTextureScale("_BaseMap", Vector2.one / meters);
            m.SetFloat("_SmoothnessTextureChannel", 1);
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            return m;
        }

        // ---- Straße ----

        static void Slab(GeometryBatch b, Material material, float z0, float z1, float top) =>
            b.Box(material, new Vector3(0, top - 0.1f, (z0 + z1) * 0.5f), new Vector3(150, 0.2f, z1 - z0));

        static void BuildStreet(GeometryBatch b)
        {
            Slab(b, outPavement, 2.4f, 4.0f, Walk);
            Slab(b, outAsphalt, 4.0f, 9.2f, Street);
            Slab(b, outPavement, 9.2f, Across + 0.3f, Walk);
            foreach (float z in new[] { 4.0f, 9.2f })
                b.Box(outStone, new Vector3(0, Street + 0.06f, z), new Vector3(150, 0.13f, 0.14f));
            for (float x = -58; x < 58; x += 2.6f)
                b.Box(outMarking, new Vector3(x, Street + 0.002f, 7.45f), new Vector3(1.2f, 0.004f, 0.1f));
            foreach (float x in new[] { -5.6f, 2.1f, 11f })
                b.Cylinder(outIron, new Vector3(x, Street, 6.7f), new Vector3(x, Street + 0.008f, 6.7f), 0.33f, 0.33f, 20);

            // Unter der Laterne ist eine Stelle trocken (der Gedanke am Fenster spielt darauf an).
            var dry = Mat("Aussen_Trockene_Stelle", "#ffffff", 0.05f, transparent: true);
            dry.SetTexture("_BaseMap", Generated("trocken", 128, 128, (u, v) =>
            {
                float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                d += (Mathf.PerlinNoise(u * 9f, v * 9f) - 0.5f) * 0.25f;
                return new Color(0.27f, 0.25f, 0.23f, Mathf.Clamp01((0.85f - d) * 5f));
            }, true));
            Quad("Trockene Stelle", GameObject.Find("Draussen").transform, new Vector3(-2.35f, Walk + 0.004f, 9.85f),
                new Vector2(0.95f, 0.75f), dry, Quaternion.Euler(90, 0, 0));
        }

        // ---- Häuser ----

        struct Opening
        {
            public float x, width, bottom, top;
            public Opening(float x, float width, float bottom, float top)
            {
                this.x = x;
                this.width = width;
                this.bottom = bottom;
                this.top = top;
            }
        }

        /// <summary>Mauerstreifen mit ausgesparten Öffnungen (von links nach rechts).</summary>
        static void Wall(GeometryBatch b, Material m, float x0, float x1, float y0, float y1, float z, Opening[] openings)
        {
            const float depth = 0.34f;
            void Piece(float left, float right, float bottom, float top)
            {
                if (right - left < 0.01f || top - bottom < 0.01f) return;
                b.Box(m, new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, z + depth * 0.5f),
                    new Vector3(right - left, top - bottom, depth));
            }

            float x = x0;
            foreach (var o in openings)
            {
                float left = o.x - o.width * 0.5f, right = o.x + o.width * 0.5f;
                Piece(x, left, y0, y1);
                Piece(left, right, y0, o.bottom);
                Piece(left, right, o.top, y1);
                x = right;
            }
            Piece(x, x1, y0, y1);
        }

        /// <summary>Rahmen, Kreuz und Fensterbrett; die Scheibe nur, wenn kein Licht brennt.</summary>
        static void WindowParts(GeometryBatch b, Material surround, Opening o, float z, bool glass)
        {
            float cy = (o.bottom + o.top) * 0.5f, h = o.top - o.bottom, fz = z + 0.17f;
            foreach (float y in new[] { o.bottom + 0.035f, o.top - 0.035f })
                b.Box(outFrame, new Vector3(o.x, y, fz), new Vector3(o.width, 0.07f, 0.07f));
            foreach (float x in new[] { o.x - o.width * 0.5f + 0.035f, o.x + o.width * 0.5f - 0.035f, o.x })
                b.Box(outFrame, new Vector3(x, cy, fz), new Vector3(0.065f, h, 0.06f));
            b.Box(outFrame, new Vector3(o.x, o.bottom + h * 0.68f, fz), new Vector3(o.width, 0.045f, 0.05f));
            if (glass) b.Box(outGlass, new Vector3(o.x, cy, z + 0.22f), new Vector3(o.width, h, 0.02f));

            b.Box(outStone, new Vector3(o.x, o.bottom - 0.035f, z - 0.03f), new Vector3(o.width + 0.18f, 0.07f, 0.18f));
            // Fasche: schmaler, vorspringender Rand
            b.Box(surround, new Vector3(o.x, o.top + 0.08f, z - 0.02f), new Vector3(o.width + 0.26f, 0.14f, 0.06f));
            foreach (float s in new[] { -1f, 1f })
                b.Box(surround, new Vector3(o.x + s * (o.width * 0.5f + 0.06f), cy, z - 0.012f), new Vector3(0.1f, h, 0.05f));
        }

        /// <summary>Was man in dunklen Fenstern sieht: Gardinen, halbe Rollläden oder nichts.</summary>
        static void WindowDressing(GeometryBatch b, System.Random random, Opening o, float z)
        {
            float h = o.top - o.bottom;
            switch (random.Next(6))
            {
                case 0:
                    foreach (float s in new[] { -1f, 1f })
                        b.Box(outCurtain, new Vector3(o.x + s * o.width * 0.32f, (o.bottom + o.top) * 0.5f, z + 0.205f),
                            new Vector3(o.width * 0.26f, h - 0.1f, 0.005f));
                    break;
                case 1:
                    b.Box(outCurtain, new Vector3(o.x - o.width * 0.27f, (o.bottom + o.top) * 0.5f, z + 0.205f),
                        new Vector3(o.width * 0.4f, h - 0.1f, 0.005f));
                    break;
                case 2:
                case 3:
                    int slats = 3 + random.Next(9);
                    for (int i = 0; i < slats; i++)
                        b.Box(outShutter, new Vector3(o.x, o.top - 0.11f - i * 0.085f, z + 0.11f),
                            new Vector3(o.width - 0.12f, 0.075f, 0.03f));
                    break;
            }
        }

        static void Balcony(GeometryBatch b, float x, float floorY, float z, float width)
        {
            b.Box(outStone, new Vector3(x, floorY + 0.05f, z - 0.4f), new Vector3(width, 0.14f, 0.85f));
            float front = z - 0.8f, top = floorY + 1.12f;
            b.Box(outIron, new Vector3(x, top, front), new Vector3(width, 0.05f, 0.05f));
            for (float px = x - width * 0.5f + 0.03f; px <= x + width * 0.5f; px += 0.13f)
                b.Box(outIron, new Vector3(px, floorY + 0.62f, front), new Vector3(0.018f, 1f, 0.018f));
            foreach (float s in new[] { -1f, 1f })
                b.Box(outIron, new Vector3(x + s * (width * 0.5f - 0.02f), top, z - 0.4f), new Vector3(0.04f, 0.04f, 0.8f));
        }

        static void Roof(GeometryBatch b, float x0, float x1, float eave, float z)
        {
            const float length = 3.4f, angle = 36f;
            float middle = (x0 + x1) * 0.5f, width = x1 - x0;
            var rise = new Vector3(0, Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
            b.Box(outRoof, new Vector3(middle, eave + 0.1f, z - 0.2f) + rise * (length * 0.5f),
                new Vector3(width, 0.12f, length), Quaternion.Euler(-angle, 0, 0));
            b.Box(outIron, new Vector3(middle, eave + 0.04f, z - 0.24f), new Vector3(width, 0.1f, 0.14f));

            for (float x = x0 + 2.3f; x < x1 - 1f; x += 5.4f)
            {
                var chimney = new Vector3(x, eave + 1.95f, z + 1.9f);
                b.Box(outStone, chimney, new Vector3(0.55f, 1.1f, 0.4f));
                b.Box(outIron, chimney + Vector3.up * 0.6f, new Vector3(0.64f, 0.08f, 0.48f));
                b.Cylinder(outIron, chimney + new Vector3(0.7f, 0.2f, 0), chimney + new Vector3(0.7f, 1.6f, 0), 0.015f, 0.01f, 6);
                for (int i = 0; i < 3; i++)
                    b.Box(outIron, chimney + new Vector3(0.7f, 1.1f + i * 0.2f, 0), new Vector3(0.45f - i * 0.08f, 0.015f, 0.015f));
            }
        }

        /// <summary>Ein Haus: Erdgeschoss aus Sockelstein, darüber "floors" Stockwerke mit Fensterreihen.</summary>
        static void House(GeometryBatch b, System.Random random, Material wall, float x0, float x1, float z, float ground,
            float floorHeight, int floors, float[] columns, float windowWidth, System.Func<int, int, bool> skipGlass = null)
        {
            var surround = outFrame;
            float baseY = Street + ground;
            for (int floor = 0; floor < floors; floor++)
            {
                float y = baseY + floor * floorHeight;
                var openings = new Opening[columns.Length];
                for (int i = 0; i < columns.Length; i++)
                    openings[i] = new Opening(columns[i], windowWidth, y + 0.9f, y + 2.3f);
                Wall(b, wall, x0, x1, y, y + floorHeight, z, openings);

                for (int i = 0; i < openings.Length; i++)
                {
                    bool lit = skipGlass != null && skipGlass(floor, i);
                    WindowParts(b, surround, openings[i], z, !lit);
                    if (!lit)
                    {
                        WindowDressing(b, random, openings[i], z);
                        outDark.Add(new Vector4(openings[i].x, (openings[i].bottom + openings[i].top) * 0.5f, z, openings[i].width));
                    }
                }
                b.Box(outStone, new Vector3((x0 + x1) * 0.5f, y + 0.02f, z - 0.03f), new Vector3(x1 - x0, 0.11f, 0.1f));
            }

            float eave = baseY + floors * floorHeight;
            Roof(b, x0, x1, eave, z);
            // Seitenwände, damit man an den Enden nicht hindurchsieht
            foreach (float x in new[] { x0 + 0.1f, x1 - 0.1f })
                b.Box(wall, new Vector3(x, (Street + eave) * 0.5f, z + 3f), new Vector3(0.2f, eave - Street, 5.6f));
            // Fallrohr
            b.Cylinder(outIron, new Vector3(x0 + 0.25f, Street, z - 0.08f), new Vector3(x0 + 0.25f, eave, z - 0.08f), 0.055f, 0.055f, 8);
        }

        static void GroundFloor(GeometryBatch b, float x0, float x1, float z, float height, float[] columns, int door)
        {
            var openings = new Opening[columns.Length];
            for (int i = 0; i < columns.Length; i++)
                openings[i] = i == door
                    ? new Opening(columns[i], 1.35f, Street + 0.36f, Street + 2.75f)
                    : new Opening(columns[i], 1.5f, Street + 1.05f, Street + 2.45f);
            Wall(b, outStone, x0, x1, Street, Street + height, z - 0.05f, openings);

            for (int i = 0; i < openings.Length; i++)
            {
                var o = openings[i];
                if (i == door)
                {
                    b.Box(outWood, new Vector3(o.x, Street + 1.45f, z + 0.2f), new Vector3(o.width, 2.2f, 0.08f));
                    foreach (float y in new[] { 0.95f, 1.85f })
                        b.Box(outWood, new Vector3(o.x, Street + y, z + 0.14f), new Vector3(o.width - 0.35f, 0.65f, 0.04f));
                    b.Box(outGlass, new Vector3(o.x, Street + 2.66f, z + 0.2f), new Vector3(o.width, 0.2f, 0.03f));
                    b.Box(outFrame, new Vector3(o.x + 0.4f, Street + 1.42f, z + 0.11f), new Vector3(0.05f, 0.18f, 0.04f));
                    b.Box(outFrame, new Vector3(o.x + 0.95f, Street + 1.5f, z - 0.07f), new Vector3(0.2f, 0.34f, 0.03f));
                    for (int step = 0; step < 2; step++)
                        b.Box(outStone, new Vector3(o.x, Street + 0.18f + step * 0.12f, z - 0.45f + step * 0.22f),
                            new Vector3(1.8f - step * 0.15f, 0.12f, 0.6f - step * 0.1f));
                    b.Box(outLampGlass, new Vector3(o.x, Street + 2.93f, z - 0.1f), new Vector3(0.22f, 0.12f, 0.08f));
                    continue;
                }

                WindowParts(b, outStone, o, z, true);
                for (float x = o.x - o.width * 0.5f + 0.12f; x < o.x + o.width * 0.5f; x += 0.16f)
                    b.Box(outIron, new Vector3(x, (o.bottom + o.top) * 0.5f, z - 0.01f), new Vector3(0.018f, o.top - o.bottom, 0.018f));
            }
        }

        static float[] Spread(float x0, float x1, float spacing)
        {
            var list = new List<float>();
            for (float x = x0 + spacing * 0.6f; x < x1 - spacing * 0.4f; x += spacing) list.Add(x);
            return list.ToArray();
        }

        static void BuildHouses(GeometryBatch b, System.Random random)
        {
            // Gegenüber: Altbau, Fensterachsen wie bei uns. Die mittlere liegt genau vor dem eigenen Fenster.
            var columns = new[] { -6.5f, -3.4f, -0.3f, 2.8f, 5.9f };
            var ochre = Plaster("Aussen_Putz_Ocker", "#b39a78");
            GroundFloor(b, -8.3f, 7.7f, Across, 3.2f, columns, 1);
            House(b, random, ochre, -8.3f, 7.7f, Across, 3.2f, 2.9f, 3, columns, 1.7f,
                (floor, column) => floor == 1 && column == 2);
            foreach (int floor in new[] { 1, 2 })
            foreach (float x in new[] { columns[0], columns[4] })
                Balcony(b, x, Street + 3.2f + floor * 2.9f, Across, 2.2f);

            // Nachbarhäuser, anders hoch und anders verputzt
            var grey = Plaster("Aussen_Putz_Grau", "#8b94a3");
            var left = Spread(-27f, -8.3f, 2.6f);
            GroundFloor(b, -27f, -8.3f, Across + 0.25f, 3f, left, 4);
            House(b, random, grey, -27f, -8.3f, Across + 0.25f, 3f, 2.75f, 4, left, 1.3f);

            var rose = Plaster("Aussen_Putz_Rot", "#96695c");
            var right = Spread(7.7f, 27f, 2.9f);
            GroundFloor(b, 7.7f, 27f, Across - 0.3f, 3.4f, right, 1);
            House(b, random, rose, 7.7f, 27f, Across - 0.3f, 3.4f, 3.05f, 2, right, 1.5f);

            // Weiter die Straße entlang
            void Row(Material wall, float x0, float x1, float z, float floorHeight, int floors, float spacing)
            {
                var windows = Spread(x0, x1, spacing);
                GroundFloor(b, x0, x1, z, 3.2f, windows, 2);
                House(b, random, wall, x0, x1, z, 3.2f, floorHeight, floors, windows, 1.4f);
            }
            Row(rose, -43f, -27f, Across - 0.15f, 3f, 3, 2.9f);
            Row(ochre, -60f, -43f, Across + 0.2f, 2.8f, 4, 2.8f);
            Row(grey, 27f, 43f, Across + 0.15f, 2.8f, 4, 2.7f);
            Row(ochre, 43f, 60f, Across - 0.1f, 3f, 3, 3f);
        }

        /// <summary>Das eine beleuchtete Zimmer gegenüber. Erst nach dem Klopfen steht dort jemand.</summary>
        static void BuildLitRoom(Transform outside, GeometryBatch b)
        {
            const float x = -0.3f;
            float sill = Street + 3.2f + 2.9f + 0.9f, z = Across;

            var room = Mat("Aussen_Zimmer", "#ffffff", unlit: true);
            room.SetTexture("_BaseMap", Generated("zimmer_gegenueber", 256, 192, (u, v) =>
            {
                float lamp = Mathf.Exp(-((u - 0.22f) * (u - 0.22f) * 5f + (v - 0.62f) * (v - 0.62f) * 6f));
                var c = Color.Lerp(new Color(0.2f, 0.11f, 0.06f), new Color(0.95f, 0.66f, 0.32f), lamp);
                if (u > 0.6f && u < 0.76f && v > 0.55f && v < 0.75f) c *= 0.55f;          // Bild an der Wand
                if (u > 0.55f && v < 0.33f) c *= 0.6f;                                     // Schrank
                if (u > 0.55f && v > 0.33f && v < 0.36f) c *= 0.4f;
                c *= 0.95f + 0.1f * Mathf.PerlinNoise(u * 60f, v * 60f);
                c.a = 1;
                return c;
            }));
            Quad("Zimmer gegenueber", outside, new Vector3(x, sill + 0.7f, z + 0.75f), new Vector2(2.6f, 2.1f), room);

            var shade = Mat("Aussen_Schirm", "#ffd596", unlit: true);
            b.Cylinder(outIron, new Vector3(x - 0.55f, sill - 0.3f, z + 0.55f), new Vector3(x - 0.55f, sill + 0.75f, z + 0.55f), 0.015f, 0.015f, 6);
            b.Cylinder(shade, new Vector3(x - 0.55f, sill + 0.72f, z + 0.55f), new Vector3(x - 0.55f, sill + 0.98f, z + 0.55f), 0.16f, 0.09f, 14);

            var curtain = Mat("Aussen_Vorhang_warm", "#8a4b26", unlit: true);
            for (int i = 0; i < 5; i++)
                b.Box(curtain, new Vector3(x + 0.53f + i * 0.072f, sill + 0.68f, z + 0.3f + (i % 2) * 0.03f),
                    new Vector3(0.068f, 1.36f, 0.02f));

            var watcher = Character(outside, Figur.Aussendienst, new Vector3(x + 0.27f, sill - 0.9f, z + 0.42f), 180);
            watcher.name = "Gestalt";
            Breathe(watcher, 14);
            watcher.gameObject.AddComponent<AppearsUnseen>().hideFlag = "figureGone"; // "flag" bleibt "knocked"
            PointLight("Fensterschein gegenueber", outside, new Vector3(x, sill + 0.5f, z - 0.45f), "#ffb468", 1.6f, 3.2f);
        }

        // ---- Dinge auf der Straße ----

        static void Car(GeometryBatch b, Material paint, float x, float z, bool hatchback)
        {
            var at = new Vector3(x, Street, z);
            var body = hatchback
                ? new[] { V(-1.9f, 0.27f), V(-1.98f, 0.45f), V(-1.97f, 0.8f), V(-1.86f, 0.98f), V(-1.3f, 1.02f), V(0.95f, 0.96f),
                    V(1.5f, 0.87f), V(1.86f, 0.76f), V(1.98f, 0.55f), V(1.96f, 0.36f), V(1.8f, 0.26f), V(-1.6f, 0.24f) }
                : new[] { V(-2.1f, 0.28f), V(-2.19f, 0.5f), V(-2.15f, 0.82f), V(-1.95f, 0.94f), V(-1.3f, 0.98f), V(0.95f, 0.94f),
                    V(1.55f, 0.85f), V(2.04f, 0.73f), V(2.18f, 0.53f), V(2.15f, 0.36f), V(2f, 0.27f), V(-1.8f, 0.25f) };
            var glass = hatchback
                ? new[] { V(-1.82f, 0.96f), V(-1.68f, 1.28f), V(-1.45f, 1.45f), V(-0.6f, 1.5f), V(0.2f, 1.46f), V(0.62f, 1.28f), V(1.1f, 0.93f) }
                : new[] { V(-1.5f, 0.93f), V(-1.05f, 1.27f), V(-0.72f, 1.41f), V(-0.2f, 1.45f), V(0.3f, 1.41f), V(0.62f, 1.25f), V(1.06f, 0.91f) };
            // Dach und Mittelsäule sitzen bündig auf der Verglasung
            var roof = hatchback
                ? new[] { V(-1.5f, 1.41f), V(-1.43f, 1.47f), V(-0.6f, 1.53f), V(0.2f, 1.49f), V(0.34f, 1.41f) }
                : new[] { V(-0.8f, 1.37f), V(-0.7f, 1.43f), V(-0.2f, 1.475f), V(0.3f, 1.435f), V(0.42f, 1.37f) };

            b.Extrude(paint, body, at, 1.76f, 0.12f);
            b.Extrude(outGlass, glass, at, 1.56f, 0.09f);
            b.Extrude(paint, roof, at, 1.5f, 0.07f);
            foreach (float px in hatchback ? new[] { -1.15f, -0.3f } : new[] { -0.28f })
                b.Box(paint, at + new Vector3(px, 1.18f, 0), new Vector3(0.09f, 0.52f, 1.575f));

            float front = hatchback ? 1.98f : 2.18f, back = hatchback ? -1.98f : -2.2f, axle = hatchback ? 1.3f : 1.42f;
            var chromeLike = outFrame;
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float wx in new[] { -axle, axle })
                {
                    var hub = at + new Vector3(wx, 0.32f, side * 0.79f);
                    b.Cylinder(outTyre, hub - Vector3.forward * 0.11f, hub + Vector3.forward * 0.11f, 0.33f, 0.33f, 18);
                    b.Cylinder(chromeLike, hub, hub + Vector3.forward * (side * 0.118f), 0.17f, 0.15f, 12);
                }
                b.Box(chromeLike, at + new Vector3(front - 0.02f, 0.6f, side * 0.6f), new Vector3(0.06f, 0.11f, 0.3f));
                b.Box(Mat("Aussen_Ruecklicht", "#6e1512", 0.8f), at + new Vector3(back + 0.02f, 0.72f, side * 0.66f), new Vector3(0.06f, 0.13f, 0.22f));
                b.Box(paint, at + new Vector3(0.95f, 0.98f, side * 0.92f), new Vector3(0.14f, 0.11f, 0.18f));
            }
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static void Tree(GeometryBatch b, System.Random random, Vector3 from, Vector3 direction, float length, float radius, int depth)
        {
            var to = from + direction.normalized * length;
            b.Cylinder(outBark, from, to, radius, radius * 0.68f, depth > 2 ? 8 : 5);
            if (depth == 0) return;
            int branches = 2 + random.Next(2);
            for (int i = 0; i < branches; i++)
            {
                var spread = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() * 0.5f - 0.1f,
                    ((float)random.NextDouble() - 0.5f) * 0.7f);
                Tree(b, random, Vector3.Lerp(from, to, i == 0 ? 1f : 0.65f + 0.3f * (float)random.NextDouble()),
                    direction.normalized + spread * 1.6f, length * 0.74f, radius * 0.6f, depth - 1);
            }
        }

        static void Bicycle(GeometryBatch b, Vector3 at)
        {
            var frame = Mat("Aussen_Rad", "#1f6466", 0.6f, metallic: 0.4f);
            var rear = at + new Vector3(-0.52f, 0.34f, 0);
            var front = at + new Vector3(0.52f, 0.34f, 0);
            foreach (var hub in new[] { rear, front })
                for (int i = 0; i < 20; i++)
                {
                    float a = i / 20f * Mathf.PI * 2f, c = (i + 1) / 20f * Mathf.PI * 2f;
                    b.Cylinder(outTyre, hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.33f,
                        hub + new Vector3(Mathf.Cos(c), Mathf.Sin(c), 0) * 0.33f, 0.022f, 0.022f, 5);
                    if (i % 2 == 0)
                        b.Cylinder(outFrame, hub, hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.31f, 0.003f, 0.003f, 3);
                }

            var pedals = at + new Vector3(-0.04f, 0.32f, 0);
            var saddle = at + new Vector3(-0.22f, 0.82f, 0);
            var head = at + new Vector3(0.36f, 0.78f, 0);
            foreach (var (from, to) in new[] { (rear, pedals), (rear, saddle), (pedals, saddle), (pedals, head), (saddle, head), (head, front) })
                b.Cylinder(frame, from, to, 0.018f, 0.018f, 6);
            b.Box(outTyre, saddle + Vector3.up * 0.03f, new Vector3(0.24f, 0.05f, 0.09f));
            b.Cylinder(outIron, head, head + Vector3.up * 0.2f, 0.015f, 0.015f, 6);
            b.Box(outIron, head + Vector3.up * 0.2f, new Vector3(0.05f, 0.03f, 0.42f));
        }

        static void BuildStreetThings(GeometryBatch b, System.Random random)
        {
            Car(b, Mat("Aussen_Lack_Rot", "#5c1418", 0.86f, metallic: 0.55f), -2.7f, 4.95f, false);
            // Unter der Plane vor dem Haus steht seit Wochen ein Wagen, den niemand vermisst.
            var covered = Model("covered_car", null, new Vector3(3.9f, Street, 5.15f), 90);
            foreach (var part in covered.GetComponentsInChildren<Renderer>())
                part.sharedMaterial.SetColor("_BaseColor", new Color(0.3f, 0.34f, 0.4f));
            Car(b, Mat("Aussen_Lack_Blau", "#16264a", 0.86f, metallic: 0.55f), -8.4f, 4.95f, true);
            Car(b, Mat("Aussen_Lack_Weiss", "#a9aca8", 0.8f, metallic: 0.2f), 9.4f, 5f, false);

            // Mülltonnen
            var bins = new[] { Mat("Aussen_Tonne_Schwarz", "#1d1f23", 0.4f), Mat("Aussen_Tonne_Blau", "#1c3b69", 0.4f), Mat("Aussen_Tonne_Gelb", "#a98c1c", 0.4f) };
            for (int i = 0; i < bins.Length; i++)
            {
                var at = new Vector3(3.7f + i * 0.72f, Walk, 11.45f);
                b.Box(bins[i], at + Vector3.up * 0.55f, new Vector3(0.58f, 1.02f, 0.62f));
                b.Box(bins[i], at + Vector3.up * 1.09f, new Vector3(0.64f, 0.08f, 0.68f));
                foreach (float s in new[] { -0.22f, 0.22f })
                    b.Cylinder(outTyre, at + new Vector3(s - 0.04f, 0.09f, 0.3f), at + new Vector3(s + 0.04f, 0.09f, 0.3f), 0.09f, 0.09f, 10);
            }

            Bicycle(b, new Vector3(-6.3f, Walk, 11.55f));
            Tree(b, random, new Vector3(-7.6f, Walk, 9.9f), Vector3.up, 2.3f, 0.17f, 5);
            Tree(b, random, new Vector3(6.6f, Walk, 9.9f), Vector3.up, 2.1f, 0.15f, 5);

            for (float x = -12; x <= 12; x += 2.4f)
            {
                if (Mathf.Abs(x + 2.4f) < 1f) continue;
                b.Cylinder(outIron, new Vector3(x, Walk, 9.4f), new Vector3(x, Walk + 0.75f, 9.4f), 0.045f, 0.04f, 8);
            }
        }

        // ---- Himmel und Licht ----

        /// <summary>Wolkendecke als Zylinder rundherum, damit man nirgends ins Leere schaut.</summary>
        static void BuildSky(Transform outside)
        {
            const float radius = 70f, bottom = -14f, top = 46f;
            const int sides = 72;

            var sky = Mat("Himmel", "#ffffff", unlit: true);
            sky.SetTexture("_BaseMap", Generated("himmel", 1024, 256, (u, v) =>
            {
                float y = Mathf.Lerp(bottom, top, v), a = u * Mathf.PI * 2f;
                // unten von der Stadt angeleuchtet
                var c = Color.Lerp(new Color(0.2f, 0.15f, 0.18f), SkyTop, Mathf.SmoothStep(0, 1, (y - 12f) / 28f));
                // Rauschen auf einem Kreis abgetastet: nahtlos rundherum
                float clouds = Mathf.PerlinNoise(20f + Mathf.Cos(a) * 9f, 20f + Mathf.Sin(a) * 9f + v * 8f) * 0.65f +
                               Mathf.PerlinNoise(50f + Mathf.Cos(a) * 27f, 50f + Mathf.Sin(a) * 27f + v * 22f) * 0.35f;
                c *= Mathf.Lerp(0.6f + clouds * 0.85f, 1f, Mathf.SmoothStep(0, 1, (y - 34f) / 12f));
                c.a = 1;
                return c;
            }));

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var around = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius + 2f);
                vertices.Add(around + Vector3.up * bottom);
                vertices.Add(around + Vector3.up * top);
                uvs.Add(new Vector2(i / (float)sides, 0));
                uvs.Add(new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++)
            {
                int k = i * 2;
                // von innen sichtbar
                triangles.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            Shape("Himmel", outside, Vector3.zero, MeshFactory.Save(mesh), sky)
                .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void StreetEnd(Transform outside, System.Random random, float yaw, float x0, float x1)
        {
            var end = Group("Strassenende", outside);
            var b = new GeometryBatch();
            var windows = Spread(x0, x1, 2.9f);
            var wall = Plaster("Aussen_Putz_Ende", "#80767a");
            // gebaut wie ein Haus gegenüber, danach um 90 Grad gedreht
            GroundFloor(b, x0, x1, 58f, 3.2f, windows, -1);
            House(b, random, wall, x0, x1, 58f, 3.2f, 2.9f, 4, windows, 1.4f);
            b.Build(end);
            end.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void BuildStreetLamps(Transform outside)
        {
            void Lamp(Vector3 foot, float yaw, float power)
            {
                var probe = Model("street_lamp_01", outside, foot, yaw);
                float scale = 4.7f / BoundsOf(probe).size.y;
                Object.DestroyImmediate(probe);
                var lamp = Model("street_lamp_01", outside, foot, yaw, scale);

                // Der Leuchtenkopf ist das, was ganz oben sitzt.
                var bounds = BoundsOf(lamp);
                var sum = Vector3.zero;
                int count = 0;
                foreach (var filter in lamp.GetComponentsInChildren<MeshFilter>())
                foreach (var vertex in filter.sharedMesh.vertices)
                {
                    var p = filter.transform.TransformPoint(vertex);
                    if (p.y < bounds.max.y - bounds.size.y * 0.08f) continue;
                    sum += p;
                    count++;
                }
                var head = count > 0 ? sum / count : new Vector3(foot.x, bounds.max.y, foot.z);

                // Strahlt nur nach unten: so scheint nichts durch die Wände in die Wohnung.
                if (power > 0)
                {
                    SpotLight("Laternenlicht", outside, head + Vector3.down * 0.25f, new Vector3(90, 0, 0), "#ffa24a", power, 11f, 150f, false);
                    PointLight("Laternenschein", outside, head + Vector3.down * 0.3f, "#ffae5c", 0.8f, 1.6f);
                }
                var glow = new GeometryBatch();
                glow.Box(outLampGlass, head + Vector3.down * 0.17f, new Vector3(0.17f, 0.07f, 0.17f));
                glow.Build(lamp.transform.parent);
            }

            Lamp(new Vector3(-2.4f, Walk, 9.65f), 0, 26f);
            Lamp(new Vector3(2.5f, Walk, 3.65f), 180, 20f);
            Lamp(new Vector3(11.5f, Walk, 9.65f), 0, 22f);
            Lamp(new Vector3(-12.5f, Walk, 9.65f), 0, 22f);
            foreach (float x in new[] { -48f, -36f, -24f, 24f, 36f, 48f })
                Lamp(new Vector3(x, Walk, 9.65f), 0, 0);
        }

        static void BuildOutsideLights(Transform outside)
        {
            // Kühles Restlicht des bedeckten Himmels auf den Fassaden (strahlt vom Fenster weg).
            foreach (float x in new[] { -13f, -3.5f, 6.5f, 16f })
                SpotLight("Himmelslicht", outside, new Vector3(x, 8f, 3f), new Vector3(42, 0, 0), "#6f86bd", 24f, 19f, 130f, false);
            PointLight("Hauseingang", outside, new Vector3(-3.4f, Street + 2.75f, Across - 0.45f), "#ffc98a", 1.4f, 3.5f);

            var moon = new GameObject("Mondlicht").AddComponent<Light>();
            moon.transform.SetParent(outside);
            moon.type = LightType.Directional;
            moon.color = UIFactory.Hex("#6f86c8");
            moon.intensity = 0.4f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(28, 168, 0);
            RenderSettings.sun = moon;

            // Eigene Spiegelung für die nasse Straße
            var probe = new GameObject("Spiegelung Strasse").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(outside);
            probe.transform.position = new Vector3(0, -3.6f, 7.4f);
            probe.center = new Vector3(0, 2f, 0);
            probe.size = new Vector3(50, 12, 10);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = UIFactory.Hex("#0b0f1a");
        }
    }
}
