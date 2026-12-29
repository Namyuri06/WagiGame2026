using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 부하 비둘기 명단과 대형 위치를 관리합니다.
/// 모집 또는 제거가 성공했을 때 인원수 변경을 알립니다.
/// </summary>
[DisallowMultipleComponent]
public sealed class MinionRoster : MonoBehaviour
{
    private readonly List<MinionMember> members = new List<MinionMember>();

    [Header("Follower formation")]
    [SerializeField] private SpriteRenderer facingSprite;
    [SerializeField, Min(0f)] private float followDistance = 0.9f;
    [SerializeField, Min(0f)] private float memberSpacing = 0.65f;
    [SerializeField, Min(0f)] private float followSpeed = 6f;
    [SerializeField, Min(0.01f)] private float smoothTime = 0.12f;

    /// <summary>모집 시 +1, 제거 시 -1을 전달합니다.</summary>
    public event Action<int> MinionCountDeltaRequested;

    public int MinionCount => members.Count;

    /// <summary>군단을 이끄는 플레이어 Transform입니다.</summary>
    public Transform FollowTarget => transform;

    public float FollowSpeed => followSpeed;
    public float SmoothTime => smoothTime;

    /// <summary>모집 순서 인덱스를 반환합니다. 명단에 없으면 -1입니다.</summary>
    public int GetMemberIndex(MinionMember member)
    {
        if (ReferenceEquals(member, null))
            return -1;

        return members.IndexOf(member);
    }

    /// <summary>모집 순서에 따라 한 줄 대형 위치를 계산합니다.</summary>
    public bool TryGetFollowPosition(MinionMember member, out Vector3 position)
    {
        int index = GetMemberIndex(member);

        if (index < 0)
        {
            position = default;
            return false;
        }

        float facing = GetFacingDirection();
        Vector3 leaderPosition = FollowTarget.position;

        // 인간 동료와 번갈아 서는 위치를 공통 대형에서 가져옵니다.
        float distanceBehindPlayer = member.Appearance != null ? member.Appearance.FollowDistance
            : followDistance + Mathf.Min(index, AllyAppearance.VisibleLimit - 1) * memberSpacing;

        position = leaderPosition + new Vector3(
            -facing * distanceBehindPlayer,
            0f,
            0f);

        return true;
    }

    /// <summary>
    /// 모집 성공이 확인된 비둘기를 군단에 한 번 등록합니다.
    /// </summary>
    public bool TryRecruit(MinionMember member)
    {
        if (member == null || members.Contains(member) || !member.TryJoin(this))
            return false;

        members.Add(member);

        GamePopulation.AddMinion(member.PopulationId);
        MinionCountDeltaRequested?.Invoke(1);

        return true;
    }

    /// <summary>군단원을 한 번 제거합니다.</summary>
    public bool Remove(MinionMember member)
    {
        // OnDestroy에서는 Unity의 ==가 파괴 중인 컴포넌트를 null로 볼 수 있어
        // C# 참조 자체를 확인합니다.
        if (ReferenceEquals(member, null))
            return false;

        int memberIndex = members.IndexOf(member);

        if (memberIndex < 0)
            return false;

        members.RemoveAt(memberIndex);
        member.Leave(this);

        GamePopulation.RemoveMinion(member.PopulationId);
        MinionCountDeltaRequested?.Invoke(-1);

        return true;
    }

    private void OnDestroy()
    {
        if (members.Count == 0)
            return;

        var departingMembers = new List<MinionMember>(members);
        int removedCount = departingMembers.Count;
        members.Clear();

        foreach (MinionMember member in departingMembers)
        {
            if (!ReferenceEquals(member, null))
                GamePopulation.RemoveMinion(member.PopulationId);
            if (member != null)
                member.Leave(this);
        }

        MinionCountDeltaRequested?.Invoke(-removedCount);

    }

    private float GetFacingDirection()
    {
        if (facingSprite != null)
            return facingSprite.flipX ? -1f : 1f;

        return transform.localScale.x < 0f ? -1f : 1f;
    }
}
