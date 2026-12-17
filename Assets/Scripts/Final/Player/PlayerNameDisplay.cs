using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerNameDisplay : NetworkBehaviour
{
    [SerializeField] private TextMeshProUGUI playerNameTxt;
    [SerializeField] private Transform nameCanvas;
    [SerializeField] private bool lookAtCamera = true;

    private readonly NetworkVariable<FixedString64Bytes> networkPlayerName = new(
        writePerm: NetworkVariableWritePermission.Owner
    );

    private Quaternion initialRotation;

    private void Awake()
    {
        if (nameCanvas != null)
            initialRotation = nameCanvas.rotation;
    }

    public override void OnNetworkSpawn()
    {
        networkPlayerName.OnValueChanged += OnNameChanged;

        if (IsOwner)
        {
            string nameToSet = string.IsNullOrWhiteSpace(LobbyManager.LocalPlayerName)
                ? $"Player {OwnerClientId}"
                : LobbyManager.LocalPlayerName;

            networkPlayerName.Value = nameToSet;
        }

        UpdateText(networkPlayerName.Value);
    }

    public override void OnNetworkDespawn()
    {
        networkPlayerName.OnValueChanged -= OnNameChanged;
    }

    private void LateUpdate()
    {
        if (nameCanvas == null) return;

        if (lookAtCamera && Camera.main != null)
            nameCanvas.rotation = Camera.main.transform.rotation;
        else
            nameCanvas.rotation = initialRotation;
    }

    private void OnNameChanged(FixedString64Bytes oldName, FixedString64Bytes newName)
    {
        UpdateText(newName);
    }

    private void UpdateText(FixedString64Bytes newName)
    {
        if (playerNameTxt != null)
            playerNameTxt.text = newName.ToString();
    }
}