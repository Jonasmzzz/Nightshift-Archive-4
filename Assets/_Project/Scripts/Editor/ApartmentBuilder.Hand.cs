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
    /// Der ausgewählte Gegenstand unten rechts im Bild. Von der Hand (aus der Figur im Kapuzenpulli, ohne Arm)
    /// schaut nur ein kleines Stück über den unteren Rand. Alles ist in echten Maßen vor der Kamera aufgebaut
    /// und dann als Ganzes verkleinert, damit es nicht in Wänden steckt und trotzdem gleich groß aussieht.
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

            // Eine lockere Faust: Krümmung je Glied (Grad, aufaddiert), der Daumen liegt vorn am Gegenstand.
            var mesh = HandMesh(new[] { 62f, 138f, 200f },
                new[] { new Vector3(0.75f, 0.2f, 0.65f), new Vector3(0.4f, 0.3f, 0.87f), new Vector3(0.15f, 0.4f, 0.9f) },
                out var skin);

            // Die Faust sitzt am unteren Bildrand: Finger nach oben, Handfläche nach links, Daumen zu dir.
            var palm = new Vector3(0.36f, -0.362f, 0.52f);
            var pose = Child(root, "Griff", palm);
            var fingers = new Vector3(-0.3f, 0.85f, 0.42f).normalized;
            pose.localRotation = Quaternion.LookRotation(fingers,
                Vector3.ProjectOnPlane(new Vector3(-1f, -0.1f, 0.25f), fingers).normalized);
            var glove = new GameObject("Hand", typeof(MeshFilter), typeof(MeshRenderer));
            glove.transform.SetParent(pose, false);
            glove.GetComponent<MeshFilter>().sharedMesh = mesh;
            glove.GetComponent<MeshRenderer>().sharedMaterials = skin;

            var entries = new List<HeldItem.Entry>();
            // Das Modell entsteht im Ursprung und wird dann ins Bild gestellt. "middle" und "turn" gelten aus
            // Sicht der Kamera; gemessen wird an der Mitte dessen, was man sieht.
            void Show(string kind, Action<Transform> model, Vector3 middle, Quaternion turn, float scale = 1f)
            {
                var item = new GameObject(kind).transform;
                model(item);
                item.localScale = Vector3.one * scale;
                item.rotation = turn;
                item.position += middle - BoundsOf(item.gameObject).center;
                item.position = root.TransformPoint(item.position);
                item.rotation = root.rotation * item.rotation;
                item.SetParent(pose, true);
                entries.Add(new HeldItem.Entry { kind = kind, hand = pose.gameObject, item = item.gameObject });
            }
            // Ein fertiges Modell der Länge nach entlang +X (Zangen, Eisen).
            void Along(Transform item, string id, float size)
            {
                var model = Prop(id, item, Vector3.zero, 0, size);
                var box = BoundsOf(model).size;
                if (box.y >= box.x && box.y >= box.z) model.transform.RotateAround(BoundsOf(model).center, Vector3.forward, -90);
                else if (box.z >= box.x) model.transform.RotateAround(BoundsOf(model).center, Vector3.up, 90);
            }

            // Flach gebaute Modelle aufrichten, Oberseite zu dir; "lean" kippt sie im Bild nach links.
            Quaternion Face(float lean) => Quaternion.Euler(-12, -14, lean) * Quaternion.LookRotation(Vector3.up, Vector3.back);
            // Dasselbe für Längliches: +X zeigt nach oben.
            Quaternion Stand(float lean) => Quaternion.Euler(-10, -12, lean) * Quaternion.LookRotation(Vector3.left, Vector3.back);
            var spot = new Vector3(0.335f, -0.266f, 0.5f);

            Show("schluessel", HouseKeyModel, spot, Stand(16), 1.15f);
            Show("autoschluessel", CarKeyModel, spot, Stand(16), 1.1f);
            Show("kellerschluessel", t => KeyModel(t, ItemIron), spot, Stand(16), 1.1f);
            Show("zimmerschluessel", t => KeyModel(t, ItemBrass, "5"), spot, Stand(16), 1.05f);
            Show("kamera", CameraModel, spot + new Vector3(0, -0.005f, 0), Quaternion.Euler(6, -24, 4), 1.1f);
            Show("festplatte", DriveModel, spot, Face(10), 0.9f);
            Show("sicherung", FuseModel, spot, Quaternion.Euler(-8, -15, 62), 0.85f);
            Show("kassette", t => CassetteModel(t, "187", "#a3332c"), spot, Face(8), 0.85f);
            Show("band188", t => CassetteModel(t, "188", "#c98a2c"), spot, Face(8), 0.85f);
            Show("band199", t => CassetteModel(t, "199", "#3d7a52"), spot, Face(8), 0.85f);
            Show("band212", t => CassetteModel(t, "212", "#35619c"), spot, Face(8), 0.85f);
            Show("handrad", HandwheelModel, spot, Face(10), 0.42f);
            Show("filmrolle", ReelModel, spot, Face(10), 0.5f);
            Show("taschenlampe", t => Prop("vintage_flashlight", t, Vector3.zero, 0, 0.2f),
                new Vector3(0.335f, -0.27f, 0.52f), Quaternion.Euler(-4, -20, 0));
            Show("bolzenschneider", t => Along(t, "bolt_cutters_01", 0.34f), new Vector3(0.33f, -0.25f, 0.55f),
                Quaternion.Euler(28, 0, 12) * Quaternion.Euler(0, 0, 90));
            Show("brecheisen", t => Along(t, "crowbar_01", 0.36f), new Vector3(0.33f, -0.245f, 0.55f),
                Quaternion.Euler(28, 0, 14) * Quaternion.Euler(0, 0, 90));
            Show("kanister", t => Prop("plastic_jerrycan", t, Vector3.zero, 0, 0.2f),
                new Vector3(0.35f, -0.272f, 0.55f), Quaternion.Euler(0, 62, 0));

            // Ein Hauch Eigenlicht nur für die Ecke: so weit, dass es kaum etwas anderes erreicht.
            var fill = Child(root, "Handlicht", new Vector3(0.2f, -0.17f, 0.34f)).gameObject.AddComponent<Light>();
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
        /// Schneidet die rechte Hand (ohne Arm) aus der Figur, mit gebeugten Fingern. Ergebnis im Maß der Handfläche:
        /// Ursprung in ihrer Mitte, +Z zu den Fingern, +Y aus der Handfläche heraus, +X zum Daumen.
        /// </summary>
        static Mesh HandMesh(float[] curl, Vector3[] thumb, out Material[] materials)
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
            var arm = skin.bones.Select(b => b != null && b.IsChildOf(hand)).ToArray();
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
                       + (arm[w.boneIndex2] ? w.weight2 : 0) + (arm[w.boneIndex3] ? w.weight3 : 0) > 0.35f;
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

            var mesh = new Mesh { name = "Hand" };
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
