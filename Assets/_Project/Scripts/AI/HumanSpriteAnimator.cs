using System;
using UnityEngine;

/// <summary>
/// 인간 적의 그림을 바꿔 줍니다.
/// 생성될 때 외형(성인, 아이, 청소부)을 하나 고르고, 움직이면 걷기, 멈추면 서 있기 그림을 보여 줍니다.
/// HumanEnemyAI가 Disabled(포섭 등)가 되면 포섭 그림(빵 들고 하트)으로 바뀝니다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class HumanSpriteAnimator : MonoBehaviour
{
    [Serializable]
    public sealed class Look
    {
        public string name;
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        [Tooltip("포섭됐을 때 쓸 걷기 그림. 비워 두면 평소 그림을 그대로 씁니다.")]
        public Sprite[] bribedFrames;
    }

    [SerializeField] private Look[] looks;
    [SerializeField] private bool randomLook = true;
    [SerializeField, Min(0)] private int lookIndex;

    [Header("속도")]
    [SerializeField, Min(0.1f)] private float walkFps = 9f;
    [SerializeField, Min(0.1f)] private float bribedFps = 7f;
    [SerializeField, Min(0f)] private float moveThreshold = 0.05f;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("공격할 때 살짝 튀어나오기")]
    [SerializeField, Min(0f)] private float attackPunch = 0.12f;
    [SerializeField, Min(0.01f)] private float attackPunchTime = 0.18f;

    private SpriteRenderer spriteRenderer;
    private HumanEnemyAI ai;
    private Look look;
    private Vector3 lastPosition;
    private Vector3 baseScale;
    private float frameTimer;
    private int frame;
    private float punchTimer;
    private bool wasMoving;

    public void SetLook(int index)
    {
        if (looks == null || looks.Length == 0)
            return;

        lookIndex = Mathf.Clamp(index, 0, looks.Length - 1);
        look = looks[lookIndex];
        frame = 0;
        frameTimer = 0f;
        ShowFrame(look.idleFrames, 0);
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        ai = GetComponent<HumanEnemyAI>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (looks != null && looks.Length > 0)
            SetLook(randomLook ? UnityEngine.Random.Range(0, looks.Length) : lookIndex);

        lastPosition = transform.position;

        if (ai != null)
            ai.AttackRequested += HandleAttack;
    }

    private void OnDisable()
    {
        if (ai != null)
            ai.AttackRequested -= HandleAttack;

        transform.localScale = baseScale;
    }

    private void HandleAttack(HumanEnemyAI enemy, Transform target, float damage)
    {
        punchTimer = attackPunchTime;
    }

    private void LateUpdate()
    {
        if (look == null)
            return;

        float dt = Time.deltaTime;
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        float speed = dt > 0f ? Mathf.Abs(delta.x) / dt : 0f;
        bool moving = speed > moveThreshold;

        if (Mathf.Abs(delta.x) > 0.0001f)
            spriteRenderer.flipX = spriteFacesRight ? delta.x < 0f : delta.x > 0f;

        bool bribed = ai != null && ai.State == HumanEnemyAI.EnemyState.Disabled
                      && look.bribedFrames != null && look.bribedFrames.Length > 0;

        if (moving != wasMoving)
        {
            frame = 0;
            frameTimer = 0f;
            wasMoving = moving;
        }

        Sprite[] frames;
        float fps;

        if (bribed)
        {
            frames = look.bribedFrames;
            fps = bribedFps;
            if (!moving)
            {
                ShowFrame(frames, 0);
                UpdatePunch(dt);
                return;
            }
        }
        else if (moving)
        {
            frames = look.walkFrames;
            fps = walkFps;
        }
        else
        {
            frames = look.idleFrames;
            fps = 2f;
        }

        if (frames != null && frames.Length > 1)
        {
            frameTimer += dt;
            float step = 1f / fps;
            while (frameTimer >= step)
            {
                frameTimer -= step;
                frame = (frame + 1) % frames.Length;
            }
        }

        ShowFrame(frames, frame);
        UpdatePunch(dt);
    }

    private void UpdatePunch(float dt)
    {
        if (punchTimer <= 0f)
        {
            transform.localScale = baseScale;
            return;
        }

        punchTimer -= dt;
        float t = 1f - Mathf.Clamp01(punchTimer / attackPunchTime);
        float k = 1f + Mathf.Sin(t * Mathf.PI) * attackPunch;
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y / k, baseScale.z);
    }

    private void ShowFrame(Sprite[] frames, int index)
    {
        if (frames == null || frames.Length == 0)
            return;

        Sprite sprite = frames[index % frames.Length];
        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }
}
