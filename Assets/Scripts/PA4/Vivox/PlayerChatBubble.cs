using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using UnityEngine;

public class PlayerChatBubble : NetworkBehaviour
{
    [SerializeField] private TMP_Text chatText;
    [SerializeField] private Transform canvasTransform;
    [SerializeField] private PlayerColor playerColor;
    [SerializeField] private float displayDuration = 4f;

    private readonly NetworkVariable<FixedString64Bytes> vivoxPlayerId = new NetworkVariable<FixedString64Bytes>(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (playerColor == null)
        {
            playerColor = GetComponent<PlayerColor>();
        }

        if (chatText != null)
        {
            chatText.gameObject.SetActive(false);
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner && AuthenticationService.Instance.IsSignedIn)
        {
            SetVivoxIdServerRpc(AuthenticationService.Instance.PlayerId);
        }

        VivoxChatManager.OnPlayerMessageReceived += HandleMessageReceived;
    }

    public override void OnNetworkDespawn()
    {
        VivoxChatManager.OnPlayerMessageReceived -= HandleMessageReceived;
    }

    private void LateUpdate()
    {
        if (canvasTransform != null)
        {
            canvasTransform.rotation = Quaternion.identity;
        }
    }

    [ServerRpc]
    private void SetVivoxIdServerRpc(FixedString64Bytes playerId)
    {
        vivoxPlayerId.Value = playerId;
    }

    private void HandleMessageReceived(string senderPlayerId, string messageText)
    {
        if (string.IsNullOrEmpty(senderPlayerId) || senderPlayerId != vivoxPlayerId.Value.ToString())
        {
            return;
        }

        ShowMessage(messageText);
    }

    private void ShowMessage(string message)
    {
        if (chatText == null) return;

        chatText.text = message;

        if (playerColor != null)
        {
            chatText.color = playerColor.CurrentColor;
        }

        chatText.gameObject.SetActive(true);

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        chatText.gameObject.SetActive(false);
        hideCoroutine = null;
    }
}