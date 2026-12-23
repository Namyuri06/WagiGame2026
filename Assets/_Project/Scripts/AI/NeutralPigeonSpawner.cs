using System.Collections.Generic;
using UnityEngine;

/// <summary>Keeps a random population of neutral pigeons near the player.</summary>
public sealed class NeutralPigeonSpawner : MonoBehaviour
{
    [Header("Prefab and player")]
    [SerializeField] private MinionMember pigeonPrefab;
    [SerializeField] private Transform player;

    [Header("Population")]
    [SerializeField, Min(0)] private int minimumPopulation = 3;
    [SerializeField, Min(0)] private int maximumPopulation = 6;

    [Header("Spawn area")]
    [SerializeField, Min(0f)] private float horizontalSpawnRange = 12f;
    [SerializeField] private float groundY = -2.2f;
    [SerializeField] private float spawnZ;

    [Header("Respawn")]
    [SerializeField, Min(0f)] private float respawnDelay = 3f;

    private readonly List<MinionMember> neutralPigeons = new List<MinionMember>();
    private float nextSpawnTime;
    private bool waitingToRespawn;

    private void Start()
    {
        if (pigeonPrefab == null || player == null)
        {
            Debug.LogError("NeutralPigeonSpawner: Assign both Pigeon Prefab and Player in the Inspector.", this);
            enabled = false;
            return;
        }

        if (maximumPopulation < minimumPopulation)
            maximumPopulation = minimumPopulation;

        SpawnUntil(Random.Range(minimumPopulation, maximumPopulation + 1));
    }

    private void Update()
    {
        RemoveMissingOrRecruited();
        if (neutralPigeons.Count >= minimumPopulation)
        {
            waitingToRespawn = false;
            return;
        }

        if (!waitingToRespawn)
        {
            waitingToRespawn = true;
            nextSpawnTime = Time.time + respawnDelay;
        }

        if (Time.time >= nextSpawnTime)
        {
            SpawnUntil(Random.Range(minimumPopulation, maximumPopulation + 1));
            waitingToRespawn = false;
        }
    }

    private void SpawnUntil(int targetCount)
    {
        while (neutralPigeons.Count < targetCount)
        {
            float x = player.position.x + Random.Range(-horizontalSpawnRange, horizontalSpawnRange);
            var position = new Vector3(x, groundY, spawnZ);
            MinionMember pigeon = Instantiate(pigeonPrefab, position, Quaternion.identity);
            neutralPigeons.Add(pigeon);
        }
    }

    private void RemoveMissingOrRecruited()
    {
        for (int i = neutralPigeons.Count - 1; i >= 0; i--)
        {
            MinionMember pigeon = neutralPigeons[i];
            if (pigeon == null || pigeon.IsRecruited)
                neutralPigeons.RemoveAt(i);
        }
    }
}
