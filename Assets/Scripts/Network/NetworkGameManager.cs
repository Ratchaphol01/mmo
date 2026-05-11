using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.Collections.Generic;

public class NetworkGameManager : MonoBehaviour
{
    public static NetworkGameManager Instance { get; private set; }

    [Header("Network")]
    public string defaultAddress = "127.0.0.1";
    public ushort defaultPort    = 7777;
    public int    maxPlayers     = 32;

    [Header("Player")]
    public GameObject playerPrefab;

    NetworkManager _nm;
    readonly Dictionary<ulong, string> _playerNames = new();

    void Awake()
    {
        if (Instance) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        _nm = NetworkManager.Singleton;
    }

    public void StartHost()
    {
        ConfigureTransport(defaultAddress, defaultPort);
        _nm.OnClientConnectedCallback    += OnClientConnected;
        _nm.OnClientDisconnectCallback   += OnClientDisconnected;
        _nm.StartHost();
        Debug.Log($"[Server] Hosting on {defaultAddress}:{defaultPort}");
    }

    public void StartClient(string address, ushort port)
    {
        ConfigureTransport(address, port);
        _nm.StartClient();
        Debug.Log($"[Client] Connecting to {address}:{port}");
    }

    public void Disconnect()
    {
        _nm.Shutdown();
    }

    void ConfigureTransport(string address, ushort port)
    {
        var utp = _nm.GetComponent<UnityTransport>();
        if (!utp) return;
        utp.SetConnectionData(address, port);
    }

    void OnClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;

        // Spawn player for new client
        if (playerPrefab)
        {
            Vector3 spawnPos = GetSpawnPosition();
            var go  = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
            var no  = go.GetComponent<NetworkObject>();
            no.SpawnAsPlayerObject(clientId);
        }

        Debug.Log($"[Server] Client {clientId} connected. Total: {_nm.ConnectedClients.Count}");
    }

    void OnClientDisconnected(ulong clientId)
    {
        _playerNames.Remove(clientId);
        Debug.Log($"[Server] Client {clientId} disconnected.");
    }

    Vector3 GetSpawnPosition()
    {
        // Spread players around the starting bonfire
        float angle = Random.Range(0f, 360f);
        float dist  = Random.Range(2f, 5f);
        return new Vector3(Mathf.Cos(angle) * dist, 5f, Mathf.Sin(angle) * dist);
    }

    public void RegisterPlayerName(ulong clientId, string playerName)
    {
        _playerNames[clientId] = playerName;
    }

    public string GetPlayerName(ulong clientId)
    {
        return _playerNames.TryGetValue(clientId, out var name) ? name : $"Player {clientId}";
    }
}
