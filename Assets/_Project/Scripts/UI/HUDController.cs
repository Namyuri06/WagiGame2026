using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 화면 HUD. GameStateEvents를 구독해서 체력, 동료 비둘기 수, 포섭한 인간 수, 스킬 대기 시간을 그린다.
/// 켜질 때 구독하고 꺼질 때 구독을 해제한다.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("체력")]
    [SerializeField] private Image hpFill;
    [Tooltip("체력바가 줄어드는 속도 (1초에 전체 길이의 몇 배)")]
    [SerializeField, Min(0.1f)] private float hpFillSpeed = 3f;

    [Header("인원")]
    [SerializeField] private TMP_Text minionCountText;
    [SerializeField] private TMP_Text bribedHumanCountText;

    [Header("스킬")]
    [SerializeField] private SkillSlotUI eyeAttackSlot;
    [SerializeField] private SkillSlotUI poopBombSlot;

    private float targetHpFill = 1f;

    private void OnEnable()
    {
        GameStateEvents.PlayerHpChanged += HandlePlayerHpChanged;
        GameStateEvents.MinionCountChanged += HandleMinionCountChanged;
        GameStateEvents.BribedHumanCountChanged += HandleBribedHumanCountChanged;
        GameStateEvents.EyeAttackCooldownChanged += HandleEyeAttackCooldownChanged;
        GameStateEvents.PoopBombCooldownChanged += HandlePoopBombCooldownChanged;

        // 이미 알려진 값이 있으면 바로 그린다. 없으면 기본값(체력 가득, 인원 0).
        if (GameStateEvents.HasPlayerHp)
        {
            HandlePlayerHpChanged(GameStateEvents.LastPlayerHp, GameStateEvents.LastMaxHp);
            if (hpFill != null)
            {
                hpFill.fillAmount = targetHpFill;
            }
        }

        HandleMinionCountChanged(GameStateEvents.HasMinionCount ? GameStateEvents.LastMinionCount : 0);
        HandleBribedHumanCountChanged(GameStateEvents.HasBribedHumanCount ? GameStateEvents.LastBribedHumanCount : 0);
    }

    private void OnDisable()
    {
        GameStateEvents.PlayerHpChanged -= HandlePlayerHpChanged;
        GameStateEvents.MinionCountChanged -= HandleMinionCountChanged;
        GameStateEvents.BribedHumanCountChanged -= HandleBribedHumanCountChanged;
        GameStateEvents.EyeAttackCooldownChanged -= HandleEyeAttackCooldownChanged;
        GameStateEvents.PoopBombCooldownChanged -= HandlePoopBombCooldownChanged;
    }

    private void Update()
    {
        if (hpFill != null && !Mathf.Approximately(hpFill.fillAmount, targetHpFill))
        {
            hpFill.fillAmount = Mathf.MoveTowards(hpFill.fillAmount, targetHpFill, hpFillSpeed * Time.deltaTime);
        }
    }

    private void HandlePlayerHpChanged(float playerHp, float maxHp)
    {
        targetHpFill = maxHp > 0f ? Mathf.Clamp01(playerHp / maxHp) : 0f;
    }

    private void HandleMinionCountChanged(int minionCount)
    {
        if (minionCountText != null)
        {
            minionCountText.text = minionCount.ToString();
        }
    }

    private void HandleBribedHumanCountChanged(int bribedHumanCount)
    {
        if (bribedHumanCountText != null)
        {
            bribedHumanCountText.text = bribedHumanCount.ToString();
        }
    }

    private void HandleEyeAttackCooldownChanged(float remaining, float total)
    {
        if (eyeAttackSlot != null)
        {
            eyeAttackSlot.SetCooldown(remaining, total);
        }
    }

    private void HandlePoopBombCooldownChanged(float remaining, float total)
    {
        if (poopBombSlot != null)
        {
            poopBombSlot.SetCooldown(remaining, total);
        }
    }
}
