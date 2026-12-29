using System.Collections.Generic;
using UnityEngine;

/// <summary>포섭 동료의 외형과 화면에 표시할 대형 슬롯을 관리합니다.</summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class AllyAppearance : MonoBehaviour
{
    public const int VisibleLimit = 3;
    private const float FirstDistance = 1.05f;
    private const float FormationSpacing = 0.65f;
    private static readonly List<AllyAppearance> allies = new List<AllyAppearance>();
    [SerializeField, Range(0.3f, 1f)] private float size = 0.55f;
    [SerializeField] private Color allyTint = new Color(0.65f, 1f, 0.9f, 1f);
    private SpriteRenderer original, body;
    private bool originalEnabled;
    private bool isPigeon;
    private Transform leader;
    private SpriteRenderer leaderSprite;
    private float approachSpeed = 8f;
    private bool inFormation;
    public int Slot { get; private set; } = -1;
    public float FollowDistance { get; private set; }

    public static AllyAppearance SetRecruited(GameObject target, bool recruited, Transform followTarget = null)
    {
        var appearance = target.GetComponent<AllyAppearance>();
        if (appearance == null && recruited) appearance = target.AddComponent<AllyAppearance>();
        if (appearance != null)
        {
            appearance.leader = recruited ? followTarget : null;
            appearance.leaderSprite = followTarget != null ? followTarget.GetComponent<SpriteRenderer>() : null;
            var movement = followTarget != null ? followTarget.GetComponent<PlayerMove>() : null;
            appearance.approachSpeed = movement != null ? Mathf.Max(8f, movement.moveSpeed * 1.5f) : 8f;
            appearance.inFormation = false;
            appearance.enabled = recruited;
        }
        return appearance;
    }

    private void Awake()
    {
        original = GetComponent<SpriteRenderer>();
        isPigeon = GetComponent<MinionMember>() != null;
        if (original == null) return;
        var visual = new GameObject("Ally Visual");
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * size;
        body = visual.AddComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (original == null) return;
        originalEnabled = original.enabled;
        original.enabled = false;
        allies.Add(this);
        RefreshSlots();
        SyncVisual();
    }

    private void OnDisable()
    {
        if (original != null) original.enabled = originalEnabled;
        if (body != null) body.enabled = false;
        allies.Remove(this);
        inFormation = false;
        Slot = -1;
        RefreshSlots();
    }

    private static void RefreshSlots()
    {
        int pigeons = 0, humans = 0;
        for (int i = 0; i < allies.Count; i++)
        {
            var ally = allies[i];
            if (ally == null) continue;
            int index = ally.isPigeon ? pigeons++ : humans++;
            ally.Slot = index < VisibleLimit ? index : -1;
        }

        // 그림 크기에 관계없이 모든 동료의 중심을 같은 간격으로 배치합니다.
        int formationIndex = 0;
        for (int slot = 0; slot < VisibleLimit; slot++)
        {
            for (int kind = 0; kind < 2; kind++)
            {
                var ally = FindSlot(kind == 0, slot);
                if (ally == null) continue;
                ally.FollowDistance = FirstDistance + formationIndex++ * FormationSpacing;
            }
        }
        foreach (var ally in allies)
            if (ally != null && ally.Slot < 0) ally.FollowDistance = FirstDistance + Mathf.Max(0, formationIndex - 1) * FormationSpacing;
    }

    private static AllyAppearance FindSlot(bool pigeon, int slot)
    {
        foreach (var ally in allies)
            if (ally != null && ally.isPigeon == pigeon && ally.Slot == slot) return ally;
        return null;
    }

    private void LateUpdate()
    {
        if (leader != null)
        {
            float direction = leaderSprite != null && leaderSprite.flipX ? -1f : 1f;
            float targetX = leader.position.x - direction * FollowDistance;
            var position = transform.position;
            position.x = inFormation ? targetX : Mathf.MoveTowards(position.x, targetX, approachSpeed * Time.deltaTime);
            if (Mathf.Abs(position.x - targetX) < 0.001f) inFormation = true;
            transform.position = position;
        }
        SyncVisual();
    }

    private void SyncVisual()
    {
        if (original == null || body == null) return;
        bool visible = Slot >= 0;
        body.enabled = visible;
        if (!visible) return;
        if (original.sprite != null)
        {
            // 축소 전 스프라이트의 밑면을 기준으로 발이 같은 높이에 오도록 맞춥니다.
            var bounds = original.sprite.bounds;
            float bottom = original.flipY ? -bounds.max.y : bounds.min.y;
            float centerX = bounds.center.x * (original.flipX ? -1f : 1f);
            body.transform.localPosition = new Vector3(-centerX * size, bottom * (1f - size), 0f);
        }
        body.sprite = original.sprite;
        body.flipX = original.flipX;
        body.flipY = original.flipY;
        body.sortingLayerID = original.sortingLayerID;
        body.sortingOrder = original.sortingOrder;
        body.color = original.color * allyTint;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => allies.Clear();
}
