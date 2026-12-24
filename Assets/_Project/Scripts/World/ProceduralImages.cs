using System.Collections.Generic;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Gemalte Platzhalter für "Fotos" und "Videos" aus dem Archiv.</summary>
    public static class ProceduralImages
    {
        public const int Width = 320, Height = 200;

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Cache.Clear();

        /// <summary>Ersetzt ein gemaltes Bild durch eine fertige Textur.</summary>
        public static void Override(string key, Texture2D texture) => Cache[key] = texture;

        /// <summary>Vorhandenes Bild oder null, ohne eines zu malen.</summary>
        public static Texture2D Find(string key) => Cache.TryGetValue(key, out var texture) ? texture : null;

        public static Texture2D Get(string key)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var texture = NewTexture();
            Draw(key, texture, 0);
            Cache[key] = texture;
            return texture;
        }

        public static Texture2D NewTexture() =>
            new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };

        public static void Draw(string key, Texture2D target, float time)
        {
            var c = new Canvas2D();
            switch (key)
            {
                case "beach": Beach(c, time); break;
                case "birthday": Birthday(c); break;
                case "dog": Dog(c); break;
                case "mountain": Mountain(c); break;
                case "street": Street(c); break;
                case "door": Door(c); break;
                case "spion": Spion(c); break;
                default: c.Fill("#222222"); break;
            }
            c.Grain(key.GetHashCode() + (int)(time * 10), 9);
            target.SetPixels32(c.Pixels);
            target.Apply();
        }

        class Canvas2D
        {
            public readonly Color32[] Pixels = new Color32[Width * Height];

            public void Fill(string hex) => Rect(0, 0, Width, Height, hex);

            public void Set(int x, int y, Color32 color)
            {
                if (x >= 0 && y >= 0 && x < Width && y < Height) Pixels[y * Width + x] = color;
            }

            public void Rect(int x, int y, int w, int h, string hex)
            {
                Color32 color = UIFactory.Hex(hex);
                for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, color);
            }

            public void Gradient(int y, int h, string bottom, string top)
            {
                Color a = UIFactory.Hex(bottom), b = UIFactory.Hex(top);
                for (int j = 0; j < h; j++)
                {
                    Color32 color = Color.Lerp(a, b, j / (float)h);
                    for (int i = 0; i < Width; i++) Set(i, y + j, color);
                }
            }

            public void Ellipse(int cx, int cy, int rx, int ry, string hex)
            {
                Color32 color = UIFactory.Hex(hex);
                for (int j = -ry; j <= ry; j++)
                for (int i = -rx; i <= rx; i++)
                    if (i * i / (float)(rx * rx) + j * j / (float)(ry * ry) <= 1f)
                        Set(cx + i, cy + j, color);
            }

            public void Triangle(int cx, int baseY, int halfWidth, int height, string hex)
            {
                for (int j = 0; j < height; j++)
                {
                    int w = Mathf.RoundToInt(halfWidth * (1f - j / (float)height));
                    Rect(cx - w, baseY + j, w * 2 + 1, 1, hex);
                }
            }

            public void Grain(int seed, int amount)
            {
                var random = new System.Random(seed);
                for (int i = 0; i < Pixels.Length; i++)
                {
                    int n = random.Next(-amount, amount + 1);
                    var p = Pixels[i];
                    Pixels[i] = new Color32(Clamp(p.r + n), Clamp(p.g + n), Clamp(p.b + n), 255);
                }
            }

            static byte Clamp(int v) => (byte)Mathf.Clamp(v, 0, 255);
        }

        static void Beach(Canvas2D c, float time)
        {
            c.Gradient(100, 100, "#cfe6ee", "#4d8fc4");
            c.Ellipse(250, 165, 17, 17, "#ffe7a0");
            c.Rect(0, 55, Width, 48, "#2f7f9e");
            for (int i = 0; i < 26; i++)
            {
                int x = (int)((i * 47 + time * 22) % (Width + 30)) - 15;
                int y = 60 + (i * 13) % 40;
                c.Rect(x, y, 14, 1, "#a8dbe4");
            }
            int surf = Mathf.RoundToInt(Mathf.Sin(time * 2f) * 4f);
            c.Rect(0, 55 + surf, Width, 3, "#e9f6f4");
            c.Rect(0, 0, Width, 55 + surf, "#d9bd84");
            c.Rect(70, 18, 3, 52, "#6b4a30");
            c.Triangle(71, 62, 34, 20, "#c5453c");
            c.Rect(190, 30, 8, 24, "#3b3f55");
            c.Ellipse(194, 59, 5, 5, "#c99572");
            c.Rect(206, 30, 7, 18, "#8a3f4f");
            c.Ellipse(209, 53, 4, 4, "#c99572");
        }

        static void Birthday(Canvas2D c)
        {
            c.Fill("#8a6a52");
            c.Rect(0, 0, Width, 60, "#4a3226");
            c.Rect(60, 55, 200, 14, "#e8dfcf");
            c.Rect(125, 69, 70, 34, "#e7b9b0");
            c.Rect(125, 86, 70, 5, "#a8505a");
            for (int i = 0; i < 7; i++)
            {
                c.Rect(132 + i * 9, 103, 3, 16, "#f5f0e0");
                c.Ellipse(133 + i * 9, 123, 2, 4, "#ffc861");
            }
            c.Ellipse(50, 150, 18, 23, "#c9484f");
            c.Ellipse(84, 165, 16, 20, "#4a78b5");
            c.Ellipse(265, 155, 19, 24, "#d9a63c");
            c.Ellipse(230, 100, 16, 18, "#d8a888");
            c.Ellipse(230, 114, 17, 9, "#cfcfcf");
            c.Rect(210, 69, 40, 18, "#5d6e58");
        }

        static void Dog(Canvas2D c)
        {
            c.Gradient(90, 110, "#d7e9f0", "#7fb2d8");
            c.Rect(0, 0, Width, 92, "#5c8a45");
            c.Ellipse(165, 70, 48, 28, "#a5723f");
            c.Ellipse(212, 102, 24, 23, "#a5723f");
            c.Ellipse(195, 112, 8, 17, "#6e4726");
            c.Ellipse(233, 96, 12, 9, "#c99a68");
            c.Ellipse(242, 98, 4, 3, "#1c1410");
            c.Ellipse(219, 108, 3, 3, "#1c1410");
            foreach (int x in new[] { 130, 148, 182, 198 }) c.Rect(x, 30, 9, 28, "#8d5f33");
            c.Ellipse(108, 90, 18, 6, "#a5723f");
            c.Ellipse(70, 34, 10, 10, "#d9463e");
        }

        static void Mountain(Canvas2D c)
        {
            c.Gradient(0, Height, "#f0c9a0", "#46557f");
            c.Triangle(90, 40, 110, 110, "#4b4a5e");
            c.Triangle(90, 122, 31, 28, "#e8ecf2");
            c.Triangle(225, 40, 125, 135, "#383a4e");
            c.Triangle(225, 143, 34, 32, "#dfe4ee");
            c.Rect(0, 0, Width, 42, "#2c3b2e");
            for (int x = 8; x < Width; x += 17) c.Triangle(x, 34, 7, 22 + x % 13, "#1d2a22");
        }

        static void Street(Canvas2D c)
        {
            c.Gradient(0, Height, "#1b2233", "#080b13");
            c.Rect(70, 28, 180, 150, "#171a22");
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 5; col++)
                c.Rect(84 + col * 33, 44 + row * 33, 18, 21, "#0a0d14");
            // Das eine helle Fenster, darin jemand am Schreibtisch, von hinten.
            c.Rect(150, 110, 18, 21, "#e0b36a");
            c.Ellipse(159, 120, 4, 4, "#2a1d12");
            c.Rect(153, 110, 12, 7, "#2a1d12");
            c.Rect(0, 0, Width, 30, "#11141b");
            c.Rect(34, 28, 3, 92, "#3a3f4a");
            c.Ellipse(40, 120, 7, 4, "#f4b860");
            c.Ellipse(40, 10, 24, 5, "#3a2f20");
            var random = new System.Random(3);
            for (int i = 0; i < 240; i++) c.Rect(random.Next(Width), random.Next(Height), 1, 4, "#4d5a74");
        }

        static void Door(Canvas2D c)
        {
            c.Fill("#1a1613");
            c.Rect(0, 0, Width, 26, "#0f0c0a");
            c.Rect(108, 24, 104, 164, "#0b0908");
            c.Rect(113, 26, 94, 158, "#3c2b20");
            c.Rect(123, 40, 74, 56, "#34251b");
            c.Rect(123, 108, 74, 62, "#34251b");
            c.Ellipse(160, 140, 3, 3, "#c9b27a");
            c.Rect(188, 98, 12, 4, "#b9a36c");
            c.Rect(113, 25, 94, 2, "#c99b55");
            c.Rect(225, 122, 22, 13, "#57514a");
        }

        static void Spion(Canvas2D c)
        {
            c.Fill("#4a4e46");
            c.Rect(0, 0, Width, 62, "#2f312c");
            for (int s = 0; s < 6; s++) c.Rect(190 + s * 14, 40 + s * 13, 130, 3, "#7d8174");
            c.Rect(60, 58, 56, 104, "#211c17");
            c.Ellipse(104, 108, 2, 2, "#c9b47a");
            c.Rect(128, 150, 40, 6, "#6c7065");
            for (int i = 0; i < c.Pixels.Length; i++)
            {
                float dx = (i % Width - Width * 0.5f) / (Height * 0.5f);
                float dy = (i / Width - Height * 0.5f) / (Height * 0.5f);
                float light = Mathf.Clamp01(1.05f - (dx * dx + dy * dy));
                c.Pixels[i] = Color.Lerp(Color.black, c.Pixels[i], Mathf.Sqrt(light));
            }
        }
    }
}
