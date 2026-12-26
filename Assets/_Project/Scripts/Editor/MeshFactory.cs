using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>Erzeugt und speichert die Formen der Wohnung. UVs liegen in Metern, damit Texturen gleich groß kacheln.</summary>
    public static class MeshFactory
    {
        const string Folder = "Assets/_Project/Art/Meshes";

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static int counter;

        public static void Reset()
        {
            Cache.Clear();
            counter = 0;
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder("Assets/_Project/Art", "Meshes");
        }

        static Mesh Store(string key, Func<Mesh> build)
        {
            if (Cache.TryGetValue(key, out var mesh)) return mesh;
            mesh = build();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            AssetDatabase.CreateAsset(mesh, $"{Folder}/m{counter++:000}.asset");
            return Cache[key] = mesh;
        }

        /// <summary>Legt ein anderswo erzeugtes Mesh mit ab.</summary>
        public static Mesh Save(Mesh mesh) => Store("fertig" + counter, () => mesh);

        // ---- Quader mit runden Kanten ----

        public static Mesh RoundedBox(Vector3 size, float radius, int segments = 3, int grid = 1, float wrinkle = 0)
        {
            var h = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            return Store($"box{size:F4}{radius:F4}{segments}{grid}{wrinkle:F3}", () =>
            {
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                var inner = h - Vector3.one * radius;

                var faces = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var n in faces)
                {
                    Vector3 u, v;
                    if (n == Vector3.up) { u = Vector3.right; v = Vector3.back; }
                    else if (n == Vector3.down) { u = Vector3.right; v = Vector3.forward; }
                    else { u = Vector3.Cross(Vector3.up, n); v = Vector3.up; }

                    float hn = Mathf.Abs(Vector3.Dot(h, n));
                    var us = Coordinates(Mathf.Abs(Vector3.Dot(h, u)), radius, segments, grid);
                    var vs = Coordinates(Mathf.Abs(Vector3.Dot(h, v)), radius, segments, grid);
                    int start = vertices.Count;

                    foreach (float b in vs)
                    foreach (float a in us)
                    {
                        var p = n * hn + u * a + v * b;
                        var q = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        var normal = (p - q).sqrMagnitude > 1e-10f ? (p - q).normalized : n;
                        var vertex = q + normal * radius;
                        if (wrinkle > 0)
                            vertex += normal * ((Mathf.PerlinNoise(vertex.x * 7f + 3f, vertex.z * 7f + vertex.y * 5f) - 0.5f) * wrinkle);
                        vertices.Add(vertex);
                        normals.Add(normal);
                        uvs.Add(new Vector2(a, b));
                    }

                    for (int y = 0; y < vs.Count - 1; y++)
                    for (int x = 0; x < us.Count - 1; x++)
                    {
                        int i = start + y * us.Count + x;
                        triangles.AddRange(new[] { i, i + 1, i + us.Count + 1, i, i + us.Count + 1, i + us.Count });
                    }
                }

                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                if (wrinkle > 0) mesh.RecalculateNormals();
                return mesh;
            });
        }

        static List<float> Coordinates(float half, float radius, int segments, int grid)
        {
            var list = new List<float>();
            for (int i = 0; i <= segments; i++)
                list.Add(-half + radius - radius * Mathf.Tan((segments - i) / (float)segments * Mathf.PI * 0.25f));
            for (int i = 1; i < grid; i++)
                list.Add(Mathf.Lerp(-half + radius, half - radius, i / (float)grid));
            for (int i = segments; i >= 0; i--)
                list.Add(half - radius + radius * Mathf.Tan((segments - i) / (float)segments * Mathf.PI * 0.25f));
            return list;
        }

        // ---- Flache Körper mit runden Ecken (Handy, Tasten, Gerätegehäuse) ----

        /// <summary>
        /// Von oben gesehen ein abgerundetes Rechteck; unten "bottom", oben "top" groß. Ursprung in der Mitte der
        /// Unterseite.
        /// </summary>
        public static Mesh Slab(Vector2 bottom, Vector2 top, float height, float radius, float bevel) =>
            Store($"slab{bottom:F4}{top:F4}{height:F4}{radius:F4}{bevel:F4}", () =>
            {
                const int corner = 6;
                Vector3[] Outline(Vector2 size, float inset, float y)
                {
                    var half = size * 0.5f - Vector2.one * inset;
                    float r = Mathf.Max(0.0002f, Mathf.Min(radius - inset, Mathf.Min(half.x, half.y)));
                    var points = new Vector3[4 * (corner + 1)];
                    int n = 0;
                    for (int q = 0; q < 4; q++)
                    {
                        float cx = (q == 0 || q == 3 ? 1 : -1) * (half.x - r);
                        float cz = (q < 2 ? 1 : -1) * (half.y - r);
                        for (int i = 0; i <= corner; i++)
                        {
                            float angle = (q + i / (float)corner) * Mathf.PI * 0.5f;
                            points[n++] = new Vector3(cx + Mathf.Cos(angle) * r, y, cz + Mathf.Sin(angle) * r);
                        }
                    }
                    return points;
                }

                var layers = new[]
                {
                    Outline(bottom, bevel, 0), Outline(bottom, 0, bevel), Outline(top, 0, height - bevel), Outline(top, bevel, height)
                };
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                int count = layers[0].Length;

                void Add(Vector3 p)
                {
                    vertices.Add(p);
                    uvs.Add(new Vector2(p.x, p.z + p.y));
                }

                // Jede Schicht mit eigenen Punkten, damit die Kanten lesbar bleiben.
                for (int band = 0; band < 3; band++)
                {
                    int start = vertices.Count;
                    for (int i = 0; i <= count; i++)
                    {
                        Add(layers[band][i % count]);
                        Add(layers[band + 1][i % count]);
                    }
                    for (int i = 0; i < count; i++)
                    {
                        int a = start + i * 2;
                        triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
                    }
                }
                foreach (bool upper in new[] { true, false })
                {
                    var ring = layers[upper ? 3 : 0];
                    int center = vertices.Count;
                    Add(new Vector3(0, ring[0].y, 0));
                    foreach (var p in ring) Add(p);
                    for (int i = 0; i < count; i++)
                    {
                        int a = center + 1 + i, b = center + 1 + (i + 1) % count;
                        triangles.AddRange(upper ? new[] { center, b, a } : new[] { center, a, b });
                    }
                }

                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            });

        // ---- Computermaus ----

        const float MouseLength = 0.118f;

        /// <summary>Punkt auf der Schale: t von hinten (0) nach vorn (1), angle von rechts (0) über oben nach links (Pi).</summary>
        public static Vector3 MousePoint(float t, float angle)
        {
            float round = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(2 * t - 1), 2.6f)), 0.45f);
            float width = 0.033f * round * (1 - 0.1f * Mathf.Sin(t * Mathf.PI * 1.6f));
            float height = Mathf.Lerp(0.036f, 0.022f, Mathf.SmoothStep(0, 1, (t - 0.35f) / 0.65f)) * Mathf.Pow(round, 0.7f);
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.7f) * width,
                Mathf.Pow(Mathf.Max(0, s), 0.8f) * height, (t - 0.5f) * MouseLength);
        }

        public static Mesh Mouse() => Store("maus", () =>
        {
            const int along = 40, around = 32;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= along; i++)
            for (int k = 0; k <= around; k++)
            {
                float t = i / (float)along;
                vertices.Add(MousePoint(t, k / (float)around * Mathf.PI));
                uvs.Add(new Vector2(k / (float)around, t));
            }
            int ring = around + 1;
            for (int i = 0; i < along; i++)
            for (int k = 0; k < around; k++)
            {
                int a = i * ring + k;
                triangles.AddRange(new[] { a, a + 1, a + ring + 1, a, a + ring + 1, a + ring });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        });

        // ---- Rotationskörper (Tasse, Lampenschirm, Rohr ...) ----

        /// <summary>profile: x = Radius, y = Höhe, von außen unten nach oben (und innen wieder hinab).</summary>
        public static Mesh Lathe(string key, Vector2[] profile, int segments = 32) => Store("lathe" + key, () =>
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // Jedes Profilstück bekommt eigene Punkte, damit Ränder scharf bleiben.
            for (int p = 0; p < profile.Length - 1; p++)
            {
                int start = vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s / (float)segments * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    for (int e = 0; e < 2; e++)
                    {
                        var point = profile[p + e];
                        vertices.Add(direction * point.x + Vector3.up * point.y);
                        uvs.Add(new Vector2(s / (float)segments, point.y));
                    }
                }
                for (int s = 0; s < segments; s++)
                {
                    int i = start + s * 2;
                    triangles.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        });

        // ---- Schläuche und Kabel ----

        public static Mesh Tube(Vector3[] path, float radius, int sides = 8)
        {
            var key = "tube" + radius;
            foreach (var p in path) key += p.ToString("F3");
            return Store(key, () =>
            {
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                for (int i = 0; i < path.Length; i++)
                {
                    var tangent = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var rotation = Quaternion.LookRotation(tangent, Mathf.Abs(tangent.y) > 0.95f ? Vector3.forward : Vector3.up);
                    for (int s = 0; s <= sides; s++)
                    {
                        float angle = s / (float)sides * Mathf.PI * 2f;
                        var normal = rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                        vertices.Add(path[i] + normal * radius);
                        normals.Add(normal);
                        uvs.Add(new Vector2(s / (float)sides, i * 0.05f));
                    }
                }
                int ring = sides + 1;
                for (int i = 0; i < path.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * ring + s;
                    triangles.AddRange(new[] { a, a + 1, a + ring + 1, a, a + ring + 1, a + ring });
                }
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                return mesh;
            });
        }

        /// <summary>Weiche Kurve durch Start, zwei Stützpunkte und Ende.</summary>
        public static Vector3[] Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int steps = 24)
        {
            var points = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, s = 1 - t;
                points[i] = a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + d * (t * t * t);
            }
            return points;
        }

        // ---- Hängender Stoff ----

        /// <summary>
        /// Übereinander liegende Ellipsen (y = Höhe, x = Versatz seitlich, z = halbe Tiefe, w = halbe Breite), mit Falten.
        /// Breite läuft entlang Z, Tiefe entlang X.
        /// </summary>
        public static Mesh Loft(string key, Vector4[] rings, float wrinkle, int segments = 40) => Store("loft" + key, () =>
        {
            const int steps = 5;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            int count = (rings.Length - 1) * steps + 1;
            for (int i = 0; i < count; i++)
            {
                int k = Mathf.Min(i / steps, rings.Length - 2);
                var ring = Vector4.Lerp(rings[k], rings[k + 1], (i - k * steps) / (float)steps);
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s / (float)segments * Mathf.PI * 2f;
                    float fold = 1f + wrinkle * (Mathf.Sin(angle * 7f + ring.y * 5f) * 0.6f +
                        (Mathf.PerlinNoise((s % segments) * 0.23f, ring.y * 9f) - 0.5f));
                    vertices.Add(new Vector3(ring.x + Mathf.Cos(angle) * ring.z * fold, ring.y,
                        Mathf.Sin(angle) * ring.w * fold));
                    uvs.Add(new Vector2(s / (float)segments, ring.y));
                }
            }
            int width = segments + 1;
            for (int i = 0; i < count - 1; i++)
            for (int s = 0; s < segments; s++)
            {
                int a = i * width + s;
                triangles.AddRange(new[] { a, a + width, a + width + 1, a, a + width + 1, a + 1 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        });

        // ---- Vorhang ----

        public static Mesh Curtain(float width, float height, int folds, float depth, int seed) =>
            Store($"curtain{width}{height}{folds}{depth}{seed}", () =>
            {
                const int columns = 64, rows = 12;
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = x / (float)columns, v = y / (float)rows;
                    float phase = u * folds * Mathf.PI * 2f + Mathf.PerlinNoise(u * 4f + seed, v * 2f) * 2.2f;
                    float amount = depth * Mathf.Lerp(1f, 0.55f, v); // oben an der Stange enger
                    vertices.Add(new Vector3((u - 0.5f) * width * Mathf.Lerp(1.06f, 0.94f, v), v * height,
                        Mathf.Sin(phase) * amount));
                    uvs.Add(new Vector2(u * width * 1.6f, v * height));
                }
                int front = vertices.Count;
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int i = y * (columns + 1) + x;
                    triangles.AddRange(new[] { i, i + columns + 1, i + columns + 2, i, i + columns + 2, i + 1 });
                }
                // Rückseite
                for (int i = 0; i < front; i++)
                {
                    vertices.Add(vertices[i]);
                    uvs.Add(uvs[i]);
                }
                int count = triangles.Count;
                for (int i = 0; i < count; i += 3)
                    triangles.AddRange(new[] { triangles[i] + front, triangles[i + 2] + front, triangles[i + 1] + front });

                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            });
    }
}
