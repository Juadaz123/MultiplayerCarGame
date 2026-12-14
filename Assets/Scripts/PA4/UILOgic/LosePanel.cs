using Unity.Netcode;
using UnityEngine;

public class LosePanel : NetworkBehaviour
{
    public static LosePanel Instance { get; private set; }

    [SerializeField] private GameObject panel;

    private void Awake()
    {
        Instance = this;

        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    public void ShowPanel()
    {
        if (panel != null)
        {
            panel.SetActive(true);
        }
    }

    // Suscribir este método al evento OnClick del botón de Respawn
    public void RespawnPlayer()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }

        RespawnPlayerServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RespawnPlayerServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        GameObject playerPrefab = NetworkManager.Singleton.NetworkConfig.PlayerPrefab;

        if (playerPrefab == null) return;

        GameObject playerInstance = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
        playerInstance.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
    }
}