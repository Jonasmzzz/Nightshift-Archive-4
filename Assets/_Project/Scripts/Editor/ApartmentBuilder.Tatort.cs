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
    /// Die Tatortfotos: nachgebaute Keller, Bäder und Schlafzimmer mit den Figuren in Wund-Texturen, mit hartem
    /// Blitz abfotografiert wie mit einer billigen Digitalkamera. Alles erfunden und gerendert, keine echten Bilder.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const string CrimeDir = Root + "/Art/Tatort";
        static readonly Vector3 CrimeOrigin = new Vector3(0, -90, 0);

        static Material kFloor, kWall, kTiles, kRust, kSheet, kBag, kRope, kEnamel, kWaterRed, kCloth, kSkinTape;

        static List<PhotoLibrary.Photo> CrimePhotos()
        {
            CrimeMaterials();
            var reflections = RenderSettings.reflectionIntensity;
            RenderSettings.reflectionIntensity = 0.25f;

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

            RenderSettings.reflectionIntensity = reflections;
            return list;
        }

        static void CrimeMaterials()
        {
            kFloor = AssetLibrary.Surface("Kellerboden", "painted_concrete", 1.8f, "#8c877f", 0.75f, 1.4f);
            kWall = AssetLibrary.Surface("Kellerwand", "peeling_painted_wall", 2.2f, "#a7a294", 0.4f, 1.3f);
            kTiles = AssetLibrary.Surface("Fliesen", "terrazzo_tiles", 1.1f, "#c3c2bc", 1f);
            kRust = AssetLibrary.Surface("Rost", "rusty_painted_metal", 1.2f, "#8d8f8c", 0.8f);
            kSheet = Mat("Tatort_Plane", "#dfe6ea", 0.93f, transparent: true);
            kSheet.SetColor("_BaseColor", new Color(0.8f, 0.86f, 0.9f, 0.2f));
            kBag = Mat("Tatort_Sack", "#0b0c0e", 0.72f);
            kRope = Mat("Tatort_Seil", "#8b7350", 0.1f);
            kEnamel = Mat("Tatort_Email", "#d9d6cc", 0.85f);
            kWaterRed = Mat("Tatort_Wasser", "#3a0306", 0.97f);
            kCloth = Mat("Tatort_Laken", "#8d8b86", 0.05f);
            kSkinTape = Mat("Tatort_Klebeband", "#3b342a", 0.55f);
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

        static GameObject OnFloor(Transform parent, string texture, Vector3 at, float size, float turn, float lift = 0.004f) =>
            Decal(parent, texture, at + Vector3.up * lift, new Vector2(size, size), Quaternion.Euler(90, turn, 0));

        static GameObject OnBackWall(Transform parent, string texture, Vector3 at, Vector2 size, float roll = 0) =>
            Decal(parent, texture, at, size, Quaternion.Euler(0, 0, roll), 0.45f);

        /// <summary>Boden, Rückwand und zwei Seitenwände.</summary>
        static Transform Room(Material ground, Material walls, float back = 1.5f, float half = 2.4f)
        {
            var set = Group("Tatort");
            var o = CrimeOrigin;
            Box("Boden", set, o + new Vector3(0, -0.05f, -1), new Vector3(half * 2 + 1, 0.1f, 7), ground, false);
            Box("Rueckwand", set, o + new Vector3(0, 1.5f, back + 0.05f), new Vector3(half * 2 + 1, 3.2f, 0.1f), walls, false);
            foreach (float side in new[] { -1f, 1f })
                Box("Seitenwand", set, o + new Vector3(side * (half + 0.05f), 1.5f, -1), new Vector3(0.1f, 3.2f, 6), walls, false);
            return set;
        }

        /// <summary>Figur mit eigenen Fototexturen. "head"/"body" wählen die Fassung: heil, tot, verletzt.</summary>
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
                    var material = Mat("Foto_" + name + variant, "#ffffff", name.EndsWith("head") ? 0.32f : 0.12f);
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
                    ring[i] = centre + new Vector3(Mathf.Cos(a) * radiusX, k * 0.028f + Mathf.Sin(a + k) * 0.008f, Mathf.Sin(a) * radiusZ);
                }
                Shape("Seil", parent, Vector3.zero, MeshFactory.Tube(ring, 0.009f), kRope);
            }
        }

        // ================= Die Aufnahmen =================

        static Texture2D ShootDemir()
        {
            var set = Room(kFloor, kWall);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0, 0, 0.15f);
            Seated(set, seat + new Vector3(0, 0, 0.04f), 180);
            var man = Person(set, Figur.Demir, "tot", "tot", seat, 180, true, 62, 45);
            Bend(man, "Spine1", Vector3.right, 12);
            Bend(man, "Head", Vector3.right, 30);
            Bend(man, "Head", Vector3.forward, 22);
            foreach (var side in new[] { "L", "R" })
            {
                Bend(man, side + " UpperArm", Vector3.right, 58);
                Bend(man, side + " Forearm", Vector3.right, 66);
            }
            var chest = Bone(man, "Spine1").position;
            Rope(set, new Vector3(chest.x, chest.y - 0.02f, chest.z), 0.21f, 0.17f, 4);
            foreach (var side in new[] { "L", "R" })
            {
                var ankle = Bone(man, side + " Foot").position;
                Rope(set, ankle + Vector3.up * 0.04f, 0.065f, 0.065f, 3);
            }

            Quad("Plane", set, seat + new Vector3(0, 0.002f, -0.1f), new Vector2(2.0f, 1.8f), kSheet, Quaternion.Euler(90, 8, 0));
            OnFloor(set, "blut_lache", seat + new Vector3(0.05f, 0, -0.3f), 1.35f, 30, 0.006f);
            OnFloor(set, "blut_spritzer", seat + new Vector3(-0.7f, 0, -0.45f), 0.9f, 120);
            OnFloor(set, "blut_schleif", seat + new Vector3(0.85f, 0, 0.1f), 1.5f, 78);
            OnBackWall(set, "blut_spritzer", o + new Vector3(0.55f, 1.25f, 1.49f), new Vector2(1.3f, 1.3f), -12);
            OnBackWall(set, "blut_schau", o + new Vector3(-0.72f, 1.36f, 1.49f), new Vector2(1.35f, 0.68f), 4);

            Model("metal_tool_chest", set, o + new Vector3(-1.15f, 0, 0.9f), 165);
            Flat("crowbar_01", set, o + new Vector3(0.7f, 0.01f, -0.45f), 68);
            Flat("handsaw_wood", set, o + new Vector3(-0.75f, 0.01f, -0.3f), 215);
            Model("wooden_bucket_01", set, o + new Vector3(0.95f, 0, 0.75f), 10);
            Model("street_rat", set, o + new Vector3(0.45f, 0, -0.55f), 250);

            return Blitz("tat_demir", set, o + new Vector3(0.28f, 1.42f, -1.85f), o + new Vector3(0, 0.72f, 0.1f), 50, "03.10.  03:58");
        }

        static Texture2D ShootBrandt()
        {
            var set = Room(kTiles, kTiles, 1.1f);
            var o = CrimeOrigin;
            var woman = Person(set, Figur.Brandt, "tot", "tot", o, 0, false, 4, 38);
            LayDown(woman, o + new Vector3(-0.85f, 0.11f, -0.15f), 78);
            Bend(woman, "L UpperArm", Vector3.forward, -68);
            Bend(woman, "R UpperArm", Vector3.forward, 24);
            Bend(woman, "R Forearm", Vector3.forward, 55);
            Bend(woman, "L Thigh", Vector3.forward, -9);
            Bend(woman, "R Thigh", Vector3.forward, 13);
            Bend(woman, "R Calf", Vector3.forward, -24);
            Bend(woman, "Head", Vector3.up, 34);

            var head = Bone(woman, "Head").position;
            var floorHead = new Vector3(head.x, o.y, head.z);
            OnFloor(set, "blut_lache", floorHead + new Vector3(0.14f, 0, -0.02f), 1.25f, 200, 0.008f);
            OnFloor(set, "blut_spritzer", floorHead + new Vector3(0.2f, 0, -0.45f), 0.85f, 40);
            OnFloor(set, "blut_schleif", o + new Vector3(-1.25f, 0, 0.15f), 1.6f, 84);
            OnFloor(set, "blut_hand", o + new Vector3(0.15f, 0, -0.72f), 0.3f, 214);
            OnBackWall(set, "blut_hand", o + new Vector3(0.35f, 0.62f, 1.09f), new Vector2(0.42f, 0.52f), 14);
            OnBackWall(set, "blut_hand", o + new Vector3(0.75f, 0.42f, 1.09f), new Vector2(0.38f, 0.48f), -30);
            OnBackWall(set, "blut_spritzer", o + new Vector3(0.85f, 1.0f, 1.09f), new Vector2(1.1f, 1.1f), 20);
            Model("trashbag", set, o + new Vector3(1.45f, 0, 0.55f), 40);
            Model("plastic_jerrycan", set, o + new Vector3(-0.7f, 0, 0.75f), -15);

            return Blitz("tat_brandt", set, o + new Vector3(0.05f, 2.15f, -1.45f), o + new Vector3(0.05f, 0.05f, 0.05f), 52, "17.02.  04:11");
        }

        static Texture2D ShootRike()
        {
            var set = Room(kFloor, kWall, 1.2f);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0, -0.34f, 0.45f); // sie hockt fast am Boden
            var woman = Person(set, Figur.Rike, "verletzt", "verletzt", seat, 180, true, 8, 14);
            Bend(woman, "Head", Vector3.forward, 13);
            Bend(woman, "Head", Vector3.right, 8);
            foreach (var (side, sign) in new[] { ("L", 1f), ("R", -1f) })
            {
                Bend(woman, side + " UpperArm", Vector3.right, -14);
                Bend(woman, side + " Forearm", Vector3.up, sign * 18);
                Bend(woman, side + " Forearm", Vector3.right, -18);
            }
            var hands = (Bone(woman, "L Hand").position + Bone(woman, "R Hand").position) / 2f;
            var sign2 = Decal(set, "schild", hands + new Vector3(0, 0.04f, -0.09f), new Vector2(0.46f, 0.29f), Quaternion.Euler(-6, 0, 3), 0.1f);
            sign2.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            foreach (var side in new[] { "L", "R" }) Rope(set, Bone(woman, side + " Hand").position + new Vector3(0, -0.04f, 0.04f), 0.045f, 0.045f, 3);

            var mattress = AssetLibrary.Surface("Matratze", "denim_fabric_03", 0.6f, "#8d8069", 0.1f);
            Box("Matratze", set, o + new Vector3(0, 0.08f, 0.5f), new Vector3(1.7f, 0.16f, 0.95f), mattress, false, 0.07f);
            OnFloor(set, "blut_spritzer", o + new Vector3(-0.45f, 0.17f, 0.3f), 0.55f, 80);
            OnBackWall(set, "blut_hand", o + new Vector3(0.72f, 0.75f, 1.19f), new Vector2(0.35f, 0.44f), -18);
            // Striche an der Wand: sie zählt die Tage.
            var scratch = Mat("Tatort_Kratzer", "#1c1a17", 0.05f);
            for (int i = 0; i < 52; i++)
            {
                var at = o + new Vector3(-1.15f + (i % 26) * 0.033f + (i % 26 / 5) * 0.025f, i < 26 ? 1.2f : 0.98f, 1.19f);
                bool cross = i % 5 == 4;
                Box("Strich", set, cross ? at + new Vector3(-0.065f, 0, -0.002f) : at, new Vector3(0.006f, cross ? 0.19f : 0.15f, 0.002f), scratch, false, 0.001f)
                    .transform.rotation = Quaternion.Euler(0, 0, cross ? 62 : (i % 3 - 1) * 4);
            }
            Model("wooden_bucket_01", set, o + new Vector3(-1.2f, 0, 0.45f), 30);
            Model("Lantern_01", set, o + new Vector3(1.05f, 0, 0.55f), -20);
            PointLight("Laterne", set, o + new Vector3(1.05f, 0.35f, 0.5f), "#ffab55", 0.8f, 2.5f);
            Model("street_rat", set, o + new Vector3(0.7f, 0, -0.1f), 100);

            return Blitz("tat_rike", set, o + new Vector3(-0.15f, 1.28f, -1.35f), o + new Vector3(0, 0.66f, 0.45f), 48, "24.12.  01:47");
        }

        static Texture2D ShootTub()
        {
            var set = Room(kTiles, kTiles, 0.62f, 1.5f);
            var o = CrimeOrigin;
            void Side(Vector3 centre, Vector3 size) => Box("Wanne", set, o + centre, size, kEnamel, false, 0.035f);
            Side(new Vector3(0, 0.29f, -0.14f), new Vector3(1.72f, 0.58f, 0.09f));
            Side(new Vector3(0, 0.29f, 0.56f), new Vector3(1.72f, 0.58f, 0.09f));
            Side(new Vector3(-0.83f, 0.29f, 0.21f), new Vector3(0.09f, 0.58f, 0.7f));
            Side(new Vector3(0.83f, 0.29f, 0.21f), new Vector3(0.09f, 0.58f, 0.7f));
            Quad("Wasser", set, o + new Vector3(0, 0.45f, 0.21f), new Vector2(1.58f, 0.62f), kWaterRed, Quaternion.Euler(90, 0, 0));

            var woman = Person(set, Figur.Mieterin, "tot", "tot", o, 0, true, 0, 34);
            woman.SetPositionAndRotation(o + new Vector3(0.14f, -0.22f, 0.21f), Quaternion.Euler(0, -90, 0) * Quaternion.Euler(-24, 0, 0));
            woman.position += o + new Vector3(0.4f, 0.27f, 0.21f) - Bone(woman, "Pelvis").position;
            foreach (var side in new[] { "L", "R" }) Bend(woman, side + " Thigh", Vector3.right, 20);
            Bend(woman, "Head", Vector3.right, -34);
            Bend(woman, "Head", Vector3.forward, 26);
            // Ein Arm hängt über den Rand.
            var arm = Bone(woman, "L UpperArm");
            arm.rotation = Quaternion.FromToRotation(Bone(woman, "L Forearm").position - arm.position, new Vector3(-0.15f, 0.05f, -0.42f)) * arm.rotation;
            var fore = Bone(woman, "L Forearm");
            fore.rotation = Quaternion.FromToRotation(Bone(woman, "L Hand").position - fore.position, new Vector3(-0.05f, -0.36f, -0.06f)) * fore.rotation;

            var hand = Bone(woman, "L Hand").position;
            Decal(set, "blut_spritzer", new Vector3(hand.x, o.y + 0.3f, o.z - 0.19f), new Vector2(0.55f, 0.6f), Quaternion.identity);
            OnFloor(set, "blut_lache", new Vector3(hand.x, o.y, o.z - 0.42f), 0.75f, 75);
            OnBackWall(set, "blut_hand", o + new Vector3(-0.3f, 0.95f, 0.61f), new Vector2(0.4f, 0.5f), 22);
            OnBackWall(set, "blut_spritzer", o + new Vector3(0.55f, 1.05f, 0.61f), new Vector2(1.05f, 1.05f), -8);
            Box("Hahn", set, o + new Vector3(-0.68f, 0.7f, 0.56f), new Vector3(0.06f, 0.09f, 0.14f), chrome, false, 0.02f);
            Model("metal_stool_01", set, o + new Vector3(1.15f, 0, -0.35f), 15);
            Model("rubber_boots", set, o + new Vector3(-1.12f, 0, -0.3f), 40);

            return Blitz("tat_wanne", set, o + new Vector3(-0.1f, 1.85f, -1.35f), o + new Vector3(0.02f, 0.42f, 0.18f), 52, "11.05.  02:26");
        }

        static Texture2D ShootWrapped()
        {
            var set = Room(kFloor, kWall, 1.2f);
            var o = CrimeOrigin;
            Transform Lying(Figur who, string look, float blink, float jaw)
            {
                var body = Person(set, who, look, look, o, 0, false, blink, jaw);
                LayDown(body, o + new Vector3(-0.82f, 0.16f, -0.12f), 72);
                Bend(body, "L UpperArm", Vector3.forward, 5);
                Bend(body, "R UpperArm", Vector3.forward, -5);
                Bend(body, "Head", Vector3.up, 20);
                return body;
            }
            var man = Lying(Figur.Demir, "tot", 0, 30);

            // Folie: dieselbe Gestalt noch einmal, etwas dicker und halb durchsichtig.
            var wrap = Lying(Figur.Demir, "tot", 0, 30);
            var plastic = Mat("Tatort_Folie", "#c9d4dc", 0.96f, transparent: true);
            plastic.SetColor("_BaseColor", new Color(0.3f, 0.36f, 0.42f, 0.24f));
            foreach (var renderer in wrap.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => plastic).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (var bone in new[] { "Spine", "L Thigh", "R Thigh", "Head" }) Bone(wrap, bone).localScale *= bone == "Head" ? 1.2f : 1.14f;

            var axis = Quaternion.Euler(0, 72, 0) * Vector3.forward;
            foreach (var name in new[] { "Neck", "Pelvis", "L Calf" })
            {
                var p = Bone(man, name).position;
                var side = Vector3.Cross(Vector3.up, axis);
                float wide = name == "Neck" ? 0.13f : name == "Pelvis" ? 0.24f : 0.19f, high = name == "Neck" ? 0.12f : 0.15f;
                for (int k = 0; k < 2; k++)
                {
                    var ring = new Vector3[29];
                    for (int i = 0; i < ring.Length; i++)
                    {
                        float a = i / 28f * Mathf.PI * 2f;
                        ring[i] = new Vector3(p.x, o.y + high, p.z) + axis * (k * 0.035f) + side * (Mathf.Cos(a) * wide) +
                                  Vector3.up * (Mathf.Sin(a) * high);
                    }
                    Shape("Klebeband", set, Vector3.zero, MeshFactory.Tube(ring, 0.017f), kSkinTape);
                }
            }

            var head = Bone(man, "Head").position;
            OnFloor(set, "blut_lache", new Vector3(head.x, o.y, head.z) + axis * 0.18f, 1.1f, 140, 0.006f);
            OnFloor(set, "blut_schleif", o - axis * 1.35f, 1.5f, 72);
            OnBackWall(set, "blut_platz4", o + new Vector3(0.2f, 1.35f, 1.19f), new Vector2(1.7f, 0.85f), -3);
            Model("trashbag", set, o + new Vector3(-1.45f, 0, 0.65f), 10);
            Model("trashbag", set, o + new Vector3(-1.0f, 0, 0.9f), 130);
            Model("barrel_stove", set, o + new Vector3(1.45f, 0, 0.75f), -30);
            Model("plastic_jerrycan", set, o + new Vector3(0.95f, 0, -0.6f), 25);
            Flat("handsaw_wood", set, o + new Vector3(0.1f, 0.01f, -0.72f), 100);
            Model("old_tyre", set, o + new Vector3(-1.5f, 0, -0.35f), 60);

            return Blitz("tat_sack", set, o + new Vector3(0.1f, 1.9f, -1.65f), o + new Vector3(0, 0.12f, 0.05f), 50, "29.07.  04:40");
        }

        static Texture2D ShootTools()
        {
            var set = Group("Tatort");
            var o = CrimeOrigin;
            Box("Tisch", set, o + new Vector3(0, -0.05f, 0), new Vector3(2.6f, 0.1f, 1.8f), kRust, false);
            var top = o;
            Box("Tuch", set, top + new Vector3(-0.42f, 0.006f, 0.02f), new Vector3(0.7f, 0.012f, 0.52f), kCloth, false, 0.005f)
                .transform.rotation = Quaternion.Euler(0, 11, 0);
            Flat("handsaw_wood", set, top + new Vector3(-0.42f, 0.015f, 0.08f), 8);
            Flat("crowbar_01", set, top + new Vector3(0.0f, 0.004f, -0.36f), 7);
            Model("medical_box", set, top + new Vector3(0.72f, 0, 0.3f), 196, 0.8f);
            OnFloor(set, "blut_lache", top + new Vector3(-0.38f, 0, 0.0f), 0.55f, 10, 0.016f);
            OnFloor(set, "blut_spritzer", top + new Vector3(0.1f, 0, 0.05f), 1.3f, 215, 0.003f);
            OnFloor(set, "blut_hand", top + new Vector3(0.52f, 0, -0.34f), 0.27f, -38, 0.005f);

            // Der Ausdruck: das Haus, in dem man selbst sitzt.
            var photo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Generated/foto_strasse.png");
            var print = Mat("Tatort_Abzug", "#ffffff", 0.45f);
            print.SetTexture("_BaseMap", photo);
            print.SetColor("_BaseColor", new Color(2.6f, 2.6f, 2.6f));
            var lies = Quaternion.Euler(90, 0, -9);
            Quad("Rand", set, top + new Vector3(0.22f, 0.02f, 0.14f), new Vector2(0.5f, 0.35f), Mat("Tatort_Rand", "#e8e4d8", 0.3f), lies);
            Quad("Abzug", set, top + new Vector3(0.22f, 0.022f, 0.14f), new Vector2(0.46f, 0.29f), print, lies);
            // Rot eingekreist: ein Fenster.
            var circle = new Vector3[40];
            var centre = top + new Vector3(0.222f, 0.027f, 0.172f);
            for (int i = 0; i < circle.Length; i++)
            {
                float a = i / 36f * Mathf.PI * 2f;
                circle[i] = centre + new Vector3(Mathf.Cos(a) * (0.045f + i * 0.0001f), 0, Mathf.Sin(a) * 0.052f);
            }
            Shape("Kreis", set, Vector3.zero, MeshFactory.Tube(circle, 0.0035f), Mat("Tatort_Filzstift", "#b3101a", 0.6f));

            // Schlüssel mit Anhänger "4".
            var key = top + new Vector3(0.36f, 0.012f, -0.1f);
            var bow = new Vector3[25];
            for (int i = 0; i < bow.Length; i++)
                bow[i] = key + new Vector3(Mathf.Cos(i / 24f * Mathf.PI * 2f) * 0.028f, 0, Mathf.Sin(i / 24f * Mathf.PI * 2f) * 0.028f);
            Shape("Ring", set, Vector3.zero, MeshFactory.Tube(bow, 0.005f), chrome);
            Box("Bart", set, key + new Vector3(0.085f, 0, 0), new Vector3(0.12f, 0.008f, 0.016f), chrome, false, 0.003f);
            Box("Zahn", set, key + new Vector3(0.125f, 0, -0.016f), new Vector3(0.018f, 0.008f, 0.022f), chrome, false, 0.003f);

            return Blitz("tat_werkzeug", set, o + new Vector3(0, 1.55f, -0.42f), o + new Vector3(0, 0, 0.0f), 54, "23.12.  22:05");
        }

        static Texture2D ShootEmptyChair()
        {
            var set = Room(kFloor, kWall);
            var o = CrimeOrigin;
            var seat = o + new Vector3(0.1f, 0, 0.25f);
            Seated(set, seat, 172);
            Rope(set, seat + new Vector3(0, 0.82f, 0.19f), 0.22f, 0.07f, 2);
            OnFloor(set, "blut_lache", seat + new Vector3(-0.05f, 0, -0.28f), 1.15f, 250);
            OnFloor(set, "blut_schleif", seat + new Vector3(-0.95f, 0, -0.45f), 1.6f, 66);
            OnFloor(set, "blut_spritzer", seat + new Vector3(0.65f, 0, -0.3f), 0.8f, 20);
            OnBackWall(set, "blut_spritzer", o + new Vector3(-0.4f, 1.05f, 1.49f), new Vector2(1.2f, 1.2f), 30);
            OnBackWall(set, "blut_hand", o + new Vector3(0.95f, 0.9f, 1.49f), new Vector2(0.4f, 0.5f), -25);
            Quad("Plane", set, seat + new Vector3(0.75f, 0.003f, 0.3f), new Vector2(1.1f, 1.3f), kSheet, Quaternion.Euler(90, -20, 0));
            Flat("crowbar_01", set, o + new Vector3(0.75f, 0.01f, -0.25f), 115);
            Model("metal_tool_chest", set, o + new Vector3(-1.25f, 0, 1.0f), 160);
            Model("trashbag", set, o + new Vector3(1.3f, 0, 0.95f), 195);
            return Blitz("tat_stuhl", set, o + new Vector3(-0.25f, 1.5f, -1.9f), o + new Vector3(0.05f, 0.45f, 0.2f), 50, "04.06.  03:12");
        }

        /// <summary>Zwei Schlafende, aufgenommen von jemandem, der in ihrem Zimmer steht; dazu 16 Bilder für den Clip.</summary>
        static void ShootBed(System.Action<string, Texture2D> add)
        {
            var set = Room(floor, wall, 1.45f);
            var o = CrimeOrigin;
            var sheet = Mat("Tatort_Bettwaesche", "#5d6878", 0.08f);
            Box("Gestell", set, o + new Vector3(0, 0.17f, 0.15f), new Vector3(1.65f, 0.34f, 2.15f), wood, false, 0.03f);
            Box("Matratze", set, o + new Vector3(0, 0.42f, 0.15f), new Vector3(1.55f, 0.18f, 2.05f), kCloth, false, 0.07f);
            foreach (float x in new[] { -0.38f, 0.38f })
                Box("Kissen", set, o + new Vector3(x, 0.55f, 0.92f), new Vector3(0.58f, 0.13f, 0.4f), kCloth, false, 0.06f);

            var left = Person(set, Figur.Demir, "heil", "heil", o, 0, false, 100, 8);
            LayDown(left, o + new Vector3(-0.39f, 0.6f, -0.82f), 0);
            Bend(left, "Head", Vector3.up, 28);
            var right = Person(set, Figur.Brandt, "heil", "heil", o, 0, false, 100, 4);
            LayDown(right, o + new Vector3(0.39f, 0.6f, -0.72f), 0);
            Bend(right, "Head", Vector3.up, -34);
            Box("Decke", set, o + new Vector3(0, 0.66f, -0.2f), new Vector3(1.6f, 0.2f, 1.45f), sheet, false, 0.1f);
            Box("Umschlag", set, o + new Vector3(0, 0.75f, 0.5f), new Vector3(1.6f, 0.05f, 0.14f), kCloth, false, 0.025f);
            OnFloor(set, "blut_hand", o + new Vector3(0.02f, 0.76f, 0.12f), 0.34f, 12, 0.004f);
            Flat("crowbar_01", set, o + new Vector3(-0.22f, 0.765f, -0.3f), 62);
            Model("alarm_clock_01", set, o + new Vector3(1.15f, 0.5f, 1.0f), 195);
            Box("Nachttisch", set, o + new Vector3(1.15f, 0.25f, 1.05f), new Vector3(0.45f, 0.5f, 0.4f), wood, false, 0.02f);

            add("bett", Blitz("tat_bett", set, o + new Vector3(0.05f, 2.0f, -0.5f), o + new Vector3(0, 0.55f, 0.66f), 52, "02.08.  03:14", false));
            for (int i = 0; i < 16; i++)
            {
                // Jemand geht mit der Kamera näher, ganz nah an ein Gesicht.
                float k = Mathf.SmoothStep(0, 1, i / 15f);
                var from = Vector3.Lerp(new Vector3(-0.9f, 1.65f, -2.0f), new Vector3(0.06f, 1.24f, 0.28f), k);
                var at = Vector3.Lerp(new Vector3(0, 0.6f, 0.4f), new Vector3(0.39f, 0.66f, 0.9f), k);
                add("schlafclip_" + i, Blitz("schlafclip_" + i, set, o + from, o + at, 52, null, false, 480, 300, false));
            }
            Object.DestroyImmediate(set.gameObject);
        }

        static Texture2D ShootKitchen()
        {
            var set = Room(floor, wall, 2.4f);
            var o = CrimeOrigin;
            // Türöffnung in der Rückwand: dahinter ist es schwarz, und dort steht er.
            var hole = Mat("Tatort_Dunkel", "#000000", unlit: true);
            Quad("Tuer", set, o + new Vector3(-0.75f, 1.05f, 2.39f), new Vector2(0.95f, 2.1f), hole);
            foreach (float x in new[] { -1.26f, -0.24f })
                Box("Zarge", set, o + new Vector3(x, 1.07f, 2.37f), new Vector3(0.08f, 2.16f, 0.04f), trim, false, 0.01f);
            Box("Zarge", set, o + new Vector3(-0.75f, 2.16f, 2.37f), new Vector3(1.1f, 0.08f, 0.04f), trim, false, 0.01f);
            var man = Character(set, Figur.Aussendienst, o + new Vector3(-0.82f, 0, 2.22f), 172, headRoll: 16);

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
            PointLight("Kuechenlicht", set, o + new Vector3(0.45f, 2.0f, 0.3f), "#ffc98a", 1.6f, 3.5f, true);

            return Blitz("tat_kueche", set, o + new Vector3(0.95f, 1.62f, -1.55f), o + new Vector3(-0.05f, 0.95f, 1.0f), 50, "12.03.  23:52", true, 960, 600, true, 0.35f);
        }

        // ================= Kamera =================

        /// <summary>Aufnahme mit Blitz an der Kamera, Körnung, Randabfall und eingebranntem Datum.</summary>
        static Texture2D Blitz(string name, Transform set, Vector3 from, Vector3 at, float fov, string date,
            bool destroy = true, int width = 960, int height = 600, bool save = true, float power = 1f)
        {
            var look = Quaternion.LookRotation(at - from);
            float distance = Vector3.Distance(from, at);
            var flash = SpotLight("Blitz", set, from + look * new Vector3(0.07f, 0.09f, 0), look.eulerAngles, "#f4f6ff",
                1.5f * distance * distance * power, distance * 3f, Mathf.Min(125, fov * 2.1f), true);

            var camera = new GameObject("Fotoapparat").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(from, look);
            camera.fieldOfView = fov;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30;

            var large = new RenderTexture(width * 2, height * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = large });
            var small = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(large, small);
            RenderTexture.active = small;
            var shot = new Texture2D(width, height, TextureFormat.RGBA32, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = shot.GetPixels();
            RenderTexture.active = null;

            int seed = 29;
            foreach (char letter in name) seed = seed * 31 + letter;
            var random = new System.Random(seed);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width - 0.5f, v = y / (float)height - 0.5f;
                var c = pixels[y * width + x];
                // Kontrast anziehen, Tiefen absaufen lassen: so sieht eine billige Blitzaufnahme aus.
                c.r = Mathf.Clamp01((c.r - 0.03f) * 1.13f);
                c.g = Mathf.Clamp01((c.g - 0.032f) * 1.11f);
                c.b = Mathf.Clamp01((c.b - 0.03f) * 1.08f);
                c *= Mathf.Clamp01(1.05f - (u * u + v * v) * 1.25f);
                float grain = (random.Next(200) - 100) * 0.00048f;
                c.r += grain;
                c.g += grain + (random.Next(200) - 100) * 0.00012f;
                c.b += grain;
                c.a = 1;
                pixels[y * width + x] = c;
            }
            if (date != null) Stamp(pixels, width, height, date);
            shot.SetPixels(pixels);

            var path = $"{Root}/Art/Generated/{name}.png";
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(flash.gameObject);
            large.Release();
            small.Release();
            Object.DestroyImmediate(large);
            Object.DestroyImmediate(small);
            if (destroy) Object.DestroyImmediate(set.gameObject);
            return ImportPhoto(path);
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
            int left = width - text.Length * 4 * s - 6 * s, bottom = 6 * s;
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
