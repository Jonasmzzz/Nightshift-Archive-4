using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Rechnet die privaten "Fotos" aus dem Archiv (Strand, Berge, Hund, Geburtstag) Pixel für Pixel aus:
    /// Rauschen für Wolken, Wasser und Fell, weiche Kanten für Tiefenschärfe, Körnung wie bei einer Kamera.
    /// Koordinaten: x 0..1.6 von links, y 0..1 von unten.
    /// </summary>
    public static class PhotoPainter
    {
        public static Color[] Paint(string key, int width, int height, float time = 0)
        {
            var image = new Image(width, height);
            switch (key)
            {
                case "beach": Beach(image, time); break;
                case "mountain": Mountain(image); break;
                case "dog": Dog(image); break;
                case "birthday": Birthday(image); break;
            }
            image.Develop(key.Length * 131 + (int)(time * 10));
            return image.pixels;
        }

        // ================= Werkzeug =================

        class Image
        {
            public readonly int width, height;
            public readonly float pixel;
            public readonly Color[] pixels;

            public Image(int width, int height)
            {
                this.width = width;
                this.height = height;
                pixel = 1f / height;
                pixels = new Color[width * height];
            }

            /// <summary>Malt eine Schicht über alles bisherige; Alpha der Rückgabe ist die Deckung.</summary>
            public void Layer(System.Func<float, float, Color> paint)
            {
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var c = paint((x + 0.5f) * pixel, (y + 0.5f) * pixel);
                    if (c.a <= 0) continue;
                    int i = y * width + x;
                    pixels[i] = Color.Lerp(pixels[i], c, Mathf.Clamp01(c.a));
                }
            }

            /// <summary>Dünner Strich, z. B. Grashalm oder Haar.</summary>
            public void Stroke(float x0, float y0, float x1, float y1, Color color, float alpha)
            {
                int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) / pixel) + 1;
                for (int s = 0; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    int x = (int)(Mathf.Lerp(x0, x1, t) / pixel), y = (int)(Mathf.Lerp(y0, y1, t) / pixel);
                    if (x < 0 || y < 0 || x >= width || y >= height) continue;
                    int i = y * width + x;
                    pixels[i] = Color.Lerp(pixels[i], color, alpha * (1f - t * 0.4f));
                }
            }

            public void Develop(int seed)
            {
                var random = new System.Random(seed);
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int i = y * width + x;
                    float u = x / (float)width - 0.5f, v = y / (float)height - 0.5f;
                    var c = pixels[i] * (1f - (u * u + v * v) * 0.55f);
                    float grain = ((float)random.NextDouble() - 0.5f) * 0.055f;
                    pixels[i] = new Color(c.r + grain, c.g + grain, c.b + grain, 1);
                }
            }
        }

        static float Fbm(float x, float y, int octaves = 4)
        {
            float sum = 0, amplitude = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x, y) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                x = x * 2.03f + 17.3f;
                y = y * 2.03f + 9.1f;
            }
            return sum / total;
        }

        static Color Hex(string hex) => UIFactory.Hex(hex);
        static float Step(float a, float b, float v) => Mathf.SmoothStep(0, 1, (v - a) / (b - a));
        static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Deckung aus einem Abstand (negativ = innen).</summary>
        static float Cover(float distance, float soft) => Mathf.Clamp01(0.5f - distance / soft);

        static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        static float Capsule(float x, float y, float ax, float ay, float bx, float by, float radius)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-6f, dx * dx + dy * dy));
            float ex = px - dx * t, ey = py - dy * t;
            return Mathf.Sqrt(ex * ex + ey * ey) - radius;
        }

        /// <summary>Scheinbares Volumen: beleuchtet eine Ellipse wie eine Kugel (Licht von oben links).</summary>
        static float Round(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = Mathf.Clamp((x - cx) / rx, -1, 1), dy = Mathf.Clamp((y - cy) / ry, -1, 1);
            float z = Mathf.Sqrt(Mathf.Max(0, 1f - dx * dx - dy * dy));
            return Mathf.Clamp01(-dx * 0.35f + dy * 0.55f + z * 0.65f);
        }

        // ================= Berge =================

        static void Mountain(Image image)
        {
            Color top = Hex("#3f5c8e"), mid = Hex("#8c93b8"), horizon = Hex("#f2bd91");
            image.Layer((x, y) =>
            {
                var sky = y > 0.66f ? Color.Lerp(mid, top, Step(0.66f, 1f, y)) : Color.Lerp(horizon, mid, Step(0.3f, 0.66f, y));
                float sun = Mathf.Sqrt((x - 1.28f) * (x - 1.28f) + (y - 0.56f) * (y - 0.56f));
                sky += Hex("#ffc070") * Mathf.Exp(-sun * 5f) * 0.6f;
                float cloud = Step(0.5f, 0.78f, Fbm(x * 2.2f + 3f, y * 9f, 5));
                return Alpha(Color.Lerp(sky, Color.Lerp(Hex("#ffd9bd"), Hex("#6d6f94"), Step(0.6f, 0.95f, y)), cloud * 0.75f), 1);
            });

            void Ridge(float baseline, float amplitude, float frequency, int seed, Color rock, float haze, float snow)
            {
                System.Func<float, float> height = x =>
                {
                    float ridged = 1f - Mathf.Abs(Fbm(x * frequency + seed, seed * 0.7f, 3) * 2f - 1f);
                    return baseline + amplitude * ridged * ridged + (Fbm(x * 14f + seed, 2f, 4) - 0.5f) * amplitude * 0.22f;
                };
                image.Layer((x, y) =>
                {
                    float h = height(x);
                    float cover = Cover(y - h, image.pixel * 1.5f);
                    if (cover <= 0) return Color.clear;

                    // Hangneigung entscheidet, ob eine Flanke Abendsonne bekommt.
                    // Rippen laufen vom Grat schräg und unregelmäßig nach unten, nicht senkrecht.
                    float along = x + (h - y) * 0.7f + (Fbm(x * 6f, y * 6f + seed) - 0.5f) * 0.22f;
                    float slope = (height(along + 0.03f) - height(along - 0.03f)) / 0.06f;
                    float crag = Fbm(x * 11f + (h - y) * 8f + seed, y * 18f, 5);
                    float lit = Mathf.Clamp01(0.5f - slope * 0.3f + (crag - 0.5f) * 2.6f);
                    var color = Color.Lerp(rock * 0.65f, rock * 1.45f, lit);
                    if (snow > 0 && y > snow + (crag - 0.5f) * 0.2f)
                        color = Color.Lerp(Hex("#7c87ad"), Hex("#fbe6da"), lit);
                    color = Color.Lerp(color, horizon * 0.95f, haze + Mathf.Clamp01((baseline - y) * 1.2f) * 0.25f);
                    return Alpha(color, cover);
                });
            }

            Ridge(0.38f, 0.42f, 1.5f, 21, Hex("#4c4d6b"), 0.28f, 0.6f);
            Ridge(0.3f, 0.25f, 2.1f, 5, Hex("#3b4257"), 0.14f, 0f);
            Ridge(0.21f, 0.14f, 2.8f, 9, Hex("#2b3a34"), 0.05f, 0f);

            // Wiese im Vordergrund und Tannen.
            image.Layer((x, y) =>
            {
                float h = 0.17f + (Fbm(x * 2f, 4f) - 0.5f) * 0.12f;
                var grass = Color.Lerp(Hex("#1c2618"), Hex("#6d6a38"), Fbm(x * 26f, y * 60f) * Step(0, h, y));
                return Alpha(grass, Cover(y - h, image.pixel * 2f));
            });
            var random = new System.Random(8);
            for (int t = 0; t < 26; t++)
            {
                float cx = (float)random.NextDouble() * 1.7f - 0.05f;
                if (cx > 0.55f && cx < 1.05f) continue;
                float ground = 0.04f + (float)random.NextDouble() * 0.11f, tall = 0.1f + (float)random.NextDouble() * 0.16f;
                image.Layer((x, y) =>
                {
                    float r = (y - ground) / tall;
                    if (r < 0 || r > 1 || Mathf.Abs(x - cx) > tall * 0.3f) return Color.clear;
                    float tier = 0.55f + 0.45f * (1f - Mathf.Repeat(r * 7f, 1f));
                    float half = tall * 0.24f * (1f - r) * tier + 0.004f;
                    float d = Mathf.Abs(x - cx) - half - (Fbm(x * 90f, y * 90f, 2) - 0.5f) * 0.02f;
                    return Alpha(Color.Lerp(Hex("#0f1712"), Hex("#2c3a28"), Mathf.Clamp01((x - cx) / half)), Cover(d, image.pixel * 2f));
                });
            }
        }

        // ================= Strand =================

        static void Beach(Image image, float time)
        {
            const float horizon = 0.56f;
            const float sunX = 1.2f;
            image.Layer((x, y) =>
            {
                var sky = Color.Lerp(Hex("#d7e8ee"), Hex("#3f7fc0"), Step(horizon, 1f, y));
                float sun = Mathf.Sqrt((x - sunX) * (x - sunX) + (y - 0.86f) * (y - 0.86f));
                sky += Hex("#fff0c8") * (Mathf.Exp(-sun * 9f) * 0.7f + Cover(sun - 0.045f, 0.02f));
                float density = Fbm(x * 2.6f + time * 0.015f, y * 6.5f, 5);
                float cloud = Step(0.52f, 0.72f, density) * Step(horizon, horizon + 0.18f, y);
                float shade = Mathf.Clamp01((density - Fbm(x * 2.6f + time * 0.015f, (y + 0.035f) * 6.5f, 5)) * 6f + 0.6f);
                return Alpha(Color.Lerp(sky, Color.Lerp(Hex("#aab9cc"), Hex("#ffffff"), shade), cloud * 0.92f), 1);
            });

            // Ferne Landzunge
            image.Layer((x, y) =>
            {
                float h = horizon + 0.06f * Step(0.55f, 0.0f, x) * (0.5f + Fbm(x * 8f, 1f));
                float cover = Cover(y - h, image.pixel * 1.5f) * (y >= horizon - 0.004f ? 1 : 0) * (x < 0.55f ? 1 : 0);
                return Alpha(Color.Lerp(Hex("#6f8c9c"), Hex("#8aa7b6"), Fbm(x * 30f, y * 30f)), cover);
            });

            System.Func<float, float> shore = x => 0.27f + (Fbm(x * 2.4f, 3f) - 0.5f) * 0.09f + x * 0.035f
                + Mathf.Sin(time * 1.6f) * 0.018f + Mathf.Sin(x * 6f + time * 2.1f) * 0.005f;

            // Meer mit Perspektive: je näher am Horizont, desto feiner die Wellen.
            image.Layer((x, y) =>
            {
                float edge = shore(x);
                if (y >= horizon || y < edge - 0.01f) return Color.clear;
                float depth = 0.09f / Mathf.Max(0.004f, horizon - y);
                float wave = Fbm((x - 0.8f) * depth * 9f, depth * 7f - time * 1.3f, 3);
                float near = Step(horizon, edge, y);
                var water = Color.Lerp(Hex("#2b5f86"), Hex("#4fb2ae"), near * near);
                water += new Color(1, 1, 1, 0) * ((wave - 0.5f) * 0.45f);
                float column = Mathf.Exp(-Mathf.Abs(x - sunX) * (3f + depth));
                water += Hex("#fff2cc") * Step(0.56f, 0.74f, wave) * column * 1.1f;
                water = Color.Lerp(water, Hex("#b7d3dc"), Step(horizon - 0.05f, horizon, y) * 0.6f);
                return Alpha(water, Cover(edge - y, image.pixel * 2f));
            });

            // Sand, am Wasser nass und dunkel.
            image.Layer((x, y) =>
            {
                float edge = shore(x);
                float cover = Cover(y - edge, image.pixel * 2f);
                if (cover <= 0) return Color.clear;
                float depth = 0.3f / Mathf.Max(0.05f, horizon - y);
                float lumps = Fbm((x - 0.8f) * depth * 14f, depth * 22f, 4);
                var sand = Color.Lerp(Hex("#c9a672"), Hex("#ecd6a6"), lumps);
                sand += new Color(1, 1, 1, 0) * ((Mathf.PerlinNoise(x * 230f, y * 230f) - 0.5f) * 0.12f);
                float wet = Step(edge - 0.085f, edge - 0.02f, y);
                sand = Color.Lerp(sand, Color.Lerp(Hex("#8d7351"), Hex("#8fa9ab"), wet * 0.45f), wet);
                return Alpha(sand, cover);
            });

            // Fußspuren
            for (int i = 0; i < 9; i++)
            {
                float fx = 0.42f + i * 0.055f + (i % 2) * 0.03f, fy = 0.03f + i * 0.02f, size = 0.022f - i * 0.0014f;
                image.Layer((x, y) => Alpha(Hex("#9c7c52"), Cover(Ellipse(x, y, fx, fy, size, size * 0.45f), 0.01f) * 0.55f));
            }

            // Schaumkante
            image.Layer((x, y) =>
            {
                float d = Mathf.Abs(y - shore(x));
                float foam = Cover(d - 0.012f, 0.02f) * Step(0.35f, 0.62f, Fbm(x * 38f, y * 55f + time, 3));
                float second = Cover(Mathf.Abs(y - shore(x) - 0.06f) - 0.004f, 0.012f) * Step(0.45f, 0.7f, Fbm(x * 25f + 4f, y * 40f - time, 3));
                return Alpha(Hex("#f7fbf8"), Mathf.Max(foam, second * 0.8f));
            });

            // Sonnenschirm mit Schatten
            image.Layer((x, y) => Alpha(Hex("#7d6440"), Cover(Ellipse(x, y, 0.34f, 0.12f, 0.19f, 0.038f), 0.03f) * 0.55f));
            image.Layer((x, y) => Alpha(Hex("#6b5138"), Cover(Capsule(x, y, 0.3f, 0.12f, 0.33f, 0.45f, 0.007f), image.pixel * 1.5f)));
            image.Layer((x, y) =>
            {
                float d = Mathf.Max(Ellipse(x, y, 0.335f, 0.41f, 0.2f, 0.12f), 0.41f - y - 0.012f * Mathf.Abs(Mathf.Sin((x - 0.335f) * 47f)));
                bool red = Mathf.Repeat(Mathf.Atan2(x - 0.335f, y - 0.36f) * 4.2f, 2f) < 1f;
                var cloth = (red ? Hex("#c0392f") : Hex("#f0e6d2")) * (0.65f + 0.5f * Round(x, y, 0.335f, 0.41f, 0.2f, 0.12f));
                return Alpha(cloth, Cover(d, image.pixel * 1.5f));
            });

            // Zwei Personen, eine winkt an der Kamera vorbei.
            void Person(float cx, float ground, float s, Color shirt, Color trousers, bool waving)
            {
                Color skin = Hex("#b98260"), hair = Hex("#33241a");
                void Part(Color color, System.Func<float, float, float> shape)
                {
                    image.Layer((x, y) =>
                    {
                        float lx = (x - cx) / s, ly = (y - ground) / s;
                        if (Mathf.Abs(lx) > 0.2f || ly < -0.08f || ly > 0.5f) return Color.clear;
                        float light = 0.8f + Mathf.Clamp(lx * 4f, -0.25f, 0.35f) + (Fbm(x * 70f, y * 70f, 2) - 0.5f) * 0.25f;
                        return Alpha(color * light, Cover(shape(lx, ly) * s, image.pixel * 1.6f));
                    });
                }
                image.Layer((x, y) => Alpha(Hex("#7d6440"), Cover(Ellipse(x, y, cx - 0.09f * s, ground - 0.008f, 0.14f * s, 0.018f * s), 0.02f) * 0.5f));
                Part(trousers, (x, y) => Mathf.Min(Capsule(x, y, -0.028f, 0.012f, -0.018f, 0.17f, 0.019f), Capsule(x, y, 0.032f, 0.012f, 0.018f, 0.17f, 0.019f)));
                Part(shirt, (x, y) => Capsule(x, y, 0, 0.18f, 0, 0.29f, 0.043f));
                Part(skin, (x, y) => waving
                    ? Mathf.Min(Capsule(x, y, -0.036f, 0.29f, -0.062f, 0.19f, 0.012f),
                        Mathf.Min(Capsule(x, y, 0.036f, 0.29f, 0.095f, 0.33f, 0.012f), Capsule(x, y, 0.095f, 0.33f, 0.115f, 0.41f, 0.011f)))
                    : Mathf.Min(Capsule(x, y, -0.036f, 0.29f, -0.058f, 0.18f, 0.012f), Capsule(x, y, 0.036f, 0.29f, 0.056f, 0.18f, 0.012f)));
                Part(skin, (x, y) => Ellipse(x, y, 0.004f, 0.365f, 0.03f, 0.036f));
                Part(hair, (x, y) => Mathf.Max(Ellipse(x, y, 0, 0.375f, 0.034f, 0.038f), 0.368f - y - x * 0.6f));
            }
            Person(1.12f, 0.15f, 0.82f, Hex("#34466b"), Hex("#2b2b33"), true);
            Person(1.23f, 0.145f, 0.68f, Hex("#9a3f52"), Hex("#c9bda4"), false);
        }

        // ================= Hund =================

        static void Dog(Image image)
        {
            // Unscharfer Garten
            image.Layer((x, y) =>
            {
                float leaves = Fbm(x * 3.2f, y * 3.2f, 3);
                var garden = Color.Lerp(Hex("#24401f"), Hex("#8fae58"), Step(0.3f, 0.75f, leaves));
                garden = Color.Lerp(garden, Hex("#cfe0e6"), Step(0.72f, 1f, y + (Fbm(x * 2f, y * 2f) - 0.5f) * 0.3f));
                return Alpha(garden, 1);
            });
            var random = new System.Random(4);
            for (int i = 0; i < 60; i++)
            {
                float cx = (float)random.NextDouble() * 1.6f, cy = 0.45f + (float)random.NextDouble() * 0.55f;
                float r = 0.015f + (float)random.NextDouble() * 0.035f;
                var tone = random.Next(5) == 0 ? Hex("#f4efc4") : Hex("#a9c96a");
                image.Layer((x, y) => Mathf.Abs(x - cx) > r * 2 || Mathf.Abs(y - cy) > r * 2 ? Color.clear
                    : Alpha(tone, Cover(Ellipse(x, y, cx, cy, r, r), r * 0.9f) * 0.3f));
            }

            // Rasen
            image.Layer((x, y) =>
            {
                var lawn = Color.Lerp(Hex("#2f4a1d"), Hex("#7f9a3e"), Fbm(x * 14f, y * 30f));
                return Alpha(lawn, Step(0.42f, 0.3f, y));
            });
            for (int i = 0; i < 2600; i++)
            {
                float gx = (float)random.NextDouble() * 1.6f, gy = (float)random.NextDouble() * 0.33f;
                float len = 0.012f + (1f - gy / 0.33f) * 0.035f;
                image.Stroke(gx, gy, gx + ((float)random.NextDouble() - 0.5f) * len, gy + len,
                    Color.Lerp(Hex("#33501f"), Hex("#b4c862"), (float)random.NextDouble()), 0.8f);
            }
            image.Layer((x, y) => Alpha(Hex("#16240f"), Cover(Ellipse(x, y, 0.82f, 0.13f, 0.34f, 0.05f), 0.08f) * 0.7f));

            Color coat = Hex("#b9793b"), dark = Hex("#7a4a22"), cream = Hex("#ecd3a4");

            // Fellteil: ausgefranste Kante, Strähnen und Volumen.
            void Fur(Color color, float cx, float cy, float rx, float ry, float angle = 0)
            {
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                image.Layer((x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy > (rx + ry) * (rx + ry)) return Color.clear;
                    float lx = cx + dx * cos + dy * sin, ly = cy - dx * sin + dy * cos;
                    float d = Ellipse(lx, ly, cx, cy, rx, ry) + (Fbm(x * 55f, y * 55f, 3) - 0.5f) * 0.035f;
                    float strands = Fbm(x * 90f + (y - cy) * 25f, y * 28f, 3);
                    float light = 0.42f + Round(lx, ly, cx, cy, rx, ry) * 0.8f + (strands - 0.5f) * 0.8f;
                    return Alpha(color * light, Cover(d, image.pixel * 4f));
                });
            }

            Fur(coat, 1.05f, 0.19f, 0.13f, 0.035f, 0.5f);             // Rute
            Fur(coat, 0.83f, 0.3f, 0.19f, 0.2f);                      // Rumpf
            Fur(coat, 0.67f, 0.19f, 0.1f, 0.095f);                    // Hinterläufe
            Fur(coat, 0.99f, 0.19f, 0.1f, 0.095f);
            Fur(cream, 0.83f, 0.32f, 0.105f, 0.15f);                  // Brust
            foreach (float px in new[] { 0.755f, 0.905f })
            {
                Fur(coat, px, 0.22f, 0.05f, 0.13f);
                Fur(cream, px, 0.11f, 0.062f, 0.042f);                // Pfoten
            }
            Fur(coat, 0.83f, 0.6f, 0.17f, 0.16f);                     // Kopf
            Fur(dark, 0.665f, 0.58f, 0.062f, 0.135f, -0.35f);         // Ohren
            Fur(dark, 0.995f, 0.58f, 0.062f, 0.135f, 0.35f);
            Fur(cream, 0.83f, 0.545f, 0.095f, 0.078f);                // Schnauze
            Fur(cream, 0.83f, 0.66f, 0.022f, 0.075f);                 // Blesse

            void Dot(Color color, float cx, float cy, float rx, float ry, float soft, float alpha = 1) =>
                image.Layer((x, y) => Mathf.Abs(x - cx) > rx + soft || Mathf.Abs(y - cy) > ry + soft ? Color.clear
                    : Alpha(color, Cover(Ellipse(x, y, cx, cy, rx, ry), soft) * alpha));

            foreach (float ex in new[] { 0.763f, 0.897f })
            {
                Dot(dark, ex, 0.635f, 0.03f, 0.027f, 0.02f, 0.8f);
                Dot(Hex("#140b07"), ex, 0.633f, 0.02f, 0.021f, image.pixel * 2);
                Dot(Color.white, ex - 0.007f, 0.641f, 0.0055f, 0.0055f, image.pixel * 2);
            }
            Dot(Hex("#171010"), 0.83f, 0.572f, 0.037f, 0.026f, image.pixel * 2);
            Dot(Hex("#6c5a55"), 0.82f, 0.582f, 0.012f, 0.006f, 0.01f);
            image.Layer((x, y) => Alpha(Hex("#3a2218"),
                Cover(Mathf.Min(Capsule(x, y, 0.83f, 0.55f, 0.83f, 0.525f, 0.003f),
                    Mathf.Min(Capsule(x, y, 0.83f, 0.525f, 0.797f, 0.508f, 0.003f), Capsule(x, y, 0.83f, 0.525f, 0.863f, 0.508f, 0.003f))),
                    image.pixel * 2)));
            Dot(Hex("#d9697a"), 0.832f, 0.492f, 0.026f, 0.03f, image.pixel * 3);

            // Roter Ball
            image.Layer((x, y) => Alpha(Hex("#c4332b") * (0.35f + Round(x, y, 0.36f, 0.14f, 0.085f, 0.085f)),
                Cover(Ellipse(x, y, 0.36f, 0.14f, 0.085f, 0.085f), image.pixel * 2)));
            Dot(Color.white, 0.335f, 0.17f, 0.014f, 0.011f, 0.012f, 0.8f);

            for (int i = 0; i < 500; i++)
            {
                float gx = (float)random.NextDouble() * 1.6f, gy = (float)random.NextDouble() * 0.07f;
                image.Stroke(gx, gy, gx + ((float)random.NextDouble() - 0.5f) * 0.04f, gy + 0.05f,
                    Color.Lerp(Hex("#3d5c24"), Hex("#c6d874"), (float)random.NextDouble()), 0.9f);
            }
        }

        // ================= Geburtstag =================

        static void Birthday(Image image)
        {
            image.Layer((x, y) =>
            {
                var room = Color.Lerp(Hex("#2a1a14"), Hex("#6b4a36"), Step(0.2f, 1f, y));
                room *= 0.85f + 0.3f * Fbm(x * 4f, y * 4f);
                if (Mathf.Repeat(x * 11f, 1f) < 0.07f) room *= 0.9f;
                return Alpha(room, 1);
            });

            // Lichterkette im Hintergrund
            var random = new System.Random(12);
            for (int i = 0; i < 18; i++)
            {
                float cx = i * 0.095f + 0.02f, cy = 0.91f - Mathf.Abs(Mathf.Sin(i * 0.55f)) * 0.08f;
                float r = 0.022f + (float)random.NextDouble() * 0.012f;
                var tone = i % 3 == 0 ? Hex("#ffd28a") : i % 3 == 1 ? Hex("#ff9d6a") : Hex("#fff0c4");
                image.Layer((x, y) => Mathf.Abs(x - cx) > r * 3 || Mathf.Abs(y - cy) > r * 3 ? Color.clear
                    : Alpha(tone, Cover(Ellipse(x, y, cx, cy, r, r), r * 0.8f) * 0.7f));
            }

            // Oma, leicht unscharf hinter dem Kuchen
            const float soft = 0.014f;
            void Blob(Color color, float cx, float cy, float rx, float ry, float volume = 0.6f, float edge = soft)
            {
                image.Layer((x, y) =>
                {
                    if (Mathf.Abs(x - cx) > rx + edge || Mathf.Abs(y - cy) > ry + edge) return Color.clear;
                    float light = 1f - volume * 0.6f + Round(x, y, cx, cy, rx, ry) * volume;
                    light += (Fbm(x * 45f, y * 45f, 3) - 0.5f) * 0.22f;
                    return Alpha(color * light, Cover(Ellipse(x, y, cx, cy, rx, ry), edge));
                });
            }

            Color skin = Hex("#d9a283"), hair = Hex("#d8d4cf"), cardigan = Hex("#54706a");
            Blob(cardigan, 0.82f, 0.25f, 0.38f, 0.33f);
            Blob(Hex("#e9e2d4"), 0.82f, 0.51f, 0.09f, 0.075f);
            Blob(skin, 0.82f, 0.56f, 0.06f, 0.075f);
            for (int i = 0; i < 26; i++)
            {
                float a = Mathf.Lerp(-0.5f, Mathf.PI + 0.5f, i / 25f);
                Blob(hair, 0.82f + Mathf.Cos(a) * 0.14f, 0.7f + Mathf.Sin(a) * 0.14f, 0.052f, 0.052f, 0.55f);
            }
            Blob(skin, 0.82f, 0.685f, 0.125f, 0.15f);
            Blob(Hex("#d98676"), 0.755f, 0.655f, 0.03f, 0.022f, 0.3f, 0.04f);
            Blob(Hex("#d98676"), 0.885f, 0.655f, 0.03f, 0.022f, 0.3f, 0.04f);
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.Lerp(0.35f, Mathf.PI - 0.35f, i / 13f);
                Blob(hair, 0.82f + Mathf.Cos(a) * 0.105f, 0.72f + Mathf.Sin(a) * 0.098f, 0.04f, 0.034f, 0.5f);
            }
            // Lachende Augen, Brille, Mund
            image.Layer((x, y) =>
            {
                float d = 1;
                foreach (float ex in new[] { 0.775f, 0.865f })
                {
                    d = Mathf.Min(d, Mathf.Max(Mathf.Abs(Ellipse(x, y, ex, 0.695f, 0.021f, 0.013f)) - 0.003f, 0.698f - y));
                    d = Mathf.Min(d, Mathf.Abs(Ellipse(x, y, ex, 0.7f, 0.04f, 0.034f)) - 0.0028f);
                }
                d = Mathf.Min(d, Capsule(x, y, 0.813f, 0.708f, 0.827f, 0.708f, 0.0028f));
                d = Mathf.Min(d, Mathf.Max(Mathf.Abs(Ellipse(x, y, 0.82f, 0.645f, 0.042f, 0.028f)) - 0.004f, y - 0.637f));
                return Alpha(Hex("#4a2a22"), Cover(d, 0.006f));
            });
            Blob(Hex("#c98a70"), 0.82f, 0.665f, 0.014f, 0.022f, 0.8f, 0.012f);

            // Tisch mit Tischdecke
            image.Layer((x, y) =>
            {
                float folds = Fbm(x * 7f, y * 2f);
                var cloth = Color.Lerp(Hex("#b9ab94"), Hex("#efe4cc"), folds);
                if (y > 0.215f) cloth *= 1.08f;
                return Alpha(cloth, Cover(y - 0.235f - Mathf.Sin(x * 3f) * 0.004f, image.pixel * 2));
            });

            // Kuchen
            const float cakeX = 0.8f, top = 0.36f;
            image.Layer((x, y) => Alpha(Hex("#7d705c"), Cover(Ellipse(x, y, cakeX, 0.17f, 0.33f, 0.05f), 0.04f) * 0.7f));
            image.Layer((x, y) => Alpha(Hex("#e8e6e2"), Cover(Ellipse(x, y, cakeX, 0.18f, 0.31f, 0.055f), image.pixel * 2)));
            image.Layer((x, y) =>
            {
                float side = Mathf.Max(Mathf.Abs(x - cakeX) - 0.25f, Mathf.Max(y - top, 0.2f - y));
                float d = Mathf.Min(side, Ellipse(x, y, cakeX, 0.2f, 0.25f, 0.045f));
                float u = Mathf.Clamp((x - cakeX) / 0.25f, -1, 1);
                var icing = Hex("#e9a6a0");
                float drip = top - 0.035f - Mathf.Pow(Mathf.PerlinNoise(x * 34f, 1f), 3f) * 0.12f;
                if (y > drip - 0.045f * u * u) icing = Hex("#f8ecdc");
                if (Mathf.Abs(y - 0.265f + u * u * 0.04f) < 0.012f) icing = Hex("#7b3e34");
                float light = 0.55f + Mathf.Sqrt(1 - u * u) * 0.5f - u * 0.12f + (Fbm(x * 60f, y * 60f) - 0.5f) * 0.18f;
                return Alpha(icing * light, Cover(d, image.pixel * 1.5f));
            });
            image.Layer((x, y) => Alpha(Hex("#fbf1e2") * (0.93f + Fbm(x * 22f, y * 60f) * 0.14f),
                Cover(Ellipse(x, y, cakeX, top, 0.25f, 0.052f), image.pixel * 1.5f)));
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f;
                Blob(Hex("#b0283a"), cakeX + Mathf.Cos(a) * 0.205f, top + Mathf.Sin(a) * 0.038f, 0.019f, 0.017f, 0.9f, image.pixel * 2);
            }

            // Sieben Kerzen
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + 0.4f;
                float cx = cakeX + Mathf.Cos(a) * 0.14f, cy = top + Mathf.Sin(a) * 0.026f;
                var wax = i % 2 == 0 ? Hex("#8fb8d8") : Hex("#f0d27a");
                image.Layer((x, y) => Mathf.Abs(x - cx) > 0.03f || y < cy - 0.02f || y > cy + 0.12f ? Color.clear
                    : Alpha(wax * (Mathf.Repeat((y + x * 1.5f) * 45f, 1f) < 0.5f ? 1f : 0.8f),
                        Cover(Capsule(x, y, cx, cy, cx, cy + 0.085f, 0.009f), image.pixel * 1.5f)));
                image.Layer((x, y) =>
                {
                    float dx = x - cx, dy = y - cy - 0.115f;
                    float glow = Mathf.Exp(-Mathf.Sqrt(dx * dx + dy * dy) * 17f);
                    var c = Color.Lerp(Hex("#ffa53a"), Hex("#fff6cf"), Cover(Ellipse(x, y, cx, cy + 0.108f, 0.006f, 0.012f), 0.008f));
                    float flame = Cover(Ellipse(x, y, cx, cy + 0.115f, 0.012f * Mathf.Clamp01(1f - dy * 22f), 0.027f), 0.006f);
                    return Alpha(c, Mathf.Max(flame, glow * 0.45f));
                });
            }

            // Warmes Kerzenlicht über allem
            image.Layer((x, y) =>
            {
                float d = Mathf.Sqrt((x - cakeX) * (x - cakeX) + (y - 0.45f) * (y - 0.45f));
                return Alpha(Hex("#ffb45c"), Mathf.Exp(-d * 2.6f) * 0.16f);
            });
        }
    }
}
