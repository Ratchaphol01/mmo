using UnityEngine;
using Unity.Netcode;

public class PlayerCombat : NetworkBehaviour
{
    [Header("Attack Settings")]
    public float lightAttackDamageMultiplier = 1f;
    public float heavyAttackDamageMultiplier = 2.2f;
    public float lightAttackStaminaCost = 20f;
    public float heavyAttackStaminaCost = 40f;
    public float attackRange = 2f;
    public float attackAngle = 90f;
    public LayerMask enemyMask;

    [Header("Parry / Block")]
    public float parryWindowDuration = 0.3f;
    public float blockDamageReduction = 0.6f;
    public float blockStaminaCostPerHit = 30f;

    [Header("Timings")]
    public float lightAttackDuration = 0.6f;
    public float heavyAttackDuration = 1.1f;
    public float comboResetTime = 1.5f;

    PlayerStats _stats;
    Animator _anim;

    bool _isAttacking;
    bool _isBlocking;
    bool _isParrying;
    int _comboStep;
    float _comboTimer;
    float _parryTimer;
    float _attackTimer;

    public bool IsAttacking => _isAttacking;
    public bool IsBlocking  => _isBlocking;

    static readonly int AnimLightAttack  = Animator.StringToHash("LightAttack");
    static readonly int AnimHeavyAttack  = Animator.StringToHash("HeavyAttack");
    static readonly int AnimBlock        = Animator.StringToHash("Block");
    static readonly int AnimParry        = Animator.StringToHash("Parry");
    static readonly int AnimComboStep    = Animator.StringToHash("ComboStep");

    void Awake()
    {
        _stats = GetComponent<PlayerStats>();
        _anim  = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (!IsOwner || _stats.IsDead) return;

        _comboTimer  -= Time.deltaTime;
        _attackTimer -= Time.deltaTime;
        _parryTimer  -= Time.deltaTime;

        if (_comboTimer <= 0) _comboStep = 0;
        if (_attackTimer <= 0) _isAttacking = false;
        if (_parryTimer  <= 0) _isParrying  = false;

        HandleAttackInput();
        HandleBlockInput();
    }

    void HandleAttackInput()
    {
        // Light attack (LMB)
        if (Input.GetMouseButtonDown(0) && !_isBlocking && _stats.UseStamina(lightAttackStaminaCost))
        {
            _comboStep = (_comboStep % 3) + 1;
            _comboTimer  = comboResetTime;
            _attackTimer = lightAttackDuration;
            _isAttacking = true;

            _anim?.SetInteger(AnimComboStep, _comboStep);
            _anim?.SetTrigger(AnimLightAttack);
            PerformAttackServerRpc(false);
        }

        // Heavy attack (RMB held then release — simplified to E key)
        if (Input.GetKeyDown(KeyCode.E) && !_isBlocking && _stats.UseStamina(heavyAttackStaminaCost))
        {
            _comboStep   = 0;
            _attackTimer = heavyAttackDuration;
            _isAttacking = true;

            _anim?.SetTrigger(AnimHeavyAttack);
            PerformAttackServerRpc(true);
        }
    }

    void HandleBlockInput()
    {
        // RMB to block; tap for parry window
        if (Input.GetMouseButtonDown(1))
        {
            _isParrying = true;
            _parryTimer = parryWindowDuration;
            _anim?.SetTrigger(AnimParry);
        }

        _isBlocking = Input.GetMouseButton(1);
        _anim?.SetBool(AnimBlock, _isBlocking);
    }

    [ServerRpc]
    void PerformAttackServerRpc(bool isHeavy)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position + transform.forward * (attackRange * 0.5f), attackRange, enemyMask);
        float mult = isHeavy ? heavyAttackDamageMultiplier : lightAttackDamageMultiplier;

        foreach (var hit in hits)
        {
            Vector3 dir = (hit.transform.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, dir);
            if (angle > attackAngle * 0.5f) continue;

            float dmg = _stats.PhysDamage * mult;

            // Enemy
            if (hit.TryGetComponent<EnemyStats>(out var enemy))
                enemy.TakeDamage(dmg);

            // Other player (PvP)
            if (hit.TryGetComponent<PlayerStats>(out var other) && other != _stats)
                other.TakeDamageServerRpc(dmg);
        }
    }

    // Called by EnemyAI when attacking this player
    public void ReceiveHit(float rawDamage)
    {
        if (_isParrying)
        {
            // Successful parry
            ParrySuccessClientRpc();
            return;
        }

        if (_isBlocking && _stats.UseStamina(blockStaminaCostPerHit))
        {
            rawDamage *= (1f - blockDamageReduction);
        }

        _stats.TakeDamageServerRpc(rawDamage);
    }

    [ClientRpc]
    void ParrySuccessClientRpc()
    {
        _anim?.SetTrigger("ParrySuccess");
        // TODO: trigger riposte window
    }
}
