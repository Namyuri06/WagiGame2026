using UnityEngine;

/// <summary>적의 체력과 월드 공간 체력바를 관리합니다.</summary>
[DisallowMultipleComponent]
public sealed class MobHealth : MonoBehaviour
{
    private static Sprite square;
    private SpriteRenderer body, background, fill;
    public float MaxHealth { get; private set; }
    public float CurrentHealth { get; private set; }

    public static MobHealth GetOrAdd(GameObject target)
    {
        MobHealth health = target.GetComponent<MobHealth>();
        return health != null ? health : target.AddComponent<MobHealth>();
    }

    public void Initialize(float maxHealth)
    {
        MaxHealth = Mathf.Max(1f, maxHealth);
        CurrentHealth = MaxHealth;
        if (background == null) CreateBar();
        SetVisible(true);
        RefreshBar();
    }

    // 한 번의 공격으로 최대 체력 전체가 사라지지 않도록 제한합니다.
    public bool TakeDamage(float damage)
    {
        if (CurrentHealth <= 0f || damage <= 0f) return false;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - Mathf.Min(damage, MaxHealth * 0.75f));
        RefreshBar();
        return CurrentHealth <= 0f;
    }

    public void SetVisible(bool visible)
    {
        if (background != null) background.gameObject.SetActive(visible);
    }

    private void CreateBar()
    {
        body = GetComponent<SpriteRenderer>();
        if (square == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width);
        }
        var bar = new GameObject("Health Bar");
        bar.transform.SetParent(transform, false);
        background = bar.AddComponent<SpriteRenderer>();
        background.sprite = square;
        background.color = new Color(0.12f, 0.09f, 0.12f, 0.95f);
        var foreground = new GameObject("Fill");
        foreground.transform.SetParent(bar.transform, false);
        fill = foreground.AddComponent<SpriteRenderer>();
        fill.sprite = square;
        UpdatePosition();
    }

    private void RefreshBar()
    {
        if (fill == null) return;
        float ratio = MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
        // 배경 크기에 상대적인 채움 길이입니다.
        fill.transform.localScale = new Vector3(0.92f * ratio, 0.68f, 1f);
        fill.transform.localPosition = new Vector3(-0.46f + 0.46f * ratio, 0f, 0f);
        fill.color = Color.Lerp(new Color(1f, 0.22f, 0.12f), new Color(0.3f, 0.95f, 0.4f), ratio);
    }

    private void LateUpdate() => UpdatePosition();

    private void UpdatePosition()
    {
        if (background == null) return;
        Transform bar = background.transform;
        float top = body != null ? body.bounds.max.y : transform.position.y + 1f;
        bar.position = new Vector3(transform.position.x, top + 0.18f, transform.position.z);
        bar.rotation = Quaternion.identity;
        Vector3 parentScale = transform.lossyScale;
        bar.localScale = new Vector3(0.9f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
            0.12f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
        if (body != null)
        {
            background.sortingLayerID = fill.sortingLayerID = body.sortingLayerID;
            background.sortingOrder = body.sortingOrder + 10;
            fill.sortingOrder = body.sortingOrder + 11;
        }
    }
}
