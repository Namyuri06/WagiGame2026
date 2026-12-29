
using UnityEngine;

/// <summary>
/// Tracks whether this pigeon has joined a player's minion roster.
/// Recruitment success is decided by the owning gameplay system and passed
/// to MinionRoster.TryRecruit; this component does not decide combat outcomes.
/// </summary>
[RequireComponent(typeof(MinionFollower))]
public sealed class MinionMember : MonoBehaviour
{
    private MinionRoster roster;
    private MobHealth health;
    public AllyAppearance Appearance { get; private set; }
    [SerializeField, Min(1f)] private float maxHealth = 40f;

    public bool IsRecruited { get; private set; }
    public MinionRoster Roster => roster;
    internal int PopulationId { get; private set; }

    private void Awake()
    {
        health = MobHealth.GetOrAdd(gameObject);
        health.Initialize(maxHealth);
    }

    public bool ApplySkillHit(float damage, MinionRoster targetRoster)
    {
        if (IsRecruited || targetRoster == null || damage <= 0f) return false;
        GameplaySignals.Emit(GameCue.EnemyHit, transform.position);
        if (!health.TakeDamage(damage) || !targetRoster.TryRecruit(this)) return false;
        GameplaySignals.Emit(GameCue.PigeonRecruited, transform.position);
        return true;
    }

    internal bool TryJoin(MinionRoster targetRoster)
    {
        if (IsRecruited || targetRoster == null || health == null || health.CurrentHealth > 0f)
        {
            return false;
        }

        roster = targetRoster;
        PopulationId = GetInstanceID();
        IsRecruited = true;
        health.SetVisible(false);
        Appearance = AllyAppearance.SetRecruited(gameObject, true, targetRoster.FollowTarget);
        return true;
    }

    internal void Leave(MinionRoster sourceRoster)
    {
        if (roster != sourceRoster)
        {
            return;
        }

        roster = null;
        IsRecruited = false;
        AllyAppearance.SetRecruited(gameObject, false);
        if (health != null) health.Initialize(maxHealth);
    }

    private void OnDestroy()
    {
        // Destruction (including scene unload) removes this member once.
        // A temporary SetActive(false) does not remove a recruited minion.
        if (roster != null)
        {
            roster.Remove(this);
        }
    }
}
