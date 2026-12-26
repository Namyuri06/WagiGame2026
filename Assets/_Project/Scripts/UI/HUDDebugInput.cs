using UnityEngine;

/// <summary>
/// HUD 확인용 테스트 키. 다른 파트의 시스템이 아직 이벤트를 보내지 않을 때 가짜 값을 보낸다.
/// 1: 체력 -10   2: 체력 +10   3: 동료 비둘기 +1   4: 포섭 인간 +1
/// 5: 눈빛 공격 대기 3초   6: 응가 폭격 대기 5초
/// 7: 해피 엔딩   8: 노멀 엔딩   9: 배드 엔딩 (체력이 0이 돼도 배드 엔딩)
/// 실제 시스템이 연결되면 이 컴포넌트는 지우거나 체크를 꺼 두세요.
/// </summary>
public class HUDDebugInput : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHp = 100f;

    private float playerHp;
    private int minionCount;
    private int bribedHumanCount;

    private void Start()
    {
        playerHp = maxHp;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            playerHp = Mathf.Max(0f, playerHp - 10f);
            GameStateEvents.RaisePlayerHpChanged(playerHp, maxHp);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            playerHp = Mathf.Min(maxHp, playerHp + 10f);
            GameStateEvents.RaisePlayerHpChanged(playerHp, maxHp);
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            minionCount++;
            GameStateEvents.RaiseMinionCountChanged(minionCount);
        }

        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            bribedHumanCount++;
            GameStateEvents.RaiseBribedHumanCountChanged(bribedHumanCount);
        }

        if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            GameStateEvents.RaiseEyeAttackCooldownChanged(3f, 3f);
        }

        if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            GameStateEvents.RaisePoopBombCooldownChanged(5f, 5f);
        }

        if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            EndingFlow.Show(EndingType.Happy);
        }

        if (Input.GetKeyDown(KeyCode.Alpha8))
        {
            EndingFlow.Show(EndingType.Normal);
        }

        if (Input.GetKeyDown(KeyCode.Alpha9))
        {
            EndingFlow.Show(EndingType.Bad);
        }
    }
}
