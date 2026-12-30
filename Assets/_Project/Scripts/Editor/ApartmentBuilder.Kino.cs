using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Ende 3: Das Kino (Drehbuch in STORY.md). Die Apollo-Lichtspiele, weit neben allem anderen.
    /// Weg: Bühne im Scheinwerfer → Garderobe (Lukas' Spind) → Unterbühne (vier Seilzüge, Lukas) → Foyer mit
    /// Kasse und Büro (Platzanweiser) → Vorführraum (drei Rollen, die Bieter, Live) → Schluss.
    /// Die Unterbühne liegt tief unten, das Foyer hoch oben, dorthin führt nur die Aktion "warp".
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 KinoOrigin = new Vector3(4800, 0, 0);

        static Material velvet, stageBoards, hallWall, mask, gloom;

        const float HallFloor = -1f, UnderStage = -40f, FoyerLevel = 20f, StageEdge = 11.5f;

        static void BuildKino(FirstPersonController player)
        {
            siteOrigin = KinoOrigin;
            house = Group("Apollo");
            velvet = AssetLibrary.Surface("Kino_Samt", "velour_velvet", 1.2f, "#8a2026", 0.2f, 1f);
            stageBoards = AssetLibrary.Surface("Kino_Buehne", "weathered_planks", 2.2f, "#6a5644", 0.45f, 1f);
            hallWall = AssetLibrary.Surface("Kino_Wand", "decrepit_wallpaper", 2.6f, "#6e5a56", 0.15f, 1f);
            mask = Mat("Kino_Maske", "#d9d3c4", 0.55f, emission: new Color(0.05f, 0.048f, 0.042f));
            gloom = Mat("Kino_Leinwand", "#8a8a90", 0.05f);

            KinoHall(player);
            KinoDressing(player);
            KinoCellar(player);
            KinoFoyer(player);
            KinoBooth(player);

            var warp = Object.FindAnyObjectByType<Warp>();
            warp.places = warp.places.Concat(new[]
            {
                new Warp.Place { name = "kino", position = W(0, 0.03f, 16), yaw = 180 },
                new Warp.Place { name = "unterbuehne", position = W(0, UnderStage + 0.03f, 1.5f), yaw = 0 },
                new Warp.Place { name = "foyer", position = W(0, FoyerLevel + 0.03f, 1.5f), yaw = 0 },
                new Warp.Place { name = "vorfuehr", position = W(0.3f, 3.03f, -6.3f), yaw = 0 }
            }).ToArray();

            siteMood.zones = siteMood.zones.Concat(new[]
            {
                new HouseMood.Zone
                {
                    minX = 4000, maxX = 5600, sky = new Color(0.13f, 0.108f, 0.12f), equator = new Color(0.108f, 0.088f, 0.094f),
                    ground = new Color(0.066f, 0.052f, 0.048f), fog = UIFactory.Hex("#0b0809"), fogDensity = 0.012f
                }
            }).ToArray();

            siteOrigin = WaldruhOrigin;
        }

        // ================= Bausteine =================

        /// <summary>Ein Vorhang oder Verschlag zum Verstecken; "yaw" zeigt, wohin die Öffnung schaut.</summary>
        static void KinoHide(FirstPersonController player, string name, Vector3 at, float yaw, Material m, string prompt)
        {
            var box = Anchor(name, at, yaw);
            Part(box, "Rueckwand", new Vector3(0, 1.1f, -0.32f), new Vector3(0.9f, 2.2f, 0.06f), m, 0.02f);
            foreach (float x in new[] { -0.45f, 0.45f })
                Part(box, "Seite", new Vector3(x, 1.1f, 0), new Vector3(0.08f, 2.2f, 0.66f), m, 0.03f);
            for (int i = 0; i < 4; i++)
                Part(box, "Falte", new Vector3(-0.3f + i * 0.2f, 1.1f, 0.3f + (i % 2) * 0.03f), new Vector3(0.21f, 2.16f, 0.05f), m, 0.025f);
            Part(box, "Stange", new Vector3(0, 2.24f, 0.3f), new Vector3(1f, 0.04f, 0.04f), wrBrass, 0.015f);
            Box3(box.gameObject, new Vector3(0, 1.1f, 0), new Vector3(0.95f, 2.2f, 0.72f));
            var facing = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Hide(player, box.GetComponent<BoxCollider>(), prompt, box.position + Vector3.up * 1.6f + facing * 0.4f, yaw);
        }

        /// <summary>Eine Aufsicht mit fester Runde (Punkte relativ zum Kino).</summary>
        static Guard KinoGuard(FirstPersonController player, string name, Figur who, string start, string stop, bool lamp,
            params Vector3[] route)
        {
            var group = Group(name, house);
            var holder = Character(group, who, W(route[0].x, route[0].y, route[0].z), 0);
            var model = holder.GetChild(0);
            var guard = group.gameObject.AddComponent<Guard>();
            guard.player = player;
            guard.figure = holder;
            guard.model = model.gameObject;
            guard.hips = model.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01");
            guard.idle = Motion("m_idle_neutral_01");
            guard.walk = Motion("m_walk_neutral");
            guard.route = route.Select(p => W(p.x, p.y, p.z)).ToArray();
            guard.startFlag = start;
            guard.stopFlag = stop;
            if (!lamp) return guard;
            var light = SpotLight("Wachlampe", holder, holder.position + new Vector3(0.16f, 1.35f, 0.28f), new Vector3(9, 0, 0),
                "#ffe2b4", 55f, 12f, 54, true);
            light.transform.SetParent(holder, true);
            guard.lamp = light;
            guard.beam = Shaft("Kino_Lampenkegel", 0.03f);
            Box("Lampengehaeuse", holder, holder.position + new Vector3(0.16f, 1.35f, 0.22f), new Vector3(0.07f, 0.07f, 0.11f),
                wrIron, false, 0.02f);
            return guard;
        }

        /// <summary>Weiße Halbmaske mit zwei Augenlöchern, gewölbt nach +Z.</summary>
        static Mesh MaskMesh()
        {
            const int cols = 28, rows = 32;
            var points = new Vector3[(cols + 1) * (rows + 1)];
            var triangles = new List<int>();
            for (int y = 0, i = 0; y <= rows; y++)
                for (int x = 0; x <= cols; x++, i++)
                {
                    float u = Mathf.Lerp(-82f, 82f, (float)x / cols) * Mathf.Deg2Rad;
                    float v = Mathf.Lerp(-84f, 84f, (float)y / rows) * Mathf.Deg2Rad;
                    float nose = Mathf.Exp(-(u * u) * 40f) * Mathf.Exp(-(v + 0.12f) * (v + 0.12f) * 9f) * 0.022f;
                    points[i] = new Vector3(0.083f * Mathf.Sin(u) * Mathf.Cos(v), 0.112f * Mathf.Sin(v), 0.062f * Mathf.Cos(u) * Mathf.Cos(v) + nose);
                }
            bool Eye(Vector3 p) => Mathf.Pow((Mathf.Abs(p.x) - 0.033f) / 0.019f, 2) + Mathf.Pow((p.y - 0.018f) / 0.011f, 2) < 1f;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int a = y * (cols + 1) + x, b = a + cols + 1;
                    if (Eye((points[a] + points[b + 1]) * 0.5f)) continue;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var mesh = new Mesh { name = "Maske", vertices = points, triangles = triangles.ToArray(), uv = new Vector2[points.Length] };
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>Unbewegte Figur als fertige Form: viele davon kosten fast nichts.</summary>
        class Statue
        {
            public GameObject template;
            public Vector3 head, hand;
        }

        static Statue Bake(Figur who, bool sitting, float time = 1f)
        {
            var temp = Group("Vorlage");
            var holder = Character(temp, who, Vector3.zero, 0, null, time, sitting);
            var model = holder.GetChild(0);
            Transform Bone(string n) => model.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var result = new Statue
            {
                template = Group("Statue " + who).gameObject,
                head = Bone("Bip01 Head").position,
                hand = Bone("Bip01 R Hand").position
            };
            foreach (var skin in holder.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh { name = who + " " + skin.name };
                skin.BakeMesh(mesh);
                var place = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
                mesh.vertices = mesh.vertices.Select(v => place.MultiplyPoint3x4(v)).ToArray();
                mesh.normals = mesh.normals.Select(n => place.MultiplyVector(n)).ToArray();
                mesh = MeshFactory.Save(mesh);
                var part = new GameObject(skin.name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(result.template.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            }
            Object.DestroyImmediate(temp.gameObject);
            return result;
        }

        static void Place(Statue statue, Transform parent, Vector3 feet, float yaw)
        {
            var copy = Object.Instantiate(statue.template, parent);
            copy.name = "Gast";
            copy.transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
        }

        /// <summary>Filmrolle, flach auf dem Tisch liegend (Achse nach oben).</summary>
        static void ReelModel(Transform t)
        {
            var steel = Mat("Item_Spule", "#9a9ca0", 0.55f, metallic: 0.8f);
            var film = Mat("Item_Film", "#1a1412", 0.6f);
            Vector3[] Circle(float radius, float height) => Enumerable.Range(0, 33)
                .Select(i => t.TransformPoint(new Vector3(Mathf.Cos(i * Mathf.PI / 16) * radius, height, Mathf.Sin(i * Mathf.PI / 16) * radius)))
                .ToArray();
            Shape("Rand", t, Vector3.zero, MeshFactory.Tube(Circle(0.14f, 0.02f), 0.012f), steel);
            Shape("Film", t, Vector3.zero, MeshFactory.Tube(Circle(0.098f, 0.02f), 0.022f), film);
            Shape("Film innen", t, Vector3.zero, MeshFactory.Tube(Circle(0.066f, 0.02f), 0.018f), film);
            for (int i = 0; i < 3; i++)
            {
                var out_ = new Vector3(Mathf.Cos(i * Mathf.PI * 2 / 3), 0, Mathf.Sin(i * Mathf.PI * 2 / 3)) * 0.14f;
                Shape("Speiche", t, Vector3.zero, MeshFactory.Tube(new[]
                    { t.TransformPoint(new Vector3(0, 0.032f, 0)), t.TransformPoint(out_ + Vector3.up * 0.032f) }, 0.008f), steel);
            }
            Part(t, "Nabe", new Vector3(0, 0.025f, 0), new Vector3(0.06f, 0.05f, 0.06f), steel, 0.022f);
        }

        static void ReelItem(string item, Vector3 local, string requires, string thought, Transform parent = null)
        {
            var reel = Anchor("Gegenstand " + item, local, 0, parent);
            ReelModel(reel);
            Sparkle(reel, reel.position + Vector3.up * 0.07f);
            Take(reel.gameObject, item, "Nehmen", requires, thought, new Vector3(0.34f, 0.1f, 0.34f));
        }

        static void KeyItem(string item, Vector3 local, string requires, string thought, Material metal, Transform parent = null)
        {
            var key = Anchor("Gegenstand " + item, local, 35, parent);
            KeyModel(key, metal);
            Sparkle(key, key.position + Vector3.up * 0.05f);
            Take(key.gameObject, item, "Nehmen", requires, thought, new Vector3(0.22f, 0.08f, 0.16f));
        }

        /// <summary>Spielt das Bild auf der Leinwand, sobald das Flag gesetzt ist; spätere liegen davor.</summary>
        static Transform Picture3(string flag, int layer, Texture2D texture)
        {
            var holder = When("Leinwand " + flag, flag);
            var m = Mat("Kino_Bild_" + flag, "#c8c4bc", unlit: true);
            m.SetTexture("_BaseMap", texture);
            Quad("Bild", holder, W(0, 3.6f, 21.7f - layer * 0.012f), new Vector2(9.2f, 5.2f), m);
            return holder;
        }

        // ================= Saal und Bühne =================

        static void KinoHall(FirstPersonController player)
        {
            // Schale: Saal unten, Bühne einen Meter höher.
            Slab("Saalboden", -10, 10, HallFloor - 0.3f, HallFloor, -4, StageEdge, wrRugRed);
            Slab("Buehnenboden", -10, 10, HallFloor - 0.3f, 0, StageEdge, 22, stageBoards);
            Slab("Saaldecke", -10.3f, 10.3f, 7.5f, 7.8f, -4.3f, 22.3f, hallWall);
            WallRun(false, -10, -4, 22, HallFloor, 8.5f, hallWall);
            WallRun(false, 10, -4, StageEdge, HallFloor, 8.5f, hallWall);
            WallRun(false, 10, StageEdge, 22, 0, 7.5f, hallWall, 15, 1.1f);
            WallRun(true, 22, -10, 10, 0, 7.5f, hallWall);
            // Rückwand mit dem Fenster des Vorführraums
            Slab("Rueckwand unten", -10, 10, HallFloor, 4.1f, -4.2f, -4f, hallWall);
            Slab("Rueckwand oben", -10, 10, 5.1f, 7.5f, -4.2f, -4f, hallWall);
            Slab("Rueckwand links", -10, -1.5f, 4.1f, 5.1f, -4.2f, -4f, hallWall);
            Slab("Rueckwand rechts", 1.5f, 10, 4.1f, 5.1f, -4.2f, -4f, hallWall);
            Wall(W(-10, 0, StageEdge + 0.1f), W(10, 0, StageEdge + 0.1f), 3f);

            // Vorhänge links, rechts und oben
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 7; i++)
                    Box("Vorhang", house, W(side * (8.9f + (i % 2) * 0.12f), 3.7f, StageEdge - 0.05f + i * 0.012f) + Vector3.right * side * (i * 0.16f - 0.5f),
                        new Vector3(0.24f, 7.6f, 0.16f), velvet, false, 0.08f);
            for (int i = 0; i < 40; i++)
                Box("Schabracke", house, W(-7.8f + i * 0.4f, 7.0f, StageEdge + (i % 2) * 0.08f), new Vector3(0.44f, 1.1f, 0.14f), velvet, false, 0.06f);
            Box("Leinwand", house, W(0, 3.6f, 21.78f), new Vector3(9.6f, 5.6f, 0.06f), black, false, 0.02f);
            Quad("Leinwandtuch", house, W(0, 3.6f, 21.74f), new Vector2(9.2f, 5.2f), gloom);

            // Bretter: Kulissen und Kisten, hinter denen kein Licht ankommt. Sie verschwinden, sobald man oben ist.
            var set = When("Kulissen", "kinoOben", true);
            var canvas = AssetLibrary.Surface("Kino_Kulisse", "painted_plaster_wall", 1.6f, "#7a7466", 0.1f, 0.8f);
            foreach (var (x, z, w) in new[] { (-4.2f, 16.4f, 2.4f), (3.4f, 14.4f, 2.2f), (-1.2f, 19.4f, 2.8f), (5.8f, 18.6f, 2.0f), (-6.8f, 13.4f, 1.8f) })
            {
                Box("Kulisse", set, W(x, 1.4f, z), new Vector3(w, 2.8f, 0.12f), canvas, true, 0.02f);
                foreach (float bx in new[] { -w * 0.5f, w * 0.5f })
                    Box("Latte", set, W(x + bx, 1.45f, z), new Vector3(0.09f, 2.9f, 0.16f), wrTrim, false, 0.02f);
                Box("Stuetze", set, W(x, 0.05f, z + 0.35f), new Vector3(w * 0.8f, 0.08f, 0.6f), wrTrim, false, 0.02f);
            }
            foreach (var (model, x, z, yaw, size) in new[]
                     {
                         ("wooden_crate_02", 1.2f, 17.2f, 15f, 1.1f), ("old_military_crate", -3f, 13.6f, 70f, 1.1f),
                         ("vintage_suitcase", -9.2f, 16.8f, 80f, 0.8f), ("wicker_basket_01", -9.3f, 20.8f, 0f, 0.7f),
                         ("marble_bust_01", 9.2f, 21f, -140f, 0.8f), ("Rockingchair_01", 7.6f, 20.6f, 205f, 1.1f)
                     })
                Solid(house, Prop(model, house, W(x, 0, z), yaw, size));
            Solid(house, Prop("painted_wooden_chair_01", house, W(0, 0, 16.9f), 180, 1.1f));

            // Requisitentisch links mit dem Schlüssel
            float top = Table(W(-8.7f, 0, 19), 90, 1.9f);
            KeyItem("kino_garderobe", new Vector3(-8.7f, top + 0.004f, 18.8f), "",
                "Ein Schlüssel mit Pappschild: „Garderobe“.", wrBrass);
            Prop("brass_goblets", house, W(-8.75f, top, 19.45f), 40, 0.4f);
            Glow(house, W(-8.4f, 2.2f, 19), "#ffcf90", 1.4f, 3.4f);

            // Die Tür zur Garderobe, rechts
            Door("Garderobentuer", false, 10, 15, 1.1f, 0, 105, "kinoGarderobentuer", "Abgeschlossen. Irgendwo liegt der Schlüssel.",
                "kino_garderobe", consume: true);
            Sign(house, "GARDEROBE", W(9.86f, 2.45f, 15), Vector3.left, 1.6f, new Color(0.92f, 0.86f, 0.66f));
            Glow(house, W(9.3f, 2.8f, 15), "#ffd8a0", 1.6f, 3.6f);
            foreach (float x in new[] { -7f, 0, 7f })
                Glow(house, W(x, 6.4f, 17), "#6a6088", 3f, 9f);

            // Publikum: Reihen im Saal, die Gäste sehen zur Bühne.
            var seated = When("Publikum", "kinoPanik", true);
            var standing = When("Panik", "kinoPanik");
            var masks = Group("Masken", house);
            var paddles = When("Bietertafeln", "kinoPanik", true);
            var sitters = new[] { Bake(Figur.Demir, true), Bake(Figur.Brandt, true), Bake(Figur.Mieterin, true) };
            var runners = new[] { Bake(Figur.Demir, false, 0.6f), Bake(Figur.Brandt, false, 1.4f), Bake(Figur.Mieterin, false, 2.2f) };
            var face = MeshFactory.Save(MaskMesh());
            var random = new System.Random(7);
            float Next() => (float)random.NextDouble();

            void Masked(Vector3 head, float yaw, bool falls, Transform parent)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                var spot = head + Vector3.up * 0.075f + turn * new Vector3(0, 0, 0.085f);
                var go = Shape("Maske", parent, spot, face, mask, turn);
                if (!falls) return;
                var drop = go.AddComponent<SlideOnFlag>();
                drop.flag = "kinoLive";
                drop.offset = new Vector3((Next() - 0.5f) * 0.6f, HallFloor + 0.06f - spot.y, (Next() - 0.3f) * 0.5f);
                drop.turn = new Vector3(70 + Next() * 40, (Next() - 0.5f) * 120, 0);
                drop.seconds = 0.5f + Next() * 1.6f;
            }

            int number = 2;
            for (int row = 0; row < 6; row++)
            {
                float z = 9.6f - row * 1.7f, y = HallFloor + row * 0.06f;
                for (int i = 0; i < 12; i++)
                {
                    float x = -7.15f + i * 1.3f;
                    if (Mathf.Abs(x) < 0.7f) continue;
                    Box("Sitz", house, W(x, y + 0.42f, z), new Vector3(0.72f, 0.12f, 0.5f), velvet, false, 0.05f);
                    Box("Lehne", house, W(x, y + 0.78f, z - 0.3f), new Vector3(0.72f, 0.66f, 0.12f), velvet, false, 0.05f);
                    Box("Fuss", house, W(x, y + 0.18f, z), new Vector3(0.08f, 0.36f, 0.3f), wrIron, false, 0.02f);
                    if (Next() > 0.46f) continue;
                    int kind = random.Next(3);
                    var feet = W(x, y, z + 0.02f);
                    Place(sitters[kind], seated, feet, 0);
                    Masked(feet + sitters[kind].head, 0, true, masks);
                    if (Next() > 0.6f) continue;
                    var hand = feet + sitters[kind].hand;
                    Rod("Stiel", paddles, hand, 0.012f, 0.34f, wrTrim, 8);
                    Box("Tafel", paddles, hand + Vector3.up * 0.42f, new Vector3(0.2f, 0.18f, 0.012f), paper, false, 0.004f);
                    Label(paddles, (number += 3 + random.Next(9)).ToString(), hand + new Vector3(0, 0.42f, 0.008f),
                        Quaternion.Euler(0, 180, 0), 0.9f, new Color(0.1f, 0.08f, 0.08f), 0.18f);
                }
            }
            foreach (float x in new[] { -4.5f, 4.5f })
                Glow(house, W(x, 3.2f, 6.5f), "#b07460", 5.5f, 10f);
            Glow(house, W(0, 2.4f, 1.5f), "#8a5040", 3f, 8f);

            // Panik: aufgesprungen, in alle Richtungen
            for (int i = 0; i < 16; i++)
            {
                int kind = i % 3;
                var feet = W(-7f + (i % 8) * 2f + (Next() - 0.5f), HallFloor, 1f + (i / 8) * 5f + Next() * 3f);
                float yaw = 120 + Next() * 140;
                Place(runners[kind], standing, feet, yaw);
                if (i % 4 == 0) Masked(feet + Quaternion.Euler(0, yaw, 0) * runners[kind].head, yaw, false, standing);
            }
            foreach (var s in sitters.Concat(runners)) Object.DestroyImmediate(s.template);
            // Mit der Panik geht das Saallicht an: jetzt kann sich keiner mehr verstecken.
            foreach (float x in new[] { -6f, 6f })
                Glow(standing, W(x, 4.6f, 5f), "#ffe2bc", 9f, 13f);

            // Zwei Verfolgerscheinwerfer
            Follow("Scheinwerfer eins", player, new Vector3(1.5f, 6.8f, 8.6f), 2.1f, 1.5f, 9f,
                new Vector3(0, 0, 16), new Vector3(-6, 0, 14.6f), new Vector3(-7.4f, 0, 19), new Vector3(-2, 0, 17),
                new Vector3(2, 0, 13), new Vector3(7.4f, 0, 15.6f), new Vector3(4, 0, 20), new Vector3(0, 0, 18));
            Follow("Scheinwerfer zwei", player, new Vector3(-5.5f, 6.4f, 9.4f), 1.6f, 1.9f, 9f,
                new Vector3(7, 0, 13), new Vector3(2, 0, 18), new Vector3(-4.5f, 0, 13.4f), new Vector3(-7.4f, 0, 17),
                new Vector3(0, 0, 13));
        }

        static void Follow(string name, FirstPersonController player, Vector3 lampAt, float radius, float speed, float headStart,
            params Vector3[] path)
        {
            var group = Group(name, house);
            var target = W(path[0].x, path[0].y, path[0].z);
            var from = W(lampAt.x, lampAt.y, lampAt.z);
            float distance = (target - from).magnitude;
            float angle = Mathf.Atan(radius / distance) * 2f * Mathf.Rad2Deg * 1.15f;
            var lamp = SpotLight("Licht", group, from, Quaternion.LookRotation(target - from).eulerAngles, "#fff2d0",
                360f, 22f, angle, true);
            lamp.innerSpotAngle = angle * 0.8f;
            Box("Gehaeuse", group, from - (target - from).normalized * 0.2f, new Vector3(0.36f, 0.36f, 0.4f), wrIron, false, 0.14f);
            var cone = Group("Strahl", group);
            cone.position = from;
            Shape("Kegel", cone, from, Guard.ConeMesh(distance, radius), Shaft("Kino_Strahl", 0.008f), lamp.transform.rotation)
                .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            cone.rotation = Quaternion.identity;
            var shape = cone.GetChild(0);
            shape.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            var sweep = group.gameObject.AddComponent<SpotSweep>();
            sweep.player = player;
            sweep.lamp = lamp;
            sweep.cone = cone;
            sweep.path = path.Select(p => W(p.x, p.y, p.z)).ToArray();
            sweep.radius = radius;
            sweep.speed = speed;
            sweep.headStart = headStart;
            sweep.startFlag = "kino";
            sweep.stopFlag = "kinoGarderobe";
        }

        // ================= Die Garderobe =================

        static void KinoDressing(FirstPersonController player)
        {
            Slab("Garderobenboden", 10, 18, -0.3f, 0, 11, 21, wood);
            Slab("Garderobendecke", 9.9f, 18.3f, 3f, 3.2f, 10.8f, 21.2f, hallWall);
            WallRun(false, 18, 11, 21, 0, 3, hallWall);
            WallRun(true, 21, 10, 18, 0, 3, hallWall);
            WallRun(true, 11, 10, 18, 0, 3, hallWall, 16, 1.1f);
            Zone(player.transform, "Kino Garderobe", "kinoGarderobe", "kino", W(12.5f, 1, 15), new Vector3(4, 3, 9));

            // Schminkplätze mit Glühbirnen
            var bulb = Mat("Kino_Birne", "#ffe6b0", emission: new Color(3.2f, 2.3f, 1.2f));
            var glass = Mat("Kino_Spiegel", "#141618", 0.96f, metallic: 0.95f);
            foreach (float z in new[] { 13f, 15.6f, 18.2f })
            {
                Box("Spiegel", house, W(17.86f, 1.65f, z), new Vector3(0.04f, 1.1f, 1.2f), glass, false, 0.01f);
                for (int i = 0; i < 6; i++)
                    foreach (float side in new[] { -0.68f, 0.68f })
                        Box("Birne", house, W(17.83f, 1.15f + i * 0.2f, z + side), Vector3.one * 0.06f, bulb, false, 0.03f);
                Slab("Schminktisch", 17.3f, 17.9f, 0.76f, 0.8f, z - 0.75f, z + 0.75f, wood);
                Solid(house, Prop("metal_stool_01", house, W(16.7f, 0, z), 0, 0.55f));
                Glow(house, W(17.2f, 1.9f, z), "#ffcf8a", 2f, 3.8f);
            }
            Note("kino_spindzettel", new Vector3(17.82f, 1.55f, 18.2f), new Vector3(0, 90, -5), "Zettel am Spiegel lesen", "Am Spiegel",
                "L.,\n\ndu vergisst deinen Code sowieso wieder.\n\nNimm einfach die Uhrzeit,\nwenn der Hammer fällt.\n\nT.", wrHand);

            // Abendplan auf dem Tisch in der Mitte
            float top = Table(W(13.4f, 0, 14.2f), 0, 1.8f);
            Note("kino_abendplan", new Vector3(13.4f, top + 0.006f, 14.2f), new Vector3(90, 0, 16), "Ablaufplan lesen", "Ablaufplan",
                "APOLLO · Geschlossene Vorstellung\n\n\n03:00   Einlass\n\n03:30   Aufruf Los 704\n\n03:58   Hammer\n\n04:00   Saal räumen\n\n\nLicht: L.      Ansage: T.", wrTyped);
            Prop("brass_candleholders", house, W(12.95f, top, 14.35f), 0, 0.35f);

            // Kleiderstange
            Rod("Staender", house, W(11, 0, 12.2f), 0.03f, 1.9f, wrIron, 8);
            Rod("Staender", house, W(11, 0, 14f), 0.03f, 1.9f, wrIron, 8);
            Box("Stange", house, W(11, 1.9f, 13.1f), new Vector3(0.04f, 0.04f, 1.85f), wrIron, false, 0.015f);
            var cloth = new[] { velvet, wool, Mat("Kino_Mantel", "#22242a", 0.06f), Mat("Kino_Mantel2", "#3a2e24", 0.06f) };
            for (int i = 0; i < 9; i++)
                Box("Kostuem", house, W(11, 1.3f - (i % 3) * 0.06f, 12.35f + i * 0.19f), new Vector3(0.5f - (i % 2) * 0.08f, 1.05f, 0.09f),
                    cloth[i % cloth.Length], false, 0.045f);
            Wall(W(11.35f, 0, 12.2f), W(11.35f, 0, 14f), 1.9f);

            // Spinde an der Nordwand; der dritte gehört L.
            var paint = AssetLibrary.Surface("Kino_Spind", "rusty_painted_metal", 1.4f, "#4a5a54", 0.45f, 0.7f);
            string[] names = { "M.", "K.", "L.", "T." };
            for (int i = 0; i < 4; i++)
            {
                float x = 11.5f + i * 1.05f;
                if (names[i] != "L.")
                {
                    Box("Spind", house, W(x, 1.05f, 20.6f), new Vector3(0.9f, 2.1f, 0.6f), paint, true, 0.02f);
                    Label(house, names[i], W(x, 1.86f, 20.29f), Quaternion.identity, 1.6f, new Color(0.9f, 0.88f, 0.8f), 0.5f);
                    continue;
                }
                Box("Rueckwand", house, W(x, 1.05f, 20.87f), new Vector3(0.9f, 2.1f, 0.06f), paint, true, 0.01f);
                foreach (float side in new[] { -0.43f, 0.43f })
                    Box("Seite", house, W(x + side, 1.05f, 20.6f), new Vector3(0.04f, 2.1f, 0.58f), paint, true, 0.01f);
                foreach (float h in new[] { 0.04f, 0.62f, 1.5f, 2.08f })
                    Box("Fach", house, W(x, h, 20.62f), new Vector3(0.84f, 0.03f, 0.54f), paint, false, 0.01f);

                var hinge = Group("Spindtuer L", house);
                hinge.position = W(x - 0.44f, 0, 20.3f);
                Box("Blatt", hinge, W(x, 1.05f, 20.3f), new Vector3(0.88f, 2.08f, 0.03f), paint, true, 0.008f);
                Label(hinge, "L.", W(x, 1.86f, 20.28f), Quaternion.identity, 1.6f, new Color(0.9f, 0.88f, 0.8f), 0.5f);
                var open = hinge.gameObject.AddComponent<SlideOnFlag>();
                open.flag = "kinoSpind";
                open.turn = new Vector3(0, 110, 0);
                ShipKeypad(player, "Spindschloss L", new Vector3(x + 0.2f, 1.2f, 20.26f), 0, "kinoSpind", "358", "Schloss bedienen");
                house.Find("Spindschloss L").SetParent(hinge, true);

                // Inhalt: Kapuze, Handschuhe, die alte Konsole, die erste Rolle
                var dark_ = Mat("Kino_Kapuze", "#16171c", 0.05f);
                Box("Kapuze", house, W(x, 1.68f, 20.62f), new Vector3(0.3f, 0.26f, 0.26f), dark_, false, 0.12f);
                Box("Kapuzenrand", house, W(x, 1.56f, 20.6f), new Vector3(0.34f, 0.05f, 0.3f), dark_, false, 0.02f);
                foreach (float side in new[] { -0.09f, 0.09f })
                    Box("Handschuh", house, W(x + side + 0.2f, 0.665f, 20.56f), new Vector3(0.1f, 0.05f, 0.22f), dark_, false, 0.025f);
                var console = Anchor("Alte Konsole", new Vector3(x - 0.16f, 0.636f, 20.55f), 12);
                Part(console, "Gehaeuse", new Vector3(0, 0.02f, 0), new Vector3(0.28f, 0.04f, 0.16f), Mat("Kino_Konsole", "#8a8c84", 0.35f), 0.015f);
                Part(console, "Schirm", new Vector3(0, 0.042f, 0), new Vector3(0.11f, 0.004f, 0.09f), black, 0.001f);
                foreach (float bx in new[] { -0.095f, 0.085f, 0.11f })
                    Part(console, "Knopf", new Vector3(bx, 0.045f, bx > 0 ? -0.02f + (bx - 0.085f) : 0), Vector3.one * 0.022f, black, 0.01f);
                Part(console, "Gurt", new Vector3(0.1f, 0.01f, 0.13f), new Vector3(0.03f, 0.004f, 0.12f), black, 0.001f);
                var tag = Write(console, "LUKAS", new Vector3(0.1f, 0.016f, 0.13f), 0.22f, new Color(0.92f, 0.9f, 0.82f), 0.12f, wrTyped);
                tag.transform.localRotation = Quaternion.Euler(90, 0, 90);
                Aim(console.gameObject, new Vector3(0.3f, 0.1f, 0.3f));
                Inspect(console, "kino_konsole", "Konsole ansehen", "Eine alte Konsole. Auf dem Gurt steht „Lukas“.");
                Glow(When("Spindlicht " + names[i], "kinoSpind"), W(x, 1.95f, 20.42f), "#ffe0b0", 0.8f, 1.7f);
                ReelItem("rolle_kueche", new Vector3(x - 0.05f, 0.056f, 20.58f), "kinoSpind", "Eine Filmrolle. Auf dem Klebeband: „Küche“.");
                KeyItem("kino_unterbuehne", new Vector3(x + 0.22f, 1.52f, 20.5f), "kinoSpind", "Ein Schlüssel: „Unterbühne“.", ItemIron);
            }
            Glow(house, W(13.5f, 2.5f, 19.4f), "#ffd8a0", 2.6f, 4.5f);
            Glow(house, W(13f, 2.7f, 13f), "#c8b8d0", 2.2f, 5.5f);

            // Die Tür nach unten
            Door("Buehnentuer", true, 11, 16, 1.1f, 0, -105, "kinoBuehnentuer", "Zur Unterbühne. Abgeschlossen.", "kino_unterbuehne", consume: true);
            Sign(house, "UNTERBÜHNE", W(16, 2.45f, 11.13f), Vector3.forward, 1.5f, new Color(0.92f, 0.86f, 0.66f));
            Slab("Nischenboden", 15.2f, 16.8f, -0.3f, 0, 9, 11, stageBoards);
            WallRun(false, 15.2f, 9, 11, 0, 3, hallWall);
            WallRun(false, 16.8f, 9, 11, 0, 3, hallWall);
            WallRun(true, 9, 15.2f, 16.8f, 0, 3, hallWall);
            Slab("Nischendecke", 15.1f, 16.9f, 3f, 3.1f, 8.9f, 11, black, false);
            for (int i = 0; i < 4; i++)
                Box("Stufe nach unten", house, W(16, 0.012f, 10.3f - i * 0.34f), new Vector3(1.3f, 0.004f, 0.3f - i * 0.04f), black, false, 0.001f);
            var down = new GameObject("Treppe hinunter");
            down.transform.SetParent(house, true);
            down.transform.position = W(16, 0.6f, 9.35f);
            var spot = Spot(down, new Vector3(1.3f, 1.2f, 0.4f), "kinoRunter", "Hinuntergehen", "kinoRunter");
            spot.sound = "creak";
            Glow(house, W(16, 2.2f, 10.2f), "#a86048", 0.8f, 2.8f);
        }

        // ================= Die Unterbühne =================

        static void KinoCellar(FirstPersonController player)
        {
            float y = UnderStage;
            var brick = AssetLibrary.Surface("Kino_Ziegel", "stone_brick_wall_001", 2f, "#5a4c46", 0.2f, 1.2f);
            Slab("Kellerboden", -10, 10, y - 0.3f, y, 0, 22, stageBoards);
            Slab("Kellerdecke", -10.3f, 10.3f, y + 2.8f, y + 3f, -0.3f, 22.3f, stageBoards);
            WallRun(true, 0, -10, 10, y, 2.8f, brick);
            WallRun(true, 22, -10, 10, y, 2.8f, brick);
            WallRun(false, -10, 0, 22, y, 2.8f, brick);
            WallRun(false, 10, 0, 22, y, 2.8f, brick);
            foreach (float x in new[] { -6f, -2f, 2f, 6f })
                foreach (float z in new[] { 6f, 12f, 18f })
                {
                    Box("Stuetzbalken", house, W(x, y + 1.4f, z), new Vector3(0.28f, 2.8f, 0.28f), wrTrim, true, 0.03f);
                    Box("Querbalken", house, W(x, y + 2.68f, z), new Vector3(1.1f, 0.18f, 0.18f), wrTrim, false, 0.02f);
                }
            foreach (var (model, x, z, yaw, size) in new[]
                     {
                         ("wooden_crate_02", -8.8f, 1.4f, 10f, 1f), ("Barrel_01", 8.9f, 1.4f, 0f, 1f), ("GothicCabinet_01", 0.2f, 12f, 90f, 2f),
                         ("Sofa_01", -4f, 12f, 90f, 1.8f), ("vintage_suitcase", 4f, 6.2f, 30f, 0.8f), ("wine_barrel_01", -9f, 21f, 0f, 1.1f),
                         ("wooden_crate_02", 8.9f, 21f, 45f, 1f), ("cardboard_box_01", 4.2f, 12.2f, 20f, 0.8f), ("wheelchair_01", -4f, 6f, 140f, 1.1f),
                         ("marble_bust_01", 4f, 17.8f, 200f, 0.7f)
                     })
                Solid(house, Prop(model, house, W(x, y, z), yaw, size));
            KinoHide(player, "Verschlag eins", new Vector3(-9.45f, y, 11f), 90, velvet, "Hinter den Vorhang");
            KinoHide(player, "Verschlag zwei", new Vector3(9.45f, y, 13f), -90, velvet, "Hinter den Vorhang");
            KinoHide(player, "Verschlag drei", new Vector3(-3.5f, y, 21.45f), 180, velvet, "Hinter den Vorhang");

            foreach (var (x, z) in new[] { (0f, 3f), (-8f, 7f), (8f, 9f), (-8f, 17f), (7.5f, 18f), (0f, 15f), (0f, 21f) })
            {
                Box("Gitterlampe", house, W(x, y + 2.6f, z), new Vector3(0.12f, 0.18f, 0.12f),
                    Mat("Kino_Kellerlampe", "#ffc890", emission: new Color(2.4f, 1.4f, 0.7f)), false, 0.05f);
                Glow(house, W(x, y + 2.3f, z), "#e09058", 4.2f, 6.5f);
            }
            Slab("Leiter Fuss", -0.6f, 0.6f, y, y + 0.02f, 0.1f, 0.6f, shipSteel, false);
            foreach (float x in new[] { -0.35f, 0.35f })
                Rod("Leiterholm", house, W(x, y, 0.16f), 0.03f, 2.8f, wrIron, 8);
            for (float h = 0.3f; h < 2.8f; h += 0.32f)
                Box("Sprosse", house, W(0, y + h, 0.16f), new Vector3(0.7f, 0.03f, 0.03f), wrIron, false, 0.008f);

            float top = Table(W(2.4f, y, 1.4f), 0, 1.7f);
            Note("kino_buehnenplan", new Vector3(2.4f, top + 0.006f, 1.4f), new Vector3(90, 0, -12), "Bühnenplan lesen", "Verwandlung",
                "Vor dem Aufruf, in dieser Folge:\n\n\n1.   Vorhang zu\n\n2.   Gegengewicht lösen\n\n3.   Steg einfahren\n\n4.   Luke senken\n\n\nSonst klemmt alles.", wrTyped);
            Glow(house, W(2.4f, y + 2.1f, 1.8f), "#ffe0b0", 1.1f, 3f);

            // Vier Seilzüge an den Wänden
            var group = Group("Seilzuege", house);
            var winches = group.gameObject.AddComponent<ValveSet>();
            winches.flag = "kinoLuke";
            winches.order = new[] { 0, 1, 2, 3 };
            winches.wrong = "Irgendwo schlägt ein Gewicht durch. Alle Züge laufen zurück.";
            winches.sound = "creak";
            winches.valves = new[]
            {
                Winch(winches, "VORHANG", new Vector3(9.88f, y + 1.25f, 5f), 90),
                Winch(winches, "GEWICHT", new Vector3(-9.88f, y + 1.25f, 16f), -90),
                Winch(winches, "STEG", new Vector3(-9.88f, y + 1.25f, 4.5f), -90),
                Winch(winches, "LUKE", new Vector3(9.88f, y + 1.25f, 19f), 90)
            };

            // Die Hebebühne mit der zweiten Rolle kommt herunter, wenn die Züge stimmen.
            var lift = Group("Hebebuehne", house);
            lift.position = W(0, y + 2.4f, 19.4f);
            Box("Platte", lift, lift.position, new Vector3(1.4f, 0.08f, 1.4f), stageBoards, false, 0.02f);
            foreach (float x in new[] { -0.66f, 0.66f })
                foreach (float z in new[] { -0.66f, 0.66f })
                    Rod("Seil", lift, lift.position + new Vector3(x, 0, z), 0.012f, 2.6f, wool, 6);
            ReelItem("rolle_handys", new Vector3(0, y + 2.45f, 19.4f), "kinoLuke", "Die zweite Rolle: „Zwei Handys“.", lift);
            var lower = lift.gameObject.AddComponent<SlideOnFlag>();
            lower.flag = "kinoLuke";
            lower.offset = new Vector3(0, -1.75f, 0);
            lower.seconds = 2.6f;

            // Der Aufgang
            for (int i = 0; i < 6; i++)
                Box("Stufe", house, W(3.6f, y + 0.12f + i * 0.24f, 21.1f + i * 0.14f), new Vector3(1.1f, 0.05f, 0.24f), wrTrim, false, 0.01f);
            Sign(house, "FOYER", W(3.6f, y + 2.3f, 21.86f), Vector3.back, 2.4f, new Color(0.92f, 0.86f, 0.66f));
            var up = new GameObject("Treppe zum Foyer");
            up.transform.SetParent(house, true);
            up.transform.position = W(3.6f, y + 1.1f, 21.6f);
            var climb = Spot(up, new Vector3(1.2f, 1.8f, 0.5f), "kinoHoch", "Ins Foyer hinauf", "kinoHoch");
            climb.items = new[] { "rolle_handys" };
            climb.consume = false;
            climb.missing = "Erst sehe ich nach, was da über der Bühne hängt.";

            var lukas = KinoGuard(player, "Lukas", Figur.Aussendienst, "kinoUnten", "kinoOben", false,
                new Vector3(0, y, 20), new Vector3(0, y, 15), new Vector3(8, y, 15), new Vector3(8, y, 9),
                new Vector3(-8, y, 9), new Vector3(-8, y, 15), new Vector3(0, y, 15));
            lukas.walkSpeed = 0.85f;
            lukas.chaseSpeed = 2.4f;
            lukas.sight = 5.5f;
            lukas.angle = 55f;
            lukas.hearing = 10f;
            lukas.headStart = 8f;
            lukas.reason = "Lukas hat dich gefunden. Er hört jeden Schritt, nur geschlichen bist du leise.";
        }

        /// <summary>Seilwinde an der Wand; lokal -Z zeigt in den Raum.</summary>
        static Valve Winch(ValveSet set, string name, Vector3 at, float yaw)
        {
            var winch = Anchor("Zug " + name, at, yaw);
            Part(winch, "Platte", new Vector3(0, 0, 0.02f), new Vector3(0.62f, 0.62f, 0.04f), wrTrim, 0.02f);
            Part(winch, "Trommel", new Vector3(0, 0, -0.06f), new Vector3(0.16f, 0.16f, 0.14f), wrIron, 0.07f);
            Part(winch, "Seil", new Vector3(0, 0.7f, -0.04f), new Vector3(0.025f, 1.4f, 0.025f), wool, 0.012f);
            var wheel = Child(winch, "Rad", new Vector3(0, 0, -0.15f));
            var ring = Enumerable.Range(0, 25)
                .Select(i => wheel.TransformPoint(new Vector3(Mathf.Cos(i * Mathf.PI / 12) * 0.2f, Mathf.Sin(i * Mathf.PI / 12) * 0.2f, 0)))
                .ToArray();
            var red = Mat("Kino_Winde", "#8a3024", 0.4f, metallic: 0.4f);
            Shape("Kranz", wheel, Vector3.zero, MeshFactory.Tube(ring, 0.024f), red);
            for (int i = 0; i < 3; i++)
            {
                var out_ = new Vector3(Mathf.Cos(i * Mathf.PI * 2 / 3), Mathf.Sin(i * Mathf.PI * 2 / 3), 0) * 0.2f;
                Shape("Speiche", wheel, Vector3.zero, MeshFactory.Tube(new[] { wheel.position, wheel.TransformPoint(out_) }, 0.014f), red);
            }
            Part(winch, "Schild", new Vector3(0, -0.4f, -0.01f), new Vector3(0.4f, 0.11f, 0.02f), wrBrass, 0.008f);
            Write(winch, name, new Vector3(0, -0.4f, -0.025f), 0.55f, new Color(0.1f, 0.07f, 0.04f), 0.4f, wrTyped);
            Glow(winch, winch.TransformPoint(new Vector3(0, 0.35f, -0.5f)), "#ffc080", 0.7f, 2f);
            var valve = winch.gameObject.AddComponent<Valve>();
            valve.set = set;
            valve.wheel = wheel;
            valve.prompt = "Seilzug ziehen";
            Box3(winch.gameObject, new Vector3(0, 0, -0.1f), new Vector3(0.5f, 0.5f, 0.2f));
            return valve;
        }

        // ================= Foyer, Kasse und Büro =================

        static void KinoFoyer(FirstPersonController player)
        {
            float y = FoyerLevel;
            var tiles = AssetLibrary.Surface("Kino_Marmor", "marble_tiles", 2.4f, "#8a7a70", 0.75f, 0.5f);
            Slab("Foyerboden", -9, 9, y - 0.3f, y, 0, 18, tiles);
            Slab("Foyerdecke", -9.3f, 9.3f, y + 3.8f, y + 4f, -0.3f, 18.3f, hallWall);
            WallRun(true, 0, -9, 9, y, 3.8f, hallWall);
            WallRun(true, 18, -9, 9, y, 3.8f, hallWall);
            WallRun(false, -9, 0, 18, y, 3.8f, hallWall);
            WallRun(false, 9, 0, 18, y, 3.8f, hallWall, 14, 1.1f);
            Box("Laeufer", house, W(0, y + 0.012f, 9), new Vector3(2.4f, 0.01f, 17.4f), wrRugRed, false, 0.003f);
            foreach (float x in new[] { -4.5f, 4.5f })
                foreach (float z in new[] { 6f, 12f })
                {
                    Rod("Saeule", house, W(x, y, z), 0.28f, 3.8f, wrMarble, 20).AddComponent<BoxCollider>();
                }
            foreach (float z in new[] { 5f, 13f })
            {
                Prop("Chandelier_01", house, W(0, y + 2.5f, z), 0, 1.3f);
                Glow(house, W(0, y + 2.6f, z), "#ffcf90", 7f, 10f);
            }
            foreach (var (x, z, facing) in new[] { (-8.89f, 6f, Vector3.right), (-8.89f, 10f, Vector3.right), (8.89f, 6f, Vector3.left), (8.89f, 10f, Vector3.left) })
            {
                Painting(new Vector3(x, y + 1.9f, z), facing, 1f, 1.4f, Picture("Plakat" + (z > 8 ? 2 : 1), z > 8 ? "gemaelde_2" : "gemaelde_1"));
                Sconce(new Vector3(x, y + 2.95f, z + 1.2f), facing);
            }
            Label(house, "APOLLO-LICHTSPIELE\nERÖFFNET 1927", W(0, y + 2.5f, 17.86f), Quaternion.identity, 3.2f,
                new Color(0.95f, 0.8f, 0.45f), 6f);
            Solid(house, Prop("Sofa_01", house, W(-7.8f, y, 3f), 90, 2f));
            Solid(house, Prop("painted_wooden_bench", house, W(8.3f, y, 3f), -90, 1.8f));

            // Aufsteller vor dem Aufgang: dahinter kommt man ungesehen an.
            Box("Aufsteller", house, W(0, y + 1.1f, 3.3f), new Vector3(3f, 2.2f, 0.1f), wrDado, true, 0.02f);
            Box("Aufstellerfuss", house, W(0, y + 0.04f, 3.3f), new Vector3(3.2f, 0.08f, 0.5f), wrTrim, false, 0.02f);
            foreach (float side in new[] { -1f, 1f })
                Painting(new Vector3(side * 0.75f, y + 1.25f, 3.24f), Vector3.back, 0.95f, 1.35f, Picture("Plakat1", "gemaelde_1"));

            Glow(house, W(0, y + 2.6f, 2.1f), "#ffcf90", 1.4f, 3.2f);

            // Die Kasse
            Slab("Tresen", -8.9f, -6f, y, y + 1.05f, 13.2f, 13.9f, wrDado);
            Slab("Tresenplatte", -8.95f, -5.9f, y + 1.05f, y + 1.11f, 13.1f, 14f, wrTrim, false);
            Slab("Kassenwand", -6.1f, -5.95f, y, y + 2.6f, 13.9f, 17.9f, wrDado);
            Box("Kassenschild", house, W(-7.4f, y + 2.6f, 13.6f), new Vector3(2.2f, 0.4f, 0.08f), wrTrim, false, 0.02f);
            Sign(house, "KASSE", W(-7.4f, y + 2.6f, 13.55f), Vector3.back, 2.4f, new Color(0.95f, 0.8f, 0.45f));
            Prop("CashRegister_01", house, W(-7.9f, y + 1.11f, 13.55f), 180, 0.5f);
            Note("kino_kasse", new Vector3(-6.8f, y + 1.117f, 13.5f), new Vector3(90, 0, 11), "Zettel lesen", "Kasse",
                "Wechselgeld und Büroschlüssel bleiben in der Schublade.\n\nCode: die letzten drei Zahlen vom Eröffnungsjahr.\n\nNicht aufschreiben!", wrHand);
            Glow(house, W(-7.4f, y + 2.3f, 14.4f), "#ffd8a0", 1.4f, 3.6f);

            var drawer = Group("Kassenschublade", house);
            drawer.position = W(-7.2f, y + 0.8f, 13.2f);
            Box("Front", drawer, W(-7.2f, y + 0.8f, 13.17f), new Vector3(0.62f, 0.22f, 0.03f), wrTrim, false, 0.008f);
            Box("Boden", drawer, W(-7.2f, y + 0.71f, 13.38f), new Vector3(0.58f, 0.02f, 0.4f), wrTrim, false, 0.004f);
            KeyItem("kino_buero", new Vector3(-7.05f, y + 0.725f, 13.3f), "kinoKasse", "„Büro“, steht auf dem Anhänger.", wrBrass, drawer);
            var third = Anchor("Gegenstand rolle_platz4", new Vector3(-7.34f, y + 0.72f, 13.3f), 0, drawer);
            ReelModel(third);
            third.localScale = Vector3.one * 0.85f;
            Sparkle(third, third.position + Vector3.up * 0.07f);
            Take(third.gameObject, "rolle_platz4", "Nehmen", "kinoKasse", "Die dritte Rolle: „Platz 4“.", new Vector3(0.3f, 0.1f, 0.3f));
            var slide = drawer.gameObject.AddComponent<SlideOnFlag>();
            slide.flag = "kinoKasse";
            slide.offset = new Vector3(0, 0, -0.34f);
            ShipKeypad(player, "Schubladenschloss", new Vector3(-6.6f, y + 0.75f, 13.17f), 0, "kinoKasse", "927", "Schloss bedienen");

            // Tobis Büro
            Slab("Bueroboden", 9, 15, y - 0.3f, y, 10, 18, wood);
            Slab("Buerodecke", 9, 15.3f, y + 3f, y + 3.2f, 9.8f, 18.2f, hallWall);
            WallRun(false, 15, 10, 18, y, 3, wall);
            WallRun(true, 10, 9, 15, y, 3, wall);
            WallRun(true, 18, 9, 15, y, 3, wall);
            Door("Buerotuer", false, 9, 14, 1.1f, y, -105, "kinoBuerotuer", "Privat. Abgeschlossen.", "kino_buero", consume: true);
            Sign(house, "PRIVAT", W(8.86f, y + 2.45f, 14), Vector3.left, 2.2f, new Color(0.92f, 0.86f, 0.66f));
            float desk = Table(W(14.2f, y, 14), -90, 1.9f);
            Prop("classic_laptop", house, W(14.2f, desk, 13.6f), -90, 0.45f);
            Prop("desk_lamp_arm_01", house, W(14.4f, desk, 14.75f), -120, 0.55f);
            Glow(house, W(13.7f, desk + 0.55f, 14.5f), "#ffb066", 1.4f, 3.6f);
            var phone = Box("Zweites Handy", house, W(14.05f, desk + 0.008f, 14.15f), new Vector3(0.08f, 0.012f, 0.16f), black, false, 0.005f);
            Box("Display", phone.transform, phone.transform.position + Vector3.up * 0.007f, new Vector3(0.07f, 0.002f, 0.14f),
                Mat("Kino_Handy", "#20384a", emission: new Color(0.2f, 0.5f, 0.8f)), false, 0.001f);
            Aim(phone, new Vector3(0.16f, 0.06f, 0.2f));
            var chat = phone.AddComponent<Document>();
            chat.id = "kino_handy";
            chat.prompt = "Zweites Handy ansehen";
            chat.title = "Angemeldet als: M. Kessler";
            chat.font = wrTyped;
            chat.body = "an Platz 4\n\n\n23:58   Willkommen im Team.\n\n00:41   Nichts privat speichern.\n\n01:15   Den Ordner _system_backup nicht öffnen.\n\n\nEntwurf:\n\nGute Schicht.";
            Note("kino_dienst", new Vector3(14.88f, y + 1.6f, 12.6f), new Vector3(0, 90, 3), "Aushang lesen", "Dienstanweisung",
                "M. Kessler ist kein Mensch.\nEs ist ein Anschluss.\n\nWer Dienst hat, schreibt.\n\n\nNachtschicht Platz 4:   T.\n\nRegel: nie schreiben, während du\nals Freund mit ihr tippst.", wrTyped);
            var frame = Prop("standing_picture_frame_01", house, W(14.35f, desk, 13.2f), -70, 0.32f);
            var photo = new GameObject("Foto ansehen");
            photo.transform.SetParent(house, true);
            photo.transform.position = BoundsOf(frame).center;
            Aim(photo, new Vector3(0.18f, 0.3f, 0.24f));
            Inspect(photo.transform, "kino_foto", "Foto ansehen",
                "Tobi und Lukas auf einem Sofa. Zwischen ihnen die alte Konsole.");
            Solid(house, Prop("painted_wooden_chair_01", house, W(13.2f, y, 14), 90, 1.1f));
            Solid(house, Prop("wooden_bookshelf_worn", house, W(12f, y, 17.6f), 180, 2.2f));
            var chest = Prop("drawer_cabinet", house, W(12f, y, 10.55f), 0, 1.1f);
            Solid(house, chest);
            ReelItem("rolle_bieter", new Vector3(12f, BoundsOf(chest).max.y + 0.004f, 10.55f), "",
                "Die letzte Rolle: „Die Bieter“. Jede Vorstellung wird mitgefilmt.");
            Glow(house, W(12f, y + 2.6f, 13f), "#d8c8b0", 1.4f, 5f);

            // Zum Vorführraum
            Slab("Treppenblende", 6.4f, 8.9f, y + 2.5f, y + 3.8f, 0.1f, 0.3f, wrDado, false);
            for (int i = 0; i < 6; i++)
                Box("Stufe", house, W(7.6f, y + 0.1f + i * 0.2f, 1.1f - i * 0.16f), new Vector3(1.4f, 0.06f, 0.26f), wrTrim, false, 0.01f);
            Sign(house, "VORFÜHRRAUM", W(7.6f, y + 2.3f, 0.16f), Vector3.forward, 1.5f, new Color(0.95f, 0.8f, 0.45f));
            Glow(house, W(7.6f, y + 2.2f, 1.4f), "#ffb878", 1.4f, 3.4f);
            var up = new GameObject("Treppe zum Vorfuehrraum");
            up.transform.SetParent(house, true);
            up.transform.position = W(7.6f, y + 1.1f, 0.55f);
            var climb = Spot(up, new Vector3(1.4f, 1.8f, 0.6f), "kinoRauf", "Zum Vorführraum", "kinoRauf");
            climb.items = new[] { "rolle_kueche", "rolle_handys", "rolle_platz4", "rolle_bieter" };
            climb.consume = false;
            climb.missing = "Noch nicht. Oben brauche ich alle vier Rollen.";

            KinoHide(player, "Garderobenvorhang eins", new Vector3(-8.5f, y, 8f), 90, velvet, "Hinter den Vorhang");
            KinoHide(player, "Garderobenvorhang zwei", new Vector3(8.5f, y, 8f), -90, velvet, "Hinter den Vorhang");
            KinoHide(player, "Garderobenvorhang drei", new Vector3(2.6f, y, 17.4f), 180, velvet, "Hinter den Vorhang");

            var usher = KinoGuard(player, "Platzanweiser", Figur.Verfolger, "kinoOben", "kinoVorf", true,
                new Vector3(6.4f, y, 15.5f), new Vector3(2.4f, y, 15.5f), new Vector3(2.4f, y, 7.5f), new Vector3(-6.6f, y, 7.5f),
                new Vector3(-6.6f, y, 11), new Vector3(-2.4f, y, 11), new Vector3(2.4f, y, 11), new Vector3(6.4f, y, 11));
            usher.headStart = 10f;
            usher.headline = "Erwischt";
            usher.reason = "Der Platzanweiser hat dich gesehen. Säulen und Vorhänge nutzen, ducken, Lampe aus.";
            var head = usher.figure.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 Head");
            var worn = Shape("Maske", house, head.position + Vector3.up * 0.075f + usher.figure.forward * 0.09f,
                MeshFactory.Save(MaskMesh()), mask, usher.figure.rotation);
            worn.transform.SetParent(head, true);
        }

        // ================= Der Vorführraum =================

        static void KinoBooth(FirstPersonController player)
        {
            Slab("Kabinenboden", -3, 3, 2.7f, 3f, -7.4f, -4.2f, stageBoards);
            Slab("Kabinendecke", -3.2f, 3.2f, 5.8f, 6f, -7.6f, -4.2f, black);
            WallRun(true, -7.4f, -3, 3, 3, 2.8f, wall);
            WallRun(false, -3, -7.4f, -4.2f, 3, 2.8f, wall);
            WallRun(false, 3, -7.4f, -4.2f, 3, 2.8f, wall);
            Wall(W(-1.5f, 0, -4.15f), W(1.5f, 0, -4.15f), 7f);
            Glow(house, W(-1.6f, 5.2f, -6.2f), "#c85040", 1.2f, 4f);
            Glow(house, W(2f, 4.9f, -5.6f), "#ffd8a0", 1f, 3.4f);

            // Projektor am Fenster, links, damit die Sicht frei bleibt
            Slab("Projektortisch", -1.6f, -0.5f, 3f, 3.9f, -5.1f, -4.4f, wrTrim);
            Prop("filmstrip_projector_8mm", house, W(-1.05f, 3.9f, -4.75f), 0, 0.55f);
            var load = new GameObject("Projektor");
            load.transform.SetParent(house, true);
            load.transform.position = W(-1.05f, 4.15f, -4.75f);
            var loading = new GameObject("Rollen bereitlegen");
            loading.transform.SetParent(When("Projektor leer", "kinoRollen", true), true);
            loading.transform.position = load.transform.position;
            var lay = Spot(loading, new Vector3(0.6f, 0.5f, 0.6f), "kinoRollen", "Rollen bereitlegen", "kinoRollen");
            lay.items = new[] { "rolle_kueche", "rolle_handys", "rolle_platz4" };
            lay.missing = "Der Projektor ist leer. Mir fehlen noch Rollen.";
            lay.sound = "switch";

            // Die drei Rollen auf dem Seitentisch: in der richtigen Folge einlegen
            var side = When("Rollentisch", "kinoRollen");
            Slab("Seitentisch", 2.1f, 2.9f, 3f, 3.9f, -6.6f, -4.6f, wrTrim);
            var group = Group("Spielfolge", house);
            var order = group.gameObject.AddComponent<ValveSet>();
            order.flag = "filmLaeuft";
            order.wrong = "Das passt nicht aneinander. Der Projektor spult zurück.";
            order.sound = "switch";
            order.order = new[] { 2, 0, 1 };
            order.valves = new[]
            {
                SpoolChoice(order, side, "ZWEI HANDYS", new Vector3(2.55f, 4.1f, -6.2f)),
                SpoolChoice(order, side, "PLATZ 4", new Vector3(2.55f, 4.1f, -5.6f)),
                SpoolChoice(order, side, "KÜCHE", new Vector3(2.55f, 4.1f, -5.0f))
            };
            Note("kino_vorfuehrbuch", new Vector3(-2.88f, 4.6f, -5.6f), new Vector3(0, -90, -4), "Vorführbuch lesen", "Vorführbuch",
                "Geschlossene Vorstellung, 24.\n\n\nZuerst der Abend,\nan dem er dich ausgesucht hat.\n\nDanach, wie er dich\nangeschrieben hat.\n\nZuletzt deine erste Nacht.", wrHand);

            // Die vierte Rolle und der Schalter
            var fourth = new GameObject("Vierte Rolle einlegen");
            fourth.transform.SetParent(When("Projektor frei", "kinoBieter", true), true);
            var fourthHolder = new GameObject("Stelle").transform;
            fourthHolder.SetParent(When("Film gesehen", "filmGesehen"), true);
            fourth.transform.SetParent(fourthHolder, true);
            fourth.transform.position = load.transform.position;
            var feed = Spot(fourth, new Vector3(0.6f, 0.5f, 0.6f), "kinoBieter", "„Die Bieter“ einlegen", "kinoBieter");
            feed.items = new[] { "rolle_bieter" };
            feed.sound = "switch";

            var panel = Anchor("Schaltkasten", new Vector3(1.95f, 4.25f, -4.27f), 0);
            Part(panel, "Kasten", Vector3.zero, new Vector3(0.34f, 0.26f, 0.12f), wrIron, 0.02f);
            var lever = Child(panel, "Hebel", new Vector3(0, -0.02f, -0.07f));
            Part(lever, "Stiel", new Vector3(0, 0.07f, -0.02f), new Vector3(0.03f, 0.14f, 0.03f), mugRed, 0.012f);
            var throwIt = lever.gameObject.AddComponent<SlideOnFlag>();
            throwIt.flag = "kinoLive";
            throwIt.turn = new Vector3(-110, 0, 0);
            Write(panel, "LIVE", new Vector3(0, 0.1f, -0.066f), 0.5f, new Color(1f, 0.5f, 0.4f), 0.2f, wrTyped);
            var live = new GameObject("Auf Live schalten");
            live.transform.SetParent(house, true);
            live.transform.position = W(1.95f, 4.25f, -4.38f);
            var go = Spot(live, new Vector3(0.36f, 0.34f, 0.2f), "kinoLive", "Auf Live schalten", "kinoLive");
            go.conditions = new[] { "kinoBieter" };
            go.locked = "Noch nicht. Erst sollen sie sich selbst auf der Leinwand sehen.";
            go.sound = "switch";

            // Tobi, plötzlich hinter einem
            var behind = When("Tobi", "tobiDa");
            var tobi = Character(behind, Figur.Demir, W(-1.7f, 3, -6.7f), 40);
            Breathe(tobi, 8);
            Glow(behind, W(-1.2f, 4.9f, -6f), "#ffd0a0", 0.9f, 2.6f);

            var zoom = Group("Leinwandblick", house).gameObject.AddComponent<FilmZoom>();
            zoom.player = player;
            var close = Group("Blickpunkt", zoom.transform);
            close.position = W(0, 4.6f, -3.9f);
            close.rotation = Quaternion.LookRotation(W(0, 3.6f, 21.6f) - close.position);
            zoom.eye = close;
            zoom.from = new[] { "filmLaeuft", "kinoBieter", "kinoName" };
            zoom.until = new[] { "filmGesehen", "bieterGesehen", "nameGesehen" };

            // Beim Umschalten geht der Blick einmal hinunter in den Saal: fallende Masken, Panik.
            var down = Group("Saalblick", house).gameObject.AddComponent<FilmZoom>();
            down.player = player;
            var over = Group("Blickpunkt", down.transform);
            over.position = W(0, 4.75f, -3.9f);
            over.rotation = Quaternion.LookRotation(W(0, 0.4f, 7f) - over.position);
            down.eye = over;
            down.fov = 52f;
            down.from = new[] { "kinoLive" };
            down.until = new[] { "saalGesehen" };

            // Die Bilder auf der Leinwand
            var shots = KinoStills();
            Picture3("film1", 1, shots[0]);
            Picture3("film2", 2, shots[1]);
            Picture3("film3", 3, shots[2]);
            Picture3("kinoBieter", 4, shots[3]);
            var name = When("Leinwand Name", "kinoName");
            Quad("Schwarz", name, W(0, 3.6f, 21.62f), new Vector2(9.2f, 5.2f), Mat("Kino_Schwarz", "#050608", unlit: true));
            var turned = Quaternion.identity;
            Label(name, "HÖCHSTBIETEND", W(0, 5.1f, 21.6f), turned, 6f, new Color(0.85f, 0.85f, 0.82f), 9f);
            Label(name, "nachteule", W(0, 3.7f, 21.6f), turned, 12f, new Color(1f, 0.35f, 0.28f), 9f);
            Label(name, "angemeldet seit Schicht 1 · 1.284 Gebote", W(0, 2.35f, 21.6f), turned, 4.4f, new Color(0.7f, 0.72f, 0.75f), 9f);

            // Der Lichtstrahl des Projektors
            var beam = When("Projektorstrahl", "film1");
            var lens = W(-1.0f, 4.2f, -4.45f);
            var screen = W(0, 3.6f, 21.6f);
            Shape("Strahl", beam, lens, Guard.ConeMesh((screen - lens).magnitude, 4f), Shaft("Kino_Projektion", 0.006f),
                Quaternion.LookRotation(screen - lens)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static Valve SpoolChoice(ValveSet set, Transform parent, string label, Vector3 at)
        {
            var stand = Anchor("Rolle " + label, at, 90, parent);
            Part(stand, "Fuss", new Vector3(0, -0.18f, 0), new Vector3(0.22f, 0.04f, 0.12f), wrIron, 0.012f);
            var wheel = Child(stand, "Dreh", Vector3.zero);
            var reel = Child(wheel, "Spule", Vector3.zero);
            reel.localRotation = Quaternion.Euler(-90, 0, 0);
            ReelModel(reel);
            Part(stand, "Band", new Vector3(0, -0.17f, -0.09f), new Vector3(0.34f, 0.08f, 0.012f), paper, 0.003f);
            Write(stand, label, new Vector3(0, -0.17f, -0.1f), 0.42f, new Color(0.1f, 0.08f, 0.06f), 0.34f, wrTyped);
            var valve = stand.gameObject.AddComponent<Valve>();
            valve.set = set;
            valve.wheel = wheel;
            valve.prompt = "Diese Rolle einlegen";
            Box3(stand.gameObject, new Vector3(0, -0.05f, 0), new Vector3(0.34f, 0.4f, 0.16f));
            return valve;
        }

        // ================= Die Bilder im Film =================

        /// <summary>Vier Aufnahmen für die Leinwand, aus kurz aufgebauten Kulissen gerendert.</summary>
        static Texture2D[] KinoStills()
        {
            var keep = house;
            var shots = new Texture2D[4];
            var far = new Vector3(6400, 0, 0);

            Transform Room(string name)
            {
                house = Group(name);
                Block("Boden", house, far.x - 4, far.x + 4, -0.2f, 0, -3, 4, wood, false);
                Block("Wand", house, far.x - 4, far.x + 4, 0, 3, 2.4f, 2.6f, hallWall, false);
                return house;
            }

            // Freitagabend in Tobis Küche: zwei Freunde suchen jemanden aus.
            var room = Room("Kulisse Kueche");
            float board = BoundsOf(Prop("dining_table", room, far + new Vector3(0, 0, 0.4f), 0, 1.6f)).max.y;
            foreach (var (x, turn) in new[] { (-0.95f, 90f), (0.95f, -90f) })
                Prop("dining_chair_02", room, far + new Vector3(x, 0, 0.55f), turn, 1f);
            Character(room, Figur.Demir, far + new Vector3(-0.85f, 0, 0.55f), 100, sitting: true);
            Character(room, Figur.Aussendienst, far + new Vector3(0.85f, 0, 0.55f), -100, sitting: true);
            Prop("classic_laptop", room, far + new Vector3(0, board - far.y, 0.45f), 0, 0.45f);
            Prop("wine_bottles_01", room, far + new Vector3(0.35f, board - far.y, 0.7f), 0, 0.4f);
            Glow(room, far + new Vector3(0, 2.1f, 0.2f), "#ffb870", 4f, 6f);
            shots[0] = Shoot("kino_kueche", far + new Vector3(0.3f, 1.75f, -2.2f), far + new Vector3(0, 0.95f, 0.5f), 45, 640, 362, false, true);
            Object.DestroyImmediate(room.gameObject);

            // Nachts: Tobi allein, in jeder Hand ein Telefon.
            room = Room("Kulisse Handys");
            var tobi = Character(room, Figur.Demir, far + new Vector3(0, 0, 0.6f), 180, sitting: true);
            foreach (var side in new[] { "L", "R" })
            {
                var hand = tobi.GetComponentsInChildren<Transform>().First(t => t.name == $"Bip01 {side} Hand").position;
                Box("Handy", room, hand + new Vector3(0, 0.14f, -0.17f), new Vector3(0.09f, 0.17f, 0.012f),
                    Mat("Kino_Handy", "#20384a", emission: new Color(0.2f, 0.5f, 0.8f)), false, 0.004f);
                Glow(room, hand + new Vector3(0, 0.21f, -0.24f), "#8ab8f0", 0.5f, 1.4f);
            }
            Solid(room, Prop("painted_wooden_chair_01", room, far + new Vector3(0, 0, 0.75f), 180, 1.1f));
            Glow(room, far + new Vector3(1.4f, 1.9f, -0.4f), "#806a58", 1.4f, 4f);
            shots[1] = Shoot("kino_handys", far + new Vector3(-0.5f, 1.5f, -1.3f), far + new Vector3(0, 1f, 0.5f), 42, 640, 362, false, true);
            Object.DestroyImmediate(room.gameObject);

            // Die erste Nacht: du an deinem Schreibtisch, von der Kamera auf dem Schrank.
            var stream = Object.FindAnyObjectByType<StreamRoom>();
            bool lurking = stream.lurker.activeSelf, sitting = stream.you.activeSelf;
            stream.lurker.SetActive(false);
            stream.you.SetActive(true);
            shots[2] = Shoot("kino_platz4", new Vector3(1.66f, 2.16f, 0.9f), new Vector3(-0.5f, 0.75f, 1.2f), 68, 640, 362, false, true);
            stream.lurker.SetActive(lurking);
            stream.you.SetActive(sitting);

            // Die Bieter ohne Masken
            room = Room("Kulisse Bieter");
            var who = new[] { Figur.Demir, Figur.Brandt, Figur.Aussendienst, Figur.Mieterin, Figur.Demir, Figur.Brandt };
            for (int i = 0; i < who.Length; i++)
                Character(room, who[i], far + new Vector3(-1.5f + i * 0.6f, i % 2 == 0 ? 0 : 0.12f, 0.6f + (i % 2) * 0.5f),
                    180 + (i - 2.5f) * 6, null, 0.5f + i * 0.4f);
            Glow(room, far + new Vector3(0, 2.2f, -1.2f), "#e8ecff", 5f, 6f);
            shots[3] = Shoot("kino_bieter", far + new Vector3(0, 1.62f, -1.6f), far + new Vector3(0, 1.5f, 0.6f), 44, 640, 362, false, true);
            Object.DestroyImmediate(room.gameObject);

            house = keep;
            return shots;
        }
    }
}
