using UnityEngine;
using Unity.Netcode;
using System.Collections;

// Syncs non-physics state for remote player visuals
public class PlayerNetworkSync : NetworkBehaviour
{
    [Header("Interpolation")]
    public float positionLerpSpeed = 20f;
    public float rotationLerpSpeed = 20f;

    NetworkVariable<Vector3>    _netPos = new(writePerm: NetworkVariableWritePermission.Owner);
    NetworkVariable<Quaternion> _netRot = new(writePerm: NetworkVariableWritePermission.Owner);
    NetworkVariable<FixedString32Bytes> _playerName = new(writePerm: NetworkVariableWritePermission.Owner);

    [Header("Name Tag")]
    public TextMesh nameTag;

    Animator _anim;

    void Awake() => _anim = GetComponentInChildren<Animator>();

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            // Write initial values
            _netPos.Value = transform.position;
            _netRot.Value = transform.rotation;

            string name = PlayerPrefs.GetString("PlayerName", $"Unkindled {NetworkObjectId}");
            _playerName.Value = name;
        }

        _playerName.OnValueChanged += (_, v) =>
        {
            if (nameTag) nameTag.text = v.ToString();
        };

        if (nameTag) nameTag.text = _playerName.Value.ToString();

        // Hide name tag on local player
        if (IsOwner && nameTag) nameTag.gameObject.SetActive(false);
    }

    void Update()
    {
        if (IsOwner)
        {
            // Owner writes state
            _netPos.Value = transform.position;
            _netRot.Value = transform.rotation;
        }
        else
        {
            // Remote: interpolate to networked position
            transform.position = Vector3.Lerp(transform.position, _netPos.Value, positionLerpSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, _netRot.Value, rotationLerpSpeed * Time.deltaTime);
        }

        // Always face name tag to camera
        if (nameTag)
        {
            var cam = Camera.main;
            if (cam) nameTag.transform.LookAt(cam.transform);
        }
    }

    [ServerRpc]
    public void BroadcastEmoteServerRpc(int emoteId)
    {
        BroadcastEmoteClientRpc(emoteId);
    }

    [ClientRpc]
    void BroadcastEmoteClientRpc(int emoteId)
    {
        _anim?.SetTrigger($"Emote{emoteId}");
    }
}
