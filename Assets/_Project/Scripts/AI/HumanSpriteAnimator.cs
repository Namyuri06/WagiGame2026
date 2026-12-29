using System;
using UnityEngine;

/// <summary>이동 프레임과 공격 예고, 타격 동작을 표시합니다.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class HumanSpriteAnimator : MonoBehaviour
{
    [Serializable]
    public sealed class Look
    {
        public string name;
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        public Sprite[] bribedFrames;
    }

    [SerializeField] private Look[] looks;
    [SerializeField] private bool randomLook = true;
    [SerializeField, Min(0)] private int lookIndex;
    [SerializeField, Min(0.1f)] private float walkFps = 9f;
    [SerializeField, Min(0.1f)] private float bribedFps = 7f;
    [SerializeField, Min(0f)] private float moveThreshold = 0.05f;
    [SerializeField] private bool spriteFacesRight = true;
    [Header("Attack motion")]
    [SerializeField, Range(0f, 1f)] private float attackPunch = 0.22f;
    [SerializeField, Min(0.05f)] private float strikeTime = 0.22f;

    private SpriteRenderer spriteRenderer;
    private HumanEnemyAI ai;
    private Look look;
    private Vector3 lastPosition, baseScale;
    private Quaternion baseRotation;
    private float frameTimer, windupLeft, windupTotal, strikeLeft, attackDirection = 1f;
    private int frame;
    private bool wasMoving;

    public void SetLook(int index)
    {
        if (looks == null || looks.Length == 0) return;
        lookIndex = Mathf.Clamp(index, 0, looks.Length - 1);
        look = looks[lookIndex];
        frame = 0;
        frameTimer = 0f;
        if (look != null) ShowFrame(look.idleFrames, 0);
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        ai = GetComponent<HumanEnemyAI>();
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        if (looks != null && looks.Length > 0)
            SetLook(randomLook ? UnityEngine.Random.Range(0, looks.Length) : lookIndex);
        lastPosition = transform.position;
        if (ai != null)
        {
            ai.AttackStarted += HandleWindup;
            ai.AttackRequested += HandleStrike;
        }
    }

    private void Start() { if (ai != null) SetLook((int)ai.Type); }

    private void OnDisable()
    {
        if (ai != null)
        {
            ai.AttackStarted -= HandleWindup;
            ai.AttackRequested -= HandleStrike;
        }
        windupLeft = strikeLeft = 0f;
        transform.localScale = baseScale;
        transform.localRotation = baseRotation;
    }

    private void HandleWindup(HumanEnemyAI enemy, Transform target, float duration)
    {
        attackDirection = target != null && target.position.x < transform.position.x ? -1f : 1f;
        windupTotal = windupLeft = Mathf.Max(0.01f, duration);
        strikeLeft = 0f;
    }

    private void HandleStrike(HumanEnemyAI enemy, Transform target, float damage)
    {
        windupLeft = 0f;
        strikeLeft = strikeTime;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        bool moving = dt > 0f && Mathf.Abs(delta.x) / dt > moveThreshold;
        if (ai != null && ai.State != HumanEnemyAI.EnemyState.Attack)
            windupLeft = strikeLeft = 0f;
        bool attacking = windupLeft > 0f || strikeLeft > 0f;
        if (attacking)
            spriteRenderer.flipX = spriteFacesRight ? attackDirection < 0f : attackDirection > 0f;
        else if (Mathf.Abs(delta.x) > 0.0001f)
            spriteRenderer.flipX = spriteFacesRight ? delta.x < 0f : delta.x > 0f;

        if (look != null)
        {
            if (moving != wasMoving) { frame = 0; frameTimer = 0f; wasMoving = moving; }
            bool bribed = ai != null && ai.IsBribed && look.bribedFrames != null && look.bribedFrames.Length > 0;
            Sprite[] frames = bribed ? look.bribedFrames : moving ? look.walkFrames : look.idleFrames;
            float fps = bribed ? bribedFps : moving ? walkFps : 2f;
            if (frames != null && frames.Length > 1)
            {
                frameTimer += dt;
                float step = 1f / Mathf.Max(0.1f, fps);
                while (frameTimer >= step) { frameTimer -= step; frame = (frame + 1) % frames.Length; }
            }
            ShowFrame(frames, frame);
        }

        float tilt = 0f, stretch = 0f;
        float style = ai != null && ai.Type == HumanEnemyAI.HumanType.Sweeper ? 1.3f : 1f;
        if (windupLeft > 0f)
        {
            float t = 1f - Mathf.Clamp01(windupLeft / windupTotal);
            tilt = -22f * t;
            stretch = -attackPunch * 0.45f * t;
            windupLeft = Mathf.Max(0f, windupLeft - dt);
        }
        else if (strikeLeft > 0f)
        {
            float t = 1f - Mathf.Clamp01(strikeLeft / strikeTime);
            float pulse = Mathf.Sin(t * Mathf.PI);
            tilt = 32f * pulse;
            stretch = attackPunch * pulse;
            strikeLeft = Mathf.Max(0f, strikeLeft - dt);
        }
        transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, -tilt * attackDirection * style);
        float scale = 1f + stretch;
        transform.localScale = new Vector3(baseScale.x * scale, baseScale.y / scale, baseScale.z);
    }

    private void ShowFrame(Sprite[] frames, int index)
    {
        if (frames == null || frames.Length == 0) return;
        Sprite sprite = frames[index % frames.Length];
        if (sprite != null) spriteRenderer.sprite = sprite;
    }
}