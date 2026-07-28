using UnityEngine;

[ExecuteAlways]
public class WorldRotationViewer : MonoBehaviour
{
    [Header("실시간 월드 회전값")]
    [Tooltip("이 수치는 읽기 전용입니다.")]
    public Vector3 worldRotation;

    [Header("디버그 옵션")]
    public bool printToConsole = false;

    void Update()
    {
        worldRotation = transform.eulerAngles;

        if (printToConsole && Application.isPlaying)
        {
            Debug.Log($"<color=orange>[{gameObject.name}]</color> 월드 회전: {worldRotation}");
        }
    }
}
