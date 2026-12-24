using System;
using UnityEngine;

/// <summary>
/// 일반 인간 적의 공통 AI입니다.
/// 순찰하고, 플레이어를 감지하면 추적한 뒤 공격 이벤트를 보냅니다.
/// </summary>
public sealed class HumanEnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Attack,
        Disabled
    }

    [Header("References")]
    [SerializeField] private Transform player;

    [Header("Patrol")]
    [SerializeField] private float patrolDistance = 3f;
    [SerializeField, Min(0f)] private float patrolSpeed = 1.5f;
    [SerializeField, Min(0f)] private float patrolPause = 0.5f;

    [Header("Detection and attack")]
    [SerializeField, Min(0f)] private float detectionRange = 6f;
    [SerializeField, Min(0f)] private float loseTargetRange = 8f;
    [SerializeField, Min(0f)] private float attackRange = 1.2f;
    [SerializeField, Min(0f)] private float chaseSpeed = 2.5f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.2f;
    [SerializeField, Min(0f)] private float attackDamage = 1f;

    public event Action<HumanEnemyAI, Transform, float> AttackRequested;

    public EnemyState State { get; private set; } = EnemyState.Patrol;
    public bool IsNeutralized => neutralized;

    private float patrolStartX;
    private int patrolDirection = 1;
    private float pauseTimer;
    private float attackTimer;
    private bool neutralized;

    private void Start()
    {
        patrolStartX = transform.position.x;

        if (player == null)
            FindPlayer();
    }

    private void Update()
    {
        if (neutralized)
        {
            State = EnemyState.Disabled;
            return;
        }

        if (player == null)
        {
            FindPlayer();

            if (player == null)
                return;
        }

        float distance = Mathf.Abs(player.position.x - transform.position.x);

        if (State == EnemyState.Patrol && distance <= detectionRange)
        {
            State = EnemyState.Chase;
        }
        else if ((State == EnemyState.Chase || State == EnemyState.Attack)
                 && distance > loseTargetRange)
        {
            ResetToPatrol();
        }

        if (State == EnemyState.Patrol)
        {
            Patrol();
        }
        else if (distance <= attackRange)
        {
            Attack();
        }
        else
        {
            State = EnemyState.Chase;
            MoveHorizontally(player.position.x, chaseSpeed);
        }

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;
    }

    private void Patrol()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.deltaTime;
            return;
        }

        float patrolEdge = patrolStartX + patrolDirection * patrolDistance;
        MoveHorizontally(patrolEdge, patrolSpeed);

        if (Mathf.Abs(transform.position.x - patrolEdge) <= 0.05f)
        {
            patrolDirection *= -1;
            pauseTimer = patrolPause;
        }
    }

    private void Attack()
    {
        State = EnemyState.Attack;

        if (attackTimer > 0f)
            return;

        AttackRequested?.Invoke(this, player, attackDamage);
        attackTimer = attackCooldown;
    }

    private void MoveHorizontally(float targetX, float speed)
    {
        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(
            position.x,
            targetX,
            speed * Time.deltaTime);

        transform.position = position;
    }

    private void ResetToPatrol()
    {
        State = EnemyState.Patrol;
        attackTimer = 0f;
        pauseTimer = patrolPause;
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;
    }

    /// <summary>플레이어 참조를 직접 지정합니다.</summary>
    public void SetPlayer(Transform targetPlayer)
    {
        player = targetPlayer;

        if (player == null)
            ResetToPatrol();
    }

    /// <summary>포섭, 기절 등으로 적의 행동을 멈추거나 다시 활성화합니다.</summary>
    public void SetNeutralized(bool value)
    {
        neutralized = value;

        if (neutralized)
            State = EnemyState.Disabled;
        else
            ResetToPatrol();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
