using System;
using UnityEngine;

public enum GameCue
{
    EyeAttack, PoopBomb, PigeonRecruited, HumanRecruited,
    Tribute, PlayerHit, FoodCollected, HumanDefeated, EnemyHit
}

/// <summary>연출과 게임 규칙을 분리하는 위치 기반 알림입니다.</summary>
public static class GameplaySignals
{
    public static event Action<GameCue, Vector3> Cue;
    public static event Action<Transform, float> PlayerDamageRequested;

    public static void Emit(GameCue cue, Vector3 position) => Cue?.Invoke(cue, position);
    public static void RequestPlayerDamage(Transform target, float damage)
        => PlayerDamageRequested?.Invoke(target, damage);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Cue = null;
        PlayerDamageRequested = null;
    }
}
