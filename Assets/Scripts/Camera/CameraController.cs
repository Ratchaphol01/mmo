using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Follow")]
    public float followDistance = 5f;
    public float followHeight   = 2f;
    public float smoothSpeed    = 10f;

    [Header("Look")]
    public float mouseSensitivity = 2f;
    public float minPitch = -30f;
    public float maxPitch =  60f;

    [Header("Lock-On")]
    public float lockOnRadius   = 20f;
    public float lockOnFOV      = 60f;
    public LayerMask enemyMask;

    Transform _target;
    Transform _lockTarget;
    float _yaw;
    float _pitch;

    public bool      IsLockedOn  => _lockTarget != null;
    public Transform LockTarget  => _lockTarget;

    public void SetTarget(Transform t) => _target = t;

    public Vector3 GetForward()
    {
        Vector3 f = transform.forward;
        f.y = 0;
        return f.normalized;
    }

    public Vector3 GetRight()
    {
        Vector3 r = transform.right;
        r.y = 0;
        return r.normalized;
    }

    void Update()
    {
        HandleLockOnInput();
    }

    void LateUpdate()
    {
        if (!_target) return;

        if (IsLockedOn)
            UpdateLockOnCamera();
        else
            UpdateFreeCamera();
    }

    void UpdateFreeCamera()
    {
        _yaw   += Input.GetAxis("Mouse X") * mouseSensitivity;
        _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        _pitch  = Mathf.Clamp(_pitch, minPitch, maxPitch);

        Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0);
        Vector3 offset = rot * new Vector3(0, 0, -followDistance);
        Vector3 desiredPos = _target.position + Vector3.up * followHeight + offset;

        // Simple wall collision
        if (Physics.Linecast(_target.position + Vector3.up * followHeight, desiredPos, out RaycastHit hit))
            desiredPos = hit.point + hit.normal * 0.2f;

        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
        transform.LookAt(_target.position + Vector3.up * followHeight);
    }

    void UpdateLockOnCamera()
    {
        if (!_lockTarget) return;

        Vector3 midpoint = (_target.position + _lockTarget.position) * 0.5f + Vector3.up;
        Vector3 back     = (_target.position - _lockTarget.position).normalized;
        Vector3 desired  = _target.position + back * followDistance + Vector3.up * followHeight;

        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
        transform.LookAt(midpoint);
    }

    void HandleLockOnInput()
    {
        if (!Input.GetKeyDown(KeyCode.Q)) return;

        if (IsLockedOn)
        {
            _lockTarget = null;
            return;
        }

        // Find nearest enemy in front
        Collider[] cols = Physics.OverlapSphere(_target.position, lockOnRadius, enemyMask);
        Transform best  = null;
        float bestScore = float.MinValue;

        foreach (var c in cols)
        {
            Vector3 dir   = (c.transform.position - _target.position).normalized;
            float angle   = Vector3.Angle(transform.forward, dir);
            if (angle > lockOnFOV * 0.5f) continue;
            float score = -angle - Vector3.Distance(_target.position, c.transform.position) * 0.1f;
            if (score > bestScore) { bestScore = score; best = c.transform; }
        }

        _lockTarget = best;
    }
}
