using UnityEngine;

/// <summary>플레이어의 스킬 판정, 체력, 음식 성장을 담당합니다.</summary>
[DisallowMultipleComponent]
public sealed class PlayerCombat : MonoBehaviour
{
    [SerializeField] private CombatBalance balance;
    [SerializeField] private Sprite breadSprite;
    [SerializeField, Min(1f)] private float maxHp = 100f;
    [SerializeField, Min(0f)] private float foodHealing = 10f;
    [SerializeField, Min(1)] private int foodPerGrowth = 5;
    [SerializeField, Min(0f)] private float growthHp = 10f;
    [Header("Food spawning")]
    [SerializeField, Min(0f)] private float firstFoodDelay = 25f;
    [SerializeField, Min(1f)] private float minFoodInterval = 40f;
    [SerializeField, Min(1f)] private float maxFoodInterval = 60f;
    [SerializeField, Min(0.1f)] private float foodScale = 1.4f;
    [SerializeField, Min(0.1f)] private float eyeRange = 9f;
    [SerializeField, Min(0.1f)] private float hitHeight = 1.5f;
    [SerializeField, Min(0.1f)] private float poopRange = 7f;
    [SerializeField] private KeyCode eyeKey = KeyCode.R;
    [SerializeField] private KeyCode poopKey = KeyCode.E;

    private SpriteRenderer facing;
    private float hp, eyeRemaining, poopRemaining;
    private int foodCount;
    private bool dead;
    private float nextFoodSpawn;
    private GameObject activeFood;

    public float PlayerHp => hp;
    public int FoodCount => foodCount;
    public float EyeAttackCooldown => balance != null ? balance.eyeCooldown : 2f;
    public float PoopBombCooldown => balance != null ? balance.poopCooldown : 5f;
    private float Direction => facing != null && facing.flipX ? -1f : 1f;

    private void Awake()
    {
        facing = GetComponent<SpriteRenderer>();
        hp = maxHp;
    }

    private void OnEnable()
    {
        GameplaySignals.PlayerDamageRequested += HandleDamage;
        GameplaySignals.Cue += HandleCue;
    }

    private void Start()
    {
        GameStateEvents.RaisePlayerHpChanged(hp, maxHp);
        GameStateEvents.RaiseMinionCountChanged(GamePopulation.MinionCount);
        GameStateEvents.RaiseBribedHumanCountChanged(GamePopulation.BribedHumanCount);
        nextFoodSpawn = Time.time + firstFoodDelay;
    }

    private void OnDisable()
    {
        GameplaySignals.PlayerDamageRequested -= HandleDamage;
        GameplaySignals.Cue -= HandleCue;
    }

    private void Update()
    {
        if (dead) return;
        eyeRemaining = Mathf.Max(0f, eyeRemaining - Time.deltaTime);
        poopRemaining = Mathf.Max(0f, poopRemaining - Time.deltaTime);
        if (Input.GetKeyDown(eyeKey)) UseEyeAttack();
        if (Input.GetKeyDown(poopKey)) UsePoopBomb();
        if (Time.time >= nextFoodSpawn && activeFood == null)
        {
            Vector3 position = transform.position + new Vector3(Direction * Random.Range(3f, 7f), 0f, 0f);
            PlayerMove movement = GetComponent<PlayerMove>();
            if (movement != null) position.y = movement.GroundY;
            SpawnFood(position);
        }
    }

    private bool InFront(Vector3 point, float range)
    {
        Vector3 delta = point - transform.position;
        float forward = delta.x * Direction;
        return forward >= -0.5f && forward <= range && Mathf.Abs(delta.y) <= hitHeight;
    }

    // 모바일 버튼에서도 호출할 수 있습니다.
    public void UseEyeAttack()
    {
        if (dead || eyeRemaining > 0f) return;
        eyeRemaining = EyeAttackCooldown;
        GameStateEvents.RaiseEyeAttackCooldownChanged(eyeRemaining, EyeAttackCooldown);
        GameplaySignals.Emit(GameCue.EyeAttack, transform.position);
        float damage = balance != null ? balance.eyeDamage : 20f;
        foreach (HumanEnemyAI human in FindObjectsByType<HumanEnemyAI>(FindObjectsSortMode.None))
            if (InFront(human.transform.position, eyeRange)) human.ApplySkillHit(damage, transform);
        MinionRoster roster = GetComponent<MinionRoster>();
        if (roster != null)
            foreach (MinionMember pigeon in FindObjectsByType<MinionMember>(FindObjectsSortMode.None))
                if (!pigeon.IsRecruited && InFront(pigeon.transform.position, eyeRange))
                    pigeon.ApplySkillHit(damage, roster);
    }

    public void UsePoopBomb()
    {
        if (dead || poopRemaining > 0f) return;
        poopRemaining = PoopBombCooldown;
        GameStateEvents.RaisePoopBombCooldownChanged(poopRemaining, PoopBombCooldown);
        GameplaySignals.Emit(GameCue.PoopBomb, transform.position);
        float damage = balance != null ? balance.poopDamage : 30f;
        foreach (HumanEnemyAI human in FindObjectsByType<HumanEnemyAI>(FindObjectsSortMode.None))
            if (InFront(human.transform.position, poopRange)) human.ApplySkillHit(damage, transform);
        MinionRoster roster = GetComponent<MinionRoster>();
        if (roster != null)
            foreach (MinionMember pigeon in FindObjectsByType<MinionMember>(FindObjectsSortMode.None))
                if (!pigeon.IsRecruited && InFront(pigeon.transform.position, poopRange))
                    pigeon.ApplySkillHit(damage, roster);
    }

    private void HandleDamage(Transform target, float damage)
    {
        if (target != transform || dead || damage <= 0f) return;
        hp = Mathf.Max(0f, hp - damage);
        dead = hp <= 0f;
        GameplaySignals.Emit(GameCue.PlayerHit, transform.position);
        GameStateEvents.RaisePlayerHpChanged(hp, maxHp);
    }

    public void CollectFood()
    {
        if (dead) return;
        foodCount++;
        if (foodCount % foodPerGrowth == 0) maxHp += growthHp;
        hp = Mathf.Min(maxHp, hp + foodHealing);
        GameplaySignals.Emit(GameCue.FoodCollected, transform.position);
        GameStateEvents.RaisePlayerHpChanged(hp, maxHp);
    }

    private void HandleCue(GameCue cue, Vector3 position)
    {
        if (cue == GameCue.Tribute && Time.time >= nextFoodSpawn && activeFood == null)
            SpawnFood(position);
    }

    private void SpawnFood(Vector3 position)
    {
        if (breadSprite == null) return;
        GameObject food = new GameObject("Bread");
        food.transform.position = position;
        food.transform.localScale = Vector3.one * foodScale;
        SpriteRenderer renderer = food.AddComponent<SpriteRenderer>();
        renderer.sprite = breadSprite;
        renderer.sortingOrder = 20;
        food.AddComponent<FoodPickup>().Initialize(this);
        activeFood = food;
        nextFoodSpawn = Time.time + Random.Range(minFoodInterval, Mathf.Max(minFoodInterval, maxFoodInterval));
        Destroy(food, 35f);
    }
}
