using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>엔딩 종류. Happy = 비둘기 왕, Normal = 원래 삶으로, Bad = 비둘기 통구이.</summary>
public enum EndingType
{
    Happy,
    Normal,
    Bad
}

/// <summary>
/// 엔딩 화면으로 넘어가는 입구.
/// 스테이지가 끝나면 EndingFlow.Show(EndingType.Happy) 처럼 한 줄만 부르면 된다.
/// 플레이어 체력이 0이 되면(GameStateEvents.PlayerHpChanged) 자동으로 배드 엔딩으로 간다.
/// </summary>
public static class EndingFlow
{
    public const string EndingSceneName = "EndingScene";

    /// <summary>체력 0일 때 자동으로 배드 엔딩을 띄울지. 다른 파트가 직접 처리하면 false로 바꾸면 된다.</summary>
    public static bool AutoBadEndingOnDeath = true;

    public static EndingType LastEnding { get; private set; } = EndingType.Normal;
    public static bool HasEnding { get; private set; }

    public static void BeginRun()
    {
        LastEnding = EndingType.Normal;
        HasEnding = false;
        AutoBadEndingOnDeath = true;
    }

    public static void Show(EndingType ending)
    {
        if (HasEnding) return;
        LastEnding = ending;
        HasEnding = true;
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(EndingSceneName))
        {
            Debug.LogWarning($"[EndingFlow] '{EndingSceneName}' 씬이 Build Settings에 없어요.");
            return;
        }

        SceneManager.LoadScene(EndingSceneName);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        BeginRun();
    }

    // GameStateEvents가 SubsystemRegistration에서 이벤트를 비우므로, 그 뒤에 구독한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Subscribe()
    {
        GameStateEvents.PlayerHpChanged -= HandlePlayerHpChanged;
        GameStateEvents.PlayerHpChanged += HandlePlayerHpChanged;
    }

    private static void HandlePlayerHpChanged(float playerHp, float maxHp)
    {
        if (!AutoBadEndingOnDeath || maxHp <= 0f || playerHp > 0f)
            return;

        if (SceneManager.GetActiveScene().name == EndingSceneName)
            return;

        Show(EndingType.Bad);
    }
}
