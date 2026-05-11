using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyStats))]
public class EnemyAI : NetworkBehaviour
{
    public enum State { Idle, Patrol, Chase, Attack, Dead }

    [Header("Detection")]
    public float detectRange  = 12f;
    public float attackRange  = 2.2f;
    public float loseRange    = 20f;
    public float fieldOfView  = 120f;

    [Header("Attack")]
    public float attackCooldown    = 1.8f;
    public float attackWindup      = 0.5f;
    public float attackDamageDelay = 0.7f;

    [Header("Patrol")]
    public Transform[] patrolPoints;
    public float patrolWaitTime = 2f;

    // -- components --
    NavMeshAgent _agent;
    EnemyStats   _stats;
    Animator     _anim;

    // -- state --
    State _state = State.Idle;
    Transform _target;
    int   _patrolIndex;
    float _patrolWaitTimer;
    float _attackCooldownTimer;
    bool  _waitingAtPatrol;

    static readonly int AnimSpeed   = Animator.StringToHash("Speed");
    static readonly int AnimAttack  = Animator.StringToHash("Attack");
    static readonly int AnimDead    = Animator.StringToHash("Dead");

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _stats = GetComponent<EnemyStats>();
        _anim  = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        // Only server runs AI
        if (!IsServer || _state == State.Dead) return;

        _attackCooldownTimer -= Time.deltaTime;

        switch (_state)
        {
            case State.Idle:    UpdateIdle();    break;
            case State.Patrol:  UpdatePatrol();  break;
            case State.Chase:   UpdateChase();   break;
            case State.Attack:  UpdateAttack();  break;
        }

        _anim?.SetFloat(AnimSpeed, _agent.velocity.magnitude);
    }

    // ----- State logic -----

    void UpdateIdle()
    {
        if (TryDetectPlayer()) return;
        if (patrolPoints != null && patrolPoints.Length > 0)
            ChangeState(State.Patrol);
    }

    void UpdatePatrol()
    {
        if (TryDetectPlayer()) return;

        if (_waitingAtPatrol)
        {
            _patrolWaitTimer -= Time.deltaTime;
            if (_patrolWaitTimer <= 0)
            {
                _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
                _waitingAtPatrol = false;
            }
            return;
        }

        Transform dest = patrolPoints[_patrolIndex];
        _agent.SetDestination(dest.position);

        if (!_agent.pathPending && _agent.remainingDistance < 0.5f)
        {
            _waitingAtPatrol = true;
            _patrolWaitTimer = patrolWaitTime;
        }
    }

    void UpdateChase()
    {
        if (!_target || _stats.IsDead) { ChangeState(State.Patrol); return; }

        float dist = Vector3.Distance(transform.position, _target.position);

        if (dist > loseRange)      { _target = null; ChangeState(State.Patrol); return; }
        if (dist <= attackRange)   { ChangeState(State.Attack); return; }

        _agent.SetDestination(_target.position);
    }

    void UpdateAttack()
    {
        if (!_target) { ChangeState(State.Patrol); return; }

        float dist = Vector3.Distance(transform.position, _target.position);
        if (dist > attackRange * 1.3f) { ChangeState(State.Chase); return; }

        // Face target
        Vector3 dir = (_target.position - transform.position).normalized;
        dir.y = 0;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        _agent.SetDestination(transform.position); // stop moving

        if (_attackCooldownTimer <= 0)
        {
            _attackCooldownTimer = attackCooldown;
            _anim?.SetTrigger(AnimAttack);
            Invoke(nameof(DealDamage), attackDamageDelay);
        }
    }

    void DealDamage()
    {
        if (_state == State.Dead || !_target) return;

        float dist = Vector3.Distance(transform.position, _target.position);
        if (dist > attackRange * 1.5f) return;

        if (_target.TryGetComponent<PlayerCombat>(out var combat))
            combat.ReceiveHit(_stats.physDamage);
    }

    bool TryDetectPlayer()
    {
        Collider[] cols = Physics.OverlapSphere(transform.position, detectRange);
        foreach (var c in cols)
        {
            if (!c.TryGetComponent<PlayerStats>(out var ps)) continue;
            if (ps.IsDead) continue;

            Vector3 dir   = (c.transform.position - transform.position).normalized;
            float   angle = Vector3.Angle(transform.forward, dir);
            if (angle > fieldOfView * 0.5f) continue;

            // Line-of-sight check
            if (Physics.Raycast(transform.position + Vector3.up, dir,
                out RaycastHit hit, detectRange) && hit.collider == c)
            {
                _target = c.transform;
                ChangeState(State.Chase);
                return true;
            }
        }
        return false;
    }

    void ChangeState(State next)
    {
        _state = next;
        if (next != State.Attack && next != State.Chase)
            _agent.isStopped = false;
    }

    public void OnDeath()
    {
        _state = State.Dead;
        _agent.isStopped = true;
        _anim?.SetTrigger(AnimDead);
        Invoke(nameof(Despawn), 5f);
    }

    void Despawn()
    {
        if (IsServer) GetComponent<NetworkObject>().Despawn();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
