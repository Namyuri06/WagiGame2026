#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>에디터의 Play 버튼은 현재 편집 중인 씬과 무관하게 타이틀에서 시작합니다.</summary>
[InitializeOnLoad]
public static class StartSceneOnPlay
{
    private const string Path = "Assets/_Project/Scenes/StartScene.unity";

    static StartSceneOnPlay()
    {
        EditorApplication.delayCall += SetStartScene;
    }

    public static void SetStartScene()
    {
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Path);
        if (scene != null) EditorSceneManager.playModeStartScene = scene;
    }
}
#endif
