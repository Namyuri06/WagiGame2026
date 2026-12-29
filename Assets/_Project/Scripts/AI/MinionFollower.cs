using UnityEngine;

/// <summary>
/// 포섭된 비둘기를 플레이어 뒤쪽으로 이동시키고,
/// 모집 순서에 따라 화면에 그리는 순서와 점프 간격을 관리합니다.
/// </summary>
[RequireComponent(typeof(MinionMember))]
public sealed class MinionFollower : MonoBehaviour
{
    [Header("바닥")]
    [Tooltip("비둘기가 서 있을 바닥의 월드 Y 좌표")]
    [SerializeField] private float groundY = -2.2f;

    [Header("따라가기")]
    [SerializeField, Min(0f)] private float horizontalFollowSpeed = 5f;
    [SerializeField, Min(0f)] private float jumpHeight = 2.2f;
    [SerializeField, Min(0.1f)] private float jumpDuration = 0.8f;

    [Header("점프 간격")]
    [Tooltip("주인공과 1번 부하, 각 부하 사이의 점프 시작 간격")]
    [SerializeField, Min(0f)] private float jumpFollowDelay = 0.2f;

    [Header("스프라이트 그리기 순서")]
    [Tooltip("가장 앞에 있는 부하의 Order in Layer. 플레이어보다 낮게 설정하세요.")]
    [SerializeField] private int nearestFollowerSortingOrder = 19;

    private MinionMember member;
    private SpriteRenderer spriteRenderer;

    private bool wasLeaderAirborne;
    private bool queuedJump;
    private bool isJumping;

    private float jumpTimer;
    private float jumpStartDelayTimer;

    private void Awake()
    {
        member = GetComponent<MinionMember>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (!member.IsRecruited || member.Roster == null)
        {
            wasLeaderAirborne = false;
            queuedJump = false;
            isJumping = false;
            jumpTimer = 0f;
            jumpStartDelayTimer = 0f;
            return;
        }

        MinionRoster roster = member.Roster;

        if (!roster.TryGetFollowPosition(member, out Vector3 targetPosition))
            return;

        int memberIndex = roster.GetMemberIndex(member);

        // 가까운 부하일수록 큰 Order in Layer를 받아 앞에 그려집니다.
        if (spriteRenderer != null && memberIndex >= 0)
            spriteRenderer.sortingOrder = nearestFollowerSortingOrder - Mathf.Min(memberIndex, AllyAppearance.VisibleLimit - 1);

        Transform leader = roster.FollowTarget;
        bool leaderAirborne = leader.position.y > groundY + 0.1f;

        // 플레이어가 새로 점프하면 부하 순번에 맞춰 점프를 예약합니다.
        if (leaderAirborne && !wasLeaderAirborne)
        {
            int delayStep = Mathf.Min(memberIndex, AllyAppearance.VisibleLimit - 1) + 1;

            queuedJump = true;
            jumpStartDelayTimer = jumpFollowDelay * delayStep;
        }

        wasLeaderAirborne = leaderAirborne;

        Vector3 position = transform.position;

        // MinionRoster가 계산한 줄 위치를 따라갑니다.
        if (member.Appearance == null)
            position.x = Mathf.MoveTowards(position.x, targetPosition.x,
                Mathf.Max(horizontalFollowSpeed, roster.FollowSpeed) * Time.deltaTime);

        if (jumpStartDelayTimer > 0f)
            jumpStartDelayTimer -= Time.deltaTime;

        if (isJumping)
        {
            jumpTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(jumpTimer / jumpDuration);

            float jumpArc = 4f * jumpHeight * progress * (1f - progress);
            position.y = groundY + jumpArc;

            if (progress >= 1f)
            {
                position.y = groundY;
                isJumping = false;
                jumpTimer = 0f;
            }
        }
        else
        {
            position.y = groundY;

            // 예약된 시간이 지난 뒤, 땅에 있을 때만 점프를 시작합니다.
            if (queuedJump && jumpStartDelayTimer <= 0f)
            {
                isJumping = true;
                jumpTimer = 0f;
                queuedJump = false;
            }
        }

        transform.position = position;
    }
}
