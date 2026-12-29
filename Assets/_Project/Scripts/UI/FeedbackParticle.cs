using UnityEngine;

public sealed class FeedbackParticle : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Vector3 velocity;
    private float life = 0.65f;
    private float remaining;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        velocity = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.8f, 1.8f), 0f);
        remaining = life;
    }

    private void Update()
    {
        remaining -= Time.deltaTime;
        if (remaining <= 0f) { Destroy(gameObject); return; }
        transform.position += velocity * Time.deltaTime;
        Color color = spriteRenderer.color;
        color.a = Mathf.Clamp01(remaining / life);
        spriteRenderer.color = color;
    }
}
