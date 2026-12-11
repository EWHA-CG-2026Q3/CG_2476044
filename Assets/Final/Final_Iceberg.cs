using System.Collections.Generic;
using UnityEngine;

// 빙산 메시: 층마다 다각형 고리를 쌓고, 이웃한 두 층의 고리를 삼각형으로 이어 만듦
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_Iceberg : MonoBehaviour
{
    [Range(3, 16)] public int layers = 7;
    [Range(5, 16)] public int sides = 9;
    public float height = 8f;
    public float radius = 4f;
    public int seed = 1;
    public float jagged = 0.35f;
    // 탁상형, 쐐기형, 돔형, 봉우리형, 쌍봉(드라이독)형
    public enum Form { Tabular, Wedge, Dome, Pinnacle, Twin }
    public Form form = Form.Tabular;

    Mesh mesh;

    void OnEnable()
    {
        mesh = new Mesh { name = "Iceberg" };
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Build();
    }

    void OnValidate()
    {
        if (mesh != null) Build();
    }

    // 삼각형마다 정점을 따로 둬서 얼음 결정처럼 각지게
    static void Tri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

    // 바닥 위치마다 꼭대기 높이 비율
    static float Shape(Form f, float x, float z, Vector2 dir)
    {
        float t = x * dir.x + z * dir.y;
        switch (f)
        {
            // 평평한 윗면, dir 쪽 끝만 한 단 낮게 꺾임
            case Form.Tabular: return 1f - 0.05f * t - 0.2f * Mathf.Clamp01((t - 0.3f) * 5);
            // dir 반대쪽은 낮고 dir 쪽으로 갈수록 높아지는 비탈
            case Form.Wedge: return Mathf.Lerp(0.22f, 1f, Mathf.Clamp01((t + 1) * 0.5f));
            // 중심을 dir 쪽으로 조금 옮긴 둥근 언덕
            case Form.Dome:
                float dx = x - 0.3f * dir.x, dz = z - 0.3f * dir.y;
                return 0.42f + 0.58f * Mathf.Sqrt(Mathf.Max(0, 1 - (dx * dx + dz * dz) / 1.6f));
            // 큰 봉우리 하나와 반대쪽의 절반 높이 봉우리
            case Form.Pinnacle: return 0.35f + 0.65f * Mathf.Max(Bump(x, z, dir * 0.4f, 0.75f), 0.5f * Bump(x, z, -dir * 0.35f, 0.7f)) - 0.06f * t;
            // 쌍봉형: 비슷한 높이의 봉우리 둘 사이가 움푹 파임
            default: return 0.3f + 0.7f * Mathf.Max(Bump(x, z, dir * 0.55f, 0.6f), 0.8f * Bump(x, z, -dir * 0.5f, 0.55f));
        }
    }

    // 점 c에서 멀어질수록 낮아지는 봉우리 하나
    static float Bump(float x, float z, Vector2 c, float w)
    {
        float d = Mathf.Sqrt((x - c.x) * (x - c.x) + (z - c.y) * (z - c.y));
        return Mathf.Clamp01((1 - d / w) * 2.2f);
    }

    void Build()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();

        var rng = new System.Random(seed);
        float dirA = (float)rng.NextDouble() * Mathf.PI * 2;
        var dir = new Vector2(Mathf.Cos(dirA), Mathf.Sin(dirA));

        // 탁상형은 한쪽으로 더 길쭉하게
        float aspect;
        if (form == Form.Tabular) aspect = 1.2f + 0.4f * (float)rng.NextDouble();
        else aspect = 1f + 0.2f * (float)rng.NextDouble();

        // 벽 꼭대기에서 바닥보다 얼마나 좁아지는지
        float taper;
        switch (form)
        {
            case Form.Tabular: taper = 0.95f; break;
            case Form.Dome: taper = 0.8f; break;
            case Form.Pinnacle: taper = 0.62f; break;
            default: taper = 0.88f; break;
        }
        var lean = new Vector3(dir.x, 0, dir.y) * radius * 0.08f;

        var sideR = new float[sides];
        for (int k = 0; k < sides; k++) sideR[k] = 1 + jagged * ((float)rng.NextDouble() * 2 - 1);

        // 앞쪽 고리는 벽, 나머지는 윗면
        int top = layers >= 5 ? layers / 2 - 1 : 1;
        int wall = layers - top;
        var p = new Vector3[layers, sides];
        for (int i = 0; i < layers; i++)
        {
            float strata = 1 + 0.05f * ((float)rng.NextDouble() * 2 - 1);
            for (int k = 0; k < sides; k++)
            {
                float a = 2 * Mathf.PI * k / sides;
                float cx = Mathf.Cos(a) * sideR[k], cz = Mathf.Sin(a) * sideR[k];
                float jit = 1 + 0.08f * jagged * ((float)rng.NextDouble() * 2 - 1);
                float s, y, g = 1;
                if (i == 0)
                {
                    // 땅속에 묻히는 바닥
                    g = 0;
                    s = 1.18f * jit;
                    y = -0.5f - 0.2f * (float)rng.NextDouble();
                }
                else if (i == 1)
                {
                    // 밑동: 땅 바로 위에서 조금 들어감
                    if (wall == 2) g = 1;
                    else g = 0.07f;
                    s = 1.06f * jit;
                    y = height * Shape(form, cx * taper, cz * taper, dir) * g;
                }
                else if (i < wall)
                {
                    // 벽: 위로 갈수록 taper만큼 좁아짐
                    g = Mathf.Lerp(0.07f, 1f, (i - 1f) / (wall - 2));
                    s = Mathf.Lerp(1f, taper, g) * strata * jit;
                    y = height * Shape(form, cx * taper, cz * taper, dir) * g;
                }
                else
                {
                    // 윗면: 안쪽 고리일수록 작아짐
                    s = taper * (1 - (float)(i - wall + 1) / (top + 1)) * jit;
                    y = height * (Shape(form, cx * s, cz * s, dir) + 0.04f * jagged * ((float)rng.NextDouble() * 2 - 1));
                }
                p[i, k] = lean * g + new Vector3(cx * s * aspect * radius, y, cz * s * radius);
            }
        }
        Vector3 tip = lean + new Vector3(0, height * Shape(form, 0, 0, dir), 0);

        for (int i = 0; i < layers - 1; i++)
        {
            for (int k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                Vector3 a = p[i, k], b = p[i, k1], d = p[i + 1, k], e = p[i + 1, k1];
                Tri(verts, tris, a, d, e);
                Tri(verts, tris, a, e, b);
            }
        }
        for (int k = 0; k < sides; k++)
        {
            int k1 = (k + 1) % sides;
            Tri(verts, tris, p[layers - 1, k], tip, p[layers - 1, k1]);
        }

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
