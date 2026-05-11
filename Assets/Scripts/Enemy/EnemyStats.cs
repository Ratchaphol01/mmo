using UnityEngine;
using Unity.Netcode;
using System;

public class EnemyStats : NetworkBehaviour
{
    [Header("Stats")]
    public float maxHp      = 200f;
    public float physDamage = 25f;
    public int   soulsDrop  = 150;
    public string enemyName = "Hollow Soldier";

    NetworkVariable<float> _currentHp = new(writePerm: NetworkVariableWritePermission.Server);
    NetworkVariable<bool>  _isDead    = new(writePerm: NetworkVariableWritePermission.Server);

    public float CurrentHp => _currentHp.Value;
    public bool  IsDead    => _isDead.Value;

    public event Action<float, float> OnHpChanged;
    public event Action               OnDeath;

    public override void OnNetworkSpawn()
    {
        if (IsServer) _currentHp.Value = maxHp;
        _currentHp.OnValueChanged += (_, v) => OnHpChanged?.Invoke(v, maxHp);
    }

    // Called server-side by PlayerCombat
    public void TakeDamage(float amount)
    {
        if (!IsServer || IsDead) return;
        _currentHp.Value = Mathf.Max(0, _currentHp.Value - amount);
        ShowDamageClientRpc(amount);
        if (_currentHp.Value <= 0) Die();
    }

    void Die()
    {
        _isDead.Value = true;
        OnDeath?.Invoke();
        NotifyKillerClientRpc(soulsDrop);
        GetComponent<EnemyAI>()?.OnDeath();
    }

    [ClientRpc]
    void ShowDamageClientRpc(float amount)
    {
        // TODO: Spawn floating damage number prefab
        Debug.Log($"[{enemyName}] -{amount:F0} HP");
    }

    [ClientRpc]
    void NotifyKillerClientRpc(int souls)
    {
        // Award souls to the local player who is near
        var players = FindObjectsOfType<PlayerStats>();
        foreach (var p in players)
        {
            if (p.IsOwner)
            {
                p.AddSoulsServerRpc(souls);
                break;
            }
        }
    }
}
