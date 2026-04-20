using UnityEngine;
using System.Collections.Generic;

public static class MeshGen
{
    public static Mesh[] GenerateBuildingMeshes(List<RoadBlock> blocks, System.Func<RoadBlock, float> getHeight)
    {
        List<Mesh> meshes = new List<Mesh>();

        foreach (var block in blocks)
        {
            float height = getHeight(block);
            Mesh mesh = BuildMesh(block.vertices, height);
            meshes.Add(mesh);
        }

        return meshes.ToArray();
    }

    public static Mesh BuildMesh(Vector2[] verts2D, float height)
    {
        Mesh mesh = new Mesh();

        int n = verts2D.Length;

        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        // ========= 1. 底面 =========
        int baseStart = vertices.Count;

        for (int i = 0; i < n; i++)
            vertices.Add(new Vector3(verts2D[i].x, 0, verts2D[i].y));

        List<int> baseTris = Triangulate(verts2D);

        // 底面要反向（朝下）
        for (int i = 0; i < baseTris.Count; i += 3)
        {
            triangles.Add(baseStart + baseTris[i]);
            triangles.Add(baseStart + baseTris[i + 1]);
            triangles.Add(baseStart + baseTris[i + 2]);
        }

        // ========= 2. 顶面 =========
        int topStart = vertices.Count;

        for (int i = 0; i < n; i++)
            vertices.Add(new Vector3(verts2D[i].x, height, verts2D[i].y));

        // 顶面正常顺序
        for (int i = 0; i < baseTris.Count; i += 3)
        {
            triangles.Add(topStart + baseTris[i]);
            triangles.Add(topStart + baseTris[i + 2]);
            triangles.Add(topStart + baseTris[i + 1]);
        }

        // ========= 3. 侧面 =========
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;

            Vector3 v0 = new Vector3(verts2D[i].x, 0, verts2D[i].y);
            Vector3 v1 = new Vector3(verts2D[next].x, 0, verts2D[next].y);
            Vector3 v2 = new Vector3(verts2D[next].x, height, verts2D[next].y);
            Vector3 v3 = new Vector3(verts2D[i].x, height, verts2D[i].y);

            int idx = vertices.Count;

            vertices.Add(v0);
            vertices.Add(v1);
            vertices.Add(v2);
            vertices.Add(v3);

            // 两个三角形
            triangles.Add(idx + 0);
            triangles.Add(idx + 2);
            triangles.Add(idx + 1);

            triangles.Add(idx + 0);
            triangles.Add(idx + 3);
            triangles.Add(idx + 2);
        }

        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();

        return mesh;
    }
    static List<int> Triangulate(Vector2[] verts)
    {
        List<int> indices = new List<int>();

        List<int> V = new List<int>();
        for (int i = 0; i < verts.Length; i++) V.Add(i);

        int guard = 0;

        while (V.Count > 3 && guard < 10000)
        {
            guard++;

            bool earFound = false;

            for (int i = 0; i < V.Count; i++)
            {
                int prev = V[(i - 1 + V.Count) % V.Count];
                int curr = V[i];
                int next = V[(i + 1) % V.Count];

                if (IsEar(verts, prev, curr, next, V))
                {
                    indices.Add(prev);
                    indices.Add(curr);
                    indices.Add(next);

                    V.RemoveAt(i);
                    earFound = true;
                    break;
                }
            }

            if (!earFound) break;
        }

        if (V.Count == 3)
        {
            indices.Add(V[0]);
            indices.Add(V[1]);
            indices.Add(V[2]);
        }

        return indices;
    }
    static bool IsEar(Vector2[] verts, int i0, int i1, int i2, List<int> V)
    {
        Vector2 a = verts[i0];
        Vector2 b = verts[i1];
        Vector2 c = verts[i2];

        // 必须是凸的
        if (Cross(b - a, c - b) <= 0) return false;

        // 内部不能有点
        foreach (int vi in V)
        {
            if (vi == i0 || vi == i1 || vi == i2) continue;
            if (PointInTriangle(verts[vi], a, b, c)) return false;
        }

        return true;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float c1 = Cross(b - a, p - a);
        float c2 = Cross(c - b, p - b);
        float c3 = Cross(a - c, p - c);

        return (c1 >= 0 && c2 >= 0 && c3 >= 0);
    }
}