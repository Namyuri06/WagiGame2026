using UnityEngine;

/// <summary>
/// 횡스크롤 배경 레이어를 카메라 이동에 맞춰 천천히 움직이고, 좌우로 끝없이 반복한다.
/// SpriteRenderer를 Tiled 모드(그림 3장 폭)로 그려서 에디터에서도 빈틈 없이 보이고,
/// 실행 중에는 카메라에서 가장 가까운 칸으로 한 장씩 옮겨 끝없이 이어지게 한다.
/// 배경 그림은 왼쪽 끝과 오른쪽 끝이 이어지게(seamless) 그려져 있어야 이음새가 보이지 않는다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    private const int TileCount = 3;

    [Tooltip("0 = 땅처럼 월드에 고정(비둘기와 같은 속도로 지나감), 1 = 하늘처럼 카메라에 붙어 움직이지 않는 것처럼 보임")]
    [Range(0f, 1f)]
    [SerializeField] private float parallaxFactor = 0.5f;

    [Tooltip("카메라가 위아래로 움직일 때도 같은 비율로 따라갈지")]
    [SerializeField] private bool followCameraY = false;

    private Transform cameraTransform;
    private float tileWidth;
    private Vector3 startPosition;
    private Vector3 startCameraPosition;

#if UNITY_EDITOR
    private void OnValidate()
    {
        // OnValidate 안에서 바로 크기를 바꾸면 경고가 떠서, 한 프레임 뒤에 적용한다.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
            {
                MakeTiled(GetComponent<SpriteRenderer>());
            }
        };
    }
#endif

    private void Start()
    {
        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (mainCamera == null || spriteRenderer.sprite == null)
        {
            Debug.LogWarning($"{name}: 카메라나 스프라이트가 없어 배경 반복을 끕니다.", this);
            enabled = false;
            return;
        }

        MakeTiled(spriteRenderer);
        cameraTransform = mainCamera.transform;
        tileWidth = spriteRenderer.sprite.bounds.size.x * Mathf.Abs(transform.lossyScale.x);
        startPosition = transform.position;
        startCameraPosition = cameraTransform.position;
    }

    private static void MakeTiled(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
        {
            return;
        }

        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        spriteRenderer.tileMode = SpriteTileMode.Continuous;
        spriteRenderer.size = new Vector2(spriteSize.x * TileCount, spriteSize.y);
    }

    private void LateUpdate()
    {
        Vector3 cameraDelta = cameraTransform.position - startCameraPosition;

        float x = startPosition.x + cameraDelta.x * parallaxFactor;
        // 카메라에서 가장 가까운 칸으로 옮겨서 끝없이 이어지게 한다.
        x += Mathf.Round((cameraTransform.position.x - x) / tileWidth) * tileWidth;

        float y = followCameraY
            ? startPosition.y + cameraDelta.y * parallaxFactor
            : startPosition.y;

        transform.position = new Vector3(x, y, startPosition.z);
    }
}
