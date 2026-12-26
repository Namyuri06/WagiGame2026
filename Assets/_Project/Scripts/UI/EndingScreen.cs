using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// EndingScene의 화면. EndingFlow.LastEnding에 맞는 그림을 띄우고 버튼 두 개를 처리한다.
/// 씬을 바로 플레이하면(EndingFlow를 거치지 않으면) previewEnding 그림을 보여 준다.
/// </summary>
public class EndingScreen : MonoBehaviour
{
    [SerializeField] private Image background;

    [Header("엔딩 그림")]
    [SerializeField] private Sprite happySprite;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite badSprite;

    [Header("버튼이 갈 씬")]
    [SerializeField] private string gameSceneName = "MainGameScene";
    [SerializeField] private string titleSceneName = "StartScene";

    [Tooltip("이 씬만 따로 플레이할 때 보여 줄 엔딩")]
    [SerializeField] private EndingType previewEnding = EndingType.Happy;

    [Header("나타나는 연출")]
    [SerializeField, Min(0f)] private float fadeInTime = 0.6f;
    [SerializeField] private CanvasGroup buttonGroup;
    [SerializeField, Min(0f)] private float buttonDelay = 0.8f;

    private float timer;

    private void Start()
    {
        EndingType ending = EndingFlow.HasEnding ? EndingFlow.LastEnding : previewEnding;

        if (background != null)
        {
            Sprite sprite = SpriteFor(ending);
            if (sprite != null)
                background.sprite = sprite;

            background.color = fadeInTime > 0f ? Color.black : Color.white;
        }

        if (buttonGroup != null)
        {
            buttonGroup.alpha = 0f;
            buttonGroup.interactable = false;
        }
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;

        if (background != null && fadeInTime > 0f)
        {
            float t = Mathf.Clamp01(timer / fadeInTime);
            background.color = Color.Lerp(Color.black, Color.white, t);
        }

        if (buttonGroup != null && !buttonGroup.interactable)
        {
            float t = Mathf.Clamp01((timer - buttonDelay) / 0.3f);
            buttonGroup.alpha = t;
            if (t >= 1f)
                buttonGroup.interactable = true;
        }
    }

    private Sprite SpriteFor(EndingType ending)
    {
        switch (ending)
        {
            case EndingType.Happy: return happySprite;
            case EndingType.Bad: return badSprite;
            default: return normalSprite;
        }
    }

    public void Retry()
    {
        Load(gameSceneName);
    }

    public void GoToTitle()
    {
        Load(titleSceneName);
    }

    private static void Load(string sceneName)
    {
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[EndingScreen] '{sceneName}' 씬이 Build Settings에 없어요.");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
