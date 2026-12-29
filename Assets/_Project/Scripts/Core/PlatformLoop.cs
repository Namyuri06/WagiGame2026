using UnityEngine;

/// <summary>
/// 자식 발판들을 loopWidth 간격으로 계속 반복시킨다.
/// 카메라에서 loopWidth/2보다 멀어진 발판은 반대쪽으로 옮겨 붙인다 (화면 밖에서만 일어남).
/// 그래서 어느 방향으로 가도 같은 배치가 끝없이 이어진다.
/// </summary>
public class PlatformLoop : MonoBehaviour
{
    [Tooltip("반복되는 한 구간의 너비 (유닛). 자식 발판들이 이 안에 놓여 있어야 한다.")]
    [SerializeField, Min(20f)] private float loopWidth = 48f;

    private Transform cam;

    private void LateUpdate()
    {
        if (cam == null)
        {
            Camera c = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (c == null)
                return;
            cam = c.transform;
        }

        float camX = cam.position.x;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            Vector3 p = child.position;
            float shift = Mathf.Round((camX - p.x) / loopWidth) * loopWidth;
            if (shift != 0f)
            {
                p.x += shift;
                child.position = p;
            }
        }
    }
}
