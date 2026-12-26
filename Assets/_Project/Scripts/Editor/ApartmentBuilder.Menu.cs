using TMPro;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Der Tisch für das Hauptmenü, weit abseits der Wohnung: Kassetten als Menüpunkte, Rekorder, Lampe,
    /// Wecker mit echter Uhrzeit, Telefon, ein Foto – und hinten eine offene Tür ins Dunkle.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static readonly Vector3 MenuOrigin = new Vector3(60f, -30f, 0f); // Ursprung = Tischplatte
        const float MenuFloor = -0.76f;

        static MenuStage BuildMenuStage()
        {
            var root = Group("Menuebuehne");
            root.position = MenuOrigin;
            Vector3 At(float x, float y, float z) => MenuOrigin + new Vector3(x, y, z);

            var wood = AssetLibrary.Surface("Menue_Tisch", "walnut_veneer", 0.9f, "#7a5238", 0.8f, 0.8f);
            var wall = AssetLibrary.Surface("Menue_Wand", "peeling_painted_wall", 2.4f, "#8e9a96", 0.3f, 1.1f);
            var floor = AssetLibrary.Surface("Menue_Boden", "wooden_floor_02", 1.6f, "#6a5446", 0.5f, 1f);
            var trim = Mat("Menue_Zarge", "#4a3a30", 0.3f);
            var dark = Mat("Menue_Schwarz", "#010102", unlit: true);
            var plastic = Mat("Menue_Plastik", "#14161a", 0.55f);
            var cream = Mat("Menue_Spule", "#b9b2a0", 0.3f);
            var paper = Mat("Menue_Etikett", "#cfc3a4", 0.05f);
            var paperLit = Mat("Menue_Etikett_Wahl", "#ffd48a", 0.05f, new Color(0.16f, 0.085f, 0.01f));
            var polaroid = Mat("Menue_Fotorand", "#d8d3c4", 0.25f);

            // ---- Raum ----
            Box("Tisch", root, At(0, -0.025f, 0.08f), new Vector3(1.7f, 0.05f, 0.82f), wood, false);
            foreach (float x in new[] { -0.8f, 0.8f })
                Box("Tischbein", root, At(x, -0.4f, 0.42f), new Vector3(0.06f, 0.72f, 0.06f), wood, false);
            Box("Boden", root, At(0, MenuFloor - 0.05f, 0.5f), new Vector3(5f, 0.1f, 4.6f), floor, false);
            Box("Decke", root, At(0, 1.9f, 0.5f), new Vector3(5f, 0.1f, 4.6f), wall, false);
            Box("Rueckseite", root, At(0, 0.55f, -1.75f), new Vector3(5f, 2.7f, 0.1f), wall, false);
            foreach (float x in new[] { -2.3f, 2.3f })
                Box("Seitenwand", root, At(x, 0.55f, 0.5f), new Vector3(0.1f, 2.7f, 4.6f), wall, false);

            // Rückwand mit offener Tür
            const float doorX = 0.42f, doorWidth = 0.92f, doorTop = MenuFloor + 2.05f, z = 1.55f;
            float left = doorX - doorWidth * 0.5f, right = doorX + doorWidth * 0.5f;
            Box("Wand links", root, At((-2.3f + left) * 0.5f, 0.55f, z), new Vector3(left + 2.3f, 2.7f, 0.12f), wall, false);
            Box("Wand rechts", root, At((2.3f + right) * 0.5f, 0.55f, z), new Vector3(2.3f - right, 2.7f, 0.12f), wall, false);
            Box("Sturz", root, At(doorX, (doorTop + 1.9f) * 0.5f, z), new Vector3(doorWidth, 1.9f - doorTop, 0.12f), wall, false);
            foreach (float x in new[] { left, right })
                Box("Zarge", root, At(x, (MenuFloor + doorTop) * 0.5f, z - 0.07f), new Vector3(0.07f, doorTop - MenuFloor, 0.03f), trim, false);
            Box("Zarge oben", root, At(doorX, doorTop, z - 0.07f), new Vector3(doorWidth + 0.07f, 0.07f, 0.03f), trim, false);
            Quad("Dunkel dahinter", root, At(doorX, 0.45f, z + 0.75f), new Vector2(2.2f, 2.6f), dark);

            // ---- Kassetten ----
            var places = new[] { At(0.3f, 0.034f, 0.4f), At(0.322f, 0.034f, 0.23f), At(0.298f, 0.034f, 0.06f), At(0.318f, 0.034f, -0.11f) };
            var yaws = new[] { -4f, 3f, -2f, 5f };
            var shells = new[] { "#1b1d22", "#3a1b18", "#1d2a33", "#26241d" };
            var names = new[] { "FORTSETZEN", "NEUE SCHICHT", "EINSTELLUNGEN", "BEENDEN" };
            var tapes = new MenuStage.Tape[names.Length];
            GameObject stand = null;
            for (int i = 0; i < names.Length; i++)
            {
                var tape = Group("Kassette " + names[i], root);
                tape.position = places[i];
                Vector3 T(float x, float y, float dz) => places[i] + new Vector3(x, y, dz);
                var flat = Quaternion.Euler(90, 0, 0);

                Box("Gehaeuse", tape, T(0, 0.012f, 0), new Vector3(0.205f, 0.024f, 0.128f), Mat("Menue_Kassette_" + i, shells[i], 0.6f), false, 0.007f);
                var label = Quad("Etikett", tape, T(0, 0.0246f, 0.019f), new Vector2(0.188f, 0.072f), paper, flat).GetComponent<Renderer>();
                Box("Sichtfenster", tape, T(0, 0.0243f, -0.039f), new Vector3(0.11f, 0.002f, 0.03f), plastic, false, 0.001f);
                foreach (float x in new[] { -0.03f, 0.03f })
                    Rod("Spule", tape, T(x, 0.0248f, -0.039f), 0.0095f, 0.002f, cream, 12);

                var text = new GameObject("Schrift").AddComponent<TextMeshPro>();
                text.transform.SetParent(tape, false);
                text.transform.SetPositionAndRotation(T(0, 0.0254f, 0.019f), flat);
                text.rectTransform.sizeDelta = new Vector2(0.176f, 0.064f);
                text.text = names[i];
                text.color = UIFactory.Hex("#1c140e");
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.enableAutoSizing = true;
                text.fontSizeMin = 0.04f;
                text.fontSizeMax = 0.3f;
                text.lineSpacing = -8;

                var hit = tape.gameObject.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.center = new Vector3(0, 0.02f, 0);
                hit.size = new Vector3(0.215f, 0.05f, 0.138f);
                tape.rotation = Quaternion.Euler(-22f, yaws[i], 0); // schräg, der Schrift wegen
                // Die Leiste, an der die hintere Kante lehnt.
                stand = Box("Staender", root, places[i] + new Vector3(0, -0.012f, 0.052f), new Vector3(0.24f, 0.046f, 0.022f), trim, false);
                tape.localScale = Vector3.one * 1.28f; // groß genug zum Lesen
                tapes[i] = new MenuStage.Tape { body = tape, label = label, text = text, hit = hit };
            }

            // ---- Rekorder ----
            var player = AssetLibrary.Model("portable_cassette_player");
            player.transform.localScale *= 2.3f;
            player.transform.rotation = Quaternion.Euler(0, 9, 0) * Quaternion.Euler(90, 0, 0) * player.transform.rotation;
            var box = BoundsOf(player);
            player.transform.position += At(-0.14f, 0, 0.13f) - new Vector3(box.center.x, box.min.y, box.center.z);
            player.transform.SetParent(root, true);
            var slot = Group("Fach", root);
            slot.SetPositionAndRotation(At(-0.14f, 0.045f, 0.13f), Quaternion.Euler(0, 9, 0));

            // ---- Lampe ----
            var foot = At(-0.55f, 0, 0.33f);
            var lamp = Model("desk_lamp_arm_01", root, foot, 0, 0.62f);
            Renderer bulb = null;
            foreach (var r in lamp.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m.name.EndsWith("light")) bulb = r;
            var pivot = lamp.transform.position;
            Vector3 head = bulb != null ? bulb.bounds.center : BoundsOf(lamp).center + Vector3.up * 0.2f;
            lamp.transform.RotateAround(pivot, Vector3.up, Vector3.SignedAngle(
                Vector3.ProjectOnPlane(head - pivot, Vector3.up), new Vector3(1f, 0, -0.35f), Vector3.up));
            head = bulb != null ? bulb.bounds.center : BoundsOf(lamp).center + Vector3.up * 0.2f;
            var light = SpotLight("Lampenlicht", root, head + new Vector3(0.02f, -0.02f, 0), Vector3.zero, "#ffc186", 2.4f, 2.4f, 118f, true);
            light.transform.rotation = Quaternion.LookRotation(At(0.12f, 0, 0.08f) - light.transform.position);
            PointLight("Menue Kuehllicht", root, At(1.05f, 0.55f, -0.35f), "#5d76b8", 0.45f, 2.6f);

            // ---- Krimskrams ----
            Model("book_encyclopedia_set_01", root, At(-0.3f, 0, 0.45f), 184, 0.62f);
            var clock = Model("alarm_clock_01", root, At(0.66f, 0, 0.44f), 152, 1.15f);
            Transform Hand(string name)
            {
                foreach (var t in clock.GetComponentsInChildren<Transform>())
                    if (t.name.EndsWith(name)) return t;
                throw new System.InvalidOperationException("Zeiger fehlt: " + name);
            }
            var face = Group("Zifferblatt", root);
            face.rotation = Quaternion.Euler(0, 152, 0);

            var camera = Model("security_camera_01", root, At(0.68f, 0, 0.08f), 214, 0.55f);
            var led = Quad("Aufnahmelicht", root, At(BoundsOf(camera).center.x - MenuOrigin.x, BoundsOf(camera).max.y - MenuOrigin.y + 0.004f, BoundsOf(camera).center.z - MenuOrigin.z),
                new Vector2(0.01f, 0.01f), Mat("Menue_Rot", "#ff2a1a", emission: new Color(4f, 0.2f, 0.1f)),
                Quaternion.Euler(90, 0, 0)).GetComponent<Renderer>();

            // Ein Foto vom Treppenhaus. Wenn man lange wartet, steht jemand darauf.
            var picture = Group("Foto", root);
            picture.position = At(-0.34f, 0.002f, -0.06f);
            Box("Rand", picture, picture.position, new Vector3(0.15f, 0.003f, 0.175f), polaroid, false, 0.001f);
            var photoEmpty = PhotoMaterial("Menue_Foto_leer", "foto_spion");
            var photoVisitor = PhotoMaterial("Menue_Foto_besuch", "foto_spion_besuch");
            var photo = Quad("Bild", picture, picture.position + new Vector3(0, 0.0022f, 0.012f), new Vector2(0.13f, 0.13f),
                photoEmpty, Quaternion.Euler(90, 0, 0)).GetComponent<Renderer>();
            picture.rotation = Quaternion.Euler(0, 14, 0);

            var phone = Group("Telefon", root);
            phone.position = At(0.095f, 0, 0.0f);
            Box("Gehaeuse", phone, phone.position + Vector3.up * 0.007f, new Vector3(0.1f, 0.012f, 0.19f), plastic, false, 0.008f);
            var screenOff = Mat("Menue_Display_aus", "#07090d", 0.85f);
            var screenOn = Mat("Menue_Display_an", "#2b3d5c", unlit: true);
            var screen = Quad("Display", phone, phone.position + Vector3.up * 0.0136f, new Vector2(0.088f, 0.17f), screenOff,
                Quaternion.Euler(90, 0, 0)).GetComponent<Renderer>();
            var message = new GameObject("Nachricht").AddComponent<TextMeshPro>();
            message.transform.SetParent(phone, false);
            message.transform.SetPositionAndRotation(phone.position + Vector3.up * 0.0142f, Quaternion.Euler(90, 0, 0));
            message.rectTransform.sizeDelta = new Vector2(0.08f, 0.15f);
            message.color = Color.white;
            message.alignment = TextAlignmentOptions.Center;
            message.fontSize = 0.14f;
            message.text = "";
            var phoneLight = PointLight("Displayschein", root, At(0.095f, 0.12f, 0f), "#7fa4ff", 0.35f, 0.7f);
            phone.rotation = Quaternion.Euler(0, -12, 0);
            phone.localScale = Vector3.one * 1.18f;

            // ---- Er ----
            var figure = Character(root, Figur.Aussendienst, At(doorX, MenuFloor, z + 0.2f), 180);
            figure.name = "Gestalt";
            Breathe(figure, 12);
            var doorSpot = Group("Platz in der Tuer", root);
            doorSpot.SetPositionAndRotation(figure.position, figure.rotation);
            var nearSpot = Group("Platz am Tisch", root);
            nearSpot.SetPositionAndRotation(At(0.04f, MenuFloor, 1.02f), Quaternion.Euler(33f, 180, 0)); // beugt sich vor
            var faceLight = PointLight("Gesichtschein", root, At(-0.06f, 0.42f, -0.12f), "#c9c2b8", 0.22f, 0.75f);
            var doorLight = PointLight("Tuerschein", root, At(doorX - 0.25f, 1.05f, z - 0.35f), "#7c8fc4", 0.55f, 1.6f);

            var view = Group("Menue-Kamera", root);
            view.position = At(0.02f, 0.52f, -0.8f);
            view.LookAt(At(0.02f, 0.205f, 0.5f));

            var stage = root.gameObject.AddComponent<MenuStage>();
            stage.view = view;
            stage.tapes = tapes;
            var local = new Vector3[places.Length];
            for (int i = 0; i < places.Length; i++) local[i] = places[i] - MenuOrigin;
            stage.places = local;
            stage.paper = paper;
            stage.paperLit = paperLit;
            stage.slot = slot;
            stage.lastStand = stand;
            stage.lamp = light;
            stage.doorLight = doorLight;
            stage.phoneLight = phoneLight;
            stage.faceLight = faceLight;
            stage.figure = figure;
            stage.doorSpot = doorSpot;
            stage.nearSpot = nearSpot;
            stage.photo = photo;
            stage.photoEmpty = photoEmpty;
            stage.photoVisitor = photoVisitor;
            stage.phoneScreen = screen;
            stage.screenOff = screenOff;
            stage.screenOn = screenOn;
            stage.phoneText = message;
            stage.led = led;
            stage.clockFace = face;
            stage.hourHand = Hand("hour_hand");
            stage.minuteHand = Hand("minute_hand");
            stage.secondHand = Hand("second_hand");
            return stage;
        }

        static Material PhotoMaterial(string name, string picture)
        {
            var material = Mat(name, "#8c877c", 0.35f);
            material.SetTexture("_BaseMap",
                UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Generated/{picture}.png"));
            return material;
        }
    }
}
