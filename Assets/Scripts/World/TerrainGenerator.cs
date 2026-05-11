using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshCollider))]
public class TerrainGenerator : MonoBehaviour
{
    [Header("Terrain Size")]
    public int   width       = 256;
    public int   depth       = 256;
    public float tileSize    = 1f;

    [Header("Height")]
    public float heightScale  = 30f;
    public float noiseScale   = 0.015f;
    public int   octaves      = 5;
    public float persistence  = 0.5f;
    public float lacunarity   = 2.0f;
    public int   seed         = 42;

    [Header("Cliff / Biome")]
    public float cliffThreshold = 0.65f;
    public Gradient heightGradient;

    MeshFilter   _mf;
    MeshCollider _mc;

    void Awake()
    {
        _mf = GetComponent<MeshFilter>();
        _mc = GetComponent<MeshCollider>();
    }

    void Start() => Generate();

    public void Generate()
    {
        Mesh mesh = BuildMesh();
        _mf.mesh  = mesh;
        _mc.sharedMesh = mesh;
    }

    Mesh BuildMesh()
    {
        int vw = width + 1;
        int vd = depth + 1;
        Vector3[] verts  = new Vector3[vw * vd];
        Vector2[] uvs    = new Vector2[vw * vd];
        Color[]   colors = new Color[vw * vd];

        float[,] heights = GenerateHeightmap();

        for (int z = 0; z < vd; z++)
        for (int x = 0; x < vw; x++)
        {
            int i   = z * vw + x;
            float h = heights[Mathf.Min(x, width - 1), Mathf.Min(z, depth - 1)];
            verts[i]  = new Vector3(x * tileSize, h * heightScale, z * tileSize);
            uvs[i]    = new Vector2((float)x / width, (float)z / depth);
            colors[i] = heightGradient != null ? heightGradient.Evaluate(h) : Color.green;
        }

        int quadCount = width * depth;
        int[] tris = new int[quadCount * 6];
        int t = 0;
        for (int z = 0; z < depth; z++)
        for (int x = 0; x < width; x++)
        {
            int bl = z * vw + x;
            int br = bl + 1;
            int tl = bl + vw;
            int tr = tl + 1;
            tris[t++] = bl; tris[t++] = tl; tris[t++] = tr;
            tris[t++] = bl; tris[t++] = tr; tris[t++] = br;
        }

        var mesh = new Mesh { name = "Terrain" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.uv        = uvs;
        mesh.colors    = colors;
        mesh.RecalculateNormals();
        return mesh;
    }

    float[,] GenerateHeightmap()
    {
        float[,] map = new float[width, depth];
        var rng      = new System.Random(seed);
        Vector2[] offsets = new Vector2[octaves];
        for (int i = 0; i < octaves; i++)
            offsets[i] = new Vector2(rng.Next(-100000, 100000), rng.Next(-100000, 100000));

        float maxVal = float.MinValue;
        float minVal = float.MaxValue;

        for (int z = 0; z < depth; z++)
        for (int x = 0; x < width; x++)
        {
            float amp   = 1, freq = 1, value = 0;
            for (int o = 0; o < octaves; o++)
            {
                float sx = (x * noiseScale * freq) + offsets[o].x;
                float sz = (z * noiseScale * freq) + offsets[o].y;
                value += Mathf.PerlinNoise(sx, sz) * amp;
                amp  *= persistence;
                freq *= lacunarity;
            }
            map[x, z] = value;
            if (value > maxVal) maxVal = value;
            if (value < minVal) minVal = value;
        }

        // Normalize
        for (int z = 0; z < depth; z++)
        for (int x = 0; x < width; x++)
            map[x, z] = Mathf.InverseLerp(minVal, maxVal, map[x, z]);

        return map;
    }

    public float SampleHeight(float wx, float wz)
    {
        int x = Mathf.Clamp((int)(wx / tileSize), 0, width - 1);
        int z = Mathf.Clamp((int)(wz / tileSize), 0, depth - 1);
        // Approximate from mesh — in production query NavMesh or store heightmap
        if (_mf.mesh == null) return 0;
        int vw = width + 1;
        return _mf.mesh.vertices[z * vw + x].y;
    }
}
