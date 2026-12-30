using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Der Verlauf der Landstraße zum Haus Waldruh. Die Szene wird entlang dieser Linie gebaut,
    /// während der Fahrt dreht und schiebt <see cref="DriveSequence"/> die Welt danach.
    /// </summary>
    public static class DriveRoute
    {
        /// <summary>Länge der Hinfahrt in Metern.</summary>
        public const float Length = 2100f;
        /// <summary>So weit reicht die gebaute Strecke hinter den Start und über das Ziel.</summary>
        public const float First = -100f, Last = Length + 220f;
        /// <summary>Die Kulisse ist in Abschnitte geteilt, nur die nahen sind an.</summary>
        public const float Chunk = 100f;

        /// <summary>Länge in Metern und Richtungsänderung in Grad (positiv = Rechtskurve).</summary>
        public static readonly (float length, float turn)[] Bends =
        {
            (140, 0), (100, 35), (100, 0), (140, -55), (120, 40), (160, 0), (130, 60), (110, -60), (180, 0),
            (130, -45), (150, 0), (140, 50), (120, -70), (130, 45), (250, 0)
        };

        static Vector3[] points;
        static float[] headings;

        static void Bake()
        {
            if (points != null) return;
            int count = Mathf.CeilToInt(Last - First) + 1;
            headings = new float[count];
            for (int i = 0; i < count; i++)
            {
                // Gemittelt, damit keine Kurve schlagartig beginnt.
                float sum = 0;
                for (int k = -10; k <= 10; k++) sum += Raw(First + i + k * 2);
                headings[i] = sum / 21f;
            }

            points = new Vector3[count];
            for (int i = 1; i < count; i++)
                points[i] = points[i - 1] + Quaternion.Euler(0, (headings[i - 1] + headings[i]) * 0.5f, 0) * Vector3.forward;
            var zero = points[Mathf.RoundToInt(-First)];
            for (int i = 0; i < count; i++) points[i] -= zero;
        }

        static float Raw(float s)
        {
            float heading = 0, at = 0;
            foreach (var (length, turn) in Bends)
            {
                if (s <= at) break;
                heading += turn * Mathf.Clamp01((s - at) / length);
                at += length;
            }
            return heading;
        }

        static float Index(float s) => Mathf.Clamp(s - First, 0, headings.Length - 1.001f);

        /// <summary>Fahrtrichtung in Grad.</summary>
        public static float Heading(float s)
        {
            Bake();
            float f = Index(s);
            int i = (int)f;
            return Mathf.Lerp(headings[i], headings[i + 1], f - i);
        }

        /// <summary>Krümmung in 1/m, positiv in Rechtskurven.</summary>
        public static float Curvature(float s) => (Heading(s + 5) - Heading(s - 5)) / 10f * Mathf.Deg2Rad;

        public static Quaternion Facing(float s) => Quaternion.Euler(0, Heading(s), 0);

        /// <summary>Stelle an der Strecke, x Meter rechts der Straßenmitte, gemessen ab dem Start.</summary>
        public static Vector3 Point(float s, float x = 0, float y = 0)
        {
            Bake();
            float f = Index(s);
            int i = (int)f;
            return Vector3.Lerp(points[i], points[i + 1], f - i) + Facing(s) * new Vector3(x, 0, 0) + new Vector3(0, y, 0);
        }
    }
}
