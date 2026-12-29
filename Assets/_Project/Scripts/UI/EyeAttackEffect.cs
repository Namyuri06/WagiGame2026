using System.Collections;
using UnityEngine;

/// <summary>
/// 눈빛 공격 이펙트. 스킬을 쓴 순간(GameStateEvents.EyeAttackCooldownChanged가 '남은 시간 = 전체 시간'으로 올 때)
/// 비둘기 눈에서 분홍 광선이 앞으로 뻗어 나가고 반짝이가 흩날린 뒤 사라진다.
/// 피해 판정은 하지 않는다(3파트 전투 규칙 담당). 보이는 효과만 담당한다.
/// </summary>
public class EyeAttackEffect : MonoBehaviour
{
    [Header("그림")]
    [Tooltip("가로로 이어 붙여 늘리는 광선 조각 (피벗: 왼쪽 가운데)")]
    [SerializeField] private Sprite beamSprite;
    [SerializeField] private Sprite flareSprite;
    [SerializeField] private Sprite sparkleSprite;

    [Header("플레이어")]
    [SerializeField] private Transform player;
    [SerializeField] private SpriteRenderer playerRenderer;
    [Tooltip("플레이어 중심에서 눈까지의 거리 (오른쪽을 볼 때 기준, 유닛)")]
    [SerializeField] private Vector2 eyeOffset = new Vector2(0.52f, 0.27f);

    [Header("광선")]
    [SerializeField, Min(0.1f)] private float beamLength = 9f;
    [SerializeField, Min(0.01f)] private float growTime = 0.12f;
    [SerializeField, Min(0f)] private float holdTime = 0.25f;
    [SerializeField, Min(0.01f)] private float fadeTime = 0.25f;
    [SerializeField, Min(0)] private int sparkleCount = 8;
    [SerializeField] private int sortingOrder = 30;

    private void OnEnable()
    {
        GameStateEvents.EyeAttackCooldownChanged += HandleEyeAttack;
    }

    private void OnDisable()
    {
        GameStateEvents.EyeAttackCooldownChanged -= HandleEyeAttack;
    }

    private void HandleEyeAttack(float remaining, float total)
    {
        if (total <= 0f || remaining < total)
        {
            return;
        }

        if (beamSprite == null)
        {
            Debug.LogWarning("EyeAttackEffect: Beam Sprite가 비어 있어서 광선을 그릴 수 없습니다.", this);
            return;
        }

        StartCoroutine(Fire());
    }

    private float Direction => playerRenderer != null && playerRenderer.flipX ? -1f : 1f;

    private Vector3 EyePosition(float direction)
    {
        Vector3 origin = player != null ? player.position : transform.position;
        return origin + new Vector3(eyeOffset.x * direction, eyeOffset.y, 0f);
    }

    private IEnumerator Fire()
    {
        float direction = Direction;

        SpriteRenderer beam = CreateRenderer("EyeBeam", beamSprite, sortingOrder);
        beam.drawMode = SpriteDrawMode.Tiled;
        beam.tileMode = SpriteTileMode.Continuous;
        float beamHeight = beamSprite.bounds.size.y;
        beam.size = new Vector2(0f, beamHeight);
        beam.transform.localScale = new Vector3(direction, 1f, 1f);

        SpriteRenderer flare = flareSprite != null ? CreateRenderer("EyeFlare", flareSprite, sortingOrder + 1) : null;

        float elapsed = 0f;
        float total = growTime + holdTime + fadeTime;
        bool sparkled = false;
        while (elapsed < total)
        {
            elapsed += Time.deltaTime;
            Vector3 eye = EyePosition(direction);
            beam.transform.position = eye;

            float length = beamLength * Mathf.Clamp01(elapsed / growTime);
            beam.size = new Vector2(length, beamHeight);

            float alpha = elapsed < growTime + holdTime
                ? (Mathf.PingPong(elapsed * 20f, 1f) > 0.5f ? 1f : 0.85f)
                : 1f - Mathf.Clamp01((elapsed - growTime - holdTime) / fadeTime);
            SetAlpha(beam, alpha);

            if (flare != null)
            {
                flare.transform.position = eye;
                float pulse = 1f + 0.25f * Mathf.Sin(elapsed * 40f);
                flare.transform.localScale = Vector3.one * pulse;
                SetAlpha(flare, alpha);
            }

            if (!sparkled && elapsed >= growTime)
            {
                sparkled = true;
                SpawnSparkles(eye, direction);
            }

            yield return null;
        }

        Destroy(beam.gameObject);
        if (flare != null)
        {
            Destroy(flare.gameObject);
        }
    }

    private void SpawnSparkles(Vector3 eye, float direction)
    {
        if (sparkleSprite == null)
        {
            return;
        }

        for (int i = 0; i < sparkleCount; i++)
        {
            float along = Random.Range(0.8f, beamLength);
            Vector3 position = eye + new Vector3(along * direction, Random.Range(-0.35f, 0.35f), 0f);
            StartCoroutine(Sparkle(position));
        }
    }

    private IEnumerator Sparkle(Vector3 position)
    {
        SpriteRenderer sparkle = CreateRenderer("EyeSparkle", sparkleSprite, sortingOrder + 1);
        sparkle.transform.position = position;
        Vector3 drift = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 1.0f), 0f);
        float life = Random.Range(0.4f, 0.7f);
        float elapsed = 0f;
        while (elapsed < life)
        {
            elapsed += Time.deltaTime;
            sparkle.transform.position += drift * Time.deltaTime;
            SetAlpha(sparkle, 1f - elapsed / life);
            yield return null;
        }

        Destroy(sparkle.gameObject);
    }

    private static SpriteRenderer CreateRenderer(string name, Sprite sprite, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = order;
        return spriteRenderer;
    }

    private static void SetAlpha(SpriteRenderer spriteRenderer, float alpha)
    {
        Color color = spriteRenderer.color;
        color.a = alpha;
        spriteRenderer.color = color;
    }
}
