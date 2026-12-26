using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Bilder der Auktion: drei Zimmer, von einer Kamera in der Ecke gesehen. Je Person vier Stufen:
    /// allein (0), er in der Tür (1), er direkt dahinter (2), Stuhl leer und er sieht in die Kamera (w).
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static void ShootAuction(System.Action<string, Texture2D> add)
        {
            ShootCandidate(add, "neu", Figur.Mieterin, true, 61, "#ffc98a");
            ShootCandidate(add, "mutter", Figur.Brandt, true, 62, "#ffd9a8");
            ShootCandidate(add, "tobi", Figur.Verfolger, false, 63, "#8fb0ff");
        }

        static void ShootCandidate(System.Action<string, Texture2D> add, string id, Figur who, bool textures, int seed,
            string lamp)
        {
            var set = Room(floor, wall, seed, 2.4f, filthy: false);
            var o = CrimeOrigin;

            var hole = Mat("Tatort_Dunkel", "#000000", unlit: true);
            Quad("Tuer", set, o + new Vector3(-0.75f, 1.05f, 2.39f), new Vector2(0.95f, 2.1f), hole);
            foreach (float x in new[] { -1.26f, -0.24f })
                Box("Zarge", set, o + new Vector3(x, 1.07f, 2.37f), new Vector3(0.08f, 2.16f, 0.04f), trim, false, 0.01f);
            Box("Zarge", set, o + new Vector3(-0.75f, 2.16f, 2.37f), new Vector3(1.1f, 0.08f, 0.04f), trim, false, 0.01f);

            Box("Tischplatte", set, o + new Vector3(0.3f, 0.75f, 0.45f), new Vector3(1.1f, 0.05f, 0.65f), wood, false, 0.012f);
            foreach (float x in new[] { -0.17f, 0.77f })
            foreach (float z in new[] { 0.18f, 0.72f })
                Box("Bein", set, o + new Vector3(x, 0.37f, z), new Vector3(0.05f, 0.74f, 0.05f), wood, false, 0.008f);
            var seat = o + new Vector3(0.25f, 0, 0.95f);
            Seated(set, seat, 180);

            Furnish(id, set, o);

            var person = textures
                ? Person(set, who, "heil", "heil", seat, 180, true)
                : Character(set, who, seat, 180, sitting: true);
            Bend(person, "Head", Vector3.right, 20);
            var intruder = Character(set, Figur.Aussendienst, o, 180, headRoll: 14);

            PointLight("Lampe", set, o + new Vector3(0.6f, 1.9f, 0.2f), lamp, 1.5f, 4.5f, true);
            PointLight("Flurschein", set, o + new Vector3(-0.75f, 1.9f, 1.5f), "#6d7a96", 0.35f, 2.2f, false);

            var from = o + new Vector3(1.05f, 2.05f, -1.25f);
            var at = o + new Vector3(-0.15f, 0.95f, 1.15f);
            Texture2D Frame(string stage, float tilt) =>
                Blitz("kand_" + id + "_" + stage, set, from, at, 50, null, destroy: false, width: 640, height: 360,
                    power: 0.16f, roll: tilt, shake: new Vector2(0.8f, 0.3f));

            intruder.gameObject.SetActive(false);
            add("kand_" + id + "_0", Frame("0", 1.5f));

            intruder.gameObject.SetActive(true);
            intruder.position = o + new Vector3(-0.8f, 0, 2.2f);
            intruder.rotation = Quaternion.Euler(0, 172, 0);
            add("kand_" + id + "_1", Frame("1", 1.5f));

            intruder.position = seat + new Vector3(-0.2f, 0, 0.42f);
            intruder.rotation = Quaternion.Euler(0, 168, 0);
            Bend(intruder, "Head", Vector3.right, 18);
            add("kand_" + id + "_2", Frame("2", 1.5f));

            // Der Stuhl ist leer. Er steht nah vor der Kamera und sieht hinauf.
            person.gameObject.SetActive(false);
            var close = o + new Vector3(0.42f, 0, -0.25f);
            intruder.position = close;
            var toLens = from - close;
            intruder.rotation = Quaternion.Euler(0, Mathf.Atan2(toLens.x, toLens.z) * Mathf.Rad2Deg, 0);
            Bend(intruder, "Head", Vector3.right, -44);
            add("kand_" + id + "_w", Frame("w", -3f));

            Object.DestroyImmediate(set.gameObject);
        }

        /// <summary>Was das Zimmer zu diesem Menschen gehören lässt.</summary>
        static void Furnish(string id, Transform set, Vector3 o)
        {
            var glow = Mat("Auktion_Schirm", "#9db8e8", emission: new Color(0.45f, 0.6f, 1.1f));
            var cloth = Mat("Auktion_Stoff", "#3d4a5c", 0.05f);
            if (id == "neu")
            {
                // Erst eingezogen: Matratze am Boden, Kartons, Laptop.
                Box("Matratze", set, o + new Vector3(1.55f, 0.1f, 1.7f), new Vector3(0.9f, 0.2f, 1.3f), cloth, false, 0.06f);
                Model("cardboard_box_01", set, o + new Vector3(-1.75f, 0, 1.9f), 15);
                Model("cardboard_box_01", set, o + new Vector3(-1.65f, 0, 1.2f), -25);
                Box("Laptop", set, o + new Vector3(0.24f, 0.785f, 0.46f), new Vector3(0.34f, 0.018f, 0.24f), dark, false, 0.006f);
                Box("Deckel", set, o + new Vector3(0.24f, 0.89f, 0.31f), new Vector3(0.34f, 0.2f, 0.012f), dark, false, 0.004f);
                Box("Bild", set, o + new Vector3(0.24f, 0.89f, 0.318f), new Vector3(0.31f, 0.17f, 0.002f), glow, false, 0.001f);
                Rod("Tasse", set, o + new Vector3(-0.08f, 0.775f, 0.5f), 0.04f, 0.1f, mugRed);
            }
            else if (id == "mutter")
            {
                // Das Zimmer, in dem seit sieben Wochen das Licht brennt.
                Model("painted_wooden_cabinet", set, o + new Vector3(1.0f, 0, 2.15f), 180);
                Model("vintage_electric_kettle", set, o + new Vector3(0.65f, 0.775f, 0.6f), 210);
                foreach (var (x, height) in new[] { (0.75f, 0.2f), (1.02f, 0.15f), (1.25f, 0.18f) })
                {
                    Box("Rahmen", set, o + new Vector3(x, 1.16f + height / 2, 2.12f), new Vector3(height * 0.75f, height, 0.02f), wood, false, 0.004f);
                    Box("Foto", set, o + new Vector3(x, 1.16f + height / 2, 2.105f), new Vector3(height * 0.56f, height * 0.78f, 0.004f),
                        Mat("Auktion_Foto", "#b9ab90", 0.2f), false, 0.001f);
                }
                Box("Handy", set, o + new Vector3(0.2f, 0.78f, 0.36f), new Vector3(0.075f, 0.012f, 0.15f), black, false, 0.004f);
                PointLight("Stehlampe", set, o + new Vector3(-1.6f, 1.5f, 1.6f), "#ffcf96", 0.9f, 3f, false);
            }
            else
            {
                // Tobi: Bildschirm, Flaschen, Sofa.
                Box("Monitor", set, o + new Vector3(0.3f, 0.99f, 0.3f), new Vector3(0.56f, 0.34f, 0.03f), dark, false, 0.006f);
                Box("Schirm", set, o + new Vector3(0.3f, 0.99f, 0.318f), new Vector3(0.52f, 0.3f, 0.002f), glow, false, 0.001f);
                Box("Fuss", set, o + new Vector3(0.3f, 0.8f, 0.3f), new Vector3(0.08f, 0.06f, 0.08f), dark, false, 0.006f);
                var bottle = Mat("Markt_Braunglas", "#2b1304", 0.93f);
                foreach (float x in new[] { -0.1f, 0.68f, 0.76f })
                    Rod("Flasche", set, o + new Vector3(x, 0.775f, 0.55f), 0.032f, 0.2f, bottle);
                Box("Sitz", set, o + new Vector3(1.6f, 0.24f, 1.6f), new Vector3(0.85f, 0.44f, 1.3f), cloth, false, 0.1f);
                Box("Lehne", set, o + new Vector3(1.98f, 0.62f, 1.6f), new Vector3(0.24f, 0.56f, 1.3f), cloth, false, 0.1f);
                PointLight("Schirmschein", set, o + new Vector3(0.3f, 1.1f, 0.55f), "#7fa4ff", 0.7f, 2f, false);
            }
        }
    }
}
