using UnityEngine;
using Unity.Netcode;
using System;

public class PlayerStats : NetworkBehaviour
{
    [Header("Base Stats")]
    public int vitality     = 10;
    public int endurance    = 10;
    public int strength     = 10;
    public int dexterity    = 10;
    public int level        = 1;

    // Networked so all clients see correct values
    NetworkVariable<float> _currentHp       = new(writePerm: NetworkVariableWritePermission.Server);
    NetworkVariable<float> _currentStamina  = new(writePerm: NetworkVariableWritePermission.Owner);
    NetworkVariable<int>   _souls           = new(writePerm: NetworkVariableWritePermission.Server);
    NetworkVariable<bool>  _isDead          = new(writePerm: NetworkVariableWritePermission.Server);

    public float MaxHp       => 300 + vitality * 20;
    public float MaxStamina  => 80  + endurance * 12;
    public float PhysDamage  => 10  + (strength + dexterity) * 2.5f;

    public float CurrentHp      => _currentHp.Value;
    public float CurrentStamina => _currentStamina.Value;
    public int   Souls          => _souls.Value;
    public bool  IsDead         => _isDead.Value;

    public event Action<float, float> OnHpChanged;
    public event Action<float, float> OnStaminaChanged;
    public event Action<int>          OnSoulsChanged;
    public event Action               OnDeath;

    float _staminaRegenRate = 20f;
    float _staminaRegenDelay = 1.2f;
    float _staminaRegenTimer;
    PlayerController _controller;

    void Awake() => _controller = GetComponent<PlayerController>();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            _currentHp.Value      = MaxHp;
            _currentStamina.Value = MaxStamina;
            _souls.Value          = 0;
        }

        _currentHp.OnValueChanged      += (_, v) => OnHpChanged?.Invoke(v, MaxHp);
        _currentStamina.OnValueChanged += (_, v) => OnStaminaChanged?.Invoke(v, MaxStamina);
        _souls.OnValueChanged          += (_, v) => OnSoulsChanged?.Invoke(v);
    }

    void Update()
    {
        if (!IsOwner || IsDead) return;

        // Stamina regen
        bool usingStamina = _controller.IsRolling || _controller.IsSprinting;
        if (!usingStamina)
        {
            _staminaRegenTimer -= Time.deltaTime;
            if (_staminaRegenTimer <= 0)
            {
                float newStam = Mathf.Min(_currentStamina.Value + _staminaRegenRate * Time.deltaTime, MaxStamina);
                _currentStamina.Value = newStam;
            }
        }
        else
        {
            _staminaRegenTimer = _staminaRegenDelay;
        }
    }

    // Returns true if stamina was available
    public bool UseStamina(float amount)
    {
        if (_currentStamina.Value < amount) return false;
        _currentStamina.Value -= amount;
        _staminaRegenTimer = _staminaRegenDelay;
        return true;
    }

    [ServerRpc]
    public void TakeDamageServerRpc(float damage)
    {
        if (IsDead) return;
        float newHp = Mathf.Max(0, _currentHp.Value - damage);
        _currentHp.Value = newHp;
        if (newHp <= 0) KillPlayer();
    }

    void KillPlayer()
    {
        _isDead.Value = true;
        DropSoulsClientRpc(_souls.Value, transform.position);
        _souls.Value = 0;
        OnDeath?.Invoke();
        GetComponent<PlayerController>()?.Die();
    }

    [ClientRpc]
    void DropSoulsClientRpc(int amount, Vector3 position)
    {
        SoulsSystem.Instance?.SpawnSoulOrb(amount, position);
    }

    [ServerRpc]
    public void AddSoulsServerRpc(int amount)
    {
        _souls.Value += amount;
    }

    public void FullHeal()
    {
        if (IsServer) _currentHp.Value = MaxHp;
        else FullHealServerRpc();
    }

    [ServerRpc]
    void FullHealServerRpc() => _currentHp.Value = MaxHp;

    public void Revive()
    {
        if (!IsServer) return;
        _isDead.Value = false;
        _currentHp.Value = MaxHp;
        _currentStamina.Value = MaxStamina;
    }

    public void LevelUp(string stat)
    {
        int cost = level * 100;
        if (_souls.Value < cost) return;
        if (IsServer) _souls.Value -= cost;
        else LevelUpServerRpc(stat);
        level++;
        switch (stat)
        {
            case "vitality":   vitality++;   break;
            case "endurance":  endurance++;  break;
            case "strength":   strength++;   break;
            case "dexterity":  dexterity++;  break;
        }
    }

    [ServerRpc]
    void LevelUpServerRpc(string stat)
    {
        int cost = level * 100;
        if (_souls.Value >= cost) _souls.Value -= cost;
    }
}
