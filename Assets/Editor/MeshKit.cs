using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Собирает модели из простых форм. Развёртка в метрах: один повтор текстуры на uvScale метров.
public class MeshKit
{
    public const string Folder = "Assets/Art/Models/Generated";

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<List<int>> submeshes = new List<List<int>> { new List<int>() };
    private int submesh;

    public Matrix4x4 Matrix = Matrix4x4.identity;
    public float UvScale = 1f;

    public MeshKit Sub(int index)
    {
        while (submeshes.Count <= index) submeshes.Add(new List<int>());
        submesh = index;
        return this;
    }

    // Грань всегда разворачивается наружу от точки inside
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);
        if (normal.sqrMagnitude < 1e-10f) normal = Vector3.Cross(c - a, d - a);
        if (Vector3.Dot(normal, (a + b + c + d) / 4f - inside) < 0f) (b, d) = (d, b);

        Vector3 u = d - a;
        if (u.sqrMagnitude < 1e-8f) u = c - b;
        u.Normalize();
        Vector3 v = Vector3.Cross(normal, u).normalized;
        if (Vector3.Dot(v, b - a) < 0f) v = -v;

        int start = vertices.Count;
        foreach (Vector3 p in new[] { a, b, c, d })
        {
            vertices.Add(Matrix.MultiplyPoint3x4(p));
            uvs.Add(new Vector2(Vector3.Dot(p - a, u), Vector3.Dot(p - a, v)) / UvScale);
        }
        submeshes[submesh].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, Vector3 uAxis = default, Vector3 vAxis = default)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - inside) < 0f) (b, c) = (c, b);
        Vector3 u = (c - a).normalized;
        Vector3 v = Vector3.Cross(Vector3.Cross(b - a, c - a), u).normalized;
        int start = vertices.Count;
        foreach (Vector3 p in new[] { a, b, c })
        {
            vertices.Add(Matrix.MultiplyPoint3x4(p));
            uvs.Add((uAxis != default
                ? new Vector2(Vector3.Dot(p, uAxis), Vector3.Dot(p, vAxis))
                : new Vector2(Vector3.Dot(p - a, u), Vector3.Dot(p - a, v))) / UvScale);
        }
        submeshes[submesh].AddRange(new[] { start, start + 1, start + 2 });
    }

    public void Box(Vector3 center, Vector3 size) =>
        Taper(center - Vector3.up * size.y / 2f, size, 0f, 0f, 0f);

    // Коробка со скосами: верх уже низа на side с боков, front спереди, back сзади
    public void Taper(Vector3 bottom, Vector3 size, float side, float front, float back)
    {
        float x = size.x / 2f, z = size.z / 2f, h = size.y;
        Vector3[] p =
        {
            new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z),
            new Vector3(-x + side, h, -z + back), new Vector3(x - side, h, -z + back),
            new Vector3(x - side, h, z - front), new Vector3(-x + side, h, z - front)
        };
        for (int i = 0; i < 8; i++) p[i] += bottom;
        Vector3 inside = bottom + Vector3.up * h / 2f;
        Quad(p[0], p[3], p[2], p[1], inside);
        Quad(p[4], p[7], p[6], p[5], inside);
        Quad(p[0], p[4], p[5], p[1], inside);
        Quad(p[1], p[5], p[6], p[2], inside);
        Quad(p[2], p[6], p[7], p[3], inside);
        Quad(p[3], p[7], p[4], p[0], inside);
    }

    // axis - направление, start - центр основания
    public void Cylinder(Vector3 start, Vector3 axis, float length, float radius1, float radius2, int sides)
    {
        axis.Normalize();
        Vector3 right = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
        Vector3 up = Vector3.Cross(right, axis);
        Vector3 end = start + axis * length;
        Vector3 inside = (start + end) / 2f;

        for (int i = 0; i < sides; i++)
        {
            float a1 = Mathf.PI * 2f * i / sides, a2 = Mathf.PI * 2f * (i + 1) / sides;
            Vector3 d1 = right * Mathf.Cos(a1) + up * Mathf.Sin(a1);
            Vector3 d2 = right * Mathf.Cos(a2) + up * Mathf.Sin(a2);
            if (radius2 > 0.001f)
            {
                Quad(start + d1 * radius1, end + d1 * radius2, end + d2 * radius2, start + d2 * radius1, inside);
                Tri(end, end + d1 * radius2, end + d2 * radius2, inside, right, up);
            }
            else
            {
                Tri(start + d1 * radius1, end, start + d2 * radius1, inside);
            }
            Tri(start, start + d1 * radius1, start + d2 * radius1, inside, right, up);
        }
    }

    // Двускатная крыша, конёк вдоль Z
    public void Gable(Vector3 bottom, float width, float height, float length)
    {
        float x = width / 2f, z = length / 2f;
        Vector3 a = bottom + new Vector3(-x, 0f, -z), b = bottom + new Vector3(x, 0f, -z);
        Vector3 c = bottom + new Vector3(x, 0f, z), d = bottom + new Vector3(-x, 0f, z);
        Vector3 r1 = bottom + new Vector3(0f, height, -z), r2 = bottom + new Vector3(0f, height, z);
        Vector3 inside = bottom + Vector3.up * height * 0.3f;
        Quad(a, r1, r2, d, inside);
        Quad(b, r1, r2, c, inside);
        Tri(a, r1, b, inside);
        Tri(d, r2, c, inside);
        Quad(a, b, c, d, inside);
    }

    // Неровный шар: камни и кроны
    public void Blob(Vector3 center, Vector3 radius, float roughness, int seed)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        List<Vector3> p = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        Vector3 Point(Vector3 dir)
        {
            dir.Normalize();
            float n = Mathf.PerlinNoise(dir.x * 1.7f + seed * 7.3f + 50f, dir.y * 1.7f + dir.z * 2.3f + 50f) - 0.5f;
            return center + Vector3.Scale(dir, radius) * (1f + n * 2f * roughness);
        }

        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = p[f[i]].normalized, b = p[f[i + 1]].normalized, c = p[f[i + 2]].normalized;
            Vector3 ab = a + b, bc = b + c, ca = c + a;
            Tri(Point(a), Point(ab), Point(ca), center);
            Tri(Point(ab), Point(b), Point(bc), center);
            Tri(Point(ca), Point(bc), Point(c), center);
            Tri(Point(ab), Point(bc), Point(ca), center);
        }
    }

    // Гусеница: лента вокруг катков. V идёт вдоль ленты, верх - вперёд
    public void TrackLoop(float width, float height, float length, float thickness)
    {
        float r = height / 2f, straight = length / 2f - r;
        List<Vector2> path = new List<Vector2>(); // x - вдоль танка, y - высота
        const int arc = 8;
        for (int i = 0; i <= arc; i++)
        {
            float a = Mathf.PI / 2f - Mathf.PI * i / arc;
            path.Add(new Vector2(straight + Mathf.Cos(a) * r, r + Mathf.Sin(a) * r));
        }
        for (int i = 0; i <= arc; i++)
        {
            float a = -Mathf.PI / 2f - Mathf.PI * i / arc;
            path.Add(new Vector2(-straight + Mathf.Cos(a) * r, r + Mathf.Sin(a) * r));
        }

        float x = width / 2f, along = 0f;
        for (int i = 0; i < path.Count; i++)
        {
            Vector2 p1 = path[i], p2 = path[(i + 1) % path.Count];
            float step = Vector2.Distance(p1, p2);
            Vector2 i1 = Inner(p1), i2 = Inner(p2);
            float v1 = along, v2 = along + step;

            Strip(P(-x, p1), P(x, p1), P(x, p2), P(-x, p2), v1, v2, OutDir(p1, p2));
            Strip(P(-x, i1), P(x, i1), P(x, i2), P(-x, i2), v1, v2, -OutDir(p1, p2));
            Strip(P(-x, p1), P(-x, i1), P(-x, i2), P(-x, p2), v1, v2, Vector3.left);
            Strip(P(x, p1), P(x, i1), P(x, i2), P(x, p2), v1, v2, Vector3.right);
            along = v2;
        }

        Vector2 Inner(Vector2 p)
        {
            Vector2 center = new Vector2(Mathf.Clamp(p.x, -straight, straight), r);
            return p + (center - p).normalized * thickness;
        }
        Vector3 P(float px, Vector2 p) => new Vector3(px, p.y, p.x);
        Vector3 OutDir(Vector2 p1, Vector2 p2)
        {
            Vector2 mid = (p1 + p2) / 2f;
            Vector2 dir = mid - new Vector2(Mathf.Clamp(mid.x, -straight, straight), r);
            return new Vector3(0f, dir.y, dir.x);
        }
    }

    private void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float v1, float v2, Vector3 outward)
    {
        int start = vertices.Count;
        Vector3[] points = { a, b, c, d };
        Vector2[] uv = { new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v2), new Vector2(0f, v2) };
        for (int i = 0; i < 4; i++)
        {
            vertices.Add(Matrix.MultiplyPoint3x4(points[i]));
            uvs.Add(uv[i]);
        }
        bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) > 0f;
        submeshes[submesh].AddRange(front
            ? new[] { start, start + 1, start + 2, start, start + 2, start + 3 }
            : new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
    }

    // Сохраняет модель в проект. Если такая уже есть, обновляет её, и ссылки не ломаются
    public Mesh Save(string name)
    {
        Mesh mesh = new Mesh { name = name };
        if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = submeshes.Count;
        for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        Directory.CreateDirectory(Folder);
        string path = Folder + "/" + name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }
}
