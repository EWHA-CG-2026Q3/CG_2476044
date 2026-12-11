using System.Collections.Generic;
using UnityEngine;

// 이글루 메시: 반구를 벽돌 칸으로 나눠 쌓고, 안쪽 벽과 입구 터널을 붙여 만듦
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_Igloo : MonoBehaviour
{
    [Range(3, 10)] public int rings = 5;
    [Range(6, 24)] public int segments = 12;
    public float radius = 2.4f;
    public float blockInset = 0.04f;
    public float wallThickness = 0.3f;
    public float doorWidth = 1f;
    [Range(1, 3)] public int doorRings = 2;
    public float tunnelLength = 1.4f;
    public float tunnelThickness = 0.25f;
    [Range(4, 16)] public int archSegments = 8;

    Mesh mesh;
    List<Vector3> verts;
    List<Vector2> uvs;
    List<int> tris;

    void OnEnable()
    {
        mesh = new Mesh { name = "Igloo" };
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Build();
    }

    void OnValidate()
    {
        if (mesh != null) Build();
    }

    // 위도 phi, 경도 th, 반지름 r인 구 위의 점
    static Vector3 Dome(float phi, float th, float r)
    {
        float c = Mathf.Cos(phi);
        return new Vector3(r * c * Mathf.Cos(th), r * Mathf.Sin(phi), r * c * Mathf.Sin(th));
    }

    // 면마다 정점을 따로 두고, 바깥 방향을 보고 삼각형 순서를 맞춤
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0)
        {
            Vector3 temp = b;
            b = d;
            d = temp;
            Vector2 tempUv = ub;
            ub = ud;
            ud = tempUv;
        }
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
    }

    void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0)
        {
            Vector3 temp = b;
            b = c;
            c = temp;
            Vector2 tempUv = ub;
            ub = uc;
            uc = tempUv;
        }
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        uvs.Add(ua); uvs.Add(ub); uvs.Add(uc);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

    // 벽돌 한 칸: 튀어나온 앞면 하나와 줄눈 쪽으로 꺾이는 옆면 네 개
    void Block(float p0, float p1, float t0, float t1)
    {
        float rb = radius - blockInset;
        Vector3 n = Dome((p0 + p1) / 2, (t0 + t1) / 2, 1);
        Vector3 b00 = Dome(p0, t0, rb), b01 = Dome(p0, t1, rb), b11 = Dome(p1, t1, rb), b10 = Dome(p1, t0, rb);
        Vector2 u00 = new Vector2(0, 0), u01 = new Vector2(1, 0), u11 = new Vector2(1, 1), u10 = new Vector2(0, 1);

        float dp = Mathf.Min(blockInset * 1.5f / radius, (p1 - p0) * 0.25f);
        float dt = Mathf.Min(blockInset * 1.5f / (radius * Mathf.Cos((p0 + p1) / 2)), (t1 - t0) * 0.25f);
        Vector3 f00 = Dome(p0 + dp, t0 + dt, radius), f01 = Dome(p0 + dp, t1 - dt, radius);
        Vector3 f11 = Dome(p1 - dp, t1 - dt, radius), f10 = Dome(p1 - dp, t0 + dt, radius);
        float border = 0.1f;
        Vector2 w00 = new Vector2(border, border), w01 = new Vector2(1 - border, border);
        Vector2 w11 = new Vector2(1 - border, 1 - border), w10 = new Vector2(border, 1 - border);

        Quad(f00, f01, f11, f10, w00, w01, w11, w10, n);
        Quad(b00, b01, f01, f00, u00, u01, w01, w00, n);
        Quad(b01, b11, f11, f01, u01, u11, w11, w01, n);
        Quad(b11, b10, f10, f11, u11, u10, w10, w11, n);
        Quad(b10, b00, f00, f10, u10, u00, w00, w10, n);
    }

    void Shell(float r, bool inward, int doorRows, float band, float doorA, float doorB)
    {
        int count = segments * 2;
        float sign = inward ? -1 : 1;
        // 바깥 받침 껍질은 벽돌 텍스처 가장자리의 줄눈 부분만 쓰도록 UV를 좁게 잡음
        float lo = inward ? 0f : 0.02f, hi = inward ? 1f : 0.06f;
        Vector2 u00 = new Vector2(lo, lo), u01 = new Vector2(hi, lo), u11 = new Vector2(hi, hi), u10 = new Vector2(lo, hi);
        for (int i = 0; i <= rings; i++)
        {
            float p0 = i * band, p1 = p0 + band;
            float a = i < doorRows ? doorA : 0, b = i < doorRows ? doorB : 2 * Mathf.PI;
            for (int j = 0; j < count; j++)
            {
                float t0 = Mathf.Lerp(a, b, (float)j / count), t1 = Mathf.Lerp(a, b, (float)(j + 1) / count);
                if (i == rings)
                {
                    Vector3 nt = Dome((p0 + Mathf.PI / 2) / 2, (t0 + t1) / 2, sign);
                    Tri(Dome(p0, t0, r), Dome(p0, t1, r), new Vector3(0, r, 0), u00, u01, new Vector2((lo + hi) / 2, hi), nt);
                    continue;
                }
                Vector3 n = Dome((p0 + p1) / 2, (t0 + t1) / 2, sign);
                Quad(Dome(p0, t0, r), Dome(p0, t1, r), Dome(p1, t1, r), Dome(p1, t0, r), u00, u01, u11, u10, n);
            }
        }
    }

    // 터널 단면: 바닥 양끝과 그 사이의 아치 (x = 가로, y = 높이)
    Vector2[] Profile(float w, float wallHeight, float h)
    {
        var p = new Vector2[archSegments + 3];
        p[0] = new Vector2(w, 0);
        for (int k = 0; k <= archSegments; k++)
        {
            float a = Mathf.PI * k / archSegments;
            p[k + 1] = new Vector2(w * Mathf.Cos(a), wallHeight + (h - wallHeight) * Mathf.Sin(a));
        }
        p[archSegments + 2] = new Vector2(-w, 0);
        return p;
    }

    // 입구 터널: 아치 단면을 -z 방향으로 늘여 바깥 면, 안쪽 면, 끝 테두리를 만듦
    void Tunnel(float holeTop, float holeHalf, float rin)
    {
        float thick = tunnelThickness;
        float wallHeight = holeTop * 0.55f;
        float wi = holeHalf * 0.9f;
        Vector2[] outer = Profile(wi + thick, wallHeight, holeTop + thick), inner = Profile(wi, wallHeight, holeTop);
        float zEnd = -(radius + tunnelLength);
        float ho = holeTop + thick;
        float zStart = -Mathf.Sqrt(Mathf.Max(0.04f, rin * rin - ho * ho)) + 0.1f;
        int rows = Mathf.RoundToInt((zStart - zEnd) / 0.6f);
        Vector2 u00 = new Vector2(0, 0), u01 = new Vector2(1, 0), u11 = new Vector2(1, 1), u10 = new Vector2(0, 1);

        for (int k = 0; k < outer.Length - 1; k++)
        {
            Vector2 mid = (outer[k] + outer[k + 1]) / 2;
            Vector3 n = new Vector3(mid.x, mid.y - Mathf.Min(mid.y, wallHeight), 0);
            Vector2 o0 = outer[k], o1 = outer[k + 1], i0 = inner[k], i1 = inner[k + 1];
            for (int row = 0; row < rows; row++)
            {
                float z0 = Mathf.Lerp(zEnd, zStart, (float)row / rows), z1 = Mathf.Lerp(zEnd, zStart, (float)(row + 1) / rows);
                Quad(new Vector3(o0.x, o0.y, z0), new Vector3(o1.x, o1.y, z0), new Vector3(o1.x, o1.y, z1), new Vector3(o0.x, o0.y, z1),
                    u00, u01, u11, u10, n);
                Quad(new Vector3(i0.x, i0.y, z0), new Vector3(i1.x, i1.y, z0), new Vector3(i1.x, i1.y, z1), new Vector3(i0.x, i0.y, z1),
                    u00, u01, u11, u10, -n);
            }
            Quad(new Vector3(o0.x, o0.y, zEnd), new Vector3(o1.x, o1.y, zEnd), new Vector3(i1.x, i1.y, zEnd), new Vector3(i0.x, i0.y, zEnd),
                u00, u01, new Vector2(1, 0.25f), new Vector2(0, 0.25f), Vector3.back);
        }
    }

    void Build()
    {
        verts = new List<Vector3>();
        uvs = new List<Vector2>();
        tris = new List<int>();

        int doorRows = Mathf.Min(doorRings, rings - 1);
        float band = Mathf.PI / 2 / (rings + 0.5f);
        float halfDoor = Mathf.Asin(Mathf.Clamp(doorWidth / 2 / radius, 0.05f, 0.9f));
        float doorA = -Mathf.PI / 2 + halfDoor, doorB = -Mathf.PI / 2 + 2 * Mathf.PI - halfDoor;
        float full = 2 * Mathf.PI / segments;

        for (int i = 0; i < rings; i++)
        {
            float p0 = i * band, p1 = p0 + band;
            bool odd = i % 2 == 1;
            if (i < doorRows)
            {
                int count = Mathf.RoundToInt(segments * (doorB - doorA) / (2 * Mathf.PI));
                float w = (doorB - doorA) / count;
                if (!odd)
                {
                    for (int j = 0; j < count; j++) Block(p0, p1, doorA + j * w, doorA + (j + 1) * w);
                }
                else
                {
                    Block(p0, p1, doorA, doorA + w / 2);
                    for (int j = 0; j < count - 1; j++) Block(p0, p1, doorA + (j + 0.5f) * w, doorA + (j + 1.5f) * w);
                    Block(p0, p1, doorB - w / 2, doorB);
                }
            }
            else
            {
                float off = odd ? full / 2 : 0;
                for (int j = 0; j < segments; j++) Block(p0, p1, off + j * full, off + (j + 1) * full);
            }
        }

        float rb = radius - blockInset;
        float capPhi = band * rings;
        float capOff = rings % 2 == 1 ? full / 2 : 0;
        for (int j = 0; j < segments; j++)
        {
            float t0 = capOff + j * full, t1 = t0 + full;
            Tri(Dome(capPhi, t0, rb), Dome(capPhi, t1, rb), new Vector3(0, radius, 0),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1), Dome((capPhi + Mathf.PI / 2) / 2, (t0 + t1) / 2, 1));
        }

        // 벽돌 틈으로 안이 비치지 않게 바로 밑에 한 겹, 그리고 안쪽 벽
        float rm = rb * Mathf.Cos(Mathf.PI / segments) - 0.01f;
        float rin = Mathf.Min(radius - wallThickness, rm - 0.1f);
        Shell(rm, false, doorRows, band, doorA, doorB);
        Shell(rin, true, doorRows, band, doorA, doorB);

        Tunnel(radius * Mathf.Sin(doorRows * band), radius * Mathf.Sin(halfDoor), rin);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
    }
}
