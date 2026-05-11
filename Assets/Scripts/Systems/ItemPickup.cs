using UnityEngine;
using Unity.Netcode;

public enum ItemType { Weapon, Armor, Consumable, Key }

[System.Serializable]
public class ItemData
{
    public string   itemName   = "Unknown Item";
    public ItemType type       = ItemType.Consumable;
    public float    damage     = 0;
    public float    defense    = 0;
    public float    healAmount = 0;
    public Sprite   icon;
}

public class ItemPickup : NetworkBehaviour
{
    public ItemData item;
    public float    bobHeight = 0.3f;
    public float    bobSpeed  = 2f;
    public float    spinSpeed = 90f;

    NetworkVariable<bool> _taken = new(false, writePerm: NetworkVariableWritePermission.Server);

    Vector3 _startPos;

    void Start() => _startPos = transform.position;

    void Update()
    {
        if (_taken.Value) return;
        float y = _startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(_startPos.x, y, _startPos.z);
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsServer || _taken.Value) return;
        if (!other.TryGetComponent<PlayerStats>(out var player)) return;

        _taken.Value = true;
        ApplyItem(player);
        NotifyPickupClientRpc(player.OwnerClientId, item.itemName);
        Invoke(nameof(DespawnItem), 0.1f);
    }

    void ApplyItem(PlayerStats player)
    {
        switch (item.type)
        {
            case ItemType.Consumable:
                // Heal via temporary direct HP restore
                player.TakeDamageServerRpc(-item.healAmount); // negative = heal
                break;
            case ItemType.Weapon:
                Debug.Log($"[Item] {player.name} picked up weapon: {item.itemName}");
                break;
            case ItemType.Armor:
                Debug.Log($"[Item] {player.name} picked up armor: {item.itemName}");
                break;
        }
    }

    [ClientRpc]
    void NotifyPickupClientRpc(ulong targetClientId, string itemName)
    {
        // Only show message to player who picked it up
        if (NetworkManager.Singleton.LocalClientId == targetClientId)
            HUDManager.Instance?.ShowMessage($"Obtained: {itemName}");
    }

    void DespawnItem()
    {
        GetComponent<NetworkObject>().Despawn();
    }
}
