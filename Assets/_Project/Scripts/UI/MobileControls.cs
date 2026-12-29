using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 모바일 조작 UI. PlayerMove가 있는 씬에 자동으로 만들어진다 (씬/프리팹 수정 불필요).
/// 에디터에서도 보이므로 마우스로 테스트할 수 있고, PC 빌드에는 나타나지 않는다.
/// </summary>
public sealed class MobileControls : MonoBehaviour
{
    /// <summary>조이스틱 값 (-1 ~ 1)</summary>
    public static Vector2 Stick { get; private set; }

    private const float Radius = 130f;       // 조이스틱 손잡이가 움직이는 범위
    private const float DeadZone = 0.25f;
    private const float DropThreshold = -0.7f;
    private const float SkillScale = 1.45f;   // 스킬 버튼 크기 (원래 크기의 배수)

    private static bool jumpQueued, dropQueued;

    private PlayerCombat combat;
    private RectTransform safeArea, stickBase, knob;
    private int stickPointer = int.MinValue;
    private Rect appliedArea;
    private Sprite circle;

    // 누른 입력을 한 번만 꺼내 쓴다 (스크립트 실행 순서와 상관없이 놓치지 않는다)
    public static bool ConsumeJump() { bool v = jumpQueued; jumpQueued = false; return v; }
    public static bool ConsumeDrop() { bool v = dropQueued; dropQueued = false; return v; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isMobilePlatform && !Application.isEditor) return;
        // 모바일은 따로 지정하지 않으면 30fps로 제한된다
        if (Application.isMobilePlatform) Application.targetFrameRate = 60;
        if (FindFirstObjectByType<MobileControls>() != null) return;
        PlayerMove player = FindFirstObjectByType<PlayerMove>();
        if (player == null) return;

        var go = new GameObject("MobileControls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.AddComponent<MobileControls>().Build(player.GetComponent<PlayerCombat>());
    }

    private void Build(PlayerCombat playerCombat)
    {
        combat = playerCombat;

        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        circle = MakeCircle(128);
        safeArea = NewRect("SafeArea", transform);
        ApplySafeArea();

        stickBase = Circle("Joystick", Vector2.zero, new Vector2(270f, 230f), 320f);
        knob = Circle("Knob", new Vector2(0.5f, 0.5f), Vector2.zero, 140f, stickBase);
        knob.GetComponent<Image>().raycastTarget = false;
        On(stickBase, EventTriggerType.PointerDown, e =>
        {
            if (stickPointer != int.MinValue) return;
            stickPointer = e.pointerId;
            MoveStick(e);
        });
        On(stickBase, EventTriggerType.Drag, e => { if (e.pointerId == stickPointer) MoveStick(e); });
        On(stickBase, EventTriggerType.PointerUp, e => { if (e.pointerId == stickPointer) ReleaseStick(); });

        JumpButton(new Vector2(-220f, 240f), 220f);

        // 오른쪽 위의 HUD 스킬 슬롯을 오른쪽 아래로 옮겨 버튼으로 쓴다 (쿨타임 표시 유지)
        foreach (SkillSlotUI slot in FindObjectsByType<SkillSlotUI>(FindObjectsSortMode.None))
        {
            if (slot.name == "PoopBombSlot")
                MoveSkill(slot, new Vector2(-500f, 240f), () => { if (combat != null) combat.UsePoopBomb(); });
            else if (slot.name == "EyeAttackSlot")
                MoveSkill(slot, new Vector2(-220f, 520f), () => { if (combat != null) combat.UseEyeAttack(); });
        }
    }

    private void MoveSkill(SkillSlotUI slot, Vector2 position, System.Action press)
    {
        var rect = (RectTransform)slot.transform;
        rect.SetParent(safeArea, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.localScale = Vector3.one * SkillScale; // 아이콘, 쿨타임 숫자까지 함께 커진다
        slot.GetComponent<Image>().raycastTarget = true;
        On(rect, EventTriggerType.PointerDown, _ => press());
    }

    private void Update() => ApplySafeArea();

    // 노치/둥근 모서리를 피한다
    private void ApplySafeArea()
    {
        Rect area = Screen.safeArea;
        if (area == appliedArea) return;   // 바뀌었을 때만 다시 배치
        appliedArea = area;
        safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
    }

    private void MoveStick(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(stickBase, e.position, e.pressEventCamera, out Vector2 local);
        Vector2 offset = local - stickBase.rect.center;
        offset.y = Mathf.Min(offset.y, 0f);              // 위로는 움직이지 않는다
        offset = Vector2.ClampMagnitude(offset, Radius);
        knob.anchoredPosition = offset;

        Vector2 value = offset / Radius;
        // 아래로 밀어 넣는 순간 한 번만 발판에서 내려간다
        if (value.y <= DropThreshold && Stick.y > DropThreshold) dropQueued = true;
        if (Mathf.Abs(value.x) < DeadZone) value.x = 0f;
        Stick = value;
    }

    private void ReleaseStick()
    {
        stickPointer = int.MinValue;
        Stick = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }

    private void ResetInput()
    {
        ReleaseStick();
        jumpQueued = dropQueued = false;
    }

    private void OnDisable() => ResetInput();
    private void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    private RectTransform Circle(string name, Vector2 anchor, Vector2 position, float size, Transform parent = null)
    {
        RectTransform rect = NewRect(name, parent != null ? parent : safeArea);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = circle;
        image.color = new Color(1f, 1f, 1f, 0.35f);
        return rect;
    }

    // Resources/UI_Button_Jump 이미지를 스킬 슬롯과 같은 크기로 쓴다
    private void JumpButton(Vector2 position, float size)
    {
        RectTransform rect = Circle("Jump", new Vector2(1f, 0f), position, size);
        Image image = rect.GetComponent<Image>();
        Sprite sprite = Resources.Load<Sprite>("UI_Button_Jump");
        if (sprite != null)
        {
            image.sprite = sprite;
            image.color = Color.white;
        }
        else Debug.LogWarning("[MobileControls] Resources/UI_Button_Jump 스프라이트를 찾지 못했습니다. Texture Type을 확인하세요.");
        On(rect, EventTriggerType.PointerDown, _ => jumpQueued = true);
    }

    private static void On(RectTransform target, EventTriggerType type, System.Action<PointerEventData> action)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null) trigger = target.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => action((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    private static Sprite MakeCircle(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(half - distance)));
            }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
