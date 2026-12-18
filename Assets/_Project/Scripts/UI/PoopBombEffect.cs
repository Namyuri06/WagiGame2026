using System.Collections;
using UnityEngine;

/// <summary>
/// 응가 폭격 이펙트. 스킬을 쓴 순간(GameStateEvents.PoopBombCooldownChanged가 '남은 시간 = 전체 시간'으로 올 때)
/// 플레이어 앞쪽 하늘에서 응가가 차례로 떨어지고, 바닥에 닿으면 퍼졌다가 사라진다.
/// 피해 판정은 하지 않는다(3파트 전투 규칙 담당). 보이는 효과만 담당한다.
/// </summary>
public class PoopBombEffect : MonoBehaviour
{
    [Header("그림")]
    [SerializeField] private Sprite dropSprite;
    [SerializeField] private Sprite splatSprite;

    [Header("플레이어")]
    [SerializeField] private Transform player;
    [Tooltip("좌우 반전으로 바라보는 방향을 알아내는 데 쓴다")]
    [SerializeField] private SpriteRenderer playerRenderer;

    [Header("떨어지는 범위")]
    [SerializeField, Min(1)] private int dropCount = 7;
    [Tooltip("플레이어 앞쪽으로 몇 유닛부터 몇 유닛까지 떨어뜨릴지")]
    [SerializeField] private Vector2 forwardRange = new Vector2(1f, 7f);
    [Tooltip("응가가 닿아서 퍼지는 바닥 높이(월드 Y)")]
    [SerializeField] private float groundY = -3.2f;

    [Header("움직임")]
    [SerializeField, Min(0f)] private float dropInterval = 0.08f;
    [SerializeField, Min(0f)] private float startSpeed = 2f;
    [SerializeField, Min(0f)] private float gravity = 30f;
    [SerializeField, Min(0.05f)] private float splatDuration = 0.6f;
    [SerializeField] private int sortingOrder = 30;

    private void OnEnable()
    {
        GameStateEvents.PoopBombCooldownChanged += HandlePoopBomb;
    }

    private void OnDisable()
    {
        GameStateEvents.PoopBombCooldownChanged -= HandlePoopBomb;
    }

    private void HandlePoopBomb(float remaining, float total)
    {
        if (total <= 0f || remaining < total)
        {
            return;
        }

        if (dropSprite == null)
        {
            Debug.LogWarning("PoopBombEffect: Drop Sprite가 비어 있어서 응가를 떨어뜨릴 수 없습니다.", this);
            return;
        }

        StartCoroutine(Bomb());
    }

    private IEnumerator Bomb()
    {
        Vector3 origin = player != null ? player.position : transform.position;
        float direction = playerRenderer != null && playerRenderer.flipX ? -1f : 1f;

        Camera cam = Camera.main;
        float topY = cam != null && cam.orthographic
            ? cam.transform.position.y + cam.orthographicSize + 1f
            : origin.y + 7f;

        for (int i = 0; i < dropCount; i++)
        {
            float t = (i + Random.Range(0f, 0.8f)) / dropCount;
            float x = origin.x + direction * Mathf.Lerp(forwardRange.x, forwardRange.y, t);
            Vector3 start = new Vector3(x, topY + Random.Range(0f, 1.5f), 0f);
            StartCoroutine(Drop(start));
            yield return new WaitForSeconds(dropInterval);
        }
    }

    private IEnumerator Drop(Vector3 start)
    {
        GameObject drop = new GameObject("PoopDrop");
        drop.transform.position = start;
        SpriteRenderer spriteRenderer = drop.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = dropSprite;
        spriteRenderer.sortingOrder = sortingOrder;

        float speed = startSpeed;
        while (drop.transform.position.y > groundY)
        {
            speed += gravity * Time.deltaTime;
            drop.transform.position += Vector3.down * speed * Time.deltaTime;
            yield return null;
        }

        drop.transform.position = new Vector3(start.x, groundY, 0f);
        if (splatSprite != null)
        {
            spriteRenderer.sprite = splatSprite;
        }

        Color color = spriteRenderer.color;
        float elapsed = 0f;
        while (elapsed < splatDuration)
        {
            elapsed += Time.deltaTime;
            color.a = 1f - Mathf.Clamp01(elapsed / splatDuration);
            spriteRenderer.color = color;
            yield return null;
        }

        Destroy(drop);
    }
}
