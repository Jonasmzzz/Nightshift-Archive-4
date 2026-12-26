using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Tatortfotos: nachgebaute Keller, Bäder und Schlafzimmer mit den Figuren in Wund-Texturen, abfotografiert
    /// wie mit einem billigen Handy (Blitz, schief, verzerrt, verrauscht, JPEG). Alles erfunden und gerendert,
    /// keine echten Bilder.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const string CrimeDir = Root + "/Art/Tatort";
        static readonly Vector3 CrimeOrigin = new Vector3(0, -90, 0);

        static Material kFloor, kWall, kTiles, kRust, kSheet, kBag, kRope, kEnamel, kWaterRed, kCloth, kSkinTape,
            kIron, kFlesh, kGore, kBone, kHair, kScrap, kStone, kFly;

        static List<PhotoLibrary.Photo> CrimePhotos()
        {
            CrimeMaterials();
            var reflections = RenderSettings.reflectionIntensity;
            RenderSettings.reflectionIntensity = 0.25f;
            // Sonst fotografiert man die Platzhalterfarbe, solange ein Shader noch übersetzt wird.
            var async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            var list = new List<PhotoLibrary.Photo>();
            void Add(string key, Texture2D texture) => list.Add(new PhotoLibrary.Photo { key = key, texture = texture });

            Add("demir", ShootDemir());
            Add("brandt", ShootBrandt());
            Add("rike_heute", ShootRike());
            Add("wanne", ShootTub());
            Add("sack", ShootWrapped());
            Add("werkzeug", ShootTools());
            Add("stuhl", ShootEmptyChair());
            ShootBed(Add);
            Add("kueche", ShootKitchen());
            ShootMarket(Add);
            ShootAuction(Add);

            RenderSettings.reflectionIntensity = reflections;
            ShaderUtil.allowAsyncCompilation = async;
            return list;
        }

        static void CrimeMaterials()
        {
            kFloor = AssetLibrary.Surface("Kellerboden", "painted_concrete", 1.8f, "#8c877f", 0.75f, 1.4f);
            kWall = AssetLibrary.Surface("Kellerwand", "peeling_painted_wall", 2.2f, "#a7a294", 0.4f, 1.3f);
            kTiles = AssetLibrary.Surface("Fliesen", "terrazzo_tiles", 1.1f, "#b9b6ac", 0.55f);
            kRust = AssetLibrary.Surface("Rost", "rusty_painted_metal", 1.2f, "#8d8f8c", 0.8f);
            kSheet = Mat("Tatort_Plane", "#dfe6ea", 0.93f, transparent: true);
            kSheet.SetColor("_BaseColor", new Color(0.8f, 0.86f, 0.9f, 0.2f));
            kBag = Mat("Tatort_Sack", "#0b0c0e", 0.72f);
            kRope = Mat("Tatort_Seil", "#8b7350", 0.1f);
            kEnamel = Mat("Tatort_Email", "#bdb8a8", 0.8f);
            kWaterRed = Mat("Tatort_Wasser", "#2a0305", 0.97f);
            kCloth = Mat("Tatort_Laken", "#77746d", 0.05f);
            kSkinTape = Mat("Tatort_Klebeband", "#3b342a", 0.55f);
            kIron = Mat("Tatort_Eisen", "#5d554c", 0.45f, metallic: 0.8f);
            kFlesh = Mat("Tatort_Haut", "#8a6256", 0.45f);
            kGore = Mat("Tatort_Fleisch", "#3d0508", 0.85f);
            kBone = Mat("Tatort_Zahn", "#cfc3a0", 0.6f);
            kHair = Mat("Tatort_Haar", "#1a120c", 0.35f);
            kScrap = Mat("Tatort_Fetzen", "#4f4a42", 0.05f);
            kStone = Mat("Tatort_Brocken", "#4a463f", 0.05f);
            kFly = Mat("Tatort_Fliege", "#050505", 0.5f);
        }

        // ================= Bausteine =================

        static Texture2D CrimeTexture(string name)
        {
            var path = $"{CrimeDir}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                AssetDatabase.ImportAsset(path);
                importer = (TextureImporter)AssetImporter.GetAtPath(path);
            }
            if (importer.maxTextureSize != 1024 || !importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.maxTextureSize = 1024;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Blut und Schmutz als flaches Abziehbild; nass, deshalb glänzt es im Blitz.</summary>
        static GameObject Decal(Transform parent, string texture, Vector3 position, Vector2 size, Quaternion rotation,
            float smoothness = 0.86f)
        {
            var material = Mat($"Tatort_{texture}_{Mathf.RoundToInt(smoothness * 100)}", "#ffffff", smoothness, transparent: true);
            material.SetTexture("_BaseMap", CrimeTexture(texture));
            var quad = Quad(texture, parent, position, size, material, rotation);
            quad.GetComponent<Renderer>().receiveShadows = true;
            return quad;
        }

        static GameObject OnFloor(Transform parent, string texture, Vector3 at, float size, float turn, float lift = 0.004f,
            float smoothness = 0.86f) =>
            Decal(parent, texture, at + Vector3.up * lift, new Vector2(size, size), Quaternion.Euler(90, turn, 0), smoothness);

        static GameObject OnBackWall(Transform parent, string texture, Vector3 at, Vector2 size, float roll = 0,
            float smoothness = 0.45f) =>
            Decal(parent, texture, at, size, Quaternion.Euler(0, 0, roll), smoothness);

        /// <summary>Boden, Rückwand und zwei Seitenwände, alles versifft.</summary>
        static Transform Room(Material ground, Material walls, int seed, float back = 1.5f, float half = 2.4f, bool filthy = true)
        {
            var set = Group("Tatort");
            var o = CrimeOrigin;
            Box("Boden", set, o + new Vector3(0, -0.05f, -1), new Vector3(half * 2 + 1, 0.1f, 7), ground, false);
            Box("Rueckwand", set, o + new Vector3(0, 1.5f, back + 0.05f), new Vector3(half * 2 + 1, 3.2f, 0.1f), walls, false);
            foreach (float side in new[] { -1f, 1f })
                Box("Seitenwand", set, o + new Vector3(side * (half + 0.05f), 1.5f, -1), new Vector3(0.1f, 3.2f, 6), walls, false);
            if (!filthy) return set;

            var random = new System.Random(seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
                OnFloor(set, "dreck", o + new Vector3(Next(-half, half) * 0.8f, 0, Next(-1.2f, back - 0.3f)), Next(0.7f, 1.6f),
                    Next(0, 360), 0.001f + i * 0.00015f, 0.25f);
            for (int i = 0; i < 6; i++)
                OnBackWall(set, "dreck", o + new Vector3(Next(-1.6f, 1.6f), Next(0.1f, 1.7f), back - 0.002f - i * 0.0002f),
                    Vector2.one * Next(0.7f, 1.5f), Next(0, 360), 0.05f);
            foreach (float side in new[] { -1f, 1f })
                OnBackWall(set, "schimmel", o + new Vector3(side * Next(0.8f, 1.5f), Next(1.5f, 1.9f), back - 0.004f),
                    Vector2.one * Next(1.0f, 1.5f), Next(0, 360), 0.05f);
            Litter(set, o + new Vector3(0, 0, 0.1f), Mathf.Min(1.7f, half), back - 0.08f, 90, random);
            return set;
        }

        /// <summary>Kleinkram auf dem Boden: Brocken, Fetzen, Haare.</summary>
        static void Litter(Transform set, Vector3 centre, float reach, float back, int count, System.Random random)
        {
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                var at = centre + new Vector3(Next(-reach, reach), 0, Next(-1.2f, 1.2f));
                at.z = Mathf.Min(at.z, CrimeOrigin.z + back);
                switch (random.Next(5))
                {
                    case 0:
                        Quad("Fetzen", set, at + Vector3.up * 0.006f, new Vector2(Next(0.02f, 0.11f), Next(0.02f, 0.07f)), kScrap,
                            Quaternion.Euler(90, Next(0, 360), 0));
                        break;
                    case 1:
                        var hair = new Vector3[9];
                        var direction = Quaternion.Euler(0, Next(0, 360), 0) * Vector3.forward;
                        for (int k = 0; k < hair.Length; k++)
                            hair[k] = at + direction * (k * 0.012f) + new Vector3(Mathf.Sin(k * 0.9f + i) * 0.012f, 0.004f, 0);
                        Shape("Haare", set, Vector3.zero, MeshFactory.Tube(hair, 0.0009f, 4), kHair);
                        break;
                    default:
                        float size = Next(0.008f, 0.034f);
                        Box("Brocken", set, at + Vector3.up * size * 0.3f, new Vector3(size, size * 0.6f, size * 0.8f), kStone, false, size * 0.25f)
                            .transform.rotation = Quaternion.Euler(Next(-20, 20), Next(0, 360), 0);
                        break;
                }
            }
        }

        static void Flies(Transform set, Vector3 around, float reach, int count, int seed)
        {
            var random = new System.Random(seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
                Box("Fliege", set, around + new Vector3(Next(-reach, reach), Next(0.005f, 0.05f), Next(-reach, reach) * 0.7f),
                    new Vector3(0.016f, 0.008f, 0.009f), kFly, false, 0.004f).transform.rotation = Quaternion.Euler(0, Next(0, 360), 0);
        }

        /// <summary>Kette aus ineinandergreifenden Gliedern, hängt leicht durch.</summary>
        static void Chain(Transform set, Vector3 from, Vector3 to, float sag = 0)
        {
            var ring = new Vector3[17];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                ring[i] = new Vector3(Mathf.Cos(a) * 0.016f, 0, Mathf.Sin(a) * 0.028f);
            }
            var link = MeshFactory.Tube(ring, 0.006f, 6);
            int count = Mathf.CeilToInt((Vector3.Distance(from, to) + sag) / 0.042f);
            Vector3 At(float k) => Vector3.Lerp(from, to, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * sag;
            for (int i = 0; i < count; i++)
            {
                var a = At(i / (float)count);
                var direction = (At((i + 1f) / count) - a).normalized;
                var up = Mathf.Abs(direction.y) > 0.9f ? Vector3.right : Vector3.up;
                Shape("Glied", set, a, link, kIron, Quaternion.LookRotation(direction, up) * Quaternion.Euler(0, 0, i % 2 * 90));
            }
        }

        /// <summary>Nackte Glühbirne am Kabel.</summary>
        static void Bulb(Transform set, Vector3 at, float power)
        {
            var glow = Mat("Tatort_Birne", "#ffdca0", emission: new Color(3f, 2.1f, 1.1f));
            Box("Birne", set, at, new Vector3(0.06f, 0.085f, 0.06f), glow, false, 0.03f);
            Cable(set, at + Vector3.up * 0.04f, at + Vector3.up * 0.4f, at + new Vector3(0.03f, 0.8f, 0), at + Vector3.up * 1.4f);
            PointLight("Birnenlicht", set, at + Vector3.down * 0.08f, "#ffb866", power, 3.5f, true);
        }

        /// <summary>Abgetrennter Finger, flach liegend.</summary>
        static void Finger(Transform set, Vector3 at, float yaw, float length = 1f)
        {
            var group = Group("Finger", set);
            group.position = at;
            var mesh = MeshFactory.Lathe("finger", new[]
            {
                new Vector2(0, 0), new Vector2(0.0125f, 0.001f), new Vector2(0.0112f, 0.024f), new Vector2(0.0128f, 0.033f),
                new Vector2(0.0102f, 0.052f), new Vector2(0.0108f, 0.062f), new Vector2(0.0072f, 0.074f), new Vector2(0, 0.077f)
            }, 12);
            Shape("Glied", group, at + Vector3.up * 0.012f, mesh, kFlesh, Quaternion.Euler(0, 0, -90));
            Box("Stumpf", group, at + new Vector3(0.001f, 0.012f, 0), new Vector3(0.006f, 0.024f, 0.024f), kGore, false, 0.003f);
            Box("Knochen", group, at + new Vector3(-0.003f, 0.012f, 0), new Vector3(0.006f, 0.008f, 0.008f), kBone, false, 0.003f);
            Box("Nagel", group, at + new Vector3(0.064f, 0.022f, 0), new Vector3(0.016f, 0.004f, 0.011f), kBone, false, 0.002f);
            group.rotation = Quaternion.Euler(0, yaw, 0);
            group.localScale = new Vector3(length, 1, 1) * 1.3f;
        }

        static void Tooth(Transform set, Vector3 at, int seed)
        {
            var group = Group("Zahn", set);
            group.position = at;
            Box("Krone", group, at + Vector3.up * 0.006f, new Vector3(0.012f, 0.011f, 0.01f), kBone, false, 0.004f);
            foreach (float x in new[] { -0.003f, 0.003f })
                Box("Wurzel", group, at + new Vector3(x, 0.006f, 0.011f), new Vector3(0.0035f, 0.0045f, 0.014f), kBone, false, 0.0015f);
            Box("Blut", group, at + new Vector3(0, 0.006f, 0.017f), new Vector3(0.008f, 0.006f, 0.005f), kGore, false, 0.002f);
            group.rotation = Quaternion.Euler(0, seed * 71 % 360, 0);
        }

        static void Pliers(Transform set, Vector3 at, float yaw)
        {
            var group = Group("Zange", set);
            group.position = at;
            var grip = Mat("Tatort_Griff", "#5a1612", 0.45f);
            foreach (float side in new[] { -1f, 1f })
            {
                var p = at + Vector3.up * (0.012f + side * 0.003f);
                Shape("Maul", group, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(p, p + new Vector3(0.03f, 0, side * 0.02f),
                    p + new Vector3(0.06f, 0, side * 0.018f), p + new Vector3(0.075f, 0, side * 0.002f), 12), 0.006f), kIron);
                Shape("Schenkel", group, Vector3.zero, MeshFactory.Tube(MeshFactory.Bezier(p, p + new Vector3(-0.05f, 0, -side * 0.01f),
                    p + new Vector3(-0.1f, 0, -side * 0.045f), p + new Vector3(-0.16f, 0, -side * 0.03f), 12), 0.009f), grip);
            }
            group.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void Cleaver(Transform set, Vector3 at, float yaw)
        {
            var group = Group("Beil", set);
            group.position = at;
            Box("Blatt", group, at + new Vector3(0.09f, 0.006f, 0), new Vector3(0.22f, 0.006f, 0.11f), kIron, false, 0.002f);
            Box("Griff", group, at + new Vector3(-0.09f, 0.014f, 0.025f), new Vector3(0.15f, 0.026f, 0.036f), wood, false, 0.01f);
            OnFloor(group, "blut_spritzer", at + new Vector3(0.12f, 0.01f, -0.01f), 0.13f, 30);
            group.rotation = Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>Figur mit eigenen Fototexturen. "head"/"body" wählen die Fassung: heil, tot, genaeht, verletzt.</summary>
        static Transform Person(Transform parent, Figur who, string head, string body, Vector3 feet, float yaw,
            bool sitting = false, float blink = 0, float jaw = 0)
        {
            var holder = Character(parent, who, feet, yaw, null, 1f, sitting);
            foreach (var renderer in holder.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                {
                    var name = m.name.Substring("Figur_".Length); // z. B. m014_head
                    var variant = name.EndsWith("head") ? "_" + head : name.EndsWith("body") ? "_" + body : "";
                    var material = Mat("Foto_" + name + variant, "#ffffff", name.EndsWith("head") ? 0.24f : 0.14f);
                    material.SetTexture("_BaseMap", CrimeTexture(name + variant));
                    if (name.EndsWith("opacity"))
                    {
                        material.SetFloat("_AlphaClip", 1);
                        material.SetFloat("_Cutoff", 0.35f);
                        material.SetFloat("_Cull", (float)CullMode.Off);
                        material.EnableKeyword("_ALPHATEST_ON");
                        material.renderQueue = (int)RenderQueue.AlphaTest;
                    }
                    return material;
                }).ToArray();

                var mesh = renderer.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    var shape = mesh.GetBlendShapeName(i);
                    if (shape.EndsWith("EyeBlinkLeft") || shape.EndsWith("EyeBlinkRight")) renderer.SetBlendShapeWeight(i, blink);
                    else if (shape.EndsWith("JawOpen")) renderer.SetBlendShapeWeight(i, jaw);
                }
            }
            return holder;
        }

        static Transform Bone(Transform holder, string name) =>
            holder.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 " + name);

        /// <summary>Knochen um eine Achse aus Sicht der Figur drehen (x = quer, y = Längsachse, z = nach vorn).</summary>
        static void Bend(Transform holder, string bone, Vector3 axis, float angle)
        {
            var t = Bone(holder, bone);
            t.rotation = Quaternion.AngleAxis(angle, holder.rotation * axis) * t.rotation;
        }

        /// <summary>Flach auf den Rücken; "heading" ist die Richtung, in die der Kopf zeigt (Grad).</summary>
        static void LayDown(Transform holder, Vector3 feet, float heading) =>
            holder.SetPositionAndRotation(feet, Quaternion.Euler(0, heading + 180, 0) * Quaternion.Euler(-90, 0, 0));

        static void Seated(Transform parent, Vector3 at, float yaw) => Model("painted_wooden_chair_01", parent, at, yaw);

        /// <summary>Werkzeug, das im Modell hochkant steht, flach auf den Boden legen.</summary>
        static void Flat(string id, Transform parent, Vector3 floorPoint, float yaw)
        {
            var go = AssetLibrary.Model(id);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 90) * go.transform.rotation;
            var bounds = BoundsOf(go);
            go.transform.position += floorPoint - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            go.transform.SetParent(parent, true);
        }

        static void Rope(Transform parent, Vector3 centre, float radiusX, float radiusZ, int loops = 3)
        {
            for (int k = 0; k < loops; k++)
            {
                var ring = new Vector3[33];
                for (int i = 0; i < ring.Length; i++)
                {
                    float a = i / 32f * Mathf.PI * 2f;
                    ring[i] = centre + new Vector3(Mathf.Cos(a) * radiusX, k * 0.022f + Mathf.Sin(a * 2 + k * 2) * 0.012f, Mathf.Sin(a) * radiusZ);
                }
                Shape("Seil", parent, Vector3.zero, MeshFactory.Tube(ring, 0.008f), kRope);
            }
        }

        /// <summary>Form mit gerundet-rechteckigem Grundriss; profile: x = Anteil der halben Breite, y = Höhe.</summary>
        static Mesh Basin(float halfX, float halfZ, Vector2[] profile)
        {
            const int segments = 72;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int p = 0; p < profile.Length - 1; p++)
            {
                int start = vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float a = s / (float)segments * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), n = Mathf.Sin(a);
                    var rim = new Vector3(Mathf.Sign(c) * Mathf.Sqrt(Mathf.Abs(c)) * halfX, 0, Mathf.Sign(n) * Mathf.Sqrt(Mathf.Abs(n)) * halfZ);
                    for (int e = 0; e < 2; e++)
                    {
                        var point = profile[p + e];
                        vertices.Add(rim * point.x + Vector3.up * point.y);
                        uvs.Add(new Vector2(s / (float)segments * 4f, point.y));
                    }
                }
                for (int s = 0; s < segments; s++)
                {
                    int i = start + s * 2;
                    triangles.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return MeshFactory.Save(mesh);
        }

        // ================= Die Aufnahmen =================

        static Texture2D ShootDemir()
        {
            var set = Room(kFloor, kWall, 1);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0, 0, 0.15f);
            Seated(set, seat + new Vector3(0, 0, 0.04f), 180);
            var man = Person(set, Figur.Demir, "tot", "tot", seat, 180, true, 55, 0);
            Bend(man, "Spine1", Vector3.right, 14);
            Bend(man, "Head", Vector3.right, 2);
            Bend(man, "Head", Vector3.forward, 19);
            foreach (var side in new[] { "L", "R" })
            {
                Bend(man, side + " UpperArm", Vector3.right, 58);
                Bend(man, side + " Forearm", Vector3.right, 66);
            }
            var chest = Bone(man, "Spine1").position;
            Rope(set, new Vector3(chest.x, chest.y - 0.05f, chest.z), 0.21f, 0.17f, 5);
            foreach (var side in new[] { "L", "R" })
            {
                var ankle = Bone(man, side + " Foot").position;
                Rope(set, ankle + Vector3.up * 0.04f, 0.065f, 0.065f, 3);
            }
            Chain(set, o + new Vector3(-0.5f, 2.4f, 0.75f), o + new Vector3(-0.42f, 0.95f, 0.7f));
            Chain(set, o + new Vector3(0.55f, 2.4f, 0.8f), o + new Vector3(0.62f, 1.25f, 0.85f));
            Chain(set, seat + new Vector3(0.16f, 0.1f, -0.3f), o + new Vector3(1.0f, 0.03f, -0.1f), 0.1f);

            Quad("Plane", set, seat + new Vector3(0, 0.008f, -0.1f), new Vector2(2.0f, 1.8f), kSheet, Quaternion.Euler(90, 8, 0));
            OnFloor(set, "blut_lache", seat + new Vector3(0.05f, 0, -0.3f), 1.5f, 30, 0.012f);
            OnFloor(set, "blut_spritzer", seat + new Vector3(-0.7f, 0, -0.45f), 1.0f, 120, 0.014f);
            OnFloor(set, "blut_schleif", seat + new Vector3(0.85f, 0, 0.1f), 1.5f, 78, 0.015f);
            OnFloor(set, "blut_fuss", seat + new Vector3(-0.5f, 0, -0.55f), 0.8f, 190, 0.016f);
            OnBackWall(set, "blut_spritzer", o + new Vector3(0.6f, 1.2f, 1.49f), new Vector2(1.4f, 1.4f), -12);
            OnBackWall(set, "blut_rinnsal", o + new Vector3(0.5f, 0.95f, 1.488f), new Vector2(1.2f, 1.5f));
            OnBackWall(set, "blut_schau", o + new Vector3(-0.68f, 1.3f, 1.487f), new Vector2(1.35f, 0.68f), 6);

            Model("metal_tool_chest", set, o + new Vector3(-1.05f, 0, 0.85f), 165);
            Flat("crowbar_01", set, o + new Vector3(0.6f, 0.02f, -0.3f), 68);
            Flat("handsaw_wood", set, o + new Vector3(-0.55f, 0.02f, -0.25f), 215);
            Model("wooden_bucket_01", set, o + new Vector3(0.85f, 0, 0.6f), 10);
            Model("street_rat", set, o + new Vector3(0.38f, 0, -0.35f), 250);
            Pliers(set, seat + new Vector3(-0.32f, 0.02f, -0.42f), 40);
            Finger(set, seat + new Vector3(0.22f, 0.014f, -0.5f), 200);
            for (int i = 0; i < 3; i++) Tooth(set, seat + new Vector3(-0.1f + i * 0.06f, 0.014f, -0.52f + i % 2 * 0.07f), i + 2);
            Flies(set, seat + new Vector3(0.05f, 0, -0.35f), 0.45f, 14, 4);

            return Blitz("tat_demir", set, o + new Vector3(0.2f, 1.3f, -0.62f), o + new Vector3(0, 1.06f, 0.1f), 50, "03.10.  03:58",
                roll: -8, shake: new Vector2(2.6f, 1.2f));
        }

        static Texture2D ShootBrandt()
        {
            var set = Room(kTiles, kTiles, 2, 1.1f);
            var o = CrimeOrigin;
            var woman = Person(set, Figur.Brandt, "tot", "tot", o, 0, false, 4, 30);
            LayDown(woman, o + new Vector3(-0.85f, 0.11f, -0.15f), 78);
            Bend(woman, "L UpperArm", Vector3.forward, -68);
            Bend(woman, "R UpperArm", Vector3.forward, 24);
            Bend(woman, "R Forearm", Vector3.forward, 55);
            Bend(woman, "L Thigh", Vector3.forward, -9);
            Bend(woman, "R Thigh", Vector3.forward, 13);
            Bend(woman, "R Calf", Vector3.forward, -24);
            Bend(woman, "Head", Vector3.up, 20);
            Bend(woman, "Head", Vector3.right, -16); // Kopf in den Nacken: der Schnitt am Hals liegt frei

            // Zwei Finger fehlen.
            foreach (var side in new[] { "L", "R" })
            foreach (var finger in new[] { side + " Finger2", side + " Finger3" })
            {
                var bone = Bone(woman, finger);
                bone.localScale = Vector3.one * 0.18f;
                Box("Stumpf", set, bone.position, Vector3.one * 0.021f, kGore, false, 0.01f);
            }
            var hand = Bone(woman, "R Hand").position;
            OnFloor(set, "blut_lache", new Vector3(hand.x, o.y, hand.z), 0.45f, 20, 0.01f, 0.5f);
            Finger(set, new Vector3(hand.x + 0.14f, o.y + 0.012f, hand.z - 0.08f), 40);
            Finger(set, new Vector3(hand.x + 0.1f, o.y + 0.012f, hand.z - 0.16f), 105);

            var head = Bone(woman, "Head").position;
            var floorHead = new Vector3(head.x, o.y, head.z);
            OnFloor(set, "blut_lache", floorHead + new Vector3(0.1f, 0, -0.02f), 1.4f, 200, 0.008f, 0.5f);
            OnFloor(set, "blut_spritzer", floorHead + new Vector3(0.2f, 0, -0.45f), 0.95f, 40, 0.012f, 0.5f);
            OnFloor(set, "blut_schleif", o + new Vector3(-1.05f, 0, 0.15f), 1.6f, 84, 0.006f, 0.5f);
            OnFloor(set, "blut_hand", o + new Vector3(0.15f, 0, -0.55f), 0.3f, 214, 0.013f, 0.5f);
            OnFloor(set, "blut_fuss", o + new Vector3(-0.3f, 0, -0.6f), 1.0f, 100, 0.014f, 0.5f);
            OnBackWall(set, "blut_hand", o + new Vector3(0.35f, 0.5f, 1.09f), new Vector2(0.42f, 0.52f), 14);
            OnBackWall(set, "blut_hand", o + new Vector3(0.75f, 0.34f, 1.088f), new Vector2(0.38f, 0.48f), -30);
            OnBackWall(set, "kratzer", o + new Vector3(-0.1f, 0.45f, 1.086f), new Vector2(0.9f, 0.9f), 6, 0.05f);
            OnBackWall(set, "blut_rinnsal", o + new Vector3(0.9f, 0.6f, 1.087f), new Vector2(1.1f, 1.3f));
            Model("trashbag", set, o + new Vector3(1.25f, 0, 0.6f), 40);
            Model("plastic_jerrycan", set, o + new Vector3(-0.25f, 0, 0.75f), -15);
            Flat("handsaw_wood", set, o + new Vector3(0.05f, 0.012f, -0.42f), 155);
            Cleaver(set, o + new Vector3(0.95f, 0.012f, -0.38f), 140);
            Flies(set, floorHead + new Vector3(0.1f, 0, 0), 0.4f, 18, 9);

            return Blitz("tat_brandt", set, o + new Vector3(0.72f, 1.1f, -0.34f), o + new Vector3(0.6f, 0.1f, 0.05f), 54, "17.02.  04:11",
                roll: -62, shake: new Vector2(-1.5f, 2.2f), finger: true);
        }

        static Texture2D ShootRike()
        {
            var set = Room(kFloor, kWall, 3, 1.2f);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0, -0.34f, 0.45f); // sie hockt fast am Boden
            var woman = Person(set, Figur.Rike, "verletzt", "verletzt", seat, 180, true, 6, 16);
            Bend(woman, "Head", Vector3.forward, 11);
            Bend(woman, "Head", Vector3.right, -4);
            foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
            {
                Bend(woman, side + " UpperArm", Vector3.right, -14);
                Bend(woman, side + " Forearm", Vector3.up, sign * 18);
                Bend(woman, side + " Forearm", Vector3.right, -18);
            }
            var hands = (Bone(woman, "L Hand").position + Bone(woman, "R Hand").position) / 2f;
            var sign2 = Decal(set, "schild", hands + new Vector3(0, 0.0f, -0.125f), new Vector2(0.44f, 0.28f), Quaternion.Euler(-6, 0, 5), 0.1f);
            sign2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            foreach (var side in new[] { "L", "R" }) Rope(set, Bone(woman, side + " Hand").position + new Vector3(0, -0.04f, 0.04f), 0.045f, 0.045f, 3);
            var neck = Bone(woman, "Neck").position;
            Rope(set, neck + new Vector3(0, -0.01f, 0), 0.07f, 0.075f, 1);
            Chain(set, neck + new Vector3(0.07f, -0.01f, 0.02f), o + new Vector3(0.8f, 1.35f, 1.18f), 0.14f);

            var mattress = AssetLibrary.Surface("Matratze", "denim_fabric_03", 0.6f, "#8d8069", 0.1f);
            Shape("Matratze", set, o + new Vector3(0, 0.08f, 0.5f), MeshFactory.RoundedBox(new Vector3(1.7f, 0.16f, 0.95f), 0.07f, 3, 24, 0.045f), mattress);
            OnFloor(set, "dreck", o + new Vector3(0.3f, 0, 0.35f), 0.9f, 10, 0.19f, 0.1f);
            OnFloor(set, "blut_spritzer", o + new Vector3(-0.45f, 0, 0.3f), 0.6f, 80, 0.192f);
            OnFloor(set, "blut_lache", o + new Vector3(0.42f, 0, 0.2f), 0.5f, 190, 0.194f);
            OnBackWall(set, "blut_hand", o + new Vector3(0.6f, 0.72f, 1.19f), new Vector2(0.35f, 0.44f), -18);
            OnBackWall(set, "kratzer", o + new Vector3(-0.55f, 0.62f, 1.188f), new Vector2(0.8f, 0.8f), -8, 0.05f);
            // Striche an der Wand: sie zählt die Tage.
            var scratch = Mat("Tatort_Kratzer", "#1c1a17", 0.05f);
            for (int i = 0; i < 78; i++)
            {
                var at = o + new Vector3(-0.95f + (i % 26) * 0.03f + (i % 26 / 5) * 0.022f, 1.38f - i / 26 * 0.19f, 1.183f);
                bool cross = i % 5 == 4;
                Box("Strich", set, cross ? at + new Vector3(-0.058f, 0, -0.002f) : at, new Vector3(0.006f, cross ? 0.17f : 0.14f, 0.002f), scratch, false, 0.001f)
                    .transform.rotation = Quaternion.Euler(0, 0, cross ? 62 : (i % 3 - 1) * 5);
            }
            Model("wooden_bucket_01", set, o + new Vector3(-0.95f, 0, 0.35f), 30);
            Model("Lantern_01", set, o + new Vector3(0.85f, 0, 0.45f), -20);
            PointLight("Laterne", set, o + new Vector3(0.85f, 0.35f, 0.4f), "#ffab55", 0.7f, 2.5f);
            Model("street_rat", set, o + new Vector3(0.45f, 0.17f, 0.15f), 100);

            return Blitz("tat_rike", set, o + new Vector3(-0.22f, 1.18f, -0.78f), o + new Vector3(0.02f, 0.72f, 0.45f), 50, "24.12.  01:47",
                roll: -6, shake: new Vector2(1.4f, 0.6f));
        }

        static Texture2D ShootTub()
        {
            var set = Room(kTiles, kTiles, 4, 0.62f, 1.5f);
            var o = CrimeOrigin;
            var centre = o + new Vector3(0, 0, 0.19f);
            Shape("Wanne", set, centre, Basin(0.88f, 0.4f, new[]
            {
                new Vector2(0, 0.02f), new Vector2(0.82f, 0.02f), new Vector2(0.92f, 0.14f), new Vector2(0.99f, 0.55f),
                new Vector2(1.035f, 0.575f), new Vector2(1.03f, 0.605f), new Vector2(0.99f, 0.615f), new Vector2(0.94f, 0.595f),
                new Vector2(0.9f, 0.45f), new Vector2(0.8f, 0.14f), new Vector2(0, 0.12f)
            }), kEnamel);
            Shape("Wasser", set, centre, Basin(0.88f, 0.4f, new[] { new Vector2(0.91f, 0.47f), new Vector2(0, 0.47f) }), kWaterRed);

            var woman = Person(set, Figur.Mieterin, "tot", "tot", o, 0, true, 0, 0);
            woman.SetPositionAndRotation(o + new Vector3(0.14f, -0.22f, 0.21f), Quaternion.Euler(0, -90, 0) * Quaternion.Euler(-24, 0, 0));
            woman.position += o + new Vector3(0.4f, 0.27f, 0.21f) - Bone(woman, "Pelvis").position;
            foreach (var side in new[] { "L", "R" }) Bend(woman, side + " Thigh", Vector3.right, 20);
            Bend(woman, "Head", Vector3.right, -26);
            Bend(woman, "Head", Vector3.forward, 26);
            // Ein Arm hängt über den Rand.
            var arm = Bone(woman, "L UpperArm");
            arm.rotation = Quaternion.FromToRotation(Bone(woman, "L Forearm").position - arm.position, new Vector3(-0.15f, 0.05f, -0.42f)) * arm.rotation;
            var fore = Bone(woman, "L Forearm");
            fore.rotation = Quaternion.FromToRotation(Bone(woman, "L Hand").position - fore.position, new Vector3(-0.05f, -0.36f, -0.06f)) * fore.rotation;

            var hand = Bone(woman, "L Hand").position;
            float front = o.z + 0.19f - 0.412f;
            Decal(set, "blut_rinnsal", new Vector3(hand.x, o.y + 0.32f, front), new Vector2(0.55f, 0.52f), Quaternion.identity);
            Decal(set, "dreck", new Vector3(o.x - 0.35f, o.y + 0.22f, front - 0.002f), new Vector2(0.9f, 0.6f), Quaternion.identity, 0.1f);
            OnFloor(set, "blut_lache", new Vector3(hand.x, o.y, o.z - 0.42f), 0.8f, 75, 0.012f);
            OnFloor(set, "blut_fuss", new Vector3(o.x - 0.45f, o.y, o.z - 0.55f), 0.9f, 265, 0.014f);
            OnBackWall(set, "blut_hand", o + new Vector3(-0.3f, 0.95f, 0.61f), new Vector2(0.4f, 0.5f), 22);
            OnBackWall(set, "blut_rinnsal", o + new Vector3(0.5f, 0.95f, 0.608f), new Vector2(1.0f, 1.2f));
            OnBackWall(set, "blut_spritzer", o + new Vector3(0.55f, 1.05f, 0.606f), new Vector2(1.05f, 1.05f), -8);
            OnBackWall(set, "schimmel", o + new Vector3(-0.75f, 0.75f, 0.604f), new Vector2(0.9f, 0.9f), 40, 0.05f);
            Box("Hahn", set, o + new Vector3(-0.68f, 0.72f, 0.55f), new Vector3(0.05f, 0.05f, 0.16f), chrome, false, 0.02f);
            Box("Hahnkopf", set, o + new Vector3(-0.68f, 0.79f, 0.57f), new Vector3(0.1f, 0.03f, 0.03f), chrome, false, 0.012f);
            Model("metal_stool_01", set, o + new Vector3(1.1f, 0, -0.25f), 15);
            Cleaver(set, o + new Vector3(-0.78f, 0.012f, -0.45f), 25);
            Flies(set, new Vector3(hand.x, o.y + 0.6f, o.z), 0.5f, 10, 21);

            return Blitz("tat_wanne", set, o + new Vector3(-0.36f, 1.28f, -0.56f), o + new Vector3(0.3f, 0.56f, 0.17f), 52, "11.05.  02:26",
                roll: 10, shake: new Vector2(2.0f, -1.0f));
        }

        static Texture2D ShootWrapped()
        {
            var set = Room(kFloor, kWall, 5, 1.2f);
            var o = CrimeOrigin;
            Transform Lying(string look)
            {
                var body = Person(set, Figur.Demir, look, "tot", o, 0, false, 0, 4);
                LayDown(body, o + new Vector3(-0.82f, 0.16f, -0.12f), 72);
                Bend(body, "L UpperArm", Vector3.forward, 5);
                Bend(body, "R UpperArm", Vector3.forward, -5);
                Bend(body, "Head", Vector3.up, 14);
                return body;
            }
            var man = Lying("genaeht");

            // Folie: dieselbe Gestalt noch einmal, etwas dicker und halb durchsichtig.
            var wrap = Lying("genaeht");
            var plastic = Mat("Tatort_Folie", "#c9d4dc", 0.96f, transparent: true);
            plastic.SetColor("_BaseColor", new Color(0.3f, 0.36f, 0.42f, 0.19f));
            foreach (var renderer in wrap.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => plastic).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var bone in new[] { "Spine", "L Thigh", "R Thigh", "Head" }) Bone(wrap, bone).localScale *= bone == "Head" ? 1.16f : 1.14f;

            var axis = Quaternion.Euler(0, 72, 0) * Vector3.forward;
            foreach (var name in new[] { "Neck", "Pelvis", "L Calf" })
            {
                var p = Bone(man, name).position;
                var side = Vector3.Cross(Vector3.up, axis);
                float wide = name == "Neck" ? 0.13f : name == "Pelvis" ? 0.24f : 0.19f, high = name == "Neck" ? 0.12f : 0.15f;
                for (int k = 0; k < 3; k++)
                {
                    var ring = new Vector3[29];
                    for (int i = 0; i < ring.Length; i++)
                    {
                        float a = i / 28f * Mathf.PI * 2f;
                        ring[i] = new Vector3(p.x, o.y + high, p.z) + axis * (k * 0.028f + Mathf.Sin(a * 2 + k) * 0.008f) +
                                  side * (Mathf.Cos(a) * wide) + Vector3.up * (Mathf.Sin(a) * high);
                    }
                    Shape("Klebeband", set, Vector3.zero, MeshFactory.Tube(ring, 0.014f), kSkinTape);
                }
            }

            var head = Bone(man, "Head").position;
            OnFloor(set, "blut_lache", new Vector3(head.x, o.y, head.z) + axis * 0.16f, 1.2f, 140, 0.012f);
            OnFloor(set, "blut_schleif", o - axis * 1.15f, 1.5f, 72, 0.01f);
            OnFloor(set, "blut_fuss", o + new Vector3(0.75f, 0, -0.55f), 0.9f, 60, 0.014f);
            OnBackWall(set, "blut_platz4", o + new Vector3(0.45f, 0.85f, 1.19f), new Vector2(1.5f, 0.75f), -4);
            OnBackWall(set, "kratzer", o + new Vector3(-0.6f, 0.6f, 1.187f), new Vector2(0.9f, 0.9f), 10, 0.05f);
            Model("trashbag", set, o + new Vector3(-0.75f, 0, 0.55f), 10);
            Model("trashbag", set, o + new Vector3(-0.25f, 0, 0.85f), 130);
            Model("barrel_stove", set, o + new Vector3(1.4f, 0, 0.6f), -30);
            Flat("handsaw_wood", set, o + new Vector3(0.2f, 0.014f, -0.5f), 100);
            Cleaver(set, o + new Vector3(0.75f, 0.014f, -0.33f), 200);
            Pliers(set, o + new Vector3(0.1f, 0.02f, 0.42f), 160);
            Flies(set, new Vector3(head.x, o.y, head.z), 0.45f, 26, 33);

            return Blitz("tat_sack", set, o + new Vector3(0.88f, 0.98f, -0.2f), o + new Vector3(0.77f, 0.22f, 0.13f), 48, "29.07.  04:40",
                roll: -66, shake: new Vector2(-2.4f, -1.0f));
        }

        static Texture2D ShootTools()
        {
            var set = Group("Tatort");
            var o = CrimeOrigin;
            Box("Tisch", set, o + new Vector3(0, -0.05f, 0), new Vector3(2.6f, 0.1f, 1.8f), kRust, false);
            var top = o;
            var random = new System.Random(6);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 7; i++)
                OnFloor(set, "dreck", top + new Vector3(Next(-0.8f, 0.8f), 0, Next(-0.5f, 0.5f)), Next(0.4f, 0.9f), Next(0, 360), 0.001f + i * 0.0002f, 0.3f);
            Shape("Tuch", set, top + new Vector3(-0.34f, 0.008f, 0.02f), MeshFactory.RoundedBox(new Vector3(0.66f, 0.016f, 0.5f), 0.008f, 3, 22, 0.022f), kCloth)
                .transform.rotation = Quaternion.Euler(0, 11, 0);
            OnFloor(set, "blut_lache", top + new Vector3(-0.33f, 0, 0.0f), 0.55f, 10, 0.028f);
            Flat("handsaw_wood", set, top + new Vector3(-0.38f, 0.03f, 0.09f), 8);
            Cleaver(set, top + new Vector3(-0.34f, 0.03f, -0.13f), 24);
            Flat("crowbar_01", set, top + new Vector3(0.05f, 0.004f, -0.36f), 7);
            Model("medical_box", set, top + new Vector3(0.62f, 0, 0.27f), 196, 0.8f);
            OnFloor(set, "blut_spritzer", top + new Vector3(0.1f, 0, 0.05f), 1.3f, 215, 0.004f);
            OnFloor(set, "blut_hand", top + new Vector3(0.46f, 0, -0.26f), 0.27f, -38, 0.006f);

            // Was abgeschnitten und gezogen wurde, liegt ordentlich in einer Reihe.
            Finger(set, top + new Vector3(-0.15f, 0.004f, -0.21f), 96, 1.05f);
            Finger(set, top + new Vector3(-0.08f, 0.004f, -0.19f), 88);
            Finger(set, top + new Vector3(-0.01f, 0.004f, -0.21f), 93, 0.9f);
            var band = new Vector3[21];
            var onFinger = top + new Vector3(-0.078f, 0.016f, -0.222f);
            for (int i = 0; i < band.Length; i++)
            {
                float a = i / 20f * Mathf.PI * 2f;
                band[i] = onFinger + new Vector3(Mathf.Cos(a) * 0.013f, Mathf.Sin(a) * 0.013f, 0);
            }
            Shape("Ehering", set, Vector3.zero, MeshFactory.Tube(band, 0.0028f), Mat("Tatort_Gold", "#c9a03c", 0.8f, metallic: 1f));
            for (int i = 0; i < 7; i++) Tooth(set, top + new Vector3(0.1f + i % 4 * 0.028f, 0.004f, -0.17f - i / 4 * 0.035f), i);
            Pliers(set, top + new Vector3(0.26f, 0.004f, -0.19f), 205);

            // Der Ausdruck: das Haus, in dem man selbst sitzt.
            var photo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Generated/foto_strasse.png");
            var print = Mat("Tatort_Abzug", "#ffffff", 0.45f);
            print.SetTexture("_BaseMap", photo);
            print.SetColor("_BaseColor", new Color(2.6f, 2.6f, 2.6f));
            var lies = Quaternion.Euler(90, 0, -9);
            Quad("Rand", set, top + new Vector3(0.16f, 0.02f, 0.11f), new Vector2(0.5f, 0.35f), Mat("Tatort_Rand", "#e8e4d8", 0.3f), lies);
            Quad("Abzug", set, top + new Vector3(0.16f, 0.022f, 0.11f), new Vector2(0.46f, 0.29f), print, lies);
            // Rot eingekreist: ein Fenster.
            var circle = new Vector3[40];
            var centre = top + new Vector3(0.162f, 0.027f, 0.142f);
            for (int i = 0; i < circle.Length; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                circle[i] = centre + new Vector3(Mathf.Cos(a) * (0.045f + i * 0.0001f), 0, Mathf.Sin(a) * 0.052f);
            }
            Shape("Kreis", set, Vector3.zero, MeshFactory.Tube(circle, 0.0035f), Mat("Tatort_Filzstift", "#b3101a", 0.6f));
            OnFloor(set, "blut_hand", top + new Vector3(0.33f, 0, 0.02f), 0.13f, 140, 0.028f);

            // Schlüssel mit Anhänger "4".
            var key = top + new Vector3(0.36f, 0.012f, -0.07f);
            var bow = new Vector3[25];
            for (int i = 0; i < bow.Length; i++)
                bow[i] = key + new Vector3(Mathf.Cos(i / 24f * Mathf.PI * 2f) * 0.028f, 0, Mathf.Sin(i / 24f * Mathf.PI * 2f) * 0.028f);
            Shape("Ring", set, Vector3.zero, MeshFactory.Tube(bow, 0.005f), chrome);
            Box("Bart", set, key + new Vector3(0.085f, 0, 0), new Vector3(0.12f, 0.008f, 0.016f), chrome, false, 0.003f);
            Box("Zahn", set, key + new Vector3(0.125f, 0, -0.016f), new Vector3(0.018f, 0.008f, 0.022f), chrome, false, 0.003f);
            Litter(set, o, 0.7f, 0.5f, 45, random);
            Flies(set, top + new Vector3(-0.2f, 0.02f, -0.05f), 0.25f, 9, 8);

            return Blitz("tat_werkzeug", set, o + new Vector3(0.1f, 0.66f, -0.6f), o + new Vector3(-0.01f, 0, -0.07f), 56, "23.12.  22:05",
                roll: 9, shake: new Vector2(0.8f, 1.8f), finger: true);
        }

        static Texture2D ShootEmptyChair()
        {
            var set = Room(kFloor, kWall, 7);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0.1f, 0, 0.25f);
            Seated(set, seat, 172);
            Rope(set, seat + new Vector3(0, 0.82f, 0.19f), 0.22f, 0.07f, 2);
            Chain(set, seat + new Vector3(-0.18f, 0.44f, -0.1f), o + new Vector3(-0.55f, 0.03f, -0.25f), 0.12f);
            Chain(set, o + new Vector3(0.65f, 2.4f, 0.9f), o + new Vector3(0.7f, 1.05f, 0.95f));
            OnFloor(set, "blut_lache", seat + new Vector3(-0.05f, 0, -0.28f), 1.25f, 250, 0.01f);
            OnFloor(set, "blut_schleif", seat + new Vector3(-0.85f, 0, -0.4f), 1.6f, 66, 0.012f);
            OnFloor(set, "blut_spritzer", seat + new Vector3(0.65f, 0, -0.3f), 0.8f, 20, 0.014f);
            OnFloor(set, "blut_fuss", seat + new Vector3(0.1f, 0, -0.9f), 1.1f, 175, 0.016f);
            OnFloor(set, "kratzer", seat + new Vector3(-0.55f, 0, -0.75f), 0.8f, 70, 0.018f, 0.2f);
            OnBackWall(set, "blut_spritzer", o + new Vector3(-0.4f, 0.95f, 1.49f), new Vector2(1.3f, 1.3f), 30);
            OnBackWall(set, "blut_rinnsal", o + new Vector3(-0.35f, 0.75f, 1.488f), new Vector2(1.1f, 1.4f));
            OnBackWall(set, "blut_hand", o + new Vector3(0.75f, 0.8f, 1.486f), new Vector2(0.4f, 0.5f), -25);
            Quad("Plane", set, seat + new Vector3(0.75f, 0.02f, 0.3f), new Vector2(1.1f, 1.3f), kSheet, Quaternion.Euler(90, -20, 0));
            Flat("crowbar_01", set, o + new Vector3(0.62f, 0.02f, -0.2f), 115);
            Model("metal_tool_chest", set, o + new Vector3(-1.05f, 0, 0.9f), 160);
            Model("trashbag", set, o + new Vector3(1.05f, 0, 0.9f), 195);
            Finger(set, seat + new Vector3(-0.2f, 0.016f, -0.42f), 320);
            for (int i = 0; i < 2; i++) Tooth(set, seat + new Vector3(0.14f + i * 0.07f, 0.016f, -0.38f), i + 5);
            Flies(set, seat + new Vector3(0, 0, -0.3f), 0.4f, 12, 14);
            return Blitz("tat_stuhl", set, o + new Vector3(-0.4f, 1.4f, -1.4f), o + new Vector3(0.05f, 0.34f, 0.12f), 52, "04.06.  03:12",
                roll: 11, shake: new Vector2(-1.8f, 1.4f));
        }

        /// <summary>Zwei Schlafende, aufgenommen von jemandem, der in ihrem Zimmer steht; dazu 16 Bilder für den Clip.</summary>
        static void ShootBed(System.Action<string, Texture2D> add)
        {
            var set = Room(floor, wall, 8, 1.45f, filthy: false);
            var o = CrimeOrigin;
            var sheet = Mat("Tatort_Bettwaesche", "#39404d", 0.08f);
            Box("Gestell", set, o + new Vector3(0, 0.17f, 0.15f), new Vector3(1.65f, 0.34f, 2.15f), wood, false, 0.03f);
            Box("Matratze", set, o + new Vector3(0, 0.42f, 0.15f), new Vector3(1.55f, 0.18f, 2.05f), kCloth, false, 0.07f);
            foreach (float x in new[] { -0.38f, 0.38f })
                Shape("Kissen", set, o + new Vector3(x, 0.55f, 0.92f), MeshFactory.RoundedBox(new Vector3(0.6f, 0.13f, 0.42f), 0.065f, 3, 14, 0.04f), kCloth);

            var left = Person(set, Figur.Demir, "heil", "heil", o, 0, false, 100, 8);
            LayDown(left, o + new Vector3(-0.39f, 0.6f, -0.82f), 0);
            Bend(left, "Head", Vector3.up, 28);
            var right = Person(set, Figur.Brandt, "heil", "heil", o, 0, false, 100, 4);
            LayDown(right, o + new Vector3(0.39f, 0.6f, -0.72f), 0);
            Bend(right, "Head", Vector3.up, -34);
            foreach (var sleeper in new[] { left, right })
            foreach (var foot in new[] { "L Foot", "R Foot" }) Bone(sleeper, foot).localScale = Vector3.one * 0.01f;
            Shape("Decke", set, o + new Vector3(0, 0.66f, -0.2f), MeshFactory.RoundedBox(new Vector3(1.64f, 0.2f, 1.45f), 0.1f, 4, 34, 0.04f), sheet);
            foreach (float x in new[] { -0.39f, 0.39f })
                Shape("Huegel", set, o + new Vector3(x, 0.72f, -0.22f), MeshFactory.RoundedBox(new Vector3(0.42f, 0.17f, 1.2f), 0.085f, 4, 20, 0.035f), sheet);
            Shape("Umschlag", set, o + new Vector3(0, 0.77f, 0.5f), MeshFactory.RoundedBox(new Vector3(1.62f, 0.05f, 0.15f), 0.025f, 3, 30, 0.04f), kCloth);
            OnFloor(set, "blut_hand", o + new Vector3(0.02f, 0.825f, 0.12f), 0.34f, 12, 0.004f);
            Flat("crowbar_01", set, o + new Vector3(-0.1f, 0.83f, -0.02f), 62);
            Model("alarm_clock_01", set, o + new Vector3(1.0f, 0.5f, 1.0f), 195);
            Box("Nachttisch", set, o + new Vector3(1.0f, 0.25f, 1.05f), new Vector3(0.45f, 0.5f, 0.4f), wood, false, 0.02f);

            add("bett", Blitz("tat_bett", set, o + new Vector3(0.3f, 1.85f, -0.5f), o + new Vector3(0, 0.55f, 0.66f), 52, "02.08.  03:14",
                destroy: false, roll: -7, shake: new Vector2(1.5f, 1.0f), finger: true));
            for (int i = 0; i < 16; i++)
            {
                // Jemand geht mit der Kamera näher, ganz nah an ein Gesicht.
                float k = Mathf.SmoothStep(0, 1, i / 15f);
                var from = Vector3.Lerp(new Vector3(-0.9f, 1.65f, -2.0f), new Vector3(0.06f, 1.24f, 0.28f), k);
                var at = Vector3.Lerp(new Vector3(0, 0.6f, 0.4f), new Vector3(0.39f, 0.66f, 0.9f), k);
                add("schlafclip_" + i, Blitz("schlafclip_" + i, set, o + from, o + at, 52, null, destroy: false, width: 480, height: 300, power: 0.6f,
                    roll: Mathf.Sin(i * 0.8f) * 3f - 3f * k, shake: new Vector2(Mathf.Sin(i * 1.7f), Mathf.Cos(i * 2.3f)) * 1.4f));
            }
            Object.DestroyImmediate(set.gameObject);
        }

        static Texture2D ShootKitchen()
        {
            var set = Room(floor, wall, 9, 2.4f, filthy: false);
            var o = CrimeOrigin;
            // Türöffnung in der Rückwand: dahinter ist es schwarz, und dort steht er.
            var hole = Mat("Tatort_Dunkel", "#000000", unlit: true);
            Quad("Tuer", set, o + new Vector3(-0.75f, 1.05f, 2.39f), new Vector2(0.95f, 2.1f), hole);
            foreach (float x in new[] { -1.26f, -0.24f })
                Box("Zarge", set, o + new Vector3(x, 1.07f, 2.37f), new Vector3(0.08f, 2.16f, 0.04f), trim, false, 0.01f);
            Box("Zarge", set, o + new Vector3(-0.75f, 2.16f, 2.37f), new Vector3(1.1f, 0.08f, 0.04f), trim, false, 0.01f);
            Character(set, Figur.Aussendienst, o + new Vector3(-0.82f, 0, 2.22f), 172, headRoll: 16);

            Box("Tischplatte", set, o + new Vector3(0.45f, 0.75f, 0.45f), new Vector3(1.1f, 0.05f, 0.7f), wood, false, 0.012f);
            foreach (float x in new[] { -0.02f, 0.92f })
            foreach (float z in new[] { 0.16f, 0.74f })
                Box("Bein", set, o + new Vector3(x, 0.37f, z), new Vector3(0.05f, 0.74f, 0.05f), wood, false, 0.008f);
            var seat = o + new Vector3(0.45f, 0, 0.98f);
            Seated(set, seat, 180);
            var woman = Person(set, Figur.Brandt, "heil", "heil", seat, 180, true, 70);
            Bend(woman, "Head", Vector3.right, 22);
            Rod("Tasse", set, o + new Vector3(0.22f, 0.775f, 0.42f), 0.04f, 0.1f, mugRed);
            Box("Handy", set, o + new Vector3(0.52f, 0.78f, 0.38f), new Vector3(0.075f, 0.012f, 0.15f), black, false, 0.004f);
            Model("vintage_electric_kettle", set, o + new Vector3(0.8f, 0.775f, 0.6f), 210);
            Model("cardboard_box_01", set, o + new Vector3(1.55f, 0, 1.9f), 20);
            Model("painted_wooden_cabinet", set, o + new Vector3(1.0f, 0, 2.15f), 180);
            PointLight("Kuechenlicht", set, o + new Vector3(0.45f, 2.0f, 0.3f), "#ffc98a", 1.4f, 3.5f, true);

            return Blitz("tat_kueche", set, o + new Vector3(0.9f, 1.55f, -1.15f), o + new Vector3(-0.18f, 1.02f, 1.1f), 48, "12.03.  23:52",
                power: 0.35f, roll: 4, shake: new Vector2(2.8f, 0.7f), finger: true);
        }

        // ================= Kamera =================

        /// <summary>
        /// Aufnahme wie mit einem billigen Handy: Blitz neben der Linse, schief gehalten, verzeichnet, verwackelt,
        /// Farbsäume, Rauschen, Randabfall, eingebranntes Datum und zuletzt grobes JPEG.
        /// </summary>
        static Texture2D Blitz(string name, Transform set, Vector3 from, Vector3 at, float fov, string date,
            bool destroy = true, int width = 960, int height = 600, float power = 1f, float roll = 0,
            Vector2 shake = default, bool finger = false)
        {
            var look = Quaternion.LookRotation(at - from) * Quaternion.Euler(0, 0, roll);
            float distance = Vector3.Distance(from, at);
            var flash = SpotLight("Blitz", set, from + look * new Vector3(0.07f, 0.09f, 0), look.eulerAngles, "#eef3ff",
                1.45f * distance * distance * power, distance * 3.2f, Mathf.Min(112, fov * 1.9f), true);

            var camera = new GameObject("Fotoapparat").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(from, look);
            camera.fieldOfView = fov;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30;

            var large = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = large });

            // Kleine Linse: erst auf zwei Drittel verkleinern, das nimmt die Render-Schärfe.
            var sharp = Shrink(large, width * 2 / 3, height * 2 / 3);
            var glow = Shrink(large, width / 14, height / 14);

            var random = new System.Random(name.Aggregate(29, (seed, letter) => seed * 31 + letter));
            float Grain() => (float)random.NextDouble() - 0.5f;
            int cell = 5, columns = width / cell + 2;
            var blotches = new Vector2[columns * (height / cell + 2)];
            for (int i = 0; i < blotches.Length; i++) blotches[i] = new Vector2(Grain(), Grain());

            float aspect = width / (float)height;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width - 0.5f, v = y / (float)height - 0.5f;
                float r2 = u * u + v * v;
                float bend = (1f + 0.17f * r2) / 1.075f; // Tonnenverzeichnung
                Vector3 sum = Vector3.zero;
                for (int s = 0; s < 4; s++)
                {
                    float k = s / 3f - 0.5f;
                    float su = u * bend + shake.x * k * 2f / width, sv = v * bend + shake.y * k * 2f / height;
                    // Farbsäume: Rot und Blau treffen nicht ganz dieselbe Stelle.
                    float fringe = 0.008f * (0.3f + r2 * 2f);
                    sum.x += sharp.GetPixelBilinear(0.5f + su * (1f + fringe), 0.5f + sv * (1f + fringe)).r;
                    sum.y += sharp.GetPixelBilinear(0.5f + su, 0.5f + sv).g;
                    sum.z += sharp.GetPixelBilinear(0.5f + su * (1f - fringe), 0.5f + sv * (1f - fringe)).b;
                }
                var c = new Color(sum.x / 4, sum.y / 4, sum.z / 4);

                // Überstrahlen heller Stellen, ausgefressen wie bei einem Handyblitz.
                var halo = glow.GetPixelBilinear(0.5f + u * bend, 0.5f + v * bend);
                c.r += Mathf.Max(0, halo.r - 0.34f) * 0.55f;
                c.g += Mathf.Max(0, halo.g - 0.34f) * 0.55f;
                c.b += Mathf.Max(0, halo.b - 0.34f) * 0.55f;
                // Lichter stauchen, sonst werden Gesichter im Blitz zu weißen Flecken.
                c.r = c.r > 0.55f ? 0.55f + (c.r - 0.55f) * 0.6f : c.r;
                c.g = c.g > 0.55f ? 0.55f + (c.g - 0.55f) * 0.6f : c.g;
                c.b = c.b > 0.55f ? 0.55f + (c.b - 0.55f) * 0.6f : c.b;
                c.r = Mathf.Clamp01((c.r - 0.028f) * 1.22f);
                c.g = Mathf.Clamp01((c.g - 0.03f) * 1.2f);
                c.b = Mathf.Clamp01((c.b - 0.028f) * 1.16f);

                // Kränklicher Stich: grünliche Schatten, gelbliche Lichter.
                float light = c.r * 0.3f + c.g * 0.6f + c.b * 0.1f;
                float grey = light * 0.14f;
                c.r = c.r * 0.86f + grey + Mathf.Lerp(0.008f, 0.012f, light);
                c.g = c.g * 0.86f + grey + Mathf.Lerp(0.022f, 0.004f, light);
                c.b = c.b * 0.86f + grey + Mathf.Lerp(0.012f, -0.035f, light);

                float corner = u * u * aspect * aspect * 0.55f + v * v;
                c *= Mathf.Clamp01(1.12f - corner * 1.35f);

                // Rauschen, im Dunkeln stärker; dazu farbige Flecken.
                float noise = Grain() * Mathf.Lerp(0.16f, 0.06f, light);
                var blotch = blotches[y / cell * columns + x / cell] * Mathf.Lerp(0.075f, 0.02f, light);
                c.r += noise + blotch.x;
                c.g += noise - (blotch.x + blotch.y) * 0.4f;
                c.b += noise + blotch.y;

                if (finger)
                {
                    // Ein Finger halb vor der Linse.
                    float dx = (u - 0.52f) * aspect, dy = v + 0.56f;
                    float cover = Mathf.Clamp01((0.36f - Mathf.Sqrt(dx * dx * 0.5f + dy * dy)) / 0.13f);
                    c = Color.Lerp(c, new Color(0.11f, 0.038f, 0.028f), cover * 0.96f);
                }
                c.a = 1;
                pixels[y * width + x] = c;
            }
            if (date != null) Stamp(pixels, width, height, date);

            var shot = new Texture2D(width, height, TextureFormat.RGBA32, false);
            shot.SetPixels(pixels);
            shot.LoadImage(shot.EncodeToJPG(date == null ? 24 : 36));

            var path = $"{Root}/Art/Generated/{name}.png";
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(sharp);
            Object.DestroyImmediate(glow);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(flash.gameObject);
            large.Release();
            Object.DestroyImmediate(large);
            if (destroy) Object.DestroyImmediate(set.gameObject);
            return ImportPhoto(path);
        }

        static Texture2D Shrink(RenderTexture source, int width, int height)
        {
            // Stufenweise halbieren, sonst flimmert das Verkleinern.
            var current = source;
            while (current.width > width * 2 && current.height > height * 2)
            {
                var half = RenderTexture.GetTemporary(current.width / 2, current.height / 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(current, half);
                if (current != source) RenderTexture.ReleaseTemporary(current);
                current = half;
            }
            var small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(current, small);
            if (current != source) RenderTexture.ReleaseTemporary(current);
            RenderTexture.active = small;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
            return texture;
        }

        /// <summary>Orange Datumsziffern unten rechts, wie bei alten Digitalkameras.</summary>
        static void Stamp(Color[] pixels, int width, int height, string text)
        {
            // 3x5-Raster je Zeichen, zeilenweise von oben.
            var glyphs = new Dictionary<char, string>
            {
                { '0', "111101101101111" }, { '1', "010110010010111" }, { '2', "111001111100111" },
                { '3', "111001111001111" }, { '4', "101101111001001" }, { '5', "111100111001111" },
                { '6', "111100111101111" }, { '7', "111001010010010" }, { '8', "111101111101111" },
                { '9', "111101111001111" }, { '.', "000000000000010" }, { ':', "000010000010000" }, { ' ', "000000000000000" }
            };
            int s = Mathf.Max(2, width / 190);
            int left = width - text.Length * 4 * s - 9 * s, bottom = 8 * s;
            var colour = new Color(1f, 0.56f, 0.12f);
            for (int i = 0; i < text.Length; i++)
            {
                if (!glyphs.TryGetValue(text[i], out var glyph)) continue;
                for (int k = 0; k < 15; k++)
                {
                    if (glyph[k] != '1') continue;
                    int gx = left + i * 4 * s + k % 3 * s, gy = bottom + (4 - k / 3) * s;
                    for (int y = gy; y < gy + s; y++)
                    for (int x = gx; x < gx + s; x++)
                        if (x >= 0 && x < width && y >= 0 && y < height) pixels[y * width + x] = colour;
                }
            }
        }
    }
}
