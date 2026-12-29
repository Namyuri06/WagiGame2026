using UnityEngine;

/// <summary>포섭, 피격, 음식 획득 위치에 짧은 시각 효과를 표시합니다.</summary>
public sealed class GameFeedback : MonoBehaviour
{
    [SerializeField] private Sprite sparkle;
    [SerializeField] private Sprite heart;

    private void OnEnable() => GameplaySignals.Cue += HandleCue;
    private void OnDisable() => GameplaySignals.Cue -= HandleCue;

    private void HandleCue(GameCue cue, Vector3 position)
    {
        if (cue == GameCue.EnemyHit || cue == GameCue.PlayerHit)
            ImpactBurst.Spawn(position, cue == GameCue.PlayerHit);
        if (cue == GameCue.EnemyHit) return;
        bool recruited = cue == GameCue.PigeonRecruited || cue == GameCue.HumanRecruited;
        if (recruited) ImpactBurst.SpawnRecruitment(position);
        if (!recruited && cue != GameCue.FoodCollected && cue != GameCue.PlayerHit
            && cue != GameCue.HumanDefeated) return;
        Sprite sprite = recruited && heart != null ? heart : sparkle;
        if (sprite == null) return;
        Color tint = cue == GameCue.PlayerHit ? new Color(1f, 0.35f, 0.35f) : Color.white;
        for (int i = 0; i < 6; i++)
        {
            GameObject effect = new GameObject("Interaction Sparkle");
            effect.transform.position = position + (Vector3)Random.insideUnitCircle * 0.55f;
            effect.transform.localScale = Vector3.one * Random.Range(0.15f, 0.3f);
            SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = 35;
            effect.AddComponent<FeedbackParticle>();
        }
    }
}
