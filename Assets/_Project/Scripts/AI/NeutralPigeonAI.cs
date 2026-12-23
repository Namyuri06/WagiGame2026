using UnityEngine;

/// <summary>
/// 포섭 전 비둘기는 자기 주변을 배회합니다.
/// 포섭된 뒤에는 MinionFollower가 이동을 맡습니다.
/// </summary>
[RequireComponent(typeof(MinionMember))]
public sealed class NeutralPigeonAI : MonoBehaviour
{
    [SerializeField, Min(0f)] private float wanderRadius = 2f;
    [SerializeField, Min(0f)] private float wanderSpeed = 1f;
    [SerializeField, Min(0.01f)] private float pointReachDistance = 0.15f;
    [SerializeField, Min(0f)] private float pauseMin = 0.5f;
    [SerializeField, Min(0f)] private float pauseMax = 1.5f;

    private MinionMember member;
    private Vector3 homePosition;
    private Vector3 wanderTarget;
    private float pauseUntil;

    private void Awake()
    {
        member = GetComponent<MinionMember>();
        homePosition = transform.position;
        ChooseWanderTarget();
    }

    private void Update()
    {
        if (member.IsRecruited)
            return;

        if (Time.time < pauseUntil)
            return;

        if ((wanderTarget - transform.position).sqrMagnitude
            <= pointReachDistance * pointReachDistance)
        {
            ChooseWanderTarget();
            return;
        }

        Vector3 target = new Vector3(
            wanderTarget.x,
            transform.position.y,
            transform.position.z);

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            wanderSpeed * Time.deltaTime);
    }

    private void ChooseWanderTarget()
    {
        Vector2 offset = Random.insideUnitCircle * wanderRadius;
        wanderTarget = homePosition + new Vector3(offset.x, 0f, 0f);

        float minPause = Mathf.Min(pauseMin, pauseMax);
        float maxPause = Mathf.Max(pauseMin, pauseMax);
        pauseUntil = Time.time + Random.Range(minPause, maxPause);
    }
}
