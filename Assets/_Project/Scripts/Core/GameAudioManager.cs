using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>씬 전환 중에도 하나의 음악과 효과음 재생기를 유지합니다.</summary>
public sealed class GameAudioManager : MonoBehaviour
{
    [Serializable]
    private struct CueClip
    {
        public GameCue cue;
        public AudioClip clip;
    }

    [SerializeField] private AudioClip music;
    [SerializeField] private CueClip[] sounds;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.65f;
    [SerializeField, Min(0.01f)] private float repeatInterval = 0.15f;
    private static GameAudioManager instance;
    private AudioSource musicSource;
    private AudioSource effectsSource;
    private readonly float[] lastPlayed = new float[Enum.GetValues(typeof(GameCue)).Length];

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.clip = music;
        musicSource.volume = musicVolume;
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.volume = effectsVolume;
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = float.NegativeInfinity;
    }

    private void OnEnable()
    {
        if (instance != this) return;
        GameplaySignals.Cue += HandleCue;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        if (musicSource != null && music != null) musicSource.Play();
    }

    private void OnDisable()
    {
        GameplaySignals.Cue -= HandleCue;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "EndingScene" || scene.name == "StartScene") musicSource.Stop();
        else if (music != null && !musicSource.isPlaying) musicSource.Play();
    }

    private void HandleCue(GameCue cue, Vector3 position)
    {
        int index = (int)cue;
        if (sounds == null || Time.unscaledTime - lastPlayed[index] < repeatInterval) return;
        foreach (CueClip entry in sounds)
        {
            if (entry.cue != cue || entry.clip == null) continue;
            lastPlayed[index] = Time.unscaledTime;
            effectsSource.PlayOneShot(entry.clip);
            break;
        }
    }
}
