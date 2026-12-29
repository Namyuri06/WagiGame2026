#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>메인 씬을 플레이 모드에서 실행해 공통 이벤트와 포섭 흐름을 확인합니다.</summary>
[InitializeOnLoad]
public static class GameplaySmokeTest
{
    private const string Running = "WagiGameplaySmokeRunning";
    private const string ResultPath = "Library/GameplaySmokeTest.txt";
    private static double started;

    static GameplaySmokeTest()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/WagiGame/Run Gameplay Smoke Test")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/Scenes/MainGameScene.unity");
        if (scene == null) throw new InvalidOperationException("Main scene missing.");
        SessionState.SetBool(Running, true);
        EditorSceneManager.playModeStartScene = scene;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Running, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode) started = EditorApplication.timeSinceStartup;
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            StartSceneOnPlay.SetStartScene();
            SessionState.SetBool(Running, false);
        }
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Running, false) || !EditorApplication.isPlaying
            || started == 0 || EditorApplication.timeSinceStartup - started < 2) return;
        started = 0;
        try
        {
            VerifyHitCounts();
            Check(StageObjective.EvaluateResult(1f, 12, 3, 15) == EndingType.Happy, "Combined ally threshold");
            Check(StageObjective.EvaluateResult(1f, 14, 0, 15) == EndingType.Normal, "Survived below threshold");
            Check(StageObjective.EvaluateResult(1f, 0, 0, 15) == EndingType.Normal, "Survived without allies");
            Check(StageObjective.EvaluateResult(0f, 15, 3, 15) == EndingType.Bad, "Death takes priority");
            PlayerCombat player = UnityEngine.Object.FindFirstObjectByType<PlayerCombat>();
            Check(player != null, "PlayerCombat");
            MinionRoster roster = player.GetComponent<MinionRoster>();
            MinionMember pigeon = UnityEngine.Object.FindFirstObjectByType<MinionMember>();
            HumanEnemyAI human = UnityEngine.Object.FindFirstObjectByType<HumanEnemyAI>();
            Check(roster != null && pigeon != null && human != null, "Scene spawns");
            int before = GamePopulation.MinionCount;
            HumanEnemyAI bombTarget = Array.Find(UnityEngine.Object.FindObjectsByType<HumanEnemyAI>(FindObjectsSortMode.None), h => h != human);
            Check(bombTarget != null, "Bomb target");
            float direction = player.GetComponent<SpriteRenderer>().flipX ? -1f : 1f;
            pigeon.transform.position = player.transform.position + Vector3.right * direction;
            human.transform.position = player.transform.position + Vector3.right * direction * 2f;
            while (human.Health > 20f)
                human.ApplySkillHit(Mathf.Min(20f, human.Health - 20f), player.transform);
            bombTarget.transform.position = player.transform.position - Vector3.right * direction * 3f;
            float hp = player.PlayerHp;
            GameplaySignals.RequestPlayerDamage(player.transform, 12);
            Check(Mathf.Approximately(player.PlayerHp, hp - 12), "Player damage");
            player.CollectFood();
            Check(player.PlayerHp > hp - 12, "Food healing");
            bool eye = false, poop = false;
            void Eye(float remaining, float total) { if (remaining > 0 && total > 0) eye = true; }
            void Poop(float remaining, float total) { if (remaining > 0 && total > 0) poop = true; }
            GameStateEvents.EyeAttackCooldownChanged += Eye;
            GameStateEvents.PoopBombCooldownChanged += Poop;
            try
            {
                player.UseEyeAttack();
                Check(!pigeon.IsRecruited, "Eye attack cannot recruit a fresh pigeon in one hit");
                bombTarget.transform.position = player.transform.position + Vector3.right * direction * 3f;
                float beforeBomb = bombTarget.Health;
                player.UsePoopBomb();
                Check(!bombTarget.IsBribed && Mathf.Approximately(beforeBomb - bombTarget.Health, 30f), "Bomb deals 30 without one-shot");
            }
            finally
            {
                GameStateEvents.EyeAttackCooldownChanged -= Eye;
                GameStateEvents.PoopBombCooldownChanged -= Poop;
            }
            Check(eye && poop, "Skill cooldown events");
            Check(pigeon.IsRecruited && GamePopulation.MinionCount >= before + 1, "Attack recruits pigeon");
            Check(!roster.TryRecruit(pigeon), "Duplicate pigeon rejected");
            int recruitedCount = GamePopulation.MinionCount;
            Check(roster.Remove(pigeon) && GamePopulation.MinionCount == recruitedCount - 1, "Pigeon removal");
            Check(!roster.TryRecruit(pigeon), "Healthy pigeon cannot join");
            pigeon.ApplySkillHit(20f, roster);
            Check(pigeon.ApplySkillHit(20f, roster) && roster.MinionCount == recruitedCount, "Pigeon rejoin");
            Check(human.IsBribed && !human.TryBribe(player.transform), "Eye attack recruits human once");
            while (!bombTarget.IsBribed) bombTarget.ApplySkillHit(30f, player.transform);
            Check(!bombTarget.TryBribe(player.transform), "Poop bomb recruits human once at zero health");
            EditorApplication.update -= VerifyConversion;
            verifyHuman = human;
            expectedHumans = GamePopulation.BribedHumanCount + Array.FindAll(UnityEngine.Object.FindObjectsByType<HumanEnemyAI>(FindObjectsSortMode.None), h => h.State == HumanEnemyAI.EnemyState.Converting).Length;
            verifyAt = EditorApplication.timeSinceStartup + 2;
            EditorApplication.update += VerifyConversion;
            return;
        }
        catch (Exception error) { Finish("FAIL: " + error); }
    }

    private static HumanEnemyAI verifyHuman;
    private static int expectedHumans;
    private static double verifyAt;

    private static void VerifyHitCounts()
    {
        var target = new GameObject("Health Test");
        try
        {
            var health = target.AddComponent<MobHealth>();
            float[] values = { 40f, 65f, 100f };
            int[] eyeHits = { 2, 4, 5 }, poopHits = { 2, 3, 4 };
            for (int i = 0; i < values.Length; i++)
            {
                health.Initialize(values[i]);
                int hits = 0;
                while (health.CurrentHealth > 0f) { health.TakeDamage(20f); hits++; }
                Check(hits == eyeHits[i], "Eye hit count");
                health.Initialize(values[i]);
                hits = 0;
                while (health.CurrentHealth > 0f) { health.TakeDamage(30f); hits++; }
                Check(hits == poopHits[i], "Poop hit count");
            }
            health.Initialize(40f);
            Check(!health.TakeDamage(1000f) && health.CurrentHealth > 0f, "Single hit limit");
        }
        finally { UnityEngine.Object.Destroy(target); }
    }

    private static void VerifyConversion()
    {
        if (EditorApplication.timeSinceStartup < verifyAt) return;
        EditorApplication.update -= VerifyConversion;
        if (verifyHuman == null || verifyHuman.State != HumanEnemyAI.EnemyState.Tribute
            || GamePopulation.BribedHumanCount != expectedHumans)
            Finish("FAIL: Human conversion count");
        else Finish("PASS: recruitment, counts, damage, food, cooldown events, conversion");
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }

    private static void Finish(string result)
    {
        File.WriteAllText(ResultPath, result);
        Debug.Log(result);
        EditorApplication.ExitPlaymode();
    }
}
#endif
