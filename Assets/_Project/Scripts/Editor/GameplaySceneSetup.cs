#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>기존 메인 씬에 게임플레이 연결을 설치합니다. 반복 실행해도 중복 추가하지 않습니다.</summary>
public static class GameplaySceneSetup
{
    private const string Root = "Assets/_Project/";
    private const string ScenePath = Root + "Scenes/MainGameScene.unity";
    private const string BalancePath = Root + "Data/CombatBalance.asset";

    [MenuItem("Tools/WagiGame/Connect Gameplay Scene")]
    public static void Connect()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
        PlayerMove player = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PlayerMove>(true)).FirstOrDefault();
        if (player == null) throw new InvalidOperationException("Main scene has no PlayerMove.");

                ConfigureLayers(scene, player);
        CombatBalance balance = AssetDatabase.LoadAssetAtPath<CombatBalance>(BalancePath);
        if (balance == null)
        {
            balance = ScriptableObject.CreateInstance<CombatBalance>();
            AssetDatabase.CreateAsset(balance, BalancePath);
        }
        PlayerCombat combat = player.GetComponent<PlayerCombat>();
        if (combat == null) combat = player.gameObject.AddComponent<PlayerCombat>();
        var combatSettings = new SerializedObject(combat);
        combatSettings.FindProperty("eyeKey").intValue = (int)KeyCode.R;
        combatSettings.FindProperty("poopKey").intValue = (int)KeyCode.E;
        combatSettings.ApplyModifiedPropertiesWithoutUndo();
        SetObject(combat, "balance", balance);
        SetObject(combat, "breadSprite", SpriteAt("Art/VFX/bread_item.png"));

        GameFeedback feedback = player.GetComponent<GameFeedback>();
        if (feedback == null) feedback = player.gameObject.AddComponent<GameFeedback>();
        SetObject(feedback, "sparkle", SpriteAt("Art/VFX/VFX_Sparkle.png"));
        SetObject(feedback, "heart", SpriteAt("Art/VFX/heart_effect.png"));

        foreach (EyeAttackEffect effect in UnityEngine.Object.FindObjectsByType<EyeAttackEffect>(FindObjectsSortMode.None))
        {
            SetObject(effect, "player", player.transform);
            SetObject(effect, "playerRenderer", player.GetComponent<SpriteRenderer>());
            SetObject(effect, "beamSprite", SpriteAt("Art/VFX/VFX_EyeBeam.png"));
            SetObject(effect, "flareSprite", SpriteAt("Art/VFX/VFX_EyeFlare.png"));
            SetObject(effect, "sparkleSprite", SpriteAt("Art/VFX/VFX_Sparkle.png"));
        }
        foreach (PoopBombEffect effect in UnityEngine.Object.FindObjectsByType<PoopBombEffect>(FindObjectsSortMode.None))
        {
            SetObject(effect, "player", player.transform);
            SetObject(effect, "playerRenderer", player.GetComponent<SpriteRenderer>());
            SetObject(effect, "dropSprite", SpriteAt("Art/VFX/VFX_Poop_Drop.png"));
            SetObject(effect, "splatSprite", SpriteAt("Art/VFX/VFX_Poop_Splat.png"));
        }
        foreach (HUDDebugInput debug in UnityEngine.Object.FindObjectsByType<HUDDebugInput>(FindObjectsSortMode.None))
        {
            debug.enabled = false;
            EditorUtility.SetDirty(debug);
        }
        foreach (MinionRosterDebugRecruit debug in UnityEngine.Object.FindObjectsByType<MinionRosterDebugRecruit>(FindObjectsSortMode.None))
        {
            debug.enabled = false;
            EditorUtility.SetDirty(debug);
        }

        GameAudioManager audio = UnityEngine.Object.FindFirstObjectByType<GameAudioManager>();
        if (audio == null)
        {
            GameObject audioObject = new GameObject("Game Audio");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(audioObject, scene);
            audio = audioObject.AddComponent<GameAudioManager>();
        }
        SetObject(audio, "music", ClipAt("BGM/BGM_CityLoop.wav"));
        var cues = new (GameCue cue, string file)[]
        {
            (GameCue.EyeAttack, "SFX_EyeAttack"),
            (GameCue.PoopBomb, "SFX_PoopBomb"),
            (GameCue.PigeonRecruited, "SFX_PigeonCoo"),
            (GameCue.HumanRecruited, "SFX_HumanRecruited"),
            (GameCue.PlayerHit, "SFX_PlayerHit"),
            (GameCue.FoodCollected, "SFX_Food"),
            (GameCue.Tribute, "SFX_Tribute"),
            (GameCue.HumanDefeated, "SFX_HumanDefeated")
        };
        var serialized = new SerializedObject(audio);
        SerializedProperty sounds = serialized.FindProperty("sounds");
        sounds.arraySize = cues.Length;
        for (int i = 0; i < cues.Length; i++)
        {
            SerializedProperty entry = sounds.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("cue").intValue = (int)cues[i].cue;
            entry.FindPropertyRelative("clip").objectReferenceValue = ClipAt("SFX/" + cues[i].file + ".wav");
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(audio);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        if (openedHere) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("Gameplay scene connected.");
    }

    private static void ConfigureLayers(UnityEngine.SceneManagement.Scene scene, PlayerMove player)
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = settings.FindProperty("tags");
        SerializedProperty layers = settings.FindProperty("layers");
        foreach (string name in new[] { "Ground", "Platform" })
        {
            bool hasTag = false, hasLayer = false;
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == name) hasTag = true;
            if (!hasTag)
            {
                int index = tags.arraySize;
                tags.InsertArrayElementAtIndex(index);
                tags.GetArrayElementAtIndex(index).stringValue = name;
            }
            for (int i = 8; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) hasLayer = true;
            if (!hasLayer)
            {
                for (int i = 8; i < layers.arraySize; i++)
                {
                    if (!string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)) continue;
                    layers.GetArrayElementAtIndex(i).stringValue = name;
                    break;
                }
            }
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        player.gameObject.tag = "Player";
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Platform platform in root.GetComponentsInChildren<Platform>(true))
            {
                platform.gameObject.tag = "Platform";
                platform.gameObject.layer = LayerMask.NameToLayer("Platform");
            }
            if (root.name == "Env_Platform_Ground")
            {
                root.tag = "Ground";
                root.layer = LayerMask.NameToLayer("Ground");
            }
        }
    }
    private static Sprite SpriteAt(string path)
    {
                string assetPath = Root + path;
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        if (sprite == null && AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        }
        if (sprite == null) throw new InvalidOperationException("Missing sprite: " + path);
        return sprite;
    }

    private static AudioClip ClipAt(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/" + path);
        if (clip == null) throw new InvalidOperationException("Missing audio: " + path);
        return clip;
    }

    private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty field = serialized.FindProperty(property);
        if (field == null) throw new InvalidOperationException(property);
        field.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
