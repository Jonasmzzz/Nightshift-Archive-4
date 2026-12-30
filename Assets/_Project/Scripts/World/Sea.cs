using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Die offene See (Ende 2): ein Gitter, dessen Höhen jedes Bild aus drei Wellen berechnet werden.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Sea : MonoBehaviour
    {
        public int cells = 90;
        public float size = 280f, height = 0.55f;

        Mesh mesh;
        Vector3[] points;
        MeshRenderer view;

        void Awake()
        {
            view = GetComponent<MeshRenderer>();
            points = new Vector3[(cells + 1) * (cells + 1)];
            var uv = new Vector2[points.Length];
            var triangles = new int[cells * cells * 6];
            float step = size / cells;
            for (int z = 0, i = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++, i++)
                {
                    points[i] = new Vector3(x * step - size * 0.5f, 0, z * step - size * 0.5f);
                    uv[i] = new Vector2(x * step, z * step) / 9f;
                }
            for (int z = 0, t = 0; z < cells; z++)
                for (int x = 0; x < cells; x++, t += 6)
                {
                    int a = z * (cells + 1) + x, b = a + cells + 1;
                    triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = a + 1;
                    triangles[t + 3] = a + 1; triangles[t + 4] = b; triangles[t + 5] = b + 1;
                }
            mesh = new Mesh { name = "See", vertices = points, uv = uv, triangles = triangles };
            mesh.MarkDynamic();
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, height * 6f, size));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        /// <summary>Wellenhöhe an einer Stelle, auch für alles, was darauf schwimmt.</summary>
        public static float Wave(float x, float z, float t) =>
            Mathf.Sin(x * 0.11f + t * 0.9f) + 0.6f * Mathf.Sin(z * 0.19f - t * 1.3f) + 0.35f * Mathf.Sin((x + z) * 0.43f + t * 2.1f);

        void Update()
        {
            if (!view.isVisible) return;
            float t = Time.time;
            for (int i = 0; i < points.Length; i++)
                points[i].y = Wave(points[i].x, points[i].z, t) * height;
            mesh.vertices = points;
            mesh.RecalculateNormals();
        }

        void OnDestroy() => Destroy(mesh);
    }
}
