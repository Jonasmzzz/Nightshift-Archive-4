using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Der ausgewählte Gegenstand unten rechts im Bild, ohne Hand und ohne Arm. Alles ist in echten Maßen vor
    /// der Kamera aufgebaut und dann als Ganzes verkleinert, damit es nicht in Wänden steckt und trotzdem
    /// gleich groß aussieht.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const float HeldScale = 0.35f;

        static void BuildHeldItem(GameObject player, Camera camera)
        {
            var old = camera.transform.Find("Item im Bild");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Item im Bild").transform;
            root.SetParent(camera.transform, false);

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
                item.SetParent(root, true);
                entries.Add(new HeldItem.Entry { kind = kind, item = item.gameObject });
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
            var spot = new Vector3(0.335f, -0.25f, 0.5f);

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
                new Vector3(0.335f, -0.25f, 0.52f), Quaternion.Euler(-4, -20, 0));
            // Lange Werkzeuge ragen von unten ins Bild.
            Show("bolzenschneider", t => Along(t, "bolt_cutters_01", 0.34f), new Vector3(0.33f, -0.25f, 0.55f),
                Quaternion.Euler(28, 0, 12) * Quaternion.Euler(0, 0, 90));
            Show("brecheisen", t => Along(t, "crowbar_01", 0.36f), new Vector3(0.33f, -0.245f, 0.55f),
                Quaternion.Euler(28, 0, 14) * Quaternion.Euler(0, 0, 90));
            Show("kanister", t => Prop("plastic_jerrycan", t, Vector3.zero, 0, 0.2f),
                new Vector3(0.35f, -0.262f, 0.55f), Quaternion.Euler(0, 62, 0));

            // Ein Hauch Eigenlicht nur für die Ecke: so weit, dass es kaum etwas anderes erreicht.
            var fill = Child(root, "ItemLicht", new Vector3(0.2f, -0.17f, 0.34f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.75f, 0.8f, 0.95f);
            fill.intensity = 0.006f;
            fill.range = 0.22f;
            fill.shadows = LightShadows.None;

            root.localScale = Vector3.one * HeldScale;
            foreach (var collider in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var held = player.GetComponent<HeldItem>();
            if (held == null) held = player.AddComponent<HeldItem>();
            held.root = root;
            held.entries = entries.ToArray();
        }
    }
}
