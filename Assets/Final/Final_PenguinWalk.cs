using UnityEngine;

// 걷는 펭귄: center 주위 원을 돌며 걸음에 맞춰 뒤뚱거림 (이동과 회전 행렬을 곱해 결합)
public class Final_PenguinWalk : MonoBehaviour
{
    public Vector3 center;
    public float radius = 5f;
    public float speed = 0.6f;
    public float phase;
    public float waddle = 12f;
    public float stride = 0.35f;
    public float bobHeight = 0.04f;

    void Update()
    {
        float dist = speed * Time.time;
        float orbit = dist / radius * Mathf.Rad2Deg + phase;
        float step = dist / stride * Mathf.PI;

        // 궤도를 돌면서 걸음에 맞춰 좌우로 기울고 들썩임
        Matrix4x4 m = Matrix4x4.Translate(center)
            * Matrix4x4.Rotate(Quaternion.Euler(0, orbit, 0))
            * Matrix4x4.Translate(new Vector3(radius, 0, 0))
            * Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0))
            * Matrix4x4.Rotate(Quaternion.Euler(0, 0, waddle * Mathf.Sin(step)))
            * Matrix4x4.Translate(new Vector3(0, bobHeight * Mathf.Abs(Mathf.Sin(step)), 0));

        transform.SetPositionAndRotation(m.GetPosition(), m.rotation);
    }
}
