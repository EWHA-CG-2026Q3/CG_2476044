using UnityEngine;

// 눈 언덕 곡면: 3차 Bezier 패치를 patches × patches개 이어 붙여 넓은 지형을 만듦
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_SnowTerrain : MonoBehaviour
{
    [Range(2, 8)] public int patches = 8;
    [Range(4, 16)] public int resolution = 10;
    public float size = 240f;
    public float duneHeight = 22f;
    public float flatRadius = 40f;
    public float riseRadius = 58f;
    public int seed = 7;

    Mesh mesh;
    float[,] ctrl;

    void OnEnable()
    {
        mesh = new Mesh { name = "SnowTerrain" };
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Build();
    }

    void OnValidate()
    {
        if (mesh != null) Build();
    }

    void BuildControl()
    {
        int n = 3 * patches + 1;
        ctrl = new float[n, n];
        float off = seed * 10f;
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                float x = -size / 2 + size * i / (n - 1);
                float z = -size / 2 + size * j / (n - 1);
                float h = Mathf.PerlinNoise(x / size * 5 + off, z / size * 5 + off * 0.7f)
                        + 0.4f * Mathf.PerlinNoise(x / size * 11 - off, z / size * 11 + off);
                float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(flatRadius, riseRadius, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))));
                ctrl[i, j] = h * duneHeight * mask;
            }
        }
        // 패치 경계의 제어점을 양옆 제어점의 중점으로 두면 이음매에서 기울기가 이어짐
        for (int j = 0; j < n; j++)
            for (int i = 3; i < n - 1; i += 3)
                ctrl[i, j] = (ctrl[i - 1, j] + ctrl[i + 1, j]) * 0.5f;
        for (int i = 0; i < n; i++)
            for (int j = 3; j < n - 1; j += 3)
                ctrl[i, j] = (ctrl[i, j - 1] + ctrl[i, j + 1]) * 0.5f;
    }

    static void Bernstein(float u, float[] b)
    {
        float m = 1 - u;
        b[0] = m * m * m;
        b[1] = 3 * u * m * m;
        b[2] = 3 * u * u * m;
        b[3] = u * u * u;
    }

    // s, t는 지형 전체를 0~1로 본 좌표
    float Evaluate(float s, float t)
    {
        float fs = s * patches, ft = t * patches;
        int ps = Mathf.Min((int)fs, patches - 1), pt = Mathf.Min((int)ft, patches - 1);
        var bu = new float[4];
        var bv = new float[4];
        Bernstein(fs - ps, bu);
        Bernstein(ft - pt, bv);
        float y = 0;
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
                y += bu[a] * bv[b] * ctrl[3 * ps + a, 3 * pt + b];
        return y;
    }

    void Build()
    {
        BuildControl();

        int n = patches * resolution;
        int row = n + 1;
        var verts = new Vector3[row * row];
        for (int j = 0; j <= n; j++)
        {
            for (int i = 0; i <= n; i++)
            {
                float s = (float)i / n, t = (float)j / n;
                float x = (s - 0.5f) * size, z = (t - 0.5f) * size;
                verts[j * row + i] = new Vector3(x, Evaluate(s, t), z);
            }
        }

        var tris = new int[n * n * 6];
        int c = 0;
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++)
            {
                int a = j * row + i, b = a + 1, d = a + row, e = d + 1;
                tris[c++] = a; tris[c++] = d; tris[c++] = b;
                tris[c++] = b; tris[c++] = d; tris[c++] = e;
            }
        }

        mesh.Clear();
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
