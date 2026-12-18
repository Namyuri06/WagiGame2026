using System;
using UnityEngine;

/// <summary>
/// 게임 상태가 바뀔 때 각 파트가 알리고, UI(HUD)가 구독하는 공용 이벤트 모음.
/// 값을 바꾸는 쪽(플레이어, 군단, 전투 시스템)이 바뀐 시점에 Raise 메서드를 한 번 호출한다.
/// 식별자는 docs/TEAM_WORKFLOW.md의 공통 데이터 이름(playerHp, minionCount, bribedHumanCount,
/// eyeAttackCooldown)을 따른다. UI는 매 프레임 다른 스크립트의 변수를 읽지 않고 이 이벤트만 구독한다.
/// </summary>
public static class GameStateEvents
{
    /// <summary>(playerHp, maxHp)</summary>
    public static event Action<float, float> PlayerHpChanged;

    /// <summary>(minionCount) 동료 비둘기 수</summary>
    public static event Action<int> MinionCountChanged;

    /// <summary>(bribedHumanCount) 포섭한 인간 수</summary>
    public static event Action<int> BribedHumanCountChanged;

    /// <summary>(남은 대기 시간, 전체 대기 시간 eyeAttackCooldown) 스킬을 쓴 순간 (eyeAttackCooldown, eyeAttackCooldown)으로 호출</summary>
    public static event Action<float, float> EyeAttackCooldownChanged;

    /// <summary>(남은 대기 시간, 전체 대기 시간) 응가 폭격을 쓴 순간 (전체, 전체)로 호출</summary>
    public static event Action<float, float> PoopBombCooldownChanged;

    // 마지막으로 알린 값. UI가 늦게 켜져도 현재 상태를 바로 그릴 수 있게 보관한다.
    public static bool HasPlayerHp { get; private set; }
    public static float LastPlayerHp { get; private set; }
    public static float LastMaxHp { get; private set; }
    public static bool HasMinionCount { get; private set; }
    public static int LastMinionCount { get; private set; }
    public static bool HasBribedHumanCount { get; private set; }
    public static int LastBribedHumanCount { get; private set; }

    public static void RaisePlayerHpChanged(float playerHp, float maxHp)
    {
        HasPlayerHp = true;
        LastPlayerHp = playerHp;
        LastMaxHp = maxHp;
        PlayerHpChanged?.Invoke(playerHp, maxHp);
    }

    public static void RaiseMinionCountChanged(int minionCount)
    {
        HasMinionCount = true;
        LastMinionCount = minionCount;
        MinionCountChanged?.Invoke(minionCount);
    }

    public static void RaiseBribedHumanCountChanged(int bribedHumanCount)
    {
        HasBribedHumanCount = true;
        LastBribedHumanCount = bribedHumanCount;
        BribedHumanCountChanged?.Invoke(bribedHumanCount);
    }

    public static void RaiseEyeAttackCooldownChanged(float remaining, float eyeAttackCooldown)
    {
        EyeAttackCooldownChanged?.Invoke(remaining, eyeAttackCooldown);
    }

    public static void RaisePoopBombCooldownChanged(float remaining, float cooldown)
    {
        PoopBombCooldownChanged?.Invoke(remaining, cooldown);
    }

    // 플레이 모드에 들어갈 때마다 이전 판의 값과 구독을 비운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        PlayerHpChanged = null;
        MinionCountChanged = null;
        BribedHumanCountChanged = null;
        EyeAttackCooldownChanged = null;
        PoopBombCooldownChanged = null;
        HasPlayerHp = false;
        HasMinionCount = false;
        HasBribedHumanCount = false;
        LastPlayerHp = 0f;
        LastMaxHp = 0f;
        LastMinionCount = 0;
        LastBribedHumanCount = 0;
    }
}
