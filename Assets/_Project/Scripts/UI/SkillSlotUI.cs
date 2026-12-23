using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스킬 슬롯 하나의 대기 시간 표시. 어두운 덮개가 시계 반대 방향으로 줄어들고 남은 초를 보여 준다.
/// SetCooldown으로 남은 시간을 받으면 그 뒤로는 스스로 줄여 나간다.
/// </summary>
public class SkillSlotUI : MonoBehaviour
{
    [SerializeField] private Image cooldownOverlay;
    [SerializeField] private TMP_Text cooldownText;

    private float remaining;
    private float total;

    public bool IsCoolingDown => remaining > 0f && total > 0f;

    private void Awake()
    {
        Refresh();
    }

    public void SetCooldown(float remainingSeconds, float totalSeconds)
    {
        total = Mathf.Max(0f, totalSeconds);
        remaining = Mathf.Clamp(remainingSeconds, 0f, total);
        Refresh();
    }

    private void Update()
    {
        if (remaining <= 0f)
        {
            return;
        }

        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        Refresh();
    }

    private void Refresh()
    {
        bool cooling = IsCoolingDown;

        if (cooldownOverlay != null)
        {
            cooldownOverlay.enabled = cooling;
            cooldownOverlay.fillAmount = cooling ? remaining / total : 0f;
        }

        if (cooldownText != null)
        {
            cooldownText.enabled = cooling;
            if (cooling)
            {
                cooldownText.text = Mathf.CeilToInt(remaining).ToString();
            }
        }
    }
}
