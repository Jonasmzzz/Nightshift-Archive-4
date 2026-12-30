using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die rechte Hand mit dem ausgewählten Gegenstand. Arm und Finger stammen aus der Figur im Kapuzenpulli
    /// ("Du"): einmal flach geöffnet, einmal als Faust. Alles ist in echten Maßen vor der Kamera aufgebaut und
    /// dann als Ganzes verkleinert, damit es nicht in Wänden steckt und trotzdem gleich groß aussieht.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const float HandScale = 0.35f;

        static void BuildHand(GameObject player, Camera camera)
        {
            var old = camera.transform.Find("Hand");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Hand").transform;
            root.SetParent(camera.transform, false);

            // Krümmung je Glied (Grad, aufaddiert) und die Richtungen der drei Daumenglieder.
            var flat = ArmMesh(new[] { 8f, 24f, 40f },
                new[] { new Vector3(0.75f, 0.1f, 0.65f), new Vector3(0.55f, 0.25f, 0.8f), new Vector3(0.35f, 0.35f, 0.87f) },
                out var skin);
            var fist = ArmMesh(new[] { 80f, 168f, 232f },
                new[] { new Vector3(0.45f, 0.55f, 0.7f), new Vector3(-0.1f, 0.65f, 0.75f), new Vector3(-0.65f, 0.45f, 0.6f) },
                out _);

            // Haltung: wo die Handfläche liegt, wohin die Finger zeigen, wohin die Handfläche.
            Transform Pose(string name, Mesh mesh, Vector3 palm, Vector3 fingers, Vector3 up)
            {
                var pose = Child(root, name, palm);
                pose.localRotation = Quaternion.LookRotation(fingers.normalized, up.normalized);
                var arm = new GameObject("Arm", typeof(MeshFilter), typeof(MeshRenderer));
                arm.transform.SetParent(pose, false);
                arm.GetComponent<MeshFilter>().sharedMesh = mesh;
                arm.GetComponent<MeshRenderer>().sharedMaterials = skin;
                return pose;
            }
            // Für Stangen: "bar" ist die Richtung, in die das Ding aus der Faust ragt.
            Transform Grip(string name, Vector3 palm, Vector3 fingers, Vector3 bar) =>
                Pose(name, fist, palm, fingers, Vector3.Cross(fingers.normalized, bar.normalized));

            var open = Pose("Offen", flat, new Vector3(0.17f, -0.185f, 0.43f), new Vector3(-0.5f, 0.22f, 0.84f),
                new Vector3(0.05f, 0.86f, -0.5f));
            var torch = Grip("Lampe", new Vector3(0.21f, -0.18f, 0.46f), new Vector3(-0.66f, -0.34f, 0.67f),
                new Vector3(0.71f, 0, 0.7f));
            var bar = Grip("Stange", new Vector3(0.21f, -0.19f, 0.45f), new Vector3(-0.82f, -0.05f, 0.55f),
                new Vector3(-0.25f, 0.82f, 0.5f));
            var carry = Grip("Tragen", new Vector3(0.23f, -0.19f, 0.5f), new Vector3(-0.66f, -0.34f, 0.67f),
                new Vector3(0.71f, 0, 0.7f));

            var entries = new List<HeldItem.Entry>();
            Transform Put(string kind, Transform pose)
            {
                var item = new GameObject(kind).transform; // bleibt beim Bauen im Ursprung, erst dann in die Hand
                entries.Add(new HeldItem.Entry { kind = kind, hand = pose.gameObject, item = item.gameObject });
                return item;
            }
            void Settle(Transform item, Transform pose, Vector3 at, Quaternion rotation, float scale = 1f)
            {
                item.SetParent(pose, false);
                item.localPosition = at;
                item.localRotation = rotation;
                item.localScale = Vector3.one * scale;
            }
            // Liegt auf der Handfläche.
            void Lay(string kind, Action<Transform> model, float height, float yaw, float scale = 1f)
            {
                var item = Put(kind, open);
                model(item);
                Settle(item, open, new Vector3(0.002f, height, 0.012f), Quaternion.Euler(0, yaw, 0), scale);
            }
            // Ein fertiges Modell der Länge nach in die Faust: "from" sagt, wie weit vom unteren Ende man greift.
            void Hold(string kind, string id, float size, Transform pose, float from, bool flip, float roll)
            {
                var item = Put(kind, pose);
                var model = Prop(id, item, Vector3.zero, 0, size);
                var s = BoundsOf(model).size;
                if (s.y >= s.x && s.y >= s.z) model.transform.RotateAround(BoundsOf(model).center, Vector3.forward, -90);
                else if (s.z >= s.x) model.transform.RotateAround(BoundsOf(model).center, Vector3.up, 90);
                if (flip) model.transform.RotateAround(BoundsOf(model).center, Vector3.up, 180);
                model.transform.RotateAround(BoundsOf(model).center, Vector3.right, roll);
                var b = BoundsOf(model);
                model.transform.position -= new Vector3(b.min.x + b.size.x * from, b.center.y, b.center.z);
                Settle(item, pose, new Vector3(0, 0.024f, 0.03f), Quaternion.identity);
            }

            Lay("schluessel", HouseKeyModel, 0.02f, -62, 1.3f);
            Lay("autoschluessel", CarKeyModel, 0.015f, -62, 1.2f);
            Lay("kellerschluessel", t => KeyModel(t, ItemIron), 0.016f, -62, 1.15f);
            Lay("zimmerschluessel", t => KeyModel(t, ItemBrass, "5"), 0.016f, -62, 1.15f);
            Lay("kamera", CameraModel, 0.072f, 20, 1.2f);
            Lay("festplatte", DriveModel, 0.017f, 15);
            Lay("sicherung", FuseModel, 0.04f, 35);
            Lay("kassette", t => CassetteModel(t, "187", "#a3332c"), 0.018f, 8);
            Lay("band188", t => CassetteModel(t, "188", "#c98a2c"), 0.018f, 8);
            Lay("band199", t => CassetteModel(t, "199", "#3d7a52"), 0.018f, 8);
            Lay("band212", t => CassetteModel(t, "212", "#35619c"), 0.018f, 8);
            Lay("handrad", HandwheelModel, 0.0f, 20, 0.55f);
            Lay("filmrolle", ReelModel, 0.006f, 0, 0.6f);
            Hold("bolzenschneider", "bolt_cutters_01", 0.42f, bar, 0.2f, false, 0);
            Hold("brecheisen", "crowbar_01", 0.5f, bar, 0.22f, false, 0);

            // Die Handlampe wird am Bügel getragen, der Scheinwerfer (+Z) zeigt nach vorn.
            var lantern = Put("taschenlampe", torch);
            var body = Prop("vintage_flashlight", lantern, Vector3.zero, 0, 0.25f);
            var shell = BoundsOf(body);
            body.transform.position -= new Vector3(shell.center.x, shell.min.y + shell.size.y * 0.72f,
                shell.center.z - shell.size.z * 0.09f);
            Settle(lantern, torch, new Vector3(0, 0.024f, 0.028f),
                Quaternion.Inverse(torch.localRotation) * Quaternion.Euler(0, -7, 0));

            // Der Kanister hängt aufrecht am Griff nach unten.
            var can = Put("kanister", carry);
            var jerry = Prop("plastic_jerrycan", can, Vector3.zero, 0, 0.42f);
            if (BoundsOf(jerry).size.x > BoundsOf(jerry).size.z) jerry.transform.RotateAround(BoundsOf(jerry).center, Vector3.up, 90);
            var box = BoundsOf(jerry);
            jerry.transform.position -= new Vector3(box.center.x, box.max.y - 0.02f, box.center.z);
            Settle(can, carry, new Vector3(0, 0.022f, 0.028f), Quaternion.Inverse(carry.localRotation));

            // Ein Hauch Eigenlicht nur für die Hand: so weit, dass es kaum etwas anderes erreicht.
            var fill = Child(root, "Handlicht", new Vector3(0.02f, -0.02f, 0.22f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.75f, 0.8f, 0.95f);
            fill.intensity = 0.006f;
            fill.range = 0.22f;
            fill.shadows = LightShadows.None;

            root.localScale = Vector3.one * HandScale;
            foreach (var collider in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var held = player.GetComponent<HeldItem>();
            if (held == null) held = player.AddComponent<HeldItem>();
            held.root = root;
            held.entries = entries.ToArray();
            held.fill = fill;
        }

        /// <summary>
        /// Schneidet den rechten Arm aus der Figur, mit gebeugten Fingern. Ergebnis im Maß der Handfläche:
        /// Ursprung in ihrer Mitte, +Z zu den Fingern, +Y aus der Handfläche heraus, +X zum Daumen.
        /// </summary>
        static Mesh ArmMesh(float[] curl, Vector3[] thumb, out Material[] materials)
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(Figur.Verfolger)));
            model.transform.position = Vector3.zero;
            var bones = model.GetComponentsInChildren<Transform>();
            Transform Bone(string name) => bones.First(t => t.name == "Bip01 R " + name);

            var hand = Bone("Hand");
            Vector3 wrist = hand.position, knuckle = Bone("Finger2").position;
            var forward = (knuckle - wrist).normalized;
            var normal = Vector3.Cross(Bone("Finger1").position - wrist, Bone("Finger4").position - wrist).normalized;
            if (Vector3.Dot(Bone("Finger02").position - wrist, normal) < 0) normal = -normal;
            var frame = Quaternion.LookRotation(forward, Vector3.ProjectOnPlane(normal, forward).normalized);
            var across = frame * Vector3.right;
            var origin = Vector3.Lerp(wrist, knuckle, 0.65f);

            void Aim(Transform bone, Transform next, Vector3 direction) =>
                bone.rotation = Quaternion.FromToRotation(next.position - bone.position, frame * direction.normalized) * bone.rotation;

            var spread = new[] { 0.04f, 0f, -0.04f, -0.09f };
            for (int i = 0; i < 4; i++)
            {
                var a = Bone("Finger" + (i + 1));
                var b = Bone("Finger" + (i + 1) + "1");
                var c = Bone("Finger" + (i + 1) + "2");
                float extra = i * 3f;
                Vector3 Bent(float angle) => Quaternion.AngleAxis(-angle, Vector3.right) * Vector3.forward + Vector3.right * spread[i];
                Aim(a, b, Bent(curl[0] + extra));
                Aim(b, c, Bent(curl[1] + extra));
                c.rotation = Quaternion.AngleAxis(-(curl[2] - curl[1]), across) * c.rotation;
            }
            Aim(Bone("Finger0"), Bone("Finger01"), thumb[0]);
            Aim(Bone("Finger01"), Bone("Finger02"), thumb[1]);
            var tip = Bone("Finger02");
            tip.rotation = Quaternion.FromToRotation(frame * thumb[1], frame * thumb[2]) * tip.rotation;

            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var source = skin.sharedMesh;
            var upper = Bone("UpperArm");
            var arm = skin.bones.Select(b => b != null && b.IsChildOf(upper)).ToArray();
            var matrices = skin.bones.Select((b, i) => b.localToWorldMatrix * source.bindposes[i]).ToArray();
            var vertices = source.vertices;
            var normals = source.normals;
            var uv = source.uv;
            var weights = source.boneWeights;
            var back = Quaternion.Inverse(frame);

            var map = new Dictionary<int, int>();
            var points = new List<Vector3>();
            var directions = new List<Vector3>();
            var coords = new List<Vector2>();
            bool OnArm(int v)
            {
                var w = weights[v];
                return (arm[w.boneIndex0] ? w.weight0 : 0) + (arm[w.boneIndex1] ? w.weight1 : 0)
                       + (arm[w.boneIndex2] ? w.weight2 : 0) + (arm[w.boneIndex3] ? w.weight3 : 0) > 0.5f;
            }
            int Take(int v)
            {
                if (map.TryGetValue(v, out int known)) return known;
                var w = weights[v];
                Vector3 p = Vector3.zero, n = Vector3.zero;
                void Add(int bone, float weight)
                {
                    if (weight <= 0) return;
                    p += matrices[bone].MultiplyPoint3x4(vertices[v]) * weight;
                    n += matrices[bone].MultiplyVector(normals[v]) * weight;
                }
                Add(w.boneIndex0, w.weight0);
                Add(w.boneIndex1, w.weight1);
                Add(w.boneIndex2, w.weight2);
                Add(w.boneIndex3, w.weight3);
                points.Add(back * (p - origin));
                directions.Add((back * n).normalized);
                coords.Add(uv[v]);
                return map[v] = points.Count - 1;
            }

            var parts = new List<List<int>>();
            var used = new List<Material>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                var triangles = source.GetTriangles(sub);
                var kept = new List<int>();
                for (int t = 0; t < triangles.Length; t += 3)
                    if (OnArm(triangles[t]) && OnArm(triangles[t + 1]) && OnArm(triangles[t + 2]))
                        for (int k = 0; k < 3; k++) kept.Add(Take(triangles[t + k]));
                if (kept.Count == 0) continue;
                parts.Add(kept);
                used.Add(CharacterMaterial(skin.sharedMaterials[sub].name));
            }

            var mesh = new Mesh { name = "Arm" };
            mesh.SetVertices(points);
            mesh.SetNormals(directions);
            mesh.SetUVs(0, coords);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i], i);
            mesh.RecalculateBounds();
            materials = used.ToArray();
            Object.DestroyImmediate(model);
            return MeshFactory.Save(mesh);
        }
    }
}
