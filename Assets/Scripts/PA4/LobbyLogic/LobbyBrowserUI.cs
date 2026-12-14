using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.UI;

public class LobbyBrowserUI : MonoBehaviour
{
    [Header("Referencias del Scroll View")]
    [SerializeField] private Transform contentContainer; // Objeto "Content"
    [SerializeField] private GameObject lobbyItemTemplate; // Objeto "lobbyGameObject"

    [Header("Configuración")]
    [SerializeField] private float refreshInterval = 4f; // Unity Lobby tiene límite de peticiones (no bajar de 2-3s)

    private float refreshTimer;
    private bool isJoining = false;
 
    private void Awake()
    {
        // Ocultamos la plantilla original para usarla solo como molde
        if (lobbyItemTemplate != null)
        {
            lobbyItemTemplate.SetActive(false);
        }
    }

    private void Start()
    {
        RefreshLobbyList();
    }

    private void Update()
    {
        if (isJoining) return;

        refreshTimer += Time.deltaTime;
        if (refreshTimer >= refreshInterval)
        {
            refreshTimer = 0f;
            RefreshLobbyList();
        }
    }

    public async void RefreshLobbyList()
    {
        try
        {
            QueryLobbiesOptions options = new QueryLobbiesOptions
            {
                Count = 25,
                Filters = new List<QueryFilter>
                {
                    // Solo mostrar lobbies con al menos 1 espacio libre
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                }
            };

            QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(options);
            UpdateLobbyUI(response.Results);
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError($"Error al buscar lobbies: {e}");
        }
    }

    private void UpdateLobbyUI(List<Lobby> lobbies)
    {
        // Limpiar elementos anteriores (sin destruir la plantilla)
        foreach (Transform child in contentContainer)
        {
            if (child.gameObject == lobbyItemTemplate) continue;
            Destroy(child.gameObject);
        }

        // Instanciar una fila por cada lobby disponible
        foreach (Lobby lobby in lobbies)
        {
            GameObject item = Instantiate(lobbyItemTemplate, contentContainer);
            item.SetActive(true);

            // Buscar los componentes por el nombre exacto de tu escena
            TMP_Text lobbyNameTxt = item.transform.Find("LobbyName")?.GetComponent<TMP_Text>();
            TMP_Text playerCountTxt = item.transform.Find("PlayerCountTxt")?.GetComponent<TMP_Text>();
            Button joinBtn = item.transform.Find("LobbyEnterBtn")?.GetComponent<Button>();

            if (lobbyNameTxt != null)
                lobbyNameTxt.text = lobby.Name;

            if (playerCountTxt != null)
                playerCountTxt.text = $"{lobby.Players.Count}/{lobby.MaxPlayers}";

            if (joinBtn != null)
            {
                // Desactivar el botón si la sala está llena
                joinBtn.interactable = lobby.Players.Count < lobby.MaxPlayers;
                joinBtn.onClick.AddListener(() => JoinLobby(lobby));
            }
        }
    }

    private async void JoinLobby(Lobby lobby)
    {
        if (isJoining) return;
        isJoining = true;

        try
        {
            JoinLobbyByIdOptions joinOptions = new JoinLobbyByIdOptions
            {
                Player = new Player
                {
                    Data = new Dictionary<string, PlayerDataObject>
                    {
                        { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, LobbyManager.LocalPlayerName) }
                    }
                }
            };

            Lobby joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, joinOptions);
            LobbyManager.CurrentLobby = joinedLobby;

            // Conectar al Relay usando el código guardado por el Host
            string relayJoinCode = joinedLobby.Data["RelayJoinCode"].Value;
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(relayJoinCode);

            NetworkManager.Singleton.GetComponent<UnityTransport>()
                .SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "udp"));

            // Conectar a Vivox si existe el canal
            if (VivoxChatManager.Instance != null && joinedLobby.Data.ContainsKey("VivoxChannel"))
            {
                string vivoxChannel = joinedLobby.Data["VivoxChannel"].Value;
                LobbyManager.CurrentVivoxChannel = vivoxChannel;
                await VivoxChatManager.Instance.JoinChatSession(vivoxChannel);
            }

            // Iniciar cliente (Netcode sincronizará automáticamente la escena "AGAR" del Host)
            if (!NetworkManager.Singleton.StartClient())
            {
                Debug.LogError("No se pudo iniciar el Cliente.");
                isJoining = false;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al unirse al lobby: {e}");
            isJoining = false;
        }
    }
}