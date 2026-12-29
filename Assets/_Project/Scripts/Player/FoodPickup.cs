using UnityEngine;

/// <summary>플레이어가 가까워지면 한 번 획득되는 음식입니다.</summary>
public sealed class FoodPickup : MonoBehaviour
{
    private PlayerCombat owner;
    private float pickupDelay;
    private bool collected;

    public void Initialize(PlayerCombat player, float delay = 0.25f)
    {
        owner = player;
        pickupDelay = delay;
    }

    private void Update()
    {
        if (collected || owner == null) return;
        pickupDelay -= Time.deltaTime;
        if (pickupDelay > 0f || Mathf.Abs(transform.position.x - owner.transform.position.x) > 1.1f || Mathf.Abs(transform.position.y - owner.transform.position.y) > 1.4f) return;
        collected = true;
        owner.CollectFood();
        Destroy(gameObject);
    }
}
