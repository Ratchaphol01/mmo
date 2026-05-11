using UnityEngine;
using Unity.Netcode;

public class BonfireCheckpoint : NetworkBehaviour
{
    [Header("Bonfire")]
    public string bonfireName = "Bonfire";
    public Transform restPosition;
    public ParticleSystem flameEffect;
    public AudioClip lightSound;
    public AudioClip menuOpenSound;

    NetworkVariable<bool> _isLit = new(false, writePerm: NetworkVariableWritePermission.Server);

    AudioSource _audio;

    public bool IsLit => _isLit.Value;

    void Awake() => _audio = GetComponent<AudioSource>();

    public override void OnNetworkSpawn()
    {
        _isLit.OnValueChanged += (_, lit) =>
        {
            if (flameEffect) flameEffect.gameObject.SetActive(lit);
        };

        if (flameEffect) flameEffect.gameObject.SetActive(_isLit.Value);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<PlayerStats>(out var player)) return;
        if (!player.IsOwner) return;

        if (!_isLit.Value) LightBonfireServerRpc();

        // Show bonfire UI
        HUDManager.Instance?.ShowBonfireMenu(this, player);
    }

    [ServerRpc(RequireOwnership = false)]
    void LightBonfireServerRpc()
    {
        _isLit.Value = true;
        LightSoundClientRpc();
    }

    [ClientRpc]
    void LightSoundClientRpc()
    {
        if (_audio && lightSound) _audio.PlayOneShot(lightSound);
    }

    // Called by HUDManager when player selects "Rest at Bonfire"
    public void Rest(PlayerStats player)
    {
        // Save checkpoint
        SaveSystem.Instance?.SaveCheckpoint(bonfireName, transform.position);

        // Heal player fully
        player.FullHeal();

        // Respawn all enemies in region
        WorldManager.Instance?.RespawnEnemiesNear(transform.position, 100f);

        if (_audio && menuOpenSound) _audio.PlayOneShot(menuOpenSound);
    }

    // Called when player dies — teleport back here
    public static void RespawnPlayer(PlayerStats player)
    {
        var checkpoint = SaveSystem.Instance?.GetLastBonfire();
        if (checkpoint == null) return;

        player.Revive();
        player.transform.position = checkpoint.position + Vector3.up;
    }
}
