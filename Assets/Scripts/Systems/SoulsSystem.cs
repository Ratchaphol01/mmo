using UnityEngine;
using Unity.Netcode;

// Handles the soul-orb mechanic: drop on death, recover on return
public class SoulsSystem : NetworkBehaviour
{
    public static SoulsSystem Instance { get; private set; }

    [Header("Soul Orb")]
    public GameObject soulOrbPrefab;  // A glowing sphere prefab
    public float      pickupRadius = 2f;

    void Awake()
    {
        if (Instance) { Destroy(gameObject); return; }
        Instance = this;
    }

    // Called on the client where the player died
    public void SpawnSoulOrb(int soulsAmount, Vector3 position)
    {
        if (!IsServer) return;
        if (!soulOrbPrefab) return;

        var go = Instantiate(soulOrbPrefab, position, Quaternion.identity);
        var orb = go.GetComponent<SoulOrb>();
        if (orb)
        {
            orb.souls = soulsAmount;
            go.GetComponent<NetworkObject>()?.Spawn();
        }
    }
}

// Attach this to the soul orb prefab
public class SoulOrb : NetworkBehaviour
{
    public int souls;

    NetworkVariable<int> _souls = new(writePerm: NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        if (IsServer) _souls.Value = souls;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;
        if (!other.TryGetComponent<PlayerStats>(out var player)) return;

        player.AddSoulsServerRpc(_souls.Value);
        HUDManager.Instance?.ShowMessage($"Retrieved {_souls.Value} souls!");
        GetComponent<NetworkObject>().Despawn();
    }

    void Update()
    {
        // Slowly pulse/float
        transform.position += Vector3.up * Mathf.Sin(Time.time * 2f) * 0.002f;
        transform.Rotate(Vector3.up, 60f * Time.deltaTime);
    }
}
