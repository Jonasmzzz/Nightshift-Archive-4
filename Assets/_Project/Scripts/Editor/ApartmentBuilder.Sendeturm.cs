using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Ende 1: Der Sendeturm (Drehbuch in STORY.md). Verschneite Funkstation auf einem Berg, weit neben allem
    /// anderen. Die Bausteine vom Haus werden weiterverwendet: dafür zeigen "house" und "siteOrigin" hierher.
    /// Weg: Wagen → Aufstieg am Seil → Brecheisen → Tor → Diesel und Schalttafel → Bunker mit drei Bändern →
    /// Mast (sie folgt) → Studio → Tastatur → Vertrag.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 TowerOrigin = new Vector3(1600, 0, 0);

        static Material snow, rock, concrete, sheet, grate, steel, snowTrack;

        static void BuildTower(FirstPersonController player)
        {
            siteOrigin = TowerOrigin;
            house = Group("Sendeturm");
            snow = AssetLibrary.Surface("Turm_Schnee", "snow_floor", 3f, "#b9c4d6", 0.25f, 1.2f);
            snowTrack = Mat("Turm_Spur", "#5d6678", 0.2f);
            rock = AssetLibrary.Surface("Turm_Fels", "cracked_concrete_wall", 2.6f, "#5a616e", 0.1f, 1.8f);
            concrete = AssetLibrary.Surface("Turm_Beton", "painted_concrete", 2.6f, "#6a6c70", 0.2f, 1f);
            sheet = AssetLibrary.Surface("Turm_Wellblech", "corrugated_iron_02", 2f, "#565c64", 0.4f, 1f);
            grate = AssetLibrary.Surface("Turm_Gitter", "metal_grate_rusty", 1.2f, "#70665c", 0.4f, 1.2f);
            steel = AssetLibrary.Surface("Turm_Stahl", "rusty_painted_metal", 1.6f, "#5a636a", 0.5f, 0.8f);

            TowerPath();
            TowerCompound(player);
            TowerSheds(player);
            TowerBunker(player);
            TowerMast(player);
            TowerStudio(player);
            TowerWeather(player);

            Zone(player.transform, "Turm Seil", "turmSeil", "turm", W(0, 1, 9), new Vector3(7, 3, 3));
            Zone(player.transform, "Turm Spuren", "turmSpuren", "turm", W(-6.5f, 1, 26), new Vector3(8, 3, 3));
            Zone(player.transform, "Turm vor dem Tor", "turmAmTor", "turm", W(2f, 1, 58.5f), new Vector3(9, 3, 5));
            Zone(player.transform, "Turm Studio", "imStudio", "turm", W(1, 1, 102), new Vector3(7.4f, 2, 3.4f));

            var warp = house.gameObject.AddComponent<Warp>();
            warp.player = player;
            warp.places = new[] { new Warp.Place { name = "turm", position = W(0, 0.03f, 2.4f), yaw = 0 } };

            siteOrigin = WaldruhOrigin;
        }

        // ---- Aufstieg ----

        static Mesh[] rocks;

        static void Rock(Vector3 local, float size, float yaw)
        {
            rocks ??= Enumerable.Range(0, 4)
                .Select(i => MeshFactory.RoundedBox(new Vector3(1.4f + i * 0.02f, 1.1f + i * 0.14f, 1.2f), 0.3f, 3, 6, 0.16f))
                .ToArray();
            int n = Mathf.Abs(Mathf.RoundToInt(local.x * 7 + local.z * 3)) % rocks.Length;
            var go = Shape("Fels", house, W(local.x, size * 0.35f, local.z), rocks[n], rock, Quaternion.Euler(yaw % 17 - 8, yaw, yaw % 11 - 5));
            go.transform.localScale = Vector3.one * size;
            var cap = Shape("Schneehaube", house, W(local.x, size * (0.82f + n * 0.04f), local.z), rocks[n], snow,
                Quaternion.Euler(0, yaw + 20, 0));
            cap.transform.localScale = new Vector3(size * 0.8f, size * 0.14f, size * 0.8f);
        }

        static void Wall(Vector3 a, Vector3 b, float height = 3f)
        {
            var block = new GameObject("Grenze").AddComponent<BoxCollider>();
            block.transform.SetParent(house, true);
            var flat = b - a;
            block.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * height * 0.5f, Quaternion.LookRotation(flat));
            block.size = new Vector3(0.4f, height, flat.magnitude + 0.3f);
        }

        static void TowerPath()
        {
            rocks = null;
            Slab("Weg", -30, 30, -0.4f, 0, -12, 62, snow);
            var path = new[]
            {
                new Vector3(0, 0, -5), new Vector3(0, 0, 12), new Vector3(-7, 0, 22), new Vector3(-7, 0, 34),
                new Vector3(5, 0, 44), new Vector3(5, 0, 54), new Vector3(0, 0, 62)
            };
            const float half = 3.1f;
            var random = new System.Random(5);
            float Next() => (float)random.NextDouble();

            // Ränder als versetzte Linienzüge, damit sich an den Knicken nichts überschneidet.
            Vector3 Offset(int i, float side)
            {
                var into = i > 0 ? (path[i] - path[i - 1]).normalized : (path[1] - path[0]).normalized;
                var from = i < path.Length - 1 ? (path[i + 1] - path[i]).normalized : into;
                var normal = Vector3.Cross(Vector3.up, (into + from).normalized);
                float stretch = 1f / Mathf.Max(0.5f, Vector3.Dot(normal, Vector3.Cross(Vector3.up, into)));
                return path[i] + normal * side * half * stretch;
            }

            foreach (float side in new[] { -1f, 1f })
                for (int i = 1; i < path.Length; i++)
                {
                    var a = Offset(i - 1, side);
                    var b = Offset(i, side);
                    Wall(W(a.x, 0, a.z), W(b.x, 0, b.z));
                    var out_ = Vector3.Cross(Vector3.up, (b - a).normalized) * side;
                    for (float t = 0.4f; t < (b - a).magnitude; t += 1.25f)
                    {
                        var at = Vector3.Lerp(a, b, t / (b - a).magnitude) + out_ * (0.7f + Next() * 0.6f);
                        Rock(at, 1.1f + Next() * 1.5f, Next() * 360f);
                    }
                }
            Wall(W(-3.6f, 0, -5), W(3.6f, 0, -5));
            for (float x = -3; x <= 3; x += 1.5f) Rock(new Vector3(x, 0, -6), 2f, x * 40);

            // Fichten hinter den Felsen
            var bark = Mat("Fahrt_Stamm", "#1d1713", 0.05f);
            var needles = Mat("Turm_Nadeln", "#22343a", 0.05f);
            var spruces = new[] { SpruceMesh(5), SpruceMesh(19) };
            float Distance(Vector3 p)
            {
                float best = 100;
                for (int i = 1; i < path.Length; i++)
                {
                    var leg = path[i] - path[i - 1];
                    float t = Mathf.Clamp01(Vector3.Dot(p - path[i - 1], leg) / leg.sqrMagnitude);
                    best = Mathf.Min(best, (p - path[i - 1] - leg * t).magnitude);
                }
                return best;
            }
            int planted = 0;
            while (planted < 130)
            {
                var p = new Vector3(-28 + Next() * 56, 0, -11 + Next() * 71);
                if (Distance(p) < 6f) continue;
                planted++;
                float size = 1.4f + Next() * 1.7f;
                Rod("Stamm", house, W(p.x, 0, p.z), 0.09f * size, 0.9f * size, bark, 7);
                var crown = Shape("Krone", house, W(p.x, 0, p.z), spruces[planted % 2], needles, Quaternion.Euler(0, Next() * 360, 0));
                crown.transform.localScale = Vector3.one * size;
            }

            // Seilwinde: Pfosten mit roten Lampen, dazwischen das Stahlseil
            var lampRed = Mat("Turm_Warnlampe", "#40100c", emission: new Color(5f, 0.25f, 0.12f));
            var cable = Mat("Turm_Seil", "#22242a", 0.5f, metallic: 0.8f);
            var posts = new List<Vector3>();
            for (int i = 1; i < path.Length; i++)
            {
                var leg = path[i] - path[i - 1];
                var side = Vector3.Cross(Vector3.up, leg.normalized) * -2.3f;
                for (float t = i == 1 ? 10f : 1.5f; t < leg.magnitude; t += 7.5f)
                    posts.Add(path[i - 1] + leg.normalized * t + side);
            }
            for (int i = 0; i < posts.Count; i++)
            {
                var p = posts[i];
                Rod("Pfosten", house, W(p.x, 0, p.z), 0.06f, 1.35f, steel, 10);
                Box("Lampe", house, W(p.x, 1.42f, p.z), new Vector3(0.09f, 0.11f, 0.09f), lampRed, false, 0.04f);
                Glow(house, W(p.x, 1.6f, p.z), "#ff4a30", 0.9f, 4.5f);
                if (i > 0)
                    Shape("Stahlseil", house, Vector3.zero,
                        MeshFactory.Tube(new[] { W(posts[i - 1].x, 1.25f, posts[i - 1].z), W(p.x, 1.25f, p.z) }, 0.012f), cable);
            }

            // Spuren im Schnee, schon vor dir da
            for (int i = 1; i < path.Length; i++)
            {
                var leg = path[i] - path[i - 1];
                var turn = Quaternion.LookRotation(leg);
                for (float t = i == 1 ? 11f : 0; t < leg.magnitude; t += 0.68f)
                {
                    var at = path[i - 1] + leg.normalized * t + turn * new Vector3(((int)(t / 0.68f) % 2 * 2 - 1) * 0.15f, 0, 0);
                    Box("Abdruck", house, W(at.x, 0.002f, at.z), new Vector3(0.11f, 0.004f, 0.26f), snowTrack, false, 0.002f)
                        .transform.rotation = turn;
                }
            }

            // Rikes Wagen, festgefahren
            var van = Group("Wagen im Schnee", house);
            var paint = Mat("Turm_Lack", "#9aa0a6", 0.6f, metallic: 0.3f);
            var glass = Mat("Waldruh_Autoglas", "#0d141d", 0.92f);
            Box("Kasten", van, W(0.9f, 1.25f, -2.6f), new Vector3(1.9f, 1.5f, 2.7f), paint, true, 0.12f);
            Box("Fahrerhaus", van, W(0.9f, 0.98f, -0.6f), new Vector3(1.85f, 0.96f, 1.3f), paint, true, 0.28f);
            Box("Scheibe", van, W(0.9f, 1.28f, -0.55f), new Vector3(1.87f, 0.34f, 1.05f), glass, false, 0.1f);
            foreach (float x in new[] { -0.04f, 1.84f })
            foreach (float z in new[] { -3.4f, -0.7f })
                Box("Rad", van, W(x, 0.24f, z), new Vector3(0.24f, 0.66f, 0.66f), black, false, 0.3f);
            var glare = Mat("Waldruh_Scheinwerfer", "#fff2d0", emission: new Color(4f, 3.4f, 2.4f));
            foreach (float x in new[] { 0.3f, 1.5f })
            {
                Box("Scheinwerfer", van, W(x, 0.75f, 0.07f), new Vector3(0.24f, 0.13f, 0.03f), glare, false, 0.04f);
                SpotLight("Fernlicht", van, W(x, 0.8f, 0.2f), new Vector3(4f, 0, 0), "#ffe6bd", 30f, 24f, 50, false);
            }
            Box("Schneewehe", van, W(1.2f, 0.12f, -0.2f), new Vector3(2.8f, 0.4f, 1.5f), snow, false, 0.2f);

            // Das Brecheisen liegt am zweiten Knick auf einer Kiste
            var crate = Prop("wooden_crate_02", house, W(-9.1f, 0, 33.6f), 25, 0.75f);
            float lid = BoundsOf(crate).max.y;
            Solid(house, crate);
            var bar = Group("Brecheisen", house);
            bar.position = W(-9.1f, lid, 33.6f);
            LayFlat(Prop("crowbar_01", bar, bar.position, 0, 0.75f), bar.position, 62);
            Sparkle(bar, bar.position + Vector3.up * 0.12f);
            Take(bar.gameObject, "brecheisen", "Nehmen", "",
                "Ein Brecheisen. Hier oben hat jemand schon einmal Türen aufgestemmt.", new Vector3(0.8f, 0.3f, 0.6f));
            Prop("Lantern_01", house, W(-9.55f, 0, 32.7f), 0, 0.4f);
            Glow(house, W(-9.3f, 0.6f, 32.9f), "#ffb45e", 1.6f, 5f);
        }

        // ---- Zaun, Tor, Gelände ----

        static void Fence(Vector3 a, Vector3 b)
        {
            var flat = b - a;
            for (float t = 0; t <= flat.magnitude; t += 2.4f)
            {
                var p = a + flat.normalized * t;
                Rod("Zaunpfosten", house, p, 0.045f, 2.3f, steel, 8);
            }
            foreach (float y in new[] { 0.25f, 0.75f, 1.25f, 1.75f, 2.2f })
                Shape("Draht", house, Vector3.zero, MeshFactory.Tube(new[] { a + Vector3.up * y, b + Vector3.up * y }, 0.008f), steel);
            Wall(a, b);
        }

        static void TowerCompound(FirstPersonController player)
        {
            Slab("Plateau", -15.4f, 15.4f, -0.4f, 0, 62, 111.4f, snow);
            Fence(W(-15, 0, 62), W(-1.65f, 0, 62));
            Fence(W(1.65f, 0, 62), W(15, 0, 62));
            Fence(W(-15, 0, 62), W(-15, 0, 111));
            Fence(W(15, 0, 62), W(15, 0, 111));
            Fence(W(-15, 0, 111), W(15, 0, 111));

            // Zwei Torflügel
            foreach (float side in new[] { -1f, 1f })
            {
                var hinge = Group(side < 0 ? "Torfluegel links" : "Torfluegel rechts", house);
                hinge.position = W(1.6f * side, 0, 62);
                for (float x = 0.05f; x < 1.6f; x += 0.19f)
                    Box("Stab", hinge, W(side * (1.6f - x), 1.12f, 62), new Vector3(0.028f, 2.1f, 0.028f), steel, false, 0.008f);
                foreach (float y in new[] { 0.18f, 1.2f, 2.14f })
                    Box("Holm", hinge, W(side * 0.8f, y, 62), new Vector3(1.55f, 0.07f, 0.05f), steel, false, 0.012f);
                var slide = hinge.gameObject.AddComponent<SlideOnFlag>();
                slide.flag = "turmTor";
                slide.turn = new Vector3(0, side < 0 ? -82 : 82, 0);
                slide.seconds = 1.6f;
            }
            var stop = new GameObject("Torsperre").AddComponent<BoxCollider>();
            stop.transform.SetParent(When("Tor zu", "turmTor", true), true);
            stop.transform.position = W(0, 1.2f, 62.2f);
            stop.size = new Vector3(3.3f, 2.4f, 0.2f);
            var handle = new GameObject("Torgriff");
            handle.transform.SetParent(When("Torgriff", "turmTor", true), true);
            handle.transform.position = W(0, 1.15f, 61.8f);
            var spot = Spot(handle, new Vector3(3.1f, 2f, 0.25f), "turmTor", "Tor aufstemmen", "turmTor");
            spot.items = new[] { "brecheisen" };
            spot.missing = "Festgefroren. Mit den Händen geht das nicht.";
            spot.sound = "door_open";
            Sign(house, "SENDEANLAGE  ·  ZUTRITT VERBOTEN", W(-4.2f, 1.6f, 61.96f), Vector3.back, 2.2f, new Color(0.85f, 0.2f, 0.15f));

            // Was herumliegt
            Solid(house, Prop("covered_car", house, W(10.6f, 0, 83.5f), 8, 4.2f));
            Solid(house, Prop("old_tyre", house, W(12.8f, 0, 90f), 40, 0.8f));
            Solid(house, Prop("Barrel_01", house, W(-13.4f, 0, 66.5f), 0, 1f));
            Solid(house, Prop("Barrel_01", house, W(-12.6f, 0, 66.2f), 70, 1f));
            Solid(house, Prop("wooden_crate_02", house, W(3.6f, 0, 70f), 15, 0.9f));
            Solid(house, Prop("concrete_road_barrier", house, W(-2.6f, 0, 66f), 12, 1.8f));
            Prop("utility_box_02", house, W(14.4f, 0, 74f), -90, 1.3f);
            var random = new System.Random(8);
            for (int i = 0; i < 26; i++)
            {
                float x = -14 + (float)random.NextDouble() * 28, z = 63 + (float)random.NextDouble() * 47;
                if (Mathf.Abs(x) < 9 && z > 64 && z < 100) continue;
                Box("Verwehung", house, W(x, 0, z), new Vector3(1.6f + i % 3, 0.24f + i % 2 * 0.1f, 1.1f + i % 4 * 0.3f), snow, false, 0.12f)
                    .transform.rotation = Quaternion.Euler(0, i * 47, 0);
            }

            // Lichter im Tal
            var valley = Mat("Turm_Tal", "#ffcf8a", unlit: true);
            valley.SetColor("_BaseColor", new Color(9f, 6f, 2.6f));
            for (int i = 0; i < 240; i++)
                Box("Licht im Tal", house,
                    W(-60 + (float)random.NextDouble() * 120, -18 - (float)random.NextDouble() * 10, 124 + (float)random.NextDouble() * 40),
                    Vector3.one * (0.14f + (float)random.NextDouble() * 0.2f), valley, false, 0.02f);

            // Flutlicht, sobald der Strom da ist
            var on = When("Turm Flutlicht", "turmStrom");
            foreach (var at in new[] { new Vector3(-3.2f, 4.2f, 68), new Vector3(3.6f, 4.2f, 84), new Vector3(-2.6f, 4.2f, 97) })
            {
                Rod("Mastlampe", house, W(at.x, 0, at.z), 0.07f, at.y, steel, 10);
                Box("Strahler", house, W(at.x, at.y + 0.05f, at.z), new Vector3(0.5f, 0.2f, 0.28f), steel, false, 0.05f);
                Box("Glas", on, W(at.x, at.y - 0.07f, at.z), new Vector3(0.44f, 0.02f, 0.22f),
                    Mat("Turm_Strahlerglas", "#ffffff", emission: new Color(5f, 5f, 4.4f)), false, 0.005f);
                var lamp = SpotLight("Flutlicht", on, W(at.x, at.y - 0.12f, at.z), new Vector3(90, 0, 0), "#e8eeff", 22f, 13f, 140, true);
                lamp.shadows = LightShadows.Soft;
            }
        }

        // ---- Generatorhaus und Lager ----

        static void Shed(float x0, float x1, float z0, float z1, bool doorEast, float doorAt, Material wall)
        {
            Slab("Boden", x0, x1, 0, 0.02f, z0, z1, concrete);
            Slab("Dach", x0 - 0.3f, x1 + 0.3f, 3, 3.22f, z0 - 0.3f, z1 + 0.3f, wall);
            Slab("Dachschnee", x0 - 0.3f, x1 + 0.3f, 3.22f, 3.32f, z0 - 0.3f, z1 + 0.3f, snow, false);
            WallRun(true, z0, x0, x1, 0, 3, wall);
            WallRun(true, z1, x0, x1, 0, 3, wall);
            WallRun(false, doorEast ? x0 : x1, z0, z1, 0, 3, wall);
            WallRun(false, doorEast ? x1 : x0, z0, z1, 0, 3, wall, doorAt, 1.5f);
        }

        static void Can(string item, Vector3 local, float yaw, string thought)
        {
            var can = Group("Kanister " + item, house);
            can.position = W(local.x, local.y, local.z);
            Prop("plastic_jerrycan", can, can.position, yaw, 0.55f);
            Sparkle(can, can.position + Vector3.up * 0.6f);
            Take(can.gameObject, item, "Nehmen", "", thought, new Vector3(0.6f, 1.1f, 0.6f));
        }

        static void TowerSheds(FirstPersonController player)
        {
            // Generatorhaus
            Shed(-12, -5, 68, 76, true, 72, sheet);
            Sign(house, "NOTSTROM", W(-4.88f, 2.5f, 72), Vector3.right, 2.4f, new Color(0.9f, 0.86f, 0.7f));
            Solid(house, Prop("portable_generator", house, W(-9.6f, 0.02f, 74.4f), 180, 1.7f));
            var tank = new GameObject("Tank");
            tank.transform.SetParent(When("Tank", "tankVoll", true), true);
            tank.transform.position = W(-9.6f, 0.7f, 74.4f);
            var fill = Spot(tank, new Vector3(1.6f, 1.2f, 1.1f), "tank", "Diesel einfüllen", "tankVoll");
            fill.items = new[] { "kanister1", "kanister2" };
            fill.missing = "Der Tank ist leer. Mit einem Kanister komme ich nicht weit.";
            fill.thought = "Gluckern. Das sollte reichen.";
            Solid(house, Prop("metal_tool_chest", house, W(-11.3f, 0.02f, 75), 90, 1.1f));
            Solid(house, Prop("old_military_crate", house, W(-6, 0.02f, 68.8f), 10, 1f));
            Prop("pipe_wrench", house, W(-11.3f, 0.9f, 75.1f), 30, 0.45f);
            Prop("korean_fire_extinguisher_01", house, W(-5.5f, 0.02f, 75.5f), 0, 0.6f);
            Prop("Lantern_01", house, W(-11.4f, 0.02f, 68.8f), 0, 0.4f);
            Glow(house, W(-11, 0.7f, 69.2f), "#ffb45e", 1.6f, 6f);
            Glow(house, W(-8.5f, 2.6f, 72), "#b9c6e0", 2.2f, 6.5f);
            SwitchBoard(player);

            Note("turm_startplan", new Vector3(-8.9f, 1.55f, 75.88f), new Vector3(0, 0, -3), "Zettel lesen", "Anfahren nach Frost",
                "Erst trinkt er.\nDann atmet er.\nDann sieht er.\nZuletzt redet er.\n\nWer die Reihenfolge ändert, steht wieder im Dunkeln.", wrHand);
            Note("turm_wartung", new Vector3(-10.6f, 1.5f, 75.88f), new Vector3(0, 0, 4), "Zettel lesen", "Wartung Mast",
                "Zum Abschalten je Ebene ein Kabel trennen.\n\nrot  =  Speisung\nschwarz  =  Rückleitung\nweiß  =  Signal\n\nDie Folge steht unten am Mast.", wrTyped);

            // Lager
            Shed(6, 12, 66, 73, false, 69.5f, sheet);
            Sign(house, "LAGER", W(5.88f, 2.5f, 69.5f), Vector3.left, 2.4f, new Color(0.9f, 0.86f, 0.7f));
            foreach (float x in new[] { 8f, 10.4f })
                Solid(house, Prop("steel_frame_shelves_01", house, W(x, 0.02f, 72.5f), 180, 2.1f));
            Solid(house, Prop("cardboard_box_01", house, W(11.3f, 0.02f, 67), 20, 0.6f));
            Solid(house, Prop("Barrel_01", house, W(6.8f, 0.02f, 66.8f), 0, 1f));
            Solid(house, Prop("wooden_crate_02", house, W(9.2f, 0.02f, 66.7f), -12, 0.8f));
            Prop("old_gas_mask", house, W(9.2f, 0.82f, 66.7f), 140, 0.35f);
            Glow(house, W(9, 2.6f, 69.5f), "#93a6c8", 0.9f, 6f);
            Can("kanister1", new Vector3(11.35f, 0.02f, 71.4f), -30, "Diesel. Halb voll, aber immerhin.");
            Can("kanister2", new Vector3(13.2f, 0.02f, 85.6f), 70, "Ein zweiter Kanister, unter der Plane versteckt. Jemand wollte nicht, dass es hier hell wird.");
        }

        static void SwitchBoard(FirstPersonController player)
        {
            var panel = Anchor("Schalttafel", new Vector3(-11.86f, 1.4f, 70.6f), -90);
            Part(panel, "Tafel", Vector3.zero, new Vector3(1.05f, 0.62f, 0.07f), steel, 0.012f);
            var red = Mat("Waldruh_SchlossRot", "#4a0c08", emission: new Color(1.8f, 0.12f, 0.08f));
            var green = Mat("Waldruh_SchlossGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var lamp = Part(panel, "Lampe", new Vector3(0, 0.25f, -0.042f), Vector3.one * 0.035f, red, 0.017f);

            var view = panel.gameObject.AddComponent<SwitchPuzzle>();
            SetUp(view, player, Child(panel, "Blick", new Vector3(0, -0.02f, -0.92f)), 48, "Schalttafel bedienen");
            view.conditions = new[] { "tankVoll" };
            view.locked = "Nichts rührt sich. Ohne Diesel ist das nur ein Brett mit Hebeln.";

            var names = new[] { "SENDER", "PUMPE", "LICHT", "LÜFTER" };
            var levers = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = (i - 1.5f) * 0.24f;
                Part(panel, "Schlitz", new Vector3(x, -0.02f, -0.037f), new Vector3(0.035f, 0.26f, 0.006f), black, 0.003f);
                var lever = Child(panel, "Hebel " + names[i], new Vector3(x, -0.02f, -0.05f));
                Part(lever, "Stange", new Vector3(0, 0.09f, 0), new Vector3(0.022f, 0.18f, 0.022f), wrIron, 0.008f);
                Part(lever, "Knauf", new Vector3(0, 0.19f, 0), new Vector3(0.06f, 0.06f, 0.06f), mugRed, 0.028f);
                lever.localRotation = Quaternion.Euler(-40, 0, 0);
                levers[i] = lever;
                Write(panel, names[i], new Vector3(x, -0.268f, -0.042f), 0.32f, new Color(0.92f, 0.9f, 0.82f), 0.23f, wrTyped);
                Hit(panel, view, i.ToString(), new Vector3(x, 0, -0.12f), new Vector3(0.18f, 0.38f, 0.2f));
            }
            view.levers = levers;
            view.order = new[] { 1, 3, 2, 0 }; // Pumpe, Lüfter, Licht, Sender
            view.lamp = lamp.GetComponent<Renderer>();
            view.lampRed = red;
            view.lampGreen = green;
            Box3(panel.gameObject, new Vector3(0, 0, -0.03f), new Vector3(1.07f, 0.64f, 0.12f));
            Glow(panel, panel.TransformPoint(new Vector3(0, 0.45f, -0.5f)), "#ffd8a0", 0.7f, 1.8f);
        }

        // ---- Bunker ----

        static void TowerBunker(FirstPersonController player)
        {
            Slab("Bunkerboden", -13, -4, 0, 0.02f, 82, 100, concrete);
            Slab("Bunkerdecke", -13.3f, -3.7f, 3, 3.3f, 81.7f, 100.3f, concrete);
            Slab("Bunkerschnee", -13.3f, -3.7f, 3.3f, 3.42f, 81.7f, 100.3f, snow, false);
            WallRun(true, 82, -13, -4, 0, 3, concrete);
            WallRun(true, 100, -13, -4, 0, 3, concrete);
            WallRun(false, -13, 82, 100, 0, 3, concrete);
            WallRun(false, -4, 82, 100, 0, 3, concrete, 86, 1.2f);
            WallRun(true, 91, -13, -4, 0, 3, concrete, -10.6f, 1.4f);
            var door = Door("Bunkertuer", false, -4, 86, 1.2f, 0, -100, "turmStrom",
                "Eine Stahltür mit elektrischem Schloss. Ohne Strom bleibt sie zu.", plain: true);
            door.transform.Find("Angel/Blatt").GetComponent<Renderer>().sharedMaterial = steel;
            Sign(house, "ARCHIV", W(-3.88f, 2.5f, 86), Vector3.right, 2.4f, new Color(0.9f, 0.86f, 0.7f));

            var bulbs = Mat("Turm_Birne", "#ffe0b0", emission: new Color(3f, 2f, 1f));
            foreach (var at in new[] { new Vector3(-8.5f, 3, 84.5f), new Vector3(-8.5f, 3, 88.8f), new Vector3(-6.5f, 3, 95), new Vector3(-11, 3, 97) })
            {
                Box("Birne", house, W(at.x, 2.86f, at.z), Vector3.one * 0.09f, bulbs, false, 0.045f);
                Glow(house, W(at.x, 2.6f, at.z), "#ffc27a", 4.2f, 7.5f);
            }

            // Vorraum: Regale voller Bänder, der Dienstplan
            var tapeBody = Mat("Turm_Kassette", "#17181c", 0.4f);
            var tapeLabel = Mat("Turm_Etikett", "#bdb59c", 0.1f);
            int night = 150;
            foreach (var (x, z, yaw) in new[] { (-12.6f, 84f, 90f), (-12.6f, 86.6f, 90f), (-12.6f, 89.2f, 90f), (-7.6f, 90.55f, 180f), (-5.4f, 90.55f, 180f) })
            {
                var shelf = Anchor("Bandregal", new Vector3(x, 0, z), yaw + 180);
                foreach (float side in new[] { -0.95f, 0.95f })
                    Part(shelf, "Wange", new Vector3(side, 1.05f, 0), new Vector3(0.05f, 2.1f, 0.4f), steel, 0.01f, true);
                for (int row = 0; row < 4; row++)
                {
                    float y = 0.3f + row * 0.55f;
                    Part(shelf, "Boden", new Vector3(0, y, 0), new Vector3(1.9f, 0.03f, 0.4f), steel, 0.006f, true);
                    for (float along = -0.85f; along < 0.85f; along += 0.055f)
                    {
                        float high = 0.17f + (night * 7 % 5) * 0.006f;
                        Part(shelf, "Band", new Vector3(along, y + 0.015f + high * 0.5f, -0.02f), new Vector3(0.042f, high, 0.26f), tapeBody, 0.004f);
                        Part(shelf, "Etikett", new Vector3(along, y + 0.015f + high * 0.62f, -0.152f), new Vector3(0.034f, 0.07f, 0.003f), tapeLabel, 0.001f);
                        night++;
                    }
                }
            }
            Label(house, "NÄCHTE  1 – 212", W(-12.3f, 2.55f, 86.6f), Quaternion.Euler(0, -90, 0), 2.2f, new Color(0.8f, 0.76f, 0.62f), 2.4f);

            float desk = Table(W(-7.6f, 0.02f, 87.8f), 0, 1.7f);
            Note("turm_dienstplan", new Vector3(-8.0f, desk + 0.006f, 87.7f), new Vector3(90, 0, 8), "Dienstplan lesen", "Dienstplan Sitzungsleitung",
                "Nacht 186    R. W. angekommen\nNacht 187    R. W. entlaufen\nNacht 188    R. W. zurück\n\nNacht 193    Übergabe der Leitung an M. Kessler\n\n\nSpind: die Nacht der Übergabe.", wrTyped);
            TapeItem("band188", new Vector3(-7.1f, desk + 0.02f, 87.8f), 30, "„Nacht 188.“ Ihre Schrift.");
            Prop("desk_lamp_arm_01", house, W(-6.95f, desk, 88.1f), -130, 0.55f);
            Solid(house, Prop("metal_stool_01", house, W(-7.6f, 0.02f, 86.9f), 0, 0.6f));

            // Hinterer Raum: Bett, Spind, Bandgerät
            Solid(house, Prop("old_bed_frame", house, W(-11.9f, 0.02f, 98.4f), 90, 2f));
            TapeItem("band199", new Vector3(-12.3f, 0.06f, 99.2f), -20, "Unter dem Bett. „Nacht 199.“");
            Solid(house, Prop("trashbag", house, W(-12.4f, 0.02f, 92), 0, 0.7f));
            Prop("wooden_bucket_01", house, W(-12.4f, 0.02f, 93), 0, 0.45f);
            Solid(house, Prop("painted_wooden_chair_01", house, W(-8.2f, 0.02f, 97.6f), 10, 1.1f));
            for (int i = 0; i < 26; i++)
                Box("Strich", house, W(-12.88f, 1.5f + i / 13 * 0.3f, 93.4f + i % 13 * 0.09f), new Vector3(0.008f, 0.2f, 0.014f), tapeLabel, false, 0.002f);

            Station(player);
            Locker(player);
        }

        /// <summary>Ein Schreibtisch; liefert die Höhe seiner Platte.</summary>
        static float Table(Vector3 at, float yaw, float size)
        {
            var model = Prop("metal_office_desk", house, at, yaw, size);
            float top = BoundsOf(model).max.y;
            Solid(house, model);
            return top;
        }

        static void TapeItem(string item, Vector3 local, float yaw, string thought)
        {
            var tape = Anchor("Gegenstand " + item, local, yaw);
            CassetteModel(tape, item.Substring(4), item == "band188" ? "#c98a2c" : item == "band199" ? "#3d7a52" : "#35619c");
            Sparkle(tape, tape.position + Vector3.up * 0.09f);
            Take(tape.gameObject, item, "Nehmen", "", thought, new Vector3(0.24f, 0.12f, 0.18f));
        }

        static void Station(FirstPersonController player)
        {
            float top = Table(W(-8.2f, 0.02f, 99.3f), 180, 1.6f);
            var holder = Group("Bandgeraet", house);
            holder.position = W(-8.2f, top, 99.2f);
            Prop("portable_cassette_player", holder, holder.position, 180, 0.5f);
            var aim = new GameObject("Bedienung");
            aim.transform.SetParent(holder, true);
            aim.transform.position = holder.position + Vector3.up * 0.14f;
            Aim(aim, new Vector3(0.55f, 0.3f, 0.3f));
            var station = aim.AddComponent<TapeStation>();
            station.font = wrTyped;
            station.tapes = new[]
            {
                new TapeStation.Tape { item = "band188", flag = "band188Gehoert", title = "Band „Nacht 188“", body =
                    "Ich bin nicht weg.\n\nDer Spiegelgang endet in der Regie. Da steht nur ein Stuhl. Er ist noch warm.\n\nIch setze mich. Nur kurz.\n\n— R." },
                new TapeStation.Tape { item = "band199", flag = "band199Gehoert", title = "Band „Nacht 199“", body =
                    "Sie geben mir Bilder zum Einstufen. Wenn ich gut sortiere, kommt niemand mit der Kapuze. Ich bin sehr gut.\n\nHeute lag eine Bewerbung dabei. Gleiches Viertel. Schläft schlecht. Fragt nie nach.\n\n— R." },
                new TapeStation.Tape { item = "band212", flag = "band212Gehoert", title = "Band „Nacht 212“", body =
                    "Protokoll der Sitzungsleitung.\n\nPlatz 4 ist angeschrieben. Die Angst glaubt man mir, ich habe sie lange geübt.\n\nWer den Turm findet, ist so weit.\n\n\nUnterschrift:  M. Kessler" }
            };
        }

        static void Locker(FirstPersonController player)
        {
            // Spind an der Ostwand, Tür nach Westen
            Slab("Spindrueckwand", -4.16f, -4.1f, 0.02f, 1.9f, 95.1f, 95.9f, steel);
            foreach (float z in new[] { 95.08f, 95.9f })
                Slab("Spindwange", -4.6f, -4.1f, 0.02f, 1.9f, z, z + 0.04f, steel);
            foreach (float y in new[] { 0.02f, 0.95f, 1.86f })
                Slab("Spindboden", -4.6f, -4.1f, y, y + 0.04f, 95.1f, 95.9f, steel);
            var hinge = Group("Spindtuer", house);
            hinge.position = W(-4.62f, 0, 95.08f);
            Box("Blatt", hinge, W(-4.62f, 0.96f, 95.5f), new Vector3(0.03f, 1.86f, 0.84f), steel, true, 0.008f);
            for (int i = 0; i < 4; i++)
                Box("Schlitz", hinge, W(-4.638f, 1.66f + i * 0.04f, 95.5f), new Vector3(0.004f, 0.012f, 0.3f), black, false, 0.002f);
            var slide = hinge.gameObject.AddComponent<SlideOnFlag>();
            slide.flag = "spindOffen";
            slide.turn = new Vector3(0, 105, 0);
            TapeItem("band212", new Vector3(-4.35f, 1.01f, 95.5f), 80, "„Nacht 212.“ Das letzte.");

            var pad = Anchor("Spindschloss", new Vector3(-4.2f, 1.3f, 96.35f), 90);
            Part(pad, "Gehaeuse", Vector3.zero, new Vector3(0.26f, 0.44f, 0.04f), wrIron, 0.015f);
            Part(pad, "Anzeige", new Vector3(-0.015f, 0.155f, -0.022f), new Vector3(0.19f, 0.075f, 0.006f), black, 0.004f);
            var display = Write(pad, "---", new Vector3(-0.015f, 0.155f, -0.027f), 0.5f, new Color(0.4f, 1f, 0.55f), 0.19f, wrTyped);
            var red = Mat("Waldruh_SchlossRot", "#4a0c08", emission: new Color(1.8f, 0.12f, 0.08f));
            var green = Mat("Waldruh_SchlossGruen", "#0c4a1a", emission: new Color(0.15f, 2.4f, 0.5f));
            var lamp = Part(pad, "Lampe", new Vector3(0.104f, 0.155f, -0.022f), Vector3.one * 0.018f, red, 0.009f);
            var view = pad.gameObject.AddComponent<KeypadPuzzle>();
            SetUp(view, player, Child(pad, "Blick", new Vector3(0, 0.04f, -0.7f)), 46, "Spindschloss bedienen");
            view.flag = "spindOffen";
            view.solution = "193";
            view.display = display;
            view.lamp = lamp.GetComponent<Renderer>();
            view.lampRed = red;
            view.lampGreen = green;
            var keys = new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0" };
            for (int i = 0; i < keys.Length; i++)
            {
                var at = new Vector3((i % 3 - 1) * 0.07f, 0.065f - i / 3 * 0.068f, -0.026f);
                Part(pad, "Taste " + keys[i], at, new Vector3(0.056f, 0.052f, 0.016f), keys[i] == "C" ? mugRed : wrEnamel, 0.008f);
                Write(pad, keys[i], at + new Vector3(0, 0, -0.011f), 0.34f, new Color(0.08f, 0.07f, 0.06f), 0.05f);
                Hit(pad, view, keys[i], at, new Vector3(0.062f, 0.06f, 0.024f));
            }
            Box3(pad.gameObject, Vector3.zero, new Vector3(0.28f, 0.46f, 0.07f));
        }

        // ---- Mast ----

        static void Rail(Vector3 a, Vector3 b)
        {
            var flat = b - a;
            // Die Kollision aus senkrechten Stücken: ein schräger Quader ragt am Fuß der Treppe in den Weg.
            var level = new Vector3(flat.x, 0, flat.z);
            int parts = Mathf.Abs(flat.y) < 0.01f ? 1 : Mathf.CeilToInt(level.magnitude / 0.4f);
            for (int i = 0; i < parts; i++)
            {
                var from = a + flat * ((float)i / parts);
                var to = a + flat * ((float)(i + 1) / parts);
                var block = new GameObject("Gelaender").AddComponent<BoxCollider>();
                block.transform.SetParent(house, true);
                float low = Mathf.Min(from.y, to.y), height = Mathf.Abs(to.y - from.y) + 1.1f;
                block.transform.SetPositionAndRotation(
                    new Vector3((from.x + to.x) * 0.5f, low + height * 0.5f, (from.z + to.z) * 0.5f), Quaternion.LookRotation(level));
                block.size = new Vector3(0.06f, height, level.magnitude / parts);
            }
            foreach (float y in new[] { 0.55f, 1.05f })
                Shape("Holm", house, Vector3.zero, MeshFactory.Tube(new[] { a + Vector3.up * y, b + Vector3.up * y }, 0.025f), steel);
            for (float t = 0; t <= flat.magnitude; t += 1.5f)
                Rod("Strebe", house, a + flat.normalized * t, 0.022f, 1.05f, steel, 8);
        }

        static void Flight(float x, float y0, float z0, float z1)
        {
            var a = W(x, y0, z0);
            var b = W(x, y0 + 3, z1);
            Ramp(a, b, 1.4f, grate);
            foreach (float side in new[] { -0.74f, 0.74f }) Rail(a + Vector3.right * side, b + Vector3.right * side);
        }

        static void TowerMast(FirstPersonController player)
        {
            foreach (float x in new[] { 1.85f, 8.15f })
            foreach (float z in new[] { 87.85f, 98.15f })
                Rod("Traeger", house, W(x, 0, z), 0.13f, 16f, steel, 10);
            for (float y = 0; y < 15; y += 3)
                foreach (float x in new[] { 1.85f, 8.15f })
                {
                    Shape("Kreuz", house, Vector3.zero, MeshFactory.Tube(new[] { W(x, y, 87.85f), W(x, y + 3, 98.15f) }, 0.035f), steel);
                    Shape("Kreuz", house, Vector3.zero, MeshFactory.Tube(new[] { W(x, y, 98.15f), W(x, y + 3, 87.85f) }, 0.035f), steel);
                }
            var beacon = Mat("Turm_Warnlampe", "#40100c", emission: new Color(5f, 0.25f, 0.12f));
            foreach (float x in new[] { 1.85f, 8.15f })
            {
                Box("Leuchtfeuer", house, W(x, 16.1f, 93), new Vector3(0.3f, 0.3f, 0.3f), beacon, false, 0.14f);
                Glow(house, W(x, 15.5f, 93), "#ff3020", 3f, 9f);
            }
            foreach (var at in new[] { new Vector3(5, 13, 98.3f), new Vector3(2, 14.5f, 90) })
                Shape("Schuessel", house, W(at.x, at.y, at.z), MeshFactory.Lathe("schuessel", new[]
                {
                    new Vector2(0, 0), new Vector2(0.4f, 0.05f), new Vector2(0.75f, 0.24f), new Vector2(0.72f, 0.26f), new Vector2(0, 0.08f)
                }, 24), steel, Quaternion.Euler(at.x > 4 ? 80 : -70, 0, 0));

            // Drei Läufe und drei Bühnen, im Zickzack
            Flight(6.8f, 0, 90, 96);
            Flight(3.2f, 3, 96, 90);
            Flight(6.8f, 6, 90, 96);
            void Deck(float y, float z0, float z1) => Slab("Buehne", 2, 8, y - 0.12f, y, z0, z1, grate);
            Deck(3, 96, 98);
            Deck(6, 88, 90);
            Deck(9, 96, 98);
            void R(float x0, float z0, float x1, float z1, float y) => Rail(W(x0, y, z0), W(x1, y, z1));
            R(2, 98, 8, 98, 3); R(2, 96, 2, 98, 3); R(8, 96, 8, 98, 3); R(3.95f, 96, 6.05f, 96, 3); R(7.55f, 96, 8, 96, 3); R(2, 96, 2.45f, 96, 3);
            R(2, 88, 8, 88, 6); R(2, 88, 2, 90, 6); R(8, 88, 8, 90, 6); R(3.95f, 90, 6.05f, 90, 6); R(7.55f, 90, 8, 90, 6); R(2, 90, 2.45f, 90, 6);
            R(2, 98, 8, 98, 9); R(2, 96, 2, 98, 9); R(8, 96, 8, 98, 9); R(2, 96, 6.05f, 96, 9); R(7.55f, 96, 8, 96, 9);
            foreach (var at in new[] { new Vector3(4.2f, 4.6f, 96.8f), new Vector3(5.8f, 7.6f, 89.2f), new Vector3(4.2f, 10.6f, 96.8f) })
                Glow(house, W(at.x, at.y, at.z), "#ff6a4a", 1.3f, 4.5f);

            Box("Tafel", house, W(5.1f, 1.35f, 88.4f), new Vector3(1.1f, 0.9f, 0.05f), sheet, true, 0.008f);
            Rod("Pfahl", house, W(5.1f, 0, 88.44f), 0.035f, 0.95f, steel, 8);
            Label(house, "MAST\n1  SPEISUNG\n2  RÜCKLEITUNG\n3  SIGNAL", W(5.1f, 1.35f, 88.37f), Quaternion.identity, 1.15f,
                new Color(0.95f, 0.92f, 0.8f), 1.05f);
            Glow(house, W(5.1f, 2.2f, 87.6f), "#ffd8a0", 0.8f, 2.6f);

            Verteiler(player, 1, "rot", new Vector3(5, 4.25f, 97.8f), 0, new[] { "weiss", "rot", "schwarz" });
            Verteiler(player, 2, "schwarz", new Vector3(5, 7.25f, 88.2f), 180, new[] { "schwarz", "weiss", "rot" });
            Verteiler(player, 3, "weiss", new Vector3(5, 10.25f, 97.8f), 0, new[] { "rot", "schwarz", "weiss" });

            // Sie
            var holder = Character(house, Figur.Rike, W(1, 0, 101), 180);
            holder.name = "Rike auf dem Mast";
            var group = Group("Verfolgerin", house);
            holder.SetParent(group, true);
            var model = holder.GetChild(0);
            var pursuer = group.gameObject.AddComponent<Pursuer>();
            pursuer.player = player;
            pursuer.figure = holder;
            pursuer.model = model.gameObject;
            pursuer.hips = model.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01");
            pursuer.idle = Motion("f_idle_neutral_01");
            pursuer.walk = Motion("m_walk_neutral");
            pursuer.speed = 0.75f;
            pursuer.path = new[]
            {
                W(1, 0, 101), W(0.4f, 0, 93), W(2, 0, 88), W(5, 0, 87), W(6.8f, 0, 90), W(6.8f, 3, 96), W(5, 3, 97),
                W(3.2f, 3, 96), W(3.2f, 6, 90), W(5, 6, 89), W(6.8f, 6, 90), W(6.8f, 9, 96), W(5, 9, 97)
            };
            Glow(holder, holder.position + new Vector3(0, 1.65f, 0.4f), "#a8b8e0", 0.45f, 1.6f);
        }

        /// <summary>Ein Verteilerkasten mit drei Kabeln.</summary>
        static void Verteiler(FirstPersonController player, int level, string solution, Vector3 at, float yaw, string[] order)
        {
            var box = Anchor("Verteiler " + level, at, yaw);
            Part(box, "Kasten", Vector3.zero, new Vector3(0.66f, 0.56f, 0.1f), sheet, 0.012f);
            Part(box, "Rueckwand", new Vector3(0, -0.03f, -0.052f), new Vector3(0.56f, 0.4f, 0.006f), Mat("Turm_Klemmbrett", "#5d6058", 0.15f), 0.002f);
            Write(box, "EBENE " + level, new Vector3(0, 0.23f, -0.058f), 0.4f, new Color(0.95f, 0.9f, 0.7f), 0.5f, wrTyped);

            var view = box.gameObject.AddComponent<CablePuzzle>();
            SetUp(view, player, Child(box, "Blick", new Vector3(0, -0.02f, -0.8f)), 44, "Verteiler öffnen");
            view.flag = "mast" + level;
            view.solution = solution;
            view.colors = order;
            var whole = new GameObject[3];
            var cut = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var color = order[i] == "rot" ? Mat("Turm_KabelRot", "#c0201a", 0.5f, emission: new Color(0.25f, 0.02f, 0.01f))
                    : order[i] == "weiss" ? Mat("Turm_KabelWeiss", "#e8e4da", 0.5f, emission: new Color(0.16f, 0.16f, 0.15f))
                    : Mat("Turm_KabelSchwarz", "#0c0c0e", 0.3f);
                float x = (i - 1) * 0.17f;
                var full = Child(box, "Kabel " + order[i], new Vector3(x, 0, -0.08f));
                Pin(full, "Ader", new Vector3(0, -0.23f, 0), 0.018f, 0.4f, color, default, 10);
                var half = Child(box, "Getrennt " + order[i], new Vector3(x, 0, -0.08f));
                Pin(half, "Unten", new Vector3(0, -0.23f, 0), 0.018f, 0.15f, color, default, 10);
                Pin(half, "Oben", new Vector3(0, 0.02f, 0), 0.018f, 0.15f, color, default, 10);
                half.gameObject.SetActive(false);
                whole[i] = full.gameObject;
                cut[i] = half.gameObject;
                Hit(box, view, order[i], new Vector3(x, -0.03f, -0.11f), new Vector3(0.13f, 0.4f, 0.1f));
            }
            view.whole = whole;
            view.cut = cut;
            Box3(box.gameObject, new Vector3(0, 0, -0.03f), new Vector3(0.68f, 0.58f, 0.14f));
            Glow(box, box.TransformPoint(new Vector3(0, 0.35f, -0.45f)), "#ffd8a0", 0.2f, 1.4f);
        }

        // ---- Studio ----

        static void TowerStudio(FirstPersonController player)
        {
            var acoustic = AssetLibrary.Surface("Turm_Schaumstoff", "velour_velvet", 0.5f, "#23262c", 0.05f, 1.6f);
            Slab("Studioboden", -3, 5, 0, 0.02f, 100, 108, concrete);
            Slab("Studiodecke", -3.3f, 5.3f, 3, 3.2f, 99.7f, 108.3f, sheet);
            Slab("Studioschnee", -3.3f, 5.3f, 3.2f, 3.32f, 99.7f, 108.3f, snow, false);
            WallRun(true, 100, -3, 5, 0, 3, concrete, 1, 1.3f);
            WallRun(true, 108, -3, 5, 0, 3, acoustic);
            WallRun(false, -3, 100, 108, 0, 3, concrete);
            WallRun(false, 5, 100, 108, 0, 3, concrete);
            Sign(house, "STUDIO", W(1, 2.55f, 99.86f), Vector3.back, 2.4f, new Color(0.9f, 0.86f, 0.7f));

            // Trennwand: Scheibe links, Tür rechts
            Slab("Bruestung", -2.9f, 0.6f, 0, 1.15f, 103.9f, 104.1f, acoustic);
            Slab("Sturz", -2.9f, 0.6f, 2.25f, 3, 103.9f, 104.1f, acoustic);
            Slab("Pfeiler", -2.9f, -2.5f, 1.15f, 2.25f, 103.9f, 104.1f, acoustic);
            Slab("Zwischenwand", 0.6f, 2.55f, 0, 3, 103.9f, 104.1f, acoustic);
            Slab("Ueber der Tuer", 2.55f, 3.85f, 2.2f, 3, 103.9f, 104.1f, acoustic);
            Slab("Restwand", 3.85f, 4.9f, 0, 3, 103.9f, 104.1f, acoustic);
            var glass = Mat("Turm_Scheibe", "#9fb4c8", 0.95f, transparent: true);
            glass.SetColor("_BaseColor", new Color(0.62f, 0.72f, 0.82f, 0.1f));
            var pane = Box("Scheibe", house, W(-0.95f, 1.7f, 104), new Vector3(3.1f, 1.1f, 0.02f), glass, true, 0.004f);
            pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var hinge = Group("Studiotuer", house);
            hinge.position = W(2.58f, 0, 104);
            Box("Blatt", hinge, W(3.2f, 1.09f, 104), new Vector3(1.22f, 2.17f, 0.07f), steel, true, 0.01f);
            Box("Riegel", hinge, W(3.62f, 1.05f, 103.94f), new Vector3(0.22f, 0.05f, 0.04f), wrBrass, false, 0.012f);
            hinge.rotation = Quaternion.Euler(0, -104, 0); // offen, ins Studio hinein
            var slide = hinge.gameObject.AddComponent<SlideOnFlag>();
            slide.flag = "studioZu";
            slide.turn = new Vector3(0, 104, 0);
            slide.seconds = 0.45f;
            var grip = new GameObject("Tuergriff");
            grip.transform.SetParent(When("Studio offen", "studioZu", true), true);
            grip.transform.position = W(3.2f, 1.1f, 103.75f);
            var shut = Spot(grip, new Vector3(1.2f, 2f, 0.12f), "studio", "Tür zuschlagen und verriegeln", "studioZu");
            shut.conditions = new[] { "mast3" };
            shut.locked = "Noch gibt es hier nichts einzusperren.";
            shut.sound = "door_lock";

            // Drinnen: ein Stuhl, ein Mikrofon, rotes Licht
            Solid(house, Prop("painted_wooden_chair_01", house, W(-0.9f, 0.02f, 106.6f), 180, 1.1f));
            Prop("round_wooden_table_01", house, W(-0.9f, 0.02f, 105.6f), 0, 0.9f);
            Rod("Mikrofonstange", house, W(-0.9f, 0.7f, 105.6f), 0.012f, 0.35f, wrIron, 8);
            Box("Mikrofon", house, W(-0.9f, 1.09f, 105.6f), new Vector3(0.09f, 0.14f, 0.09f), wrIron, false, 0.04f);
            Box("Sendelampe", house, W(1.6f, 2.7f, 103.86f), new Vector3(0.42f, 0.14f, 0.05f),
                Mat("Turm_Sendung", "#7a1010", emission: new Color(3f, 0.15f, 0.08f)), false, 0.02f);
            Label(house, "SENDUNG", W(1.6f, 2.7f, 103.82f), Quaternion.identity, 0.8f, new Color(1f, 0.92f, 0.86f), 0.5f);
            Glow(house, W(-0.9f, 2.5f, 106), "#ff6050", 1.6f, 4.5f);
            Glow(house, W(-0.9f, 2.4f, 104.8f), "#c8d4ff", 0.7f, 3f);
            Glow(house, W(1, 2.6f, 101.8f), "#ffc27a", 1.4f, 5f);

            // Sie sitzt drinnen, sobald der Mast still ist; nach dem Verriegeln steht sie an der Scheibe.
            var there = When("Rike im Studio", "mast3");
            var holder = Group("sitzt Schalter", there);
            var seated = Group("sitzt", holder);
            var switcher = holder.gameObject.AddComponent<FlagObject>();
            switcher.flag = "studioZu";
            switcher.target = seated.gameObject;
            switcher.hide = true;
            Character(seated, Figur.Rike, W(-0.9f, 0.02f, 106.55f), 180, sitting: true, headRoll: 8);
            var standing = When("Rike an der Scheibe", "studioZu");
            Character(standing, Figur.Rike, W(-0.9f, 0.02f, 104.55f), 180, time: 1.4f, headRoll: -7);

            // Das Pult
            float top = Table(W(-1, 0.02f, 103.25f), 0, 1.9f);
            var desk = Anchor("Sendepult", new Vector3(-1, top, 103.2f), 0);
            Part(desk, "Fuss", new Vector3(0, 0.03f, 0.12f), new Vector3(0.22f, 0.02f, 0.14f), black, 0.006f);
            Part(desk, "Monitor", new Vector3(0, 0.22f, 0.14f), new Vector3(0.62f, 0.36f, 0.04f), black, 0.01f);
            var picture = Mat("Turm_Schirm", "#08121c", emission: new Color(0.02f, 0.05f, 0.09f));
            Part(desk, "Schirm", new Vector3(0, 0.22f, 0.117f), new Vector3(0.57f, 0.31f, 0.004f), picture, 0.001f);
            var screen = Write(desk, "", new Vector3(0, 0.22f, 0.112f), 0.42f, new Color(0.55f, 1f, 0.7f), 0.52f, wrTyped);
            screen.rectTransform.sizeDelta = new Vector2(0.52f, 0.28f);
            screen.alignment = TMPro.TextAlignmentOptions.TopLeft;
            Part(desk, "Tastatur", new Vector3(0, 0.012f, -0.1f), new Vector3(0.44f, 0.022f, 0.16f), black, 0.006f);
            for (int row = 0; row < 4; row++)
                for (int k = 0; k < 11; k++)
                    Part(desk, "Taste", new Vector3(-0.19f + k * 0.038f, 0.026f, -0.15f + row * 0.033f), new Vector3(0.03f, 0.008f, 0.026f), steel, 0.003f);
            var type = desk.gameObject.AddComponent<TypePuzzle>();
            var eye = Child(desk, "Blick", new Vector3(0, 0.45f, -0.62f));
            eye.localRotation = Quaternion.Euler(19, 0, 0);
            SetUp(type, player, eye, 50, "An die Tastatur");
            type.conditions = new[] { "studioZu" };
            type.locked = "Solange die Tür offen ist, fasse ich hier nichts an.";
            type.screen = screen;
            Box3(desk.gameObject, new Vector3(0, 0.14f, 0), new Vector3(0.7f, 0.36f, 0.34f));
            Glow(desk, desk.TransformPoint(new Vector3(0, 0.3f, -0.25f)), "#7ad0a0", 0.5f, 1.6f);

            var contract = When("Vertrag", "turmEnde");
            var paperPos = desk.TransformPoint(new Vector3(0.56f, 0.012f, -0.08f));
            var page = Box("Vertrag", contract, paperPos, new Vector3(0.23f, 0.006f, 0.31f), paper, false, 0.001f);
            Aim(page, new Vector3(0.28f, 0.08f, 0.34f));
            var doc = page.AddComponent<Document>();
            doc.id = "vertrag";
            doc.prompt = "Vertrag lesen";
            doc.title = "Leitungsvertrag";
            doc.font = wrTyped;
            doc.body = "Die Sitzungsleitung wird übertragen.\n\nDie bisherige Leitung ist erst frei, wenn eine neue unterschrieben hat.\n\n\nBisher:  M. Kessler\n\n\nNeu:  ______________________";
        }

        // ---- Wetter ----

        /// <summary>Weicher runder Fleck, sonst sind die Flocken Vierecke.</summary>
        static Texture2D Flake()
        {
            const string path = Root + "/Art/Generated/flocke.png";
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16)) / 16f;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 1.6f)));
                }
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void TowerWeather(FirstPersonController player)
        {
            var weather = Group("Turm Wetter", house);
            var moon = new GameObject("Mond").AddComponent<Light>();
            moon.transform.SetParent(weather, true);
            moon.type = LightType.Directional;
            moon.transform.rotation = Quaternion.Euler(38, -35, 0);
            moon.color = UIFactory.Hex("#8aa0cc");
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;

            var flake = Mat("Turm_Flocke", "#ffffff", unlit: true, transparent: true);
            flake.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            flake.SetColor("_BaseColor", new Color(0.82f, 0.86f, 0.95f, 0.65f));
            flake.SetTexture("_BaseMap", Flake());
            var go = new GameObject("Schnee");
            go.transform.SetParent(weather, true);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.5f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.maxParticles = 4500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 900;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26, 1, 26);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, -1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.4f;
            // Unter Dächern schneit es nicht: die Flocken sterben, wo sie auftreffen.
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.lifetimeLoss = 1f;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = flake;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var follow = go.AddComponent<Follow>();
            follow.target = player.transform;
            follow.offset = new Vector3(-6, 5.5f, 0);
            go.transform.position = W(-6, 5.5f, 2);

            siteMood.zones = siteMood.zones.Concat(new[]
            {
                new HouseMood.Zone
                {
                    minX = 1200, maxX = 2400, sky = new Color(0.31f, 0.37f, 0.5f), equator = new Color(0.22f, 0.26f, 0.36f),
                    ground = new Color(0.13f, 0.14f, 0.18f), fog = UIFactory.Hex("#171e2d"), fogDensity = 0.03f, extra = weather.gameObject
                }
            }).ToArray();
            // Aus, bis man dort ist: sonst scheint der Mond in die Archivfotos.
            weather.gameObject.SetActive(false);
        }
    }
}
