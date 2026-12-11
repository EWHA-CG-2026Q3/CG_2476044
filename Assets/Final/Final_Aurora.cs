using UnityEngine;

// 오로라: GL.QUADS로 커튼 띠를 그리고, 아래는 lowColor, 위는 highColor로 정점마다 색을 줌
[ExecuteAlways]
public class Final_Aurora : MonoBehaviour
{
    public Material material;
    [Range(1, 6)] public int ribbons = 3;
    [Range(8, 128)] public int segments = 48;
    public float width = 260f;
    public float height = 55f;
    public float speed = 0.25f;
    public float spacing = 28f;
    public Color lowColor = new Color(0.2f, 1f, 0.55f, 0.9f);
    public Color highColor = new Color(0.65f, 0.25f, 1f, 0f);

    void OnRenderObject()
    {
        if (material == null) return;
        float t = (Application.isPlaying ? Time.time : 0f) * speed;

        material.SetPass(0);
        GL.PushMatrix();
        GL.MultMatrix(transform.localToWorldMatrix);
        GL.Begin(GL.QUADS);
        for (int r = 0; r < ribbons; r++)
        {
            for (int k = 0; k < segments; k++)
            {
                float f0 = (float)k / segments, f1 = (float)(k + 1) / segments;
                Vector3 a = Foot(r, f0, t), b = Foot(r, f1, t);
                Color ca = Shade(r, f0, t), cb = Shade(r, f1, t);

                GL.Color(ca); GL.Vertex(a);
                GL.Color(cb); GL.Vertex(b);
                GL.Color(highColor); GL.Vertex(b + Top(r, f1, t));
                GL.Color(highColor); GL.Vertex(a + Top(r, f0, t));
            }
        }
        GL.End();
        GL.PopMatrix();
    }

    // 커튼 아래 가장자리: 큰 물결과 잔물결을 겹쳐 z와 y가 일렁임
    Vector3 Foot(int r, float f, float t)
    {
        float x = (f - 0.5f) * width;
        float p = r * 1.9f;
        float z = r * spacing
            + Mathf.Sin(f * 5.5f + t * 1.3f + p) * 14f
            + Mathf.Sin(f * 13f - t * 0.8f + p * 2f) * 5f;
        float y = Mathf.Sin(f * 3.2f + t * 0.7f + p) * 6f + Mathf.Sin(f * 9f + t * 1.9f) * 2f;
        return new Vector3(x, y, z);
    }

    // 커튼 위쪽 끝까지의 높이와 앞뒤 흔들림
    Vector3 Top(int r, float f, float t)
    {
        float h = height * (0.75f + 0.25f * Mathf.Sin(f * 7f + t + r));
        return new Vector3(0, h, Mathf.Sin(f * 4f + t * 0.5f + r) * 4f);
    }

    // 세로 줄무늬로 밝기를 바꾸고 양 끝은 흐리게
    Color Shade(int r, float f, float t)
    {
        float stripe = 0.55f + 0.45f * Mathf.Sin(f * 90f + t * 6f + r * 2.3f);
        float ends = Mathf.SmoothStep(0, 1, Mathf.Min(f, 1 - f) * 5f);
        Color c = lowColor;
        c.a = lowColor.a * stripe * ends;
        return c;
    }
}
