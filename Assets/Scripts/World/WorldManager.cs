using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class WorldManager : NetworkBehaviour
{
    public static WorldManager Instance { get; private set; }

    [Header("Enemy Spawning")]
    public GameObject[] enemyPrefabs;
    public Transform[]  spawnPoints;
    public float        respawnDelay = 60f;

    [Header("World")]
    public string[] zoneNames = { "Undead Burg", "Darkroot Garden", "Blighttown", "Anor Londo" };

    // Track spawned enemies
    readonly List<(Vector3 pos, int prefabIndex, float respawnAt)> _deadEnemies = new();
    readonly List<NetworkObject> _spawnedEnemies = new();

    void Awake()
    {
        if (Instance) { Destroy(gameObject); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        SpawnAllEnemies();
    }

    void Update()
    {
        if (!IsServer) return;
        HandleRespawns();
    }

    void SpawnAllEnemies()
    {
        if (spawnPoints == null || enemyPrefabs == null) return;
        foreach (var sp in spawnPoints)
        {
            int idx = Random.Range(0, enemyPrefabs.Length);
            SpawnEnemy(idx, sp.position, sp.rotation);
        }
    }

    void SpawnEnemy(int prefabIndex, Vector3 pos, Quaternion rot)
    {
        if (prefabIndex >= enemyPrefabs.Length) return;
        var go = Instantiate(enemyPrefabs[prefabIndex], pos, rot);
        var no = go.GetComponent<NetworkObject>();
        no.Spawn();
        _spawnedEnemies.Add(no);

        // Subscribe to death
        var stats = go.GetComponent<EnemyStats>();
        int idx   = prefabIndex;
        stats.OnDeath += () =>
        {
            _spawnedEnemies.Remove(no);
            _deadEnemies.Add((pos, idx, Time.time + respawnDelay));
        };
    }

    void HandleRespawns()
    {
        for (int i = _deadEnemies.Count - 1; i >= 0; i--)
        {
            var (pos, idx, at) = _deadEnemies[i];
            if (Time.time >= at)
            {
                _deadEnemies.RemoveAt(i);
                SpawnEnemy(idx, pos, Quaternion.identity);
            }
        }
    }

    // Called when player rests at a bonfire — respawn nearby enemies immediately
    public void RespawnEnemiesNear(Vector3 origin, float radius)
    {
        if (!IsServer) return;
        for (int i = _deadEnemies.Count - 1; i >= 0; i--)
        {
            var (pos, idx, _) = _deadEnemies[i];
            if (Vector3.Distance(origin, pos) <= radius)
            {
                _deadEnemies.RemoveAt(i);
                SpawnEnemy(idx, pos, Quaternion.identity);
            }
        }
    }

    public string GetZoneName(Vector3 worldPos)
    {
        // Simple zone detection by X position for now
        int zoneIdx = Mathf.Clamp((int)(worldPos.x / 200f), 0, zoneNames.Length - 1);
        return zoneNames[zoneIdx];
    }
}
