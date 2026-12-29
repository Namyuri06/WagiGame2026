using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 비둘기가 올라설 수 있는 발판 (밑에서는 뚫고 올라가고, 위에서 내려오면 선다).
/// 오브젝트 위치(보통 그림의 바닥 가운데)에서 surfaceHeight만큼 위가 밟는 면이다.
/// Scene 뷰에서 오브젝트를 선택하면 밟는 면이 초록 선으로 보인다.
/// </summary>
public class Platform : MonoBehaviour
{
    [Tooltip("오브젝트 위치에서 밟는 면까지의 높이 (유닛)")]
    [SerializeField] private float surfaceHeight = 1f;
    [Tooltip("밟는 면의 절반 너비 (유닛)")]
    [SerializeField, Min(0.05f)] private float halfWidth = 1f;
    [Tooltip("밟는 면 가운데를 좌우로 옮길 때 (유닛)")]
    [SerializeField] private float xOffset;

    private static readonly List<Platform> Active = new List<Platform>();

    public float SurfaceY => transform.position.y + surfaceHeight * transform.lossyScale.y;
    public float CenterX => transform.position.x + xOffset * transform.lossyScale.x;
    public float HalfWidth => halfWidth * Mathf.Abs(transform.lossyScale.x);

    public bool Covers(float x)
    {
        return Mathf.Abs(x - CenterX) <= HalfWidth;
    }

    /// <summary>
    /// x 위치에서 maxY 이하에 있는 가장 높은 발판 면을 찾는다.
    /// </summary>
    public static bool TryFindSurfaceBelow(float x, float maxY, out float surfaceY)
    {
        surfaceY = float.NegativeInfinity;
        bool found = false;

        for (int i = 0; i < Active.Count; i++)
        {
            Platform platform = Active[i];
            if (!platform.Covers(x))
                continue;

            float y = platform.SurfaceY;
            if (y <= maxY && y > surfaceY)
            {
                surfaceY = y;
                found = true;
            }
        }

        return found;
    }

    private void OnEnable()
    {
        Active.Add(this);
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.9f);
        Vector3 left = new Vector3(CenterX - HalfWidth, SurfaceY, 0f);
        Vector3 right = new Vector3(CenterX + HalfWidth, SurfaceY, 0f);
        Gizmos.DrawLine(left, right);
        Gizmos.DrawLine(left, left + Vector3.down * 0.15f);
        Gizmos.DrawLine(right, right + Vector3.down * 0.15f);
    }
}
