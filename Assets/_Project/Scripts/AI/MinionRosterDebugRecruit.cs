using UnityEngine;

/// <summary>Temporary editor test helper. Remove after recruitment hookup is implemented.</summary>
[RequireComponent(typeof(MinionRoster))]
public sealed class MinionRosterDebugRecruit : MonoBehaviour
{
    [SerializeField] private MinionMember target;
    private MinionRoster roster;

    private void Awake() => roster = GetComponent<MinionRoster>();

    [ContextMenu("TEST Recruit Target Pigeon")]
    private void RecruitTarget()
    {
        if (target == null)
        {
            Debug.LogWarning("Assign a NeutralPigeon in Target first.", this);
            return;
        }

        target.ApplySkillHit(float.MaxValue, roster);
        bool recruited = target.ApplySkillHit(float.MaxValue, roster);
        Debug.Log($"Recruit result: {recruited}; roster count: {roster.MinionCount}", this);
    }
}
