using UnityEngine;
using UnityEngine.Splines;

// 위치 스플라인과 시선 스플라인을 같은 t로 따라감
[ExecuteAlways]
public class Final_CameraRail : MonoBehaviour
{
    public SplineContainer path;
    public SplineContainer lookPath;
    public float duration = 50f;
    [Range(0f, 1f)] public float preview;

    void LateUpdate()
    {
        if (path == null || lookPath == null) return;

        float t = Application.isPlaying ? Mathf.Repeat(Time.time / duration, 1f) : preview;
        Vector3 p = path.EvaluatePosition(t);
        Vector3 look = lookPath.EvaluatePosition(t);
        transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p, Vector3.up));
    }
}
