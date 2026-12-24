using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Sammelt viele Formen je Material in einem einzigen Mesh. Für die Außenwelt mit hunderten
    /// Steinen, Fensterrahmen und Ästen. UVs liegen in Metern (Weltkoordinaten).
    /// </summary>
    public class GeometryBatch
    {
        class Part
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();

        Part Get(Material material)
        {
            if (!parts.TryGetValue(material, out var part)) parts[material] = part = new Part();
            return part;
        }

        /// <summary>Dreieck mit Vorderseite in Richtung der Normalen.</summary>
        static void Triangle(Part part, int a, int b, int c, Vector3 normal)
        {
            var v = part.vertices;
            bool front = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), normal) > 0;
            part.triangles.Add(a);
            part.triangles.Add(front ? b : c);
            part.triangles.Add(front ? c : b);
        }

        public void Face(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            var part = Get(material);
            var u = (b - a).normalized;
            var w = Vector3.Cross(normal, u).normalized;
            int start = part.vertices.Count;
            foreach (var p in new[] { a, b, c, d })
            {
                part.vertices.Add(p);
                part.normals.Add(normal);
                part.uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)));
            }
            Triangle(part, start, start + 1, start + 2, normal);
            Triangle(part, start, start + 2, start + 3, normal);
        }

        public void Box(Material material, Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var r = rotation ?? Quaternion.identity;
            var h = size * 0.5f;
            var x = r * Vector3.right * h.x;
            var y = r * Vector3.up * h.y;
            var z = r * Vector3.forward * h.z;

            void Side(Vector3 n, Vector3 u, Vector3 v) =>
                Face(material, center + n - u - v, center + n + u - v, center + n + u + v, center + n - u + v, n.normalized);

            Side(x, z, y);
            Side(-x, -z, y);
            Side(y, x, z);
            Side(-y, x, -z);
            Side(z, -x, y);
            Side(-z, x, y);
        }

        /// <summary>Kegelstumpf von a nach b, mit Deckeln.</summary>
        public void Cylinder(Material material, Vector3 a, Vector3 b, float radiusA, float radiusB, int sides = 8)
        {
            var part = Get(material);
            var axis = (b - a).normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var other = Vector3.Cross(axis, side);
            float length = (b - a).magnitude;

            int start = part.vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i / (float)sides * Mathf.PI * 2f;
                var n = side * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                part.vertices.Add(a + n * radiusA);
                part.vertices.Add(b + n * radiusB);
                part.normals.Add(n);
                part.normals.Add(n);
                part.uvs.Add(new Vector2(i / (float)sides, 0));
                part.uvs.Add(new Vector2(i / (float)sides, length));
            }
            for (int i = 0; i < sides; i++)
            {
                int k = start + i * 2;
                Triangle(part, k, k + 1, k + 3, part.normals[k]);
                Triangle(part, k, k + 3, k + 2, part.normals[k]);
            }

            void Cap(Vector3 center, float radius, Vector3 normal)
            {
                int first = part.vertices.Count;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i / (float)sides * Mathf.PI * 2f;
                    var p = center + (side * Mathf.Cos(angle) + other * Mathf.Sin(angle)) * radius;
                    part.vertices.Add(p);
                    part.normals.Add(normal);
                    part.uvs.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                }
                for (int i = 1; i < sides - 1; i++) Triangle(part, first, first + i, first + i + 1, normal);
            }
            Cap(a, radiusA, -axis);
            Cap(b, radiusB, axis);
        }

        /// <summary>
        /// Seitenprofil (x, y) entlang Z ausgezogen, Kanten um "bevel" gebrochen. Für Autos.
        /// </summary>
        public void Extrude(Material material, Vector2[] profile, Vector3 origin, float width, float bevel)
        {
            var middle = Vector2.zero;
            foreach (var p in profile) middle += p;
            middle /= profile.Length;

            var inset = profile.Select(p => p + (middle - p).normalized * bevel).ToArray();
            float half = width * 0.5f;
            Vector3 At(Vector2 p, float z) => origin + new Vector3(p.x, p.y, z);

            var triangles = Triangulate(inset);
            var part = Get(material);
            foreach (float s in new[] { -1f, 1f })
            {
                var normal = new Vector3(0, 0, s);
                int start = part.vertices.Count;
                foreach (var p in inset)
                {
                    part.vertices.Add(At(p, s * half));
                    part.normals.Add(normal);
                    part.uvs.Add(p);
                }
                for (int i = 0; i < triangles.Count; i += 3)
                    Triangle(part, start + triangles[i], start + triangles[i + 1], start + triangles[i + 2], normal);
            }

            for (int i = 0; i < profile.Length; i++)
            {
                int j = (i + 1) % profile.Length;
                var edge = profile[j] - profile[i];
                var outward = new Vector2(edge.y, -edge.x).normalized;
                if (Vector2.Dot(outward, (profile[i] + profile[j]) * 0.5f - middle) < 0) outward = -outward;
                Vector3 n = outward;

                Face(material, At(profile[i], -half + bevel), At(profile[j], -half + bevel),
                    At(profile[j], half - bevel), At(profile[i], half - bevel), n);
                foreach (float s in new[] { -1f, 1f })
                    Face(material, At(profile[i], s * (half - bevel)), At(profile[j], s * (half - bevel)),
                        At(inset[j], s * half), At(inset[i], s * half), (n + new Vector3(0, 0, s)).normalized);
            }
        }

        /// <summary>Ohrenschneiden für einfache Vielecke.</summary>
        static List<int> Triangulate(Vector2[] p)
        {
            float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
            var open = Enumerable.Range(0, p.Length).ToList();
            float area = 0;
            for (int i = 0; i < p.Length; i++) area += Cross(p[i], p[(i + 1) % p.Length]);
            if (area < 0) open.Reverse();

            var result = new List<int>();
            for (int guard = 0; open.Count > 2 && guard < 200; guard++)
            {
                for (int i = 0; i < open.Count; i++)
                {
                    int a = open[(i + open.Count - 1) % open.Count], b = open[i], c = open[(i + 1) % open.Count];
                    if (Cross(p[b] - p[a], p[c] - p[a]) <= 0) continue;
                    bool blocked = open.Any(q => q != a && q != b && q != c &&
                        Cross(p[b] - p[a], p[q] - p[a]) > 0 && Cross(p[c] - p[b], p[q] - p[b]) > 0 &&
                        Cross(p[a] - p[c], p[q] - p[c]) > 0);
                    if (blocked) continue;
                    result.AddRange(new[] { a, b, c });
                    open.RemoveAt(i);
                    break;
                }
            }
            return result;
        }

        /// <summary>Legt je Material ein Objekt mit dem gesammelten Mesh an.</summary>
        public void Build(Transform parent)
        {
            foreach (var pair in parts)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.vertices);
                mesh.SetNormals(pair.Value.normals);
                mesh.SetUVs(0, pair.Value.uvs);
                mesh.SetTriangles(pair.Value.triangles, 0);

                var go = new GameObject(pair.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Save(mesh);
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
