using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 타이틀 화면 버튼 동작. StartButton → StartGame, QuitButton → QuitGame 에 연결한다.
/// 이동할 씬은 Build Profiles의 Scene List에 등록되어 있어야 한다.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    [Tooltip("게임 시작 버튼을 누르면 불러올 씬 이름")]
    [SerializeField] private string gameSceneName = "MainGameScene";

    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"'{gameSceneName}' 씬을 불러올 수 없습니다. Build Profiles의 Scene List에 추가했는지 확인하세요.", this);
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
