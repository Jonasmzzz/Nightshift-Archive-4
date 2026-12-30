using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Landstraße der Fahrt, entlang von <see cref="DriveRoute"/>: Stadtausfahrt, Felder, Brücke,
    /// Wald, Dorf, Tunnel, Baustelle, tiefer Wald. Alles steht in Abschnitten von 100 m, damit im Spiel
    /// nur die nahen an sind.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        // Wo was steht (Meter ab dem Start)
        const float TownEnd = 235, BrokenAt = 430, BridgeFrom = 620, BridgeTo = 700, VillageFrom = 990,
            VillageTo = 1190, TunnelFrom = 1330, TunnelTo = 1450, WorksFrom = 1494, WorksTo = 1537;

        class Road
        {
            public Vector3 origin;
            public Transform[] chunks;
            public readonly List<Transform> blinkers = new List<Transform>();
            public readonly List<DriveSequence.Obstacle> obstacles = new List<DriveSequence.Obstacle>();
            public readonly Dictionary<(int chunk, Material material), Band> bands =
                new Dictionary<(int, Material), Band>();
            public System.Random random = new System.Random(53);
            public Mesh[] spruces;
            public Material earth, bark, needles, post, reflector, rail, water, rock, concrete, red, white, amber, lit,
                hay, fence, lampGlow;
            public Material[] walls;

            /// <summary>Stelle an der Strecke in Weltmaßen.</summary>
            public Vector3 P(float s, float x = 0, float y = 0) => origin + DriveRoute.Point(s, x, y);
            public Quaternion F(float s) => DriveRoute.Facing(s);
            public int Index(float s) =>
                Mathf.Clamp(Mathf.FloorToInt((s - DriveRoute.First) / DriveRoute.Chunk), 0, chunks.Length - 1);
            public Transform At(float s) => chunks[Index(s)];
            /// <summary>In halben Metern, damit sich die Formen wiederholen.</summary>
            public float Range(float a, float b) => Mathf.Round((a + (float)random.NextDouble() * (b - a)) * 2f) * 0.5f;
        }

        class Band
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        static Road BuildRoad(Transform world, Vector3 origin)
        {
            var r = new Road { origin = origin };
            r.earth = Mat("Strecke_Erde", "#1a241a", 0.02f);
            r.bark = Mat("Strecke_Stamm", "#5a4636", 0.05f);
            r.needles = Mat("Strecke_Nadeln", "#33573c", 0.02f);
            r.post = Mat("Fahrt_Pfosten", "#c8cac4", 0.2f);
            r.reflector = Mat("Fahrt_Reflektor", "#ffb040", emission: new Color(2.2f, 1.2f, 0.2f));
            r.rail = Mat("Fahrt_Gelaender", "#3b4046", 0.5f, metallic: 0.6f);
            r.water = Mat("Fahrt_Wasser", "#04070b", 0.94f, metallic: 0.2f);
            r.rock = Mat("Fahrt_Fels", "#171a1c", 0.08f);
            r.concrete = Mat("Fahrt_Beton", "#4d4b47", 0.18f);
            r.red = Mat("Fahrt_Warnrot", "#b8261c", 0.35f, emission: new Color(0.35f, 0.03f, 0.02f));
            r.white = Mat("Fahrt_Warnweiss", "#d8d8d2", 0.35f, emission: new Color(0.22f, 0.22f, 0.2f));
            r.amber = Mat("Fahrt_Blinklicht", "#ffb020", emission: new Color(6f, 3f, 0.2f));
            r.lit = Mat("Fahrt_Fenster_an", "#ffcf8a", emission: new Color(1.5f, 1f, 0.5f));
            r.hay = Mat("Fahrt_Stroh", "#4a3f22", 0.05f);
            r.fence = Mat("Fahrt_Zaun", "#2c2219", 0.08f);
            r.lampGlow = Mat("Fahrt_Tunnellampe", "#ffb060", emission: new Color(4f, 2.1f, 0.6f));
            r.walls = new[] { "#5d554c", "#47505c", "#6a5142", "#565a50" }
                .Select((tint, i) => AssetLibrary.Surface($"Fahrt_Putz{i}", "painted_plaster_wall", 2.6f, tint, 0.2f, 1f))
                .ToArray();
            r.spruces = new[] { SpruceMesh(5), SpruceMesh(19), SpruceMesh(42) };

            int count = Mathf.CeilToInt((DriveRoute.Last - DriveRoute.First) / DriveRoute.Chunk);
            r.chunks = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                r.chunks[i] = Group($"Abschnitt {i:00}", world);
                r.chunks[i].position = origin;
            }

            Landscape(r);
            Town(r);
            Countryside(r);
            Bridge(r);
            Village(r);
            Tunnel(r);
            Works(r);
            Signs(r);
            LayBands(r);
            return r;
        }

        // ---- Boden ----

        /// <summary>Ein Band entlang der Strecke von x0 bis x1; die Textur läuft mit.</summary>
        static void Strip(Road r, float s0, float s1, float x0, float x1, float y, Material material)
        {
            var key = (r.Index((s0 + s1) * 0.5f), material);
            if (!r.bands.TryGetValue(key, out var band)) r.bands[key] = band = new Band();
            int steps = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / 2f)), first = band.vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)steps);
                band.vertices.Add(r.P(s, x0, y) - r.origin);
                band.vertices.Add(r.P(s, x1, y) - r.origin);
                band.uvs.Add(new Vector2(x0, s));
                band.uvs.Add(new Vector2(x1, s));
                if (i == steps) continue;
                int k = first + i * 2;
                band.triangles.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
        }

        static void LayBands(Road r)
        {
            foreach (var pair in r.bands)
            {
                var mesh = new Mesh();
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetUVs(0, pair.Value.uvs);
                mesh.SetTriangles(pair.Value.triangles, 0);
                mesh.RecalculateNormals();
                var band = Shape("Boden " + pair.Key.material.name, r.chunks[pair.Key.chunk], r.origin, MeshFactory.Save(mesh),
                    pair.Key.material);
                band.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static void Landscape(Road r)
        {
            // In kurzen Stücken, damit jedes nur die Lampen abbekommt, die wirklich in der Nähe sind.
            for (float s = DriveRoute.First; s < DriveRoute.Last - 1; s += 20f)
            {
                float e = Mathf.Min(s + 20f, DriveRoute.Last);
                Strip(r, s, e, -3.8f, 3.8f, 0, outAsphalt);
                Strip(r, s, e, -3.56f, -3.44f, 0.006f, outMarking);
                Strip(r, s, e, 3.44f, 3.56f, 0.006f, outMarking);
                bool bridge = s >= BridgeFrom && s < BridgeTo;
                if (bridge) continue;
                Strip(r, s, e, -46f, -3.8f, -0.04f, r.earth);
                Strip(r, s, e, 3.8f, 46f, -0.04f, r.earth);
            }
            for (float s = DriveRoute.First; s < DriveRoute.Last - 3; s += 8f)
                Strip(r, s, s + 3f, -0.07f, 0.07f, 0.008f, outMarking);

            // Leitpfosten
            for (float s = TownEnd + 5; s < DriveRoute.Last; s += 25f)
            {
                if (s > BridgeFrom - 4 && s < BridgeTo + 4 || s > TunnelFrom - 4 && s < TunnelTo + 4) continue;
                foreach (float x in new[] { -4.5f, 4.5f })
                {
                    var holder = Group("Pfosten", r.At(s));
                    holder.position = r.P(s, x);
                    Box("Stiel", holder, r.P(s, x, 0.5f), new Vector3(0.11f, 1f, 0.09f), r.post, false, 0.02f)
                        .transform.rotation = r.F(s);
                    Box("Reflektor", holder, r.P(s - 0.05f, x, 0.82f), new Vector3(0.06f, 0.14f, 0.012f), r.reflector, false, 0.004f)
                        .transform.rotation = r.F(s);
                }
            }
        }

        static GameObject Block(Road r, string name, float s, float x, float y, Vector3 size, Material material,
            float radius = 0.02f, float turn = 0)
        {
            var box = Box(name, r.At(s), r.P(s, x, y), size, material, false, radius);
            box.transform.rotation = r.F(s) * Quaternion.Euler(0, turn, 0);
            return box;
        }

        static void Lantern(Road r, float s, float side)
        {
            var lamp = Group("Laterne", r.At(s));
            lamp.position = r.P(s, side * 4.9f);
            var turn = r.F(s);
            Rod("Mast", lamp, r.P(s, side * 4.9f), 0.07f, 5.2f, outIron, 8);
            Box("Ausleger", lamp, r.P(s, side * 4.4f, 5.2f), new Vector3(1.1f, 0.08f, 0.08f), outIron, false, 0.02f)
                .transform.rotation = turn;
            Box("Glas", lamp, r.P(s, side * 3.95f, 5.12f), new Vector3(0.34f, 0.1f, 0.24f), outLampGlass, false, 0.04f)
                .transform.rotation = turn;
            PointLight("Licht", lamp, r.P(s, side * 3.9f, 4.9f), "#ffb566", 30f, 13f);
        }

        static void Spruce(Road r, float s, float x, float size)
        {
            var tree = Group("Fichte", r.At(s));
            tree.position = r.P(s, x);
            var trunk = Rod("Stamm", tree, r.P(s, x), 0.11f, 0.6f, r.bark, 7);
            trunk.transform.localScale = Vector3.one * size;
            var crown = Shape("Krone", tree, r.P(s, x), r.spruces[r.random.Next(r.spruces.Length)], r.needles,
                Quaternion.Euler(0, r.Range(0, 360), 0));
            crown.transform.localScale = Vector3.one * size;
        }

        static void Woods(Road r, float from, float to, float near, float every)
        {
            for (float s = from; s < to; s += every)
                foreach (float side in new[] { -1f, 1f })
                {
                    Spruce(r, s + r.Range(-1.5f, 1.5f), side * r.Range(near, near + 2.5f), r.Range(1.3f, 2.4f));
                    Spruce(r, s + r.Range(-2.5f, 2.5f), side * r.Range(near + 5f, near + 22f), r.Range(1.8f, 3.4f));
                }
        }

        // ---- Häuser ----

        /// <summary>Ein Haus mit Satteldach, die Fenster zur Straße; manche sind noch an.</summary>
        static void House(Road r, float s, float side, float setback, float width, float height, float depth)
        {
            var home = Group("Haus", r.At(s));
            float middle = side * (setback + depth * 0.5f), front = side * (setback - 0.02f);
            home.position = r.P(s, middle);
            var turn = r.F(s);
            void Part(string name, float along, float x, float y, Vector3 size, Material m, float roll = 0) =>
                Box(name, home, r.P(s, x, y) + turn * new Vector3(0, 0, along), size, m, false, 0.02f)
                    .transform.rotation = turn * Quaternion.Euler(0, 0, roll);

            var wall = r.walls[r.random.Next(r.walls.Length)];
            Part("Wand", 0, middle, height * 0.5f, new Vector3(depth, height, width), wall);
            Part("Sockel", 0, middle, 0.35f, new Vector3(depth + 0.1f, 0.7f, width + 0.1f), outStone);

            const float pitch = 32f;
            float half = depth * 0.5f + 0.3f, rise = half * Mathf.Tan(pitch * Mathf.Deg2Rad);
            foreach (float slope in new[] { -1f, 1f })
                Part("Dach", 0, middle + slope * half * 0.5f, height + rise * 0.5f - 0.05f,
                    new Vector3(half / Mathf.Cos(pitch * Mathf.Deg2Rad), 0.14f, width + 0.4f), outRoof, -slope * pitch);
            for (int i = 0; i < 5; i++) // Giebel, gestuft
                Part("Giebel", 0, middle, height + rise * (i + 0.5f) / 6f,
                    new Vector3(depth * (1f - (i + 0.5f) / 6f), rise / 6f + 0.02f, width - 0.1f), wall);

            int columns = Mathf.Max(2, Mathf.FloorToInt(width / 2.4f)), floors = Mathf.Max(1, Mathf.FloorToInt((height - 0.8f) / 2.5f));
            for (int floor = 0; floor < floors; floor++)
                for (int column = 0; column < columns; column++)
                {
                    float along = (column - (columns - 1) * 0.5f) * (width / columns), y = 1.6f + floor * 2.5f;
                    if (floor == 0 && column == columns / 2)
                    {
                        Part("Tuer", along, front, 1.05f, new Vector3(0.08f, 2.1f, 1f), outWood);
                        continue;
                    }
                    bool on = r.random.NextDouble() < 0.14;
                    Part("Rahmen", along, front, y, new Vector3(0.05f, 1.2f, 1f), outFrame);
                    Part("Scheibe", along, front - side * 0.015f, y, new Vector3(0.04f, 1.06f, 0.86f), on ? r.lit : outGlass);
                    Part("Sprosse", along, front - side * 0.04f, y, new Vector3(0.02f, 1.06f, 0.05f), outFrame);
                }
        }

        static void Town(Road r)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Strip(r, DriveRoute.First, TownEnd, side > 0 ? 3.8f : -7.6f, side > 0 ? 7.6f : -3.8f, -0.01f, outPavement);
                for (float s = -60 + (side > 0 ? 4 : 0); s < TownEnd - 8; )
                {
                    float width = r.Range(7f, 12f);
                    House(r, s, side, r.Range(8f, 9.5f), width, r.Range(5.5f, 10.5f), r.Range(6f, 8f));
                    s += width + r.Range(1.5f, 4.5f);
                }
            }
            for (float s = -20; s < TownEnd; s += 34f) Lantern(r, s, Mathf.RoundToInt(s / 34f) % 2 == 0 ? 1f : -1f);
            // Geparkt am Rand
            var parked = new (float s, float x, string model, string skin)[]
            {
                (22, 6.4f, "Car3", "car3_red"), (58, -6.4f, "Car", "car_gray"), (112, 6.4f, "Car", "car_blue"),
                (168, -6.4f, "Car4", "car4_grey")
            };
            foreach (var (s, x, model, skin) in parked) PsxCar(r.At(s), r.P(s, x), r.F(s).eulerAngles.y, model, skin);

            // Die Ampel an der letzten Kreuzung blinkt gelb.
            foreach (float side in new[] { -1f, 1f })
            {
                Rod("Ampelmast", r.At(130), r.P(130, side * 4.6f), 0.07f, 3f, outIron, 8);
                Block(r, "Ampelkasten", 130, side * 4.6f, 3.35f, new Vector3(0.32f, 0.86f, 0.28f), outIron, 0.05f);
                var light = Block(r, "Gelblicht", 129.8f, side * 4.6f, 3.35f, new Vector3(0.18f, 0.18f, 0.06f), r.amber, 0.08f);
                r.blinkers.Add(light.transform);
                Glow(light.transform, r.P(129.4f, side * 4.6f, 3.35f), "#ffb030", 2f, 7f);
            }
        }

        // ---- Felder, Wald, der liegengebliebene Wagen ----

        static void Countryside(Road r)
        {
            Fields(r, TownEnd + 10, 500);
            Woods(r, 500, BridgeFrom - 6, 6.5f, 3.6f);
            Woods(r, BridgeTo + 8, VillageFrom - 20, 6.2f, 3.4f);
            Fields(r, VillageTo + 10, TunnelFrom - 40);
            Woods(r, TunnelFrom - 40, TunnelFrom - 8, 7f, 4f);
            Woods(r, TunnelTo + 8, WorksFrom - 12, 6.5f, 3.6f);
            Woods(r, WorksFrom - 12, DriveRoute.Last - 6, 6.2f, 3.1f);

            // Liegengeblieben: Warnblinker an, die Fahrertür offen, keiner da.
            var car = RetroCar(r.At(BrokenAt), r.P(BrokenAt, 5.1f), r.F(BrokenAt).eulerAngles.y - 7f, "Blue", false, false);
            // Um die vordere Kante der Tür geschwenkt, sie steht zur Fahrbahn hin offen.
            var door = CarPart(car, "L_Door_Front");
            var shape = door.GetComponentInChildren<MeshFilter>();
            var corners = shape.sharedMesh.vertices.Select(v => car.InverseTransformPoint(shape.transform.TransformPoint(v))).ToArray();
            var hinge = new Vector3(corners.Average(v => v.x), corners.Average(v => v.y), corners.Max(v => v.z));
            door.RotateAround(car.TransformPoint(hinge), Vector3.up, 55f);
            foreach (float along in new[] { -2.34f, 2.34f })
                foreach (float x in new[] { -0.72f, 0.72f })
                {
                    var lamp = Box("Warnblinker", car, car.TransformPoint(new Vector3(x, 0.72f, along)),
                        new Vector3(0.2f, 0.1f, 0.06f), r.amber, false, 0.03f);
                    lamp.transform.rotation = car.rotation;
                    r.blinkers.Add(lamp.transform);
                    Glow(lamp.transform, car.TransformPoint(new Vector3(x, 0.8f, along + Mathf.Sign(along) * 0.3f)), "#ffa020", 1.6f, 6f);
                }
            r.obstacles.Add(new DriveSequence.Obstacle { from = BrokenAt - 2.4f, to = BrokenAt + 2.4f, left = 4.25f, right = 6f });
        }

        static void Fields(Road r, float from, float to)
        {
            foreach (float side in new[] { -1f, 1f })
                for (float s = from; s < to; s += 4f)
                {
                    Block(r, "Zaunpfahl", s, side * 7f, 0.55f, new Vector3(0.12f, 1.1f, 0.12f), r.fence);
                    foreach (float y in new[] { 0.55f, 0.95f })
                        Block(r, "Latte", s + 2f, side * 7f, y, new Vector3(0.05f, 0.08f, 4.05f), r.fence, 0.01f);
                }
            for (float s = from + 8; s < to; s += 17f)
            {
                float x = (r.random.Next(2) == 0 ? -1f : 1f) * r.Range(10f, 24f);
                var bale = Rod("Strohballen", r.At(s), Vector3.zero, 0.75f, 1.2f, r.hay, 14);
                bale.transform.SetPositionAndRotation(r.P(s, x - 0.6f, 0.75f), r.F(s) * Quaternion.Euler(0, r.Range(-40, 40), -90));
            }
            // Strommasten mit Leitungen
            for (float s = from + 4; s + 40 < to; s += 40f)
            {
                Block(r, "Mast", s, -9f, 4f, new Vector3(0.24f, 8f, 0.24f), r.bark);
                Block(r, "Querholz", s, -9f, 7.7f, new Vector3(1.6f, 0.12f, 0.12f), r.bark);
                foreach (float x in new[] { -9.7f, -8.3f })
                {
                    var a = r.P(s, x, 7.75f);
                    var b = r.P(s + 40f, x, 7.75f);
                    var wire = Box("Leitung", r.At(s), (a + b) * 0.5f, new Vector3(0.025f, 0.025f, Vector3.Distance(a, b)), black, false, 0.01f);
                    wire.transform.rotation = Quaternion.LookRotation(b - a);
                }
            }
            // Windräder weit draußen: nur die roten Warnlichter.
            for (float s = from + 30; s < to; s += 90f)
            {
                float x = (r.random.Next(2) == 0 ? -1f : 1f) * r.Range(30f, 44f);
                Block(r, "Turm", s, x, 11f, new Vector3(0.7f, 22f, 0.7f), r.rock, 0.2f);
                var light = Block(r, "Warnlicht", s, x, 22.4f, new Vector3(0.5f, 0.5f, 0.5f), r.red, 0.2f);
                r.blinkers.Add(light.transform);
            }
        }

        // ---- Brücke ----

        static void Bridge(Road r)
        {
            for (float s = BridgeFrom; s < BridgeTo; s += 20f)
            {
                Strip(r, s, Mathf.Min(s + 20f, BridgeTo), -46f, 46f, -5.5f, r.water);
                foreach (float side in new[] { -1f, 1f })
                    Strip(r, s, Mathf.Min(s + 20f, BridgeTo), side > 0 ? 3.8f : -4.9f, side > 0 ? 4.9f : -3.8f, -0.01f, r.concrete);
            }
            foreach (float side in new[] { -1f, 1f })
                for (float s = BridgeFrom; s < BridgeTo; s += 2.5f)
                {
                    Block(r, "Pfosten", s, side * 4.6f, 0.55f, new Vector3(0.09f, 1.1f, 0.09f), r.rail);
                    Block(r, "Handlauf", s + 1.25f, side * 4.6f, 1.12f, new Vector3(0.12f, 0.1f, 2.55f), r.rail);
                    Block(r, "Holm", s + 1.25f, side * 4.6f, 0.62f, new Vector3(0.05f, 0.05f, 2.55f), r.rail);
                    Block(r, "Kante", s + 1.25f, side * 4.85f, -0.45f, new Vector3(0.3f, 0.9f, 2.55f), r.concrete);
                }
            for (float s = BridgeFrom + 4; s < BridgeTo; s += 36f)
            {
                Block(r, "Pfeiler", s, 0, -3f, new Vector3(6.5f, 5.6f, 1.4f), r.concrete, 0.2f);
                Lantern(r, s + 6f, 1f);
            }
            // Ufer: an beiden Enden eine Kante nach unten
            foreach (float s in new[] { BridgeFrom, BridgeTo })
                Block(r, "Ufer", s, 0, -2.8f, new Vector3(92f, 5.5f, 1f), r.earth);
        }

        // ---- Dorf ----

        static void Village(Road r)
        {
            foreach (float side in new[] { -1f, 1f })
                for (float s = VillageFrom + (side > 0 ? 0 : 6); s < VillageTo - 6; )
                {
                    float width = r.Range(7f, 10f);
                    // Platz für die Haltestelle und die Kirche lassen
                    bool keep = side > 0 ? Mathf.Abs(s - 1055) < 10 : Mathf.Abs(s - 1100) < 14;
                    if (!keep) House(r, s, side, r.Range(7.2f, 10f), width, r.Range(4f, 6f), r.Range(6f, 7.5f));
                    s += width + r.Range(3f, 7f);
                }
            foreach (float s in new[] { 1010f, 1070f, 1130f }) Lantern(r, s, s == 1070f ? -1f : 1f);

            // Kirche
            Block(r, "Schiff", 1108, -17f, 4f, new Vector3(9f, 8f, 16f), r.walls[1], 0.05f);
            Block(r, "Turm", 1097, -15f, 8f, new Vector3(5f, 16f, 5f), r.walls[1], 0.05f);
            var spire = Shape("Spitze", r.At(1097), r.P(1097, -15f, 16f), MeshFactory.Lathe("kirchspitze", new[]
                { new Vector2(0, 0), new Vector2(3.2f, 0), new Vector2(0, 8f) }, 4), outRoof,
                r.F(1097) * Quaternion.Euler(0, 45, 0));
            spire.name = "Spitze";
            Block(r, "Zifferblatt", 1097, -12.45f, 13.2f, new Vector3(0.08f, 1.5f, 1.5f), r.lit, 0.04f);
            foreach (var (y, z, size) in new[] { (13.2f, 0.25f, 0.55f), (13.45f, 0f, 0.5f) })
                Block(r, "Zeiger", 1097 + z, -12.38f, y, new Vector3(0.03f, size > 0.52f ? 0.07f : size, size > 0.52f ? size : 0.07f), black, 0.005f);

            // Bushaltestelle mit jemandem, der um diese Zeit nicht dort sein sollte
            const float stop = 1055;
            Block(r, "Rueckwand", stop, 6.6f, 1.15f, new Vector3(0.08f, 2.1f, 3.4f), r.rail);
            Block(r, "Dach", stop, 5.9f, 2.35f, new Vector3(1.7f, 0.1f, 3.7f), outIron);
            foreach (float z in new[] { -1.6f, 1.6f })
                Block(r, "Stuetze", stop + z, 5.2f, 1.17f, new Vector3(0.08f, 2.35f, 0.08f), r.rail);
            Block(r, "Bank", stop, 6.35f, 0.48f, new Vector3(0.4f, 0.07f, 2.4f), r.fence);
            Block(r, "Stange", stop - 2.6f, 4.6f, 1.3f, new Vector3(0.07f, 2.6f, 0.07f), r.rail);
            Block(r, "Schild", stop - 2.6f, 4.6f, 2.5f, new Vector3(0.5f, 0.5f, 0.05f), r.amber, 0.24f);
            Label(r.At(stop), "H", r.P(stop - 2.64f, 4.6f, 2.5f), r.F(stop), 3.6f, new Color(0.04f, 0.18f, 0.06f), 0.5f);
            Glow(r.At(stop), r.P(stop, 5.4f, 2.2f), "#b8d8ff", 2.2f, 6f);
            var waiting = Character(r.At(stop), Figur.Verfolger, r.P(stop - 0.4f, 5.3f), r.F(stop).eulerAngles.y - 90f);
            waiting.name = "Wartender";
            Breathe(waiting, 9);
        }

        // ---- Tunnel ----

        static void Tunnel(Road r)
        {
            for (float s = TunnelFrom; s < TunnelTo; s += 4f)
            {
                float m = s + 2f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Block(r, "Wand", m, side * 5.05f, 2.4f, new Vector3(0.5f, 4.8f, 4.15f), r.concrete, 0.03f);
                    Block(r, "Sockelstreifen", m, side * 4.78f, 0.45f, new Vector3(0.06f, 0.5f, 4.15f), r.white, 0.01f);
                    Block(r, "Berg", m, side * 9.5f, 4f, new Vector3(8.4f, 9f, 4.2f), r.rock, 0.1f);
                }
                Block(r, "Decke", m, 0, 4.95f, new Vector3(10.6f, 0.4f, 4.15f), r.concrete, 0.03f);
                Block(r, "Berg oben", m, 0, 7.3f, new Vector3(11f, 4.3f, 4.2f), r.rock, 0.1f);
            }
            for (float s = TunnelFrom + 8; s < TunnelTo; s += 12f)
                foreach (float x in new[] { -3f, 3f })
                {
                    Block(r, "Tunnellampe", s, x, 4.68f, new Vector3(0.3f, 0.1f, 1.1f), r.lampGlow);
                    if (x > 0 == (Mathf.RoundToInt(s / 12f) % 2 == 0))
                        PointLight("Tunnellicht", r.At(s), r.P(s, x, 4.3f), "#ff9a38", 9f, 12f);
                }
            foreach (float s in new[] { TunnelFrom, TunnelTo })
            {
                foreach (float side in new[] { -1f, 1f })
                    Block(r, "Portal", s, side * 14.5f, 5f, new Vector3(18.4f, 11f, 0.8f), r.rock, 0.15f);
                Block(r, "Sturz", s, 0, 7.4f, new Vector3(10.6f, 4.6f, 0.8f), r.concrete, 0.1f);
                Block(r, "Kante", s + (s < 1400 ? -0.45f : 0.45f), 0, 5.2f, new Vector3(10.2f, 0.25f, 0.15f), r.white);
            }
        }

        // ---- Baustelle ----

        static void Works(Road r)
        {
            // Vorwarnung mit Pfeil nach links
            const float warn = 1466;
            Block(r, "Pfosten", warn, 5f, 0.8f, new Vector3(0.1f, 1.6f, 0.1f), r.rail);
            Block(r, "Tafel", warn, 5f, 1.9f, new Vector3(1.3f, 0.9f, 0.06f), outIron);
            Chevron(r, warn - 0.05f, 5f, 1.9f, -1f, r.amber);
            var warnLight = Block(r, "Blinklicht", warn, 5f, 2.5f, new Vector3(0.22f, 0.22f, 0.1f), r.amber, 0.1f);
            r.blinkers.Add(warnLight.transform);
            Glow(warnLight.transform, r.P(warn - 0.4f, 5f, 2.5f), "#ffa020", 2.4f, 9f);

            foreach (float s in new[] { WorksFrom + 1f, WorksTo - 1f })
            {
                for (int i = 0; i < 6; i++)
                    Block(r, "Schranke", s, 0.6f + i * 0.52f, 0.95f, new Vector3(0.52f, 0.3f, 0.07f), i % 2 == 0 ? r.red : r.white, 0.01f);
                foreach (float x in new[] { 0.55f, 3.25f })
                {
                    Block(r, "Fuss", s, x, 0.45f, new Vector3(0.08f, 0.9f, 0.08f), r.rail);
                    var lamp = Block(r, "Baulampe", s, x, 1.28f, new Vector3(0.2f, 0.2f, 0.14f), r.amber, 0.09f);
                    r.blinkers.Add(lamp.transform);
                    Glow(lamp.transform, r.P(s - 0.4f, x, 1.3f), "#ffa020", 1.8f, 7f);
                }
            }
            var cone = MeshFactory.Lathe("leitkegel", new[]
                { new Vector2(0, 0), new Vector2(0.18f, 0), new Vector2(0.17f, 0.04f), new Vector2(0.04f, 0.62f), new Vector2(0, 0.64f) }, 12);
            for (float s = WorksFrom - 14; s < WorksTo - 2; s += 4f)
            {
                float x = s < WorksFrom ? Mathf.Lerp(3.3f, 0.45f, (s - WorksFrom + 14) / 14f) : 0.45f;
                Shape("Kegel", r.At(s), r.P(s, x), cone, r.red);
                Shape("Streifen", r.At(s), r.P(s, x, 0.26f), MeshFactory.Lathe("kegelstreifen", new[]
                    { new Vector2(0.126f, 0), new Vector2(0.09f, 0.16f) }, 12), r.white);
            }
            // Ein Haufen Erde und ein Bauwagen, niemand arbeitet.
            Block(r, "Erdhaufen", 1512, 2.3f, 0.35f, new Vector3(2.1f, 0.7f, 6f), r.earth, 0.34f);
            Block(r, "Bauwagen", 1526, 2.4f, 1.15f, new Vector3(2.1f, 1.7f, 4f), Mat("Fahrt_Bauwagen", "#8a6a14", 0.3f), 0.1f);
            Block(r, "Fensterchen", 1524, 1.33f, 1.4f, new Vector3(0.05f, 0.5f, 0.8f), outGlass, 0.01f);
            r.obstacles.Add(new DriveSequence.Obstacle { from = WorksFrom, to = WorksTo, left = 0.3f, right = 3.6f });
        }

        /// <summary>Ein Pfeil aus zwei Balken; side -1 zeigt nach links.</summary>
        static void Chevron(Road r, float s, float x, float y, float side, Material material)
        {
            foreach (float up in new[] { -1f, 1f })
            {
                var bar = Block(r, "Pfeil", s, x, y + up * 0.14f, new Vector3(0.44f, 0.12f, 0.03f), material, 0.01f);
                bar.transform.rotation = r.F(s) * Quaternion.Euler(0, 0, -up * side * 42f);
            }
        }

        // ---- Schilder ----

        static void Signs(Road r)
        {
            // Richtungstafeln in den scharfen Kurven, außen
            float start = 0;
            foreach (var (length, turn) in DriveRoute.Bends)
            {
                if (Mathf.Abs(turn) >= 50f)
                    for (int i = 0; i < 5; i++)
                    {
                        float s = start + 8 + i * (length - 16) / 4f, x = -Mathf.Sign(turn) * 5.3f;
                        Block(r, "Stuetze", s, x, 0.5f, new Vector3(0.08f, 1f, 0.08f), r.rail);
                        Block(r, "Tafel", s, x, 1.25f, new Vector3(0.9f, 0.7f, 0.05f), r.white);
                        Chevron(r, s - 0.05f, x, 1.25f, Mathf.Sign(turn), r.red);
                    }
                start += length;
            }

            void Sign(float s, float x, string content, string board, Color ink, float width)
            {
                foreach (float post in new[] { -width * 0.38f, width * 0.38f })
                    Block(r, "Stuetze", s, x + post, 0.7f, new Vector3(0.08f, 1.4f, 0.08f), r.rail);
                Block(r, "Tafel", s, x, 1.75f, new Vector3(width, 0.75f, 0.06f), Mat("Fahrt_Schild" + board.Substring(1), board, 0.3f,
                    emission: UIFactory.Hex(board) * 0.3f), 0.04f);
                Label(r.At(s), content, r.P(s - 0.05f, x, 1.75f), r.F(s), 2.6f, ink, width);
            }
            var dark = new Color(0.03f, 0.03f, 0.03f);
            Sign(TownEnd + 6, 5.6f, "Rabenholt", "#d8b21c", dark, 2f);
            var cross = Block(r, "Durchgestrichen", TownEnd + 5.93f, 5.6f, 1.75f, new Vector3(2.2f, 0.07f, 0.01f), r.red, 0.005f);
            cross.transform.rotation = r.F(TownEnd) * Quaternion.Euler(0, 0, 18f);
            Sign(VillageFrom - 14, 5.6f, "Moorbach", "#d8b21c", dark, 2f);
            Sign(1215, 5.6f, "Haus Waldruh  2 km", "#1d4a2c", Color.white, 2.8f);
            Sign(DriveRoute.Length - 28, 5.6f, "Haus Waldruh", "#6a4a24", Color.white, 2.6f);
        }
    }
}
