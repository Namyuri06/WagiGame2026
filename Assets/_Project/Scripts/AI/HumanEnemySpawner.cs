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
    [Tooltip("Spawn between this distance and the maximum distance from the player.")]
    [SerializeField, Min(0f)] private float minimumSpawnDistance = 4f;
    [SerializeField, Min(0.1f)] private float maximumSpawnDistance = 12f;
    [SerializeField] private float groundY = -2.2f;
    [SerializeField] private float spawnZ;

    [Header("Respawn")]
    [SerializeField, Min(0f)] private float respawnDelay = 2f;

    private readonly List<HumanEnemyAI> enemies = new List<HumanEnemyAI>();
    private float nextRespawnTime;
    private bool respawnPending;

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

        SpawnUntilPopulation();
    }

    private void Update()
    {
        RemoveNeutralizedOrDestroyedEnemies();

        if (enemies.Count >= population)
        {
            respawnPending = false;
            return;
        }

        if (!respawnPending)
        {
            respawnPending = true;
            nextRespawnTime = Time.time + respawnDelay;
        }

        if (Time.time >= nextRespawnTime)
        {
            SpawnUntilPopulation();
            respawnPending = false;
        }
    }

    private void SpawnUntilPopulation()
    {
        while (enemies.Count < population)
        {
            // One-dimensional side-view placement: always outside the exclusion radius.
            float distance = Random.Range(minimumSpawnDistance, maximumSpawnDistance);
            float side = Random.value < 0.5f ? -1f : 1f;
            float x = player.position.x + side * distance;
            Vector3 spawnPosition = new Vector3(x, groundY, spawnZ);

            HumanEnemyAI enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            enemy.SetPlayer(player);
            enemies.Add(enemy);
        }
    }

    private void RemoveNeutralizedOrDestroyedEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            HumanEnemyAI enemy = enemies[i];
            if (enemy == null || enemy.IsNeutralized)
                enemies.RemoveAt(i);
        }
    }
}
