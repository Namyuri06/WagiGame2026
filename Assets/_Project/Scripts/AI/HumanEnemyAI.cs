using System;
using UnityEngine;

/// <summary>일반 인간의 순찰, 공격 예고, 포섭 및 상납을 관리합니다.</summary>
public sealed class HumanEnemyAI : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Attack, Disabled, Converting, Tribute }
    public enum HumanType { Adult, Child, Sweeper }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private HumanType humanType;
    [SerializeField] private bool randomType = true;
    [SerializeField, Min(1f)] private float childHealth = 40f;
    [SerializeField, Min(1f)] private float adultHealth = 65f;
    [SerializeField, Min(1f)] private float sweeperHealth = 100f;
    [SerializeField, Min(0f)] private float conversionTime = 0.7f;
    [SerializeField, Min(0.1f)] private float tributeInterval = 8f;
    [Header("Patrol and combat")]
    [SerializeField, Min(0f)] private float patrolDistance = 3f;
    [SerializeField, Min(0f)] private float patrolSpeed = 1.5f;
    [SerializeField, Min(0f)] private float patrolPause = 0.5f;
    [SerializeField, Min(0f)] private float detectionRange = 6f;
    [SerializeField, Min(0f)] private float loseTargetRange = 8f;
    [SerializeField, Min(0f)] private float attackRange = 1.2f;
    [SerializeField, Min(0f)] private float chaseSpeed = 2.5f;
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.2f;
    [SerializeField, Min(0f)] private float attackDamage = 12f;
    [SerializeField, Min(0.05f)] private float attackWindup = 0.4f;

    public event Action<HumanEnemyAI, Transform, float> AttackRequested;
    public event Action<HumanEnemyAI, Transform, float> AttackStarted;
    public event Action<HumanEnemyAI> TributeRequested;
    public EnemyState State { get; private set; } = EnemyState.Patrol;
    public HumanType Type => humanType;
    public bool IsNeutralized => State == EnemyState.Disabled || IsBribed;
    public bool IsBribed => State == EnemyState.Converting || State == EnemyState.Tribute;
    public float Health => health != null ? health.CurrentHealth : 0f;

    private MobHealth health;
    private AllyAppearance appearance;
    private float allyFollowSpeed = 6f;
    private float patrolStartX, pauseTimer, attackTimer, windupTimer, conversionTimer, tributeTimer;
    private int patrolDirection = 1, populationId;
    private bool counted, windingUp;

    private void Awake()
    {
        populationId = GetInstanceID();
        if (randomType) humanType = (HumanType)UnityEngine.Random.Range(0, 3);
        health = MobHealth.GetOrAdd(gameObject);
        health.Initialize(humanType == HumanType.Child ? childHealth : humanType == HumanType.Sweeper ? sweeperHealth : adultHealth);
        patrolStartX = transform.position.x;
    }

    private void OnEnable()
    {
        if (State == EnemyState.Tribute && !counted)
        {
            counted = true;
            GamePopulation.AddHuman(populationId);
        }
    }

    private void OnDisable()
    {
        if (counted) { counted = false; GamePopulation.RemoveHuman(populationId); }
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target != null) player = target.transform;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (State == EnemyState.Disabled) return;
        if (State == EnemyState.Converting)
        {
            conversionTimer -= dt;
            if (conversionTimer <= 0f)
            {
                State = EnemyState.Tribute;
                tributeTimer = tributeInterval;
                appearance = AllyAppearance.SetRecruited(gameObject, true, player);
                if (!counted) { counted = true; GamePopulation.AddHuman(populationId); }
                GameplaySignals.Emit(GameCue.HumanRecruited, transform.position);
            }
            return;
        }
        if (State == EnemyState.Tribute)
        {
            if (player != null && appearance == null)
            {
                var facing = player.GetComponent<SpriteRenderer>();
                float direction = facing != null && facing.flipX ? -1f : 1f;
                float distanceBehind = appearance != null ? appearance.FollowDistance : 1.05f;
                MoveHorizontally(player.position.x - direction * distanceBehind, allyFollowSpeed);
            }
            tributeTimer -= dt;
            if (tributeTimer <= 0f)
            {
                tributeTimer = tributeInterval;
                TributeRequested?.Invoke(this);
                GameplaySignals.Emit(GameCue.Tribute, transform.position);
            }
            return;
        }
        if (player == null) return;
        attackTimer = Mathf.Max(0f, attackTimer - dt);
        float distance = Mathf.Abs(player.position.x - transform.position.x);
        bool inRange = distance <= attackRange && Mathf.Abs(player.position.y - transform.position.y) <= 1.5f;
        if (windingUp)
        {
            if (!inRange) { windingUp = false; State = EnemyState.Chase; }
            else
            {
                windupTimer -= dt;
                if (windupTimer <= 0f)
                {
                    windingUp = false;
                    AttackRequested?.Invoke(this, player, attackDamage);
                    GameplaySignals.RequestPlayerDamage(player, attackDamage);
                }
                return;
            }
        }
        if (State == EnemyState.Patrol && distance <= detectionRange) State = EnemyState.Chase;
        else if (State != EnemyState.Patrol && distance > loseTargetRange) ResetToPatrol();

        if (State == EnemyState.Patrol)
        {
            if (pauseTimer > 0f) { pauseTimer -= dt; return; }
            float edge = patrolStartX + patrolDirection * patrolDistance;
            MoveHorizontally(edge, patrolSpeed);
            if (Mathf.Abs(transform.position.x - edge) < 0.05f)
            {
                patrolDirection *= -1;
                pauseTimer = patrolPause;
            }
            return;
        }
        if (inRange)
        {
            State = EnemyState.Attack;
            if (attackTimer <= 0f)
            {
                windingUp = true;
                windupTimer = attackWindup;
                attackTimer = Mathf.Max(attackCooldown, attackWindup + 0.1f);
                AttackStarted?.Invoke(this, player, attackWindup);
            }
        }
        else
        {
            State = EnemyState.Chase;
            MoveHorizontally(player.position.x, chaseSpeed * (humanType == HumanType.Child ? 1.35f : 1f));
        }
    }

    public void SetPlayer(Transform targetPlayer)
    {
        player = targetPlayer;
        if (player == null && !IsBribed) ResetToPatrol();
    }

    public bool ApplySkillHit(float damage, Transform recruiter)
    {
        if (IsNeutralized || damage <= 0f || recruiter == null) return false;
        GameplaySignals.Emit(GameCue.EnemyHit, transform.position);
        return health.TakeDamage(damage) && TryBribe(recruiter);
    }

    public bool TryBribe(Transform recruiter)
    {
        if (IsNeutralized || recruiter == null || health == null || health.CurrentHealth > 0f) return false;
        player = recruiter;
        var movement = recruiter.GetComponent<PlayerMove>();
        allyFollowSpeed = Mathf.Max(chaseSpeed, movement != null ? movement.moveSpeed * 1.3f : 6f);
        State = EnemyState.Converting;
        conversionTimer = conversionTime;
        attackTimer = 0f;
        windingUp = false;
        health.SetVisible(false);
        return true;
    }

    public void SetNeutralized(bool value)
    {
        if (IsBribed) return;
        if (value) { State = EnemyState.Disabled; windingUp = false; health.SetVisible(false); }
        else { health.Initialize(health.MaxHealth); ResetToPatrol(); }
    }

    private void ResetToPatrol()
    {
        State = EnemyState.Patrol;
        attackTimer = 0f;
        windingUp = false;
        pauseTimer = patrolPause;
    }

    private void MoveHorizontally(float targetX, float speed)
    {
        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(position.x, targetX, speed * Time.deltaTime);
        transform.position = position;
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
