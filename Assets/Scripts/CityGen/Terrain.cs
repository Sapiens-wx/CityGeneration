using UnityEngine;

public class Terrain : Singleton<Terrain>
{
    public float noiseScale = 0.01f;
    public float noiseAmp = 10f;
    public float noiseAmpDamp = 0.5f;
    public int noiseIteration = 4;
    public int meshVertices = 128;
    public int lowPolyMeshVertices = 32;
    public Material mat;

    public float SampleHeight(Vector3 worldPos) {
        return SampleHeight(new Vector2(worldPos.x, worldPos.z));
    }
    public float SampleHeight(Vector2 pos) {
        float h = 0f, amp = noiseAmp, freq = noiseScale;
        for (int i = 0; i < noiseIteration; i++)
        {
            float n = Mathf.PerlinNoise(pos.x * freq, pos.y * freq) * 2f - 1f;
            h += n * amp;
            amp *= noiseAmpDamp;
            freq *= 2f;
        }
        return h;
    }

    Mesh GenerateMesh(int numVertices)
    {
        var bounds = RoadGen.Inst.bounds;
        int n = numVertices;
        int vc = n * n;
        int tc = (n - 1) * (n - 1) * 6;

        Vector3[] verts = new Vector3[vc];
        Vector2[] uvs = new Vector2[vc];
        int[] tris = new int[tc];

        float minX = bounds.min.x, maxX = bounds.max.x;
        float minZ = bounds.min.z, maxZ = bounds.max.z;
        float dx = (maxX - minX) / (n - 1);
        float dz = (maxZ - minZ) / (n - 1);

        int vi = 0, ti = 0;

        for (int z = 0; z < n; z++)
        {
            float wz = minZ + dz * z;
            for (int x = 0; x < n; x++, vi++)
            {
                float wx = minX + dx * x;
                float h = SampleHeight(new Vector2(wx, wz));
                verts[vi] = new Vector3(wx, h, wz);
                uvs[vi] = new Vector2((float)x / (n - 1), (float)z / (n - 1));

                if (x < n - 1 && z < n - 1)
                {
                    int a = vi;
                    int b = vi + n;
                    int c = vi + 1;
                    int d = vi + n + 1;

                    tris[ti++] = a;
                    tris[ti++] = b;
                    tris[ti++] = c;

                    tris[ti++] = c;
                    tris[ti++] = b;
                    tris[ti++] = d;
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.indexFormat = vc > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        return mesh;
    }

    [ContextMenu("GenerateTerrain")]
    public GameObject GeneratePlane()
    {
        GameObject oldTerrain=GameObject.Find("terrain");
        if(oldTerrain) DestroyImmediate(oldTerrain);
        Mesh mesh=GenerateMesh(meshVertices);
        Mesh lowPolyMesh=GenerateMesh(lowPolyMeshVertices);
        GameObject go=new GameObject("terrain");
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        go.AddComponent<MeshCollider>().sharedMesh=lowPolyMesh;
        return go;
    }
}