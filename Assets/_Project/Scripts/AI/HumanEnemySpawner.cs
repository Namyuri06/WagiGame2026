using System.Collections.Generic;
using UnityEngine;

/// <summary>Maintains a population of human enemies around the player.</summary>
public sealed class HumanEnemySpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HumanEnemyAI enemyPrefab;
    [SerializeField] private Transform player;

    [Header("Population and spawn area")]
    [SerializeField, Min(1)] private int population = 5;
    [Header("Time-based difficulty")]
    [SerializeField, Min(1f)] private float difficultyStepSeconds = 30f;
    [SerializeField, Min(0)] private int additionalEnemiesPerStep = 2;
    [SerializeField, Min(1)] private int maximumHostiles = 15;
    [Tooltip("Spawn between this distance and the maximum distance from the player.")]
    [SerializeField, Min(0f)] private float minimumSpawnDistance = 4f;
    [SerializeField, Min(0.1f)] private float maximumSpawnDistance = 12f;
    [SerializeField] private float groundY = -2.2f;
    [SerializeField] private float spawnZ;

    [Header("Respawn")]
    [SerializeField, Min(0f)] private float respawnDelay = 2f;
    [SerializeField, Min(0.1f)] private float minimumSpawnInterval = 0.75f;
    [SerializeField, Min(1f)] private float despawnDistance = 24f;
    [SerializeField, Min(0.1f)] private float recoveryInterval = 0.5f;

    private readonly List<HumanEnemyAI> enemies = new List<HumanEnemyAI>();
    private float nextRespawnTime;
    private float startedAt;
    private bool needsSpawns;

    private int DifficultyStep => Mathf.FloorToInt(Mathf.Max(0f, Time.time - startedAt) / Mathf.Max(1f, difficultyStepSeconds));
    private int TargetPopulation => Mathf.Min(Mathf.Max(population, maximumHostiles), population + DifficultyStep * additionalEnemiesPerStep);
    private float SpawnInterval
    {
        get
        {
            float progress = Mathf.Clamp01((TargetPopulation - population) / (float)Mathf.Max(1, maximumHostiles - population));
            float interval = Mathf.Lerp(Mathf.Max(0.1f, respawnDelay), Mathf.Max(0.1f, minimumSpawnInterval), progress);
            return enemies.Count < 2 ? Mathf.Min(interval, recoveryInterval) : interval;
        }
    }

    private void Start()
    {
        if (enemyPrefab == null || player == null)
        {
            Debug.LogError("HumanEnemySpawner: Assign Enemy Prefab and Player in the Inspector.", this);
            enabled = false;
            return;
        }

        if (maximumSpawnDistance < minimumSpawnDistance)
            maximumSpawnDistance = minimumSpawnDistance;

        startedAt = Time.time;
        for (int i = 0; i < population; i++) SpawnEnemy();
    }

    private void Update()
    {
        RemoveNeutralizedOrDistantEnemies();

        if (enemies.Count >= TargetPopulation)
        {
            needsSpawns = false;
            return;
        }
        if (!needsSpawns)
        {
            needsSpawns = true;
            nextRespawnTime = Time.time + SpawnInterval;
        }
        if (Time.time >= nextRespawnTime)
        {
            SpawnEnemy();
            nextRespawnTime = Time.time + SpawnInterval;
        }
    }

    private void SpawnEnemy()
    {
        float distance = Random.Range(minimumSpawnDistance, maximumSpawnDistance);
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 spawnPosition = new Vector3(player.position.x + side * distance, groundY, spawnZ);
        HumanEnemyAI enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
        enemy.SetPlayer(player);
        enemies.Add(enemy);
    }

    private void RemoveNeutralizedOrDistantEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            HumanEnemyAI enemy = enemies[i];
            if (enemy == null || enemy.IsNeutralized)
            {
                enemies.RemoveAt(i);
                continue;
            }
            if (Mathf.Abs(enemy.transform.position.x - player.position.x) > Mathf.Max(despawnDistance, maximumSpawnDistance + 1f))
            {
                enemies.RemoveAt(i);
                Destroy(enemy.gameObject);
            }
        }
    }
}
