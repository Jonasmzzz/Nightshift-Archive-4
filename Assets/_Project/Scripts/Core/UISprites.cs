using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Weiche Formen und Symbole, zur Laufzeit per Abstandsfunktion gezeichnet.</summary>
    public static class UISprites
    {
        const int IconSize = 128;
        public const float CornerPixels = 32f;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => Cache.Clear();

        /// <summary>Abgerundetes Rechteck (9-Slice, Eckradius 32 Pixel).</summary>
        public static Sprite Rounded => Make("rounded", 68, 68, 33,
            (x, y) => Coverage(Box(x, y, 34, 34, 34, 34, CornerPixels)));

        /// <summary>Weicher Schlagschatten (9-Slice); Rand 48 Pixel.</summary>
        public static Sprite Shadow => Make("shadow", 130, 130, 64, (x, y) =>
        {
            float d = Box(x, y, 65, 65, 33, 33, 28);
            float a = Mathf.Clamp01(1f - d / 32f);
            return a * a * 0.75f;
        });

        public static Sprite Circle => Make("circle", IconSize, IconSize, 0, (x, y) => Coverage(Disc(x, y, 64, 64, 63)));

        /// <summary>Verlauf von deckend (links) nach durchsichtig (rechts).</summary>
        public static Sprite FadeRight => Make("fadeRight", 128, 4, 0, (x, y) =>
        {
            float a = 1f - x / 128f;
            return a * a * (3 - 2 * a);
        });

        // ---- Symbole (weiß, werden über Image.color eingefärbt) ----

        public static Sprite Folder => Icon("folder", (x, y) =>
            Mathf.Min(Box(x, y, 64, 56, 52, 36, 9), Box(x, y, 36, 92, 24, 12, 7)));

        public static Sprite Mail => Icon("mail", (x, y) =>
        {
            float body = Box(x, y, 64, 64, 52, 36, 9);
            float flap = Mathf.Min(Line(x, y, 16, 94, 64, 58), Line(x, y, 64, 58, 112, 94)) - 4f;
            return Mathf.Max(body, -flap);
        });

        /// <summary>Kartei-Kasten mit Pfeil nach oben (Portal).</summary>
        public static Sprite Upload => Icon("upload", (x, y) =>
        {
            float tray = Mathf.Max(Box(x, y, 64, 34, 50, 22, 8), -Box(x, y, 64, 48, 36, 20, 4));
            float shaft = Box(x, y, 64, 72, 8, 26, 3);
            float head = Mathf.Min(Line(x, y, 42, 88, 64, 110), Line(x, y, 64, 110, 86, 88)) - 8f;
            return Mathf.Min(tray, Mathf.Min(shaft, head));
        });

        public static Sprite Image => Icon("image", (x, y) =>
        {
            float frame = Mathf.Max(Box(x, y, 64, 64, 52, 42, 9), -Box(x, y, 64, 64, 42, 32, 3));
            float hill = Mathf.Min(Line(x, y, 28, 40, 54, 68), Line(x, y, 54, 68, 92, 34)) - 6f;
            return Mathf.Min(frame, Mathf.Min(hill, Disc(x, y, 82, 76, 9)));
        });

        public static Sprite Video => Icon("video", (x, y) =>
        {
            float frame = Mathf.Max(Box(x, y, 64, 64, 52, 42, 9), -Box(x, y, 64, 64, 42, 32, 3));
            float play = Triangle(x, y, new Vector2(50, 44), new Vector2(50, 84), new Vector2(86, 64));
            return Mathf.Min(frame, play);
        });

        public static Sprite Document => Icon("document", (x, y) =>
        {
            float page = Box(x, y, 64, 64, 38, 52, 8);
            float lines = Mathf.Min(Box(x, y, 64, 82, 24, 4, 3),
                Mathf.Min(Box(x, y, 64, 64, 24, 4, 3), Box(x, y, 56, 46, 16, 4, 3)));
            return Mathf.Max(page, -lines);
        });

        public static Sprite Lock => Icon("lock", (x, y) =>
        {
            float shackle = Mathf.Max(Mathf.Abs(Disc(x, y, 64, 78, 26)) - 7f, 74 - y);
            float body = Box(x, y, 64, 50, 36, 30, 8);
            return Mathf.Min(shackle, body);
        });

        public static Sprite Close => Icon("close", (x, y) =>
            Mathf.Min(Line(x, y, 34, 34, 94, 94), Line(x, y, 34, 94, 94, 34)) - 9f);

        public static Sprite Back => Icon("back", (x, y) =>
            Mathf.Min(Line(x, y, 82, 26, 44, 64), Line(x, y, 44, 64, 82, 102)) - 9f);

        public static Sprite Send => Icon("send", (x, y) =>
            Triangle(x, y, new Vector2(20, 24), new Vector2(20, 104), new Vector2(116, 64)));

        public static Sprite Signal => Icon("signal", (x, y) =>
            Mathf.Min(Box(x, y, 24, 34, 10, 18, 4),
                Mathf.Min(Box(x, y, 52, 46, 10, 30, 4),
                    Mathf.Min(Box(x, y, 80, 58, 10, 42, 4), Box(x, y, 108, 70, 10, 54, 4)))));

        /// <summary>Münze (Miner).</summary>
        public static Sprite Coin => Icon("coin", (x, y) =>
        {
            float ring = Mathf.Max(Disc(x, y, 64, 64, 52), -Disc(x, y, 64, 64, 40));
            float bar = Mathf.Min(Box(x, y, 64, 64, 7, 28, 3), Mathf.Min(Box(x, y, 64, 80, 18, 6, 3), Box(x, y, 64, 48, 18, 6, 3)));
            return Mathf.Min(ring, bar);
        });

        /// <summary>Schlüssel (Hack-Tool).</summary>
        public static Sprite Key => Icon("key", (x, y) =>
        {
            float head = Mathf.Max(Disc(x, y, 42, 64, 30), -Disc(x, y, 42, 64, 13));
            float shaft = Box(x, y, 90, 64, 30, 7, 3);
            float teeth = Mathf.Min(Box(x, y, 98, 48, 6, 14, 2), Box(x, y, 116, 52, 6, 10, 2));
            return Mathf.Min(head, Mathf.Min(shaft, teeth));
        });

        /// <summary>Gestapelte Kästchen (Spiele).</summary>
        public static Sprite Blocks => Icon("blocks", (x, y) =>
            Mathf.Min(Box(x, y, 36, 36, 22, 22, 6), Mathf.Min(Box(x, y, 88, 36, 22, 22, 6),
                Mathf.Min(Box(x, y, 88, 88, 22, 22, 6), Box(x, y, 40, 96, 20, 20, 6)))));

        // Ab hier nur aus der Icon-Schrift; fehlt die Grafik, steht ein Punkt da.
        public static Sprite Camera => Art("camera");
        public static Sprite Darknet => Art("darknet");
        public static Sprite Chat => Art("chat");
        public static Sprite Phone => Art("phone");
        public static Sprite Note => Art("note");
        public static Sprite Rain => Art("rain");
        public static Sprite Wifi => Art("wifi");
        public static Sprite Speaker => Art("speaker");

        static Sprite Art(string name) => Icon(name, (x, y) => Disc(x, y, 64, 64, 30));

        /// <summary>Kachel eines App-Symbols: oben heller, unten dunkler, mit feiner Lichtkante.</summary>
        public static Sprite Tile
        {
            get
            {
                if (Cache.TryGetValue("tile", out var cached) && cached != null) return cached;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Box(x + 0.5f, y + 0.5f, 64, 64, 64, 64, 30);
                    float light = Mathf.Lerp(0.58f, 0.92f, y / (size - 1f));
                    if (y > 64) light = Mathf.Lerp(light, 1.12f, Mathf.Clamp01(1 + (d + 0.5f) / 3f) * ((y - 64) / 64f));
                    byte g = (byte)(Mathf.Clamp01(light) * 255);
                    pixels[y * size + x] = new Color32(g, g, g, (byte)(Coverage(d) * 255));
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = "tile";
                return Cache["tile"] = sprite;
            }
        }

        // ---- Zeichnen ----

        /// <summary>Lieber das Symbol aus der Icon-Schrift; die gezeichnete Form bleibt als Ersatz.</summary>
        static Sprite Icon(string name, Func<float, float, float> distance)
        {
            if (Cache.TryGetValue("art_" + name, out var art) && art != null) return art;
            art = UiArt.Icon(name);
            if (art != null) return Cache["art_" + name] = art;
            return Make("icon_" + name, IconSize, IconSize, 0, (x, y) => Coverage(distance(x, y)));
        }

        static Sprite Make(string key, int width, int height, int border, Func<float, float, float> alpha)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255));
            texture.SetPixels32(pixels);
            texture.Apply();

            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = key;
            return Cache[key] = sprite;
        }

        static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        static float Box(float x, float y, float cx, float cy, float hw, float hh, float radius)
        {
            float qx = Mathf.Abs(x - cx) - hw + radius;
            float qy = Mathf.Abs(y - cy) - hh + radius;
            float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
        }

        static float Disc(float x, float y, float cx, float cy, float radius) =>
            Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius;

        static float Line(float x, float y, float ax, float ay, float bx, float by)
        {
            var p = new Vector2(x - ax, y - ay);
            var d = new Vector2(bx - ax, by - ay);
            float t = Mathf.Clamp01(Vector2.Dot(p, d) / d.sqrMagnitude);
            return (p - d * t).magnitude;
        }

        static float Triangle(float x, float y, Vector2 a, Vector2 b, Vector2 c)
        {
            var p = new Vector2(x, y);
            float Edge(Vector2 from, Vector2 to, Vector2 other)
            {
                var n = new Vector2(to.y - from.y, from.x - to.x).normalized;
                if (Vector2.Dot(other - from, n) > 0) n = -n;
                return Vector2.Dot(p - from, n);
            }
            return Mathf.Max(Edge(a, b, c), Mathf.Max(Edge(b, c, a), Edge(c, a, b)));
        }
    }
}
