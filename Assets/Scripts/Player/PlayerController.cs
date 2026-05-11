using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float rollSpeed = 10f;
    public float rollDuration = 0.5f;
    public float gravity = -20f;
    public float groundCheckRadius = 0.3f;
    public LayerMask groundMask;
    public Transform groundCheck;

    [Header("Stamina Costs")]
    public float rollStaminaCost = 25f;
    public float sprintStaminaCostPerSec = 15f;

    [Header("Rotation")]
    public float rotationSpeed = 10f;

    // -- components --
    CharacterController _cc;
    PlayerStats _stats;
    PlayerCombat _combat;
    CameraController _cam;
    Animator _anim;

    // -- state --
    Vector3 _velocity;
    bool _isGrounded;
    bool _isRolling;
    bool _isSprinting;
    float _rollTimer;
    Vector3 _rollDir;

    static readonly int AnimSpeed   = Animator.StringToHash("Speed");
    static readonly int AnimRoll    = Animator.StringToHash("Roll");
    static readonly int AnimGrounded = Animator.StringToHash("IsGrounded");

    public bool IsRolling => _isRolling;
    public bool IsSprinting => _isSprinting;

    void Awake()
    {
        _cc     = GetComponent<CharacterController>();
        _stats  = GetComponent<PlayerStats>();
        _combat = GetComponent<PlayerCombat>();
        _anim   = GetComponentInChildren<Animator>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        _cam = FindObjectOfType<CameraController>();
        if (_cam) _cam.SetTarget(transform);
    }

    void Update()
    {
        if (!IsOwner || _stats.IsDead) return;
        CheckGround();
        HandleMovement();
        HandleGravity();
    }

    void CheckGround()
    {
        _isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundMask);
        if (_isGrounded && _velocity.y < 0) _velocity.y = -2f;
        _anim?.SetBool(AnimGrounded, _isGrounded);
    }

    void HandleMovement()
    {
        if (_isRolling)
        {
            _rollTimer -= Time.deltaTime;
            _cc.Move(_rollDir * rollSpeed * Time.deltaTime);
            if (_rollTimer <= 0) _isRolling = false;
            return;
        }

        if (_combat.IsAttacking) return;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = new Vector3(h, 0, v).normalized;

        // camera-relative movement
        Vector3 camForward = _cam ? _cam.GetForward() : Vector3.forward;
        Vector3 camRight   = _cam ? _cam.GetRight()   : Vector3.right;
        Vector3 moveDir    = (camForward * input.z + camRight * input.x).normalized;

        // sprint
        _isSprinting = Input.GetKey(KeyCode.LeftShift) && input.magnitude > 0.1f && _stats.CurrentStamina > 5f;
        if (_isSprinting) _stats.UseStamina(sprintStaminaCostPerSec * Time.deltaTime);

        float speed = _isSprinting ? runSpeed : walkSpeed;
        _cc.Move(moveDir * speed * Time.deltaTime);

        // rotate toward move direction (or lock-on target)
        if (_cam && _cam.IsLockedOn)
        {
            Vector3 lookDir = (_cam.LockTarget.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), rotationSpeed * Time.deltaTime);
        }
        else if (moveDir != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), rotationSpeed * Time.deltaTime);
        }

        // roll
        if (Input.GetKeyDown(KeyCode.Space) && _stats.UseStamina(rollStaminaCost))
        {
            _rollDir    = moveDir != Vector3.zero ? moveDir : transform.forward;
            _isRolling  = true;
            _rollTimer  = rollDuration;
            _anim?.SetTrigger(AnimRoll);
        }

        _anim?.SetFloat(AnimSpeed, input.magnitude * (_isSprinting ? 2f : 1f));
    }

    void HandleGravity()
    {
        _velocity.y += gravity * Time.deltaTime;
        _cc.Move(_velocity * Time.deltaTime);
    }

    public void Die()
    {
        _anim?.SetTrigger("Die");
        _cc.enabled = false;
    }
}
