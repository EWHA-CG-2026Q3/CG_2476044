using System.Collections.Generic;
using UnityEngine;

// 물고기 메시: 좌우로 납작한 타원 단면을 머리에서 꼬리 쪽으로 쌓고 지느러미를 붙여 만듦
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Final_Fish : MonoBehaviour
{
    [Range(4, 16)] public int segments = 8;
    [Range(6, 16)] public int sides = 8;
    public float length = 0.4f;

    Mesh mesh;
    List<Vector3> verts;
    List<int> tris;

    void OnEnable()
    {
        mesh = new Mesh { name = "Fish" };
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Build();
    }

    void OnValidate()
    {
        if (mesh != null) Build();
    }

    // 삼각형마다 정점을 따로 둬서 각지게
    void Tri(Vector3 a, Vector3 b, Vector3 c)
    {
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
    }

    // 지느러미는 얇은 판이라 앞뒤 두 면을 모두 그림
    void Fin(Vector3 a, Vector3 b, Vector3 c)
    {
        Tri(a, b, c);
        Tri(a, c, b);
    }

    // 몸 높이의 절반, 앞쪽 1/3쯤에서 가장 높음
    float Half(float t)
    {
        return 0.15f * length * Mathf.Sin(0.92f * Mathf.PI * Mathf.Pow(t, 0.75f));
    }

    void Build()
    {
        verts = new List<Vector3>();
        tris = new List<int>();

        // 몸통은 앞쪽 72%, 나머지는 꼬리지느러미
        float body = 0.72f * length;
        var p = new Vector3[segments, sides];
        for (int i = 0; i < segments; i++)
        {
            float t = (float)(i + 1) / segments;
            float h = Half(t);
            float z = length / 2 - body * t;
            for (int k = 0; k < sides; k++)
            {
                // k = 0이 등 꼭대기
                float a = Mathf.PI / 2 + 2 * Mathf.PI * k / sides;
                p[i, k] = new Vector3(0.55f * h * Mathf.Cos(a), h * Mathf.Sin(a), z);
            }
        }

        var nose = new Vector3(0, 0, length / 2);
        var tail = new Vector3(0, 0, length / 2 - body);
        for (int k = 0; k < sides; k++)
        {
            int k1 = (k + 1) % sides;
            Tri(nose, p[0, k], p[0, k1]);
            for (int i = 0; i < segments - 1; i++)
            {
                Tri(p[i, k], p[i + 1, k1], p[i, k1]);
                Tri(p[i, k], p[i + 1, k], p[i + 1, k1]);
            }
            Tri(tail, p[segments - 1, k1], p[segments - 1, k]);
        }

        // 꼬리지느러미
        float hEnd = Half(1);
        var top = new Vector3(0, hEnd, tail.z);
        var bottom = new Vector3(0, -hEnd, tail.z);
        var notch = new Vector3(0, 0, -0.4f * length);
        Fin(top, new Vector3(0, 0.17f * length, -length / 2), notch);
        Fin(top, notch, bottom);
        Fin(bottom, notch, new Vector3(0, -0.17f * length, -length / 2));

        // 등지느러미
        Vector3 front = p[segments / 3, 0], back = p[segments * 2 / 3, 0];
        Fin(front, back + new Vector3(0, 0.1f * length, -0.04f * length), back);

        // 뒷지느러미
        int belly = sides / 2;
        Vector3 finFront = p[segments * 2 / 3, belly], finBack = p[segments - 2, belly];
        Fin(finFront, finBack, finBack + new Vector3(0, -0.06f * length, -0.03f * length));

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
