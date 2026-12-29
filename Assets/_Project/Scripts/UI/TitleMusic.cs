using UnityEngine;

/// <summary>타이틀 씬에서만 전용 음악을 재생합니다.</summary>
public sealed class TitleMusic : MonoBehaviour
{
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f;
    private AudioSource source;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.clip = music;
        source.volume = volume;
    }

    private void OnEnable()
    {
        if (source != null && music != null) source.Play();
    }

    private void OnDisable()
    {
        if (source != null) source.Stop();
    }
}
