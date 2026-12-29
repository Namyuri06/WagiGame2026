using UnityEngine;

/// <summary>명중 위치에 별 모양 섬광과 확장되는 원을 짧게 표시합니다.</summary>
public sealed class ImpactBurst : MonoBehaviour
{
    private static Sprite star, ring;
    private SpriteRenderer starRenderer, ringRenderer;
    private Color tint;
    private float age;
    private const float Lifetime = 0.32f;

    public static void Spawn(Vector3 position, bool playerHit)
    {
        Spawn(position, playerHit ? new Color(1f, 0.22f, 0.16f) : new Color(1f, 0.78f, 0.15f));
    }

    public static void SpawnRecruitment(Vector3 position)
    {
        Spawn(position, new Color(0.25f, 1f, 0.78f));
    }

    private static void Spawn(Vector3 position, Color tint)
    {
        if (star == null) star = CreateShape(false);
        if (ring == null) ring = CreateShape(true);
        var root = new GameObject("Impact Burst");
        root.transform.position = position;
        var burst = root.AddComponent<ImpactBurst>();
        burst.tint = tint;
        burst.starRenderer = CreateRenderer(root.transform, star, 51);
        burst.ringRenderer = CreateRenderer(root.transform, ring, 50);
    }

    private static SpriteRenderer CreateRenderer(Transform parent, Sprite sprite, int order)
    {
        var child = new GameObject("Flash");
        child.transform.SetParent(parent, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite CreateShape(bool isRing)
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = isRing ? "Impact Ring" : "Impact Star";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x + 0.5f - size / 2f) / (size / 2f);
            float dy = (y + 0.5f - size / 2f) / (size / 2f);
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx);
            float edge = isRing ? 0.82f : 0.32f + 0.62f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 12f);
            float alpha = isRing
                ? Mathf.Clamp01((0.085f - Mathf.Abs(radius - edge)) * 45f)
                : Mathf.Clamp01((edge - radius) * 45f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private void Update()
    {
        if (starRenderer == null) return;
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / Lifetime);
        if (t >= 1f) { Destroy(gameObject); return; }
        starRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.25f, t);
        starRenderer.transform.localRotation = Quaternion.Euler(0, 0, 18f + t * 35f);
        ringRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.9f, t);
        starRenderer.color = Color.Lerp(Color.white, tint, t);
        Color ringColor = tint;
        ringColor.a = 1f - t;
        ringRenderer.color = ringColor;
    }
}
