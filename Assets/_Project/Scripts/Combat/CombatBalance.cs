using UnityEngine;

[CreateAssetMenu(menuName = "WagiGame/Combat Balance")]
public sealed class CombatBalance : ScriptableObject
{
    [Header("Eye attack")]
    [Min(0.1f)] public float eyeDamage = 20f;
    [Min(0.1f)] public float eyeCooldown = 2f;
    [Header("Poop bomb")]
    [Min(0.1f)] public float poopDamage = 30f;
    [Min(0.1f)] public float poopCooldown = 5f;

}
