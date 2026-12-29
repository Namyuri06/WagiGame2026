using UnityEngine;
using UnityEngine.UI;

/// <summary>제한 시간과 비둘기·인간 포섭 수에 따라 엔딩을 결정합니다.</summary>
[DisallowMultipleComponent]
public sealed class StageObjective : MonoBehaviour
{
    private const float ClockSize = 200f;
    [SerializeField, Min(1f)] private float duration = 120f;
    [SerializeField, Min(1)] private int requiredAllies = 15;

    private PlayerCombat player;
    private GameObject hud;
    private Image timeRing;
    private RectTransform secondHand;
    private Texture2D clockTexture;
    private Sprite clockSprite;
    private Texture2D ringTexture;
    private Sprite ringSprite;
    private float remaining;
    private bool finished;

    private void Awake()
    {
        EndingFlow.BeginRun();
        player = GetComponent<PlayerCombat>();
        remaining = duration;
    }

    private void Start()
    {
        CreateHud();
    }

    private void LateUpdate()
    {
        if (finished || EndingFlow.HasEnding || player == null) return;
        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        float timeFraction = Mathf.Clamp01(remaining / duration);
        if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0, 0, -360f * timeFraction);
        if (timeRing != null)
        {
            timeRing.fillAmount = timeFraction;
            timeRing.color = remaining <= 30f ? new Color(1f, 0.25f, 0.15f, 0.42f) : new Color(0.15f, 0.75f, 0.85f, 0.34f);
        }
        if (remaining > 0f) return;
        finished = true;
        // 피해 처리는 Update에서 진행되므로 같은 프레임의 사망을 먼저 반영합니다.
        EndingFlow.Show(EvaluateResult(player.PlayerHp, GamePopulation.MinionCount,
            GamePopulation.BribedHumanCount, requiredAllies));
    }

    public static EndingType EvaluateResult(float playerHp, int pigeons, int humans, int goal)
    {
        if (playerHp <= 0f) return EndingType.Bad;
        return pigeons + humans >= goal ? EndingType.Happy : EndingType.Normal;
    }

    private void CreateHud()
    {
        hud = new GameObject("Stage Objective HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var panel = new GameObject("Timer", typeof(RectTransform));
        panel.transform.SetParent(hud.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -16);
        rect.sizeDelta = Vector2.one * ClockSize;

        var ring = new GameObject("Time remaining", typeof(RectTransform), typeof(Image));
        ring.transform.SetParent(panel.transform, false);
        Place(ring.GetComponent<RectTransform>(), Vector2.zero, Vector2.one * ClockSize);
        timeRing = ring.GetComponent<Image>();
        timeRing.sprite = CreateRingSprite();
        timeRing.type = Image.Type.Filled;
        timeRing.fillMethod = Image.FillMethod.Radial360;
        timeRing.fillOrigin = (int)Image.Origin360.Top;
        timeRing.fillClockwise = true;
        timeRing.color = new Color(0.15f, 0.75f, 0.85f, 0.34f);
        timeRing.raycastTarget = false;

        var clock = new GameObject("Clock", typeof(RectTransform), typeof(Image));
        clock.transform.SetParent(panel.transform, false);
        Place(clock.GetComponent<RectTransform>(), Vector2.zero, Vector2.one * ClockSize);
        var face = clock.GetComponent<Image>();
        face.sprite = CreateClockSprite();
        face.raycastTarget = false;
        secondHand = CreateHand(clock.transform, "Second hand", 5f, 72f, new Color(0.92f, 0.32f, 0.18f));
        ring.transform.SetAsLastSibling();
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static RectTransform CreateHand(Transform parent, string name, float width, float length, Color color)
    {
        var hand = new GameObject(name, typeof(RectTransform), typeof(Image));
        hand.transform.SetParent(parent, false);
        var rect = hand.GetComponent<RectTransform>();
        Place(rect, Vector2.zero, new Vector2(width, length));
        rect.pivot = new Vector2(0.5f, 0f);
        var image = hand.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private Sprite CreateClockSprite()
    {
        const int size = 64;
        clockTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        clockTexture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
            float tickAngle = Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round(angle / 30f) * 30f));
            bool tick = radius > 21f && radius < 26f && tickAngle < 3.5f;
            pixels[y * size + x] = radius > 30f ? new Color32(0, 0, 0, 0)
                : radius > 27f || tick || radius < 2.5f ? new Color32(35, 53, 64, 255)
                : new Color32(255, 240, 202, 255);
        }
        clockTexture.SetPixels32(pixels);
        clockTexture.Apply();
        clockSprite = Sprite.Create(clockTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return clockSprite;
    }

    private Sprite CreateRingSprite()
    {
        const int size = 64;
        ringTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ringTexture.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + 0.5f - size / 2f, dy = y + 0.5f - size / 2f;
            float radius = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(30f - radius);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
        }
        ringTexture.SetPixels32(pixels);
        ringTexture.Apply();
        ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return ringSprite;
    }

    private void OnDestroy()
    {
        if (hud != null) Destroy(hud);
        if (clockSprite != null) Destroy(clockSprite);
        if (clockTexture != null) Destroy(clockTexture);
        if (ringSprite != null) Destroy(ringSprite);
        if (ringTexture != null) Destroy(ringTexture);
    }
}
