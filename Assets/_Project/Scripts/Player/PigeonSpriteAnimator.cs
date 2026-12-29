using UnityEngine;

/// <summary>
/// 비둘기 스프라이트를 움직임에 맞춰 바꿔 끼운다. 움직이면 걷기, 멈추면 서기 그림을 돌리고,
/// 왼쪽으로 가면 좌우를 뒤집는다. 이동 코드(PlayerMove)와 상관없이 위치 변화만 보고 판단한다.
/// 스킬을 쓴 순간(GameStateEvents의 대기 시간 이벤트가 '남은 시간 = 전체 시간'으로 올 때) 공격 포즈를 잠깐 보여 준다.
/// 나중에 Animator로 바꿀 때까지 쓰는 간단한 방식이다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PigeonSpriteAnimator : MonoBehaviour
{
    [Header("프레임")]
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;

    [Header("점프")]
    [SerializeField] private Sprite jumpFrame;

    [Header("스킬 포즈")]
    [SerializeField] private Sprite eyeAttackFrame;
    [SerializeField] private Sprite poopAttackFrame;
    [Tooltip("플레이어 스킬에 맞춰 공격 포즈를 보여 줄지. 동료 비둘기는 끈다.")]
    [SerializeField] private bool reactToSkills = true;
    [Tooltip("스킬을 쓴 뒤 공격 포즈를 유지하는 시간(초)")]
    [SerializeField, Min(0f)] private float attackPoseDuration = 0.6f;

    [Header("속도 (초당 프레임)")]
    [SerializeField, Min(0.1f)] private float idleFps = 2f;
    [SerializeField, Min(0.1f)] private float walkFps = 10f;

    [Tooltip("이보다 느리게 움직이면 멈춘 것으로 본다 (유닛/초)")]
    [SerializeField, Min(0f)] private float moveThreshold = 0.05f;

    [Tooltip("그림이 오른쪽을 보고 있으면 체크")]
    [SerializeField] private bool spriteFacesRight = true;

    private SpriteRenderer spriteRenderer;
    private PlayerMove playerMove;
    private Vector3 lastPosition;
    private float timer;
    private int frameIndex;
    private bool wasWalking;
    private Sprite attackPose;
    private float attackPoseTimer;
    private float lowestY = float.MaxValue;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        playerMove = GetComponent<PlayerMove>();
        lastPosition = transform.position;
    }

    private void OnEnable()
    {
        lowestY = float.MaxValue;
        if (!reactToSkills)
        {
            return;
        }

        GameStateEvents.EyeAttackCooldownChanged += HandleEyeAttack;
        GameStateEvents.PoopBombCooldownChanged += HandlePoopBomb;
    }

    private void OnDisable()
    {
        GameStateEvents.EyeAttackCooldownChanged -= HandleEyeAttack;
        GameStateEvents.PoopBombCooldownChanged -= HandlePoopBomb;
    }

    private void HandleEyeAttack(float remaining, float total)
    {
        if (total > 0f && remaining >= total)
        {
            ShowAttackPose(eyeAttackFrame);
        }
    }

    private void HandlePoopBomb(float remaining, float total)
    {
        if (total > 0f && remaining >= total)
        {
            ShowAttackPose(poopAttackFrame);
        }
    }

    private void ShowAttackPose(Sprite pose)
    {
        if (pose == null)
        {
            return;
        }

        attackPose = pose;
        attackPoseTimer = attackPoseDuration;
    }

    private void Update()
    {
        float deltaX = transform.position.x - lastPosition.x;
        lastPosition = transform.position;
        float speed = Time.deltaTime > 0f ? Mathf.Abs(deltaX) / Time.deltaTime : 0f;
        bool walking = speed > moveThreshold;

        if (Mathf.Abs(deltaX) > 0.0001f)
        {
            bool movingRight = deltaX > 0f;
            spriteRenderer.flipX = movingRight != spriteFacesRight;
        }

        if (attackPoseTimer > 0f)
        {
            attackPoseTimer -= Time.deltaTime;
            spriteRenderer.sprite = attackPose;
            return;
        }

        // PlayerMove가 없으면(동료 비둘기) 가장 낮았던 높이보다 떠 있으면 점프로 본다.
        lowestY = Mathf.Min(lowestY, transform.position.y);
        bool airborne = playerMove != null
            ? !playerMove.IsGrounded
            : transform.position.y > lowestY + 0.05f;

        if (jumpFrame != null && airborne)
        {
            spriteRenderer.sprite = jumpFrame;
            return;
        }

        Sprite[] frames = walking ? walkFrames : idleFrames;
        if (frames == null || frames.Length == 0)
        {
            return;
        }

        if (walking != wasWalking)
        {
            wasWalking = walking;
            frameIndex = 0;
            timer = 0f;
        }

        timer += Time.deltaTime;
        float frameTime = 1f / (walking ? walkFps : idleFps);
        while (timer >= frameTime)
        {
            timer -= frameTime;
            frameIndex = (frameIndex + 1) % frames.Length;
        }

        spriteRenderer.sprite = frames[frameIndex % frames.Length];
    }
}
