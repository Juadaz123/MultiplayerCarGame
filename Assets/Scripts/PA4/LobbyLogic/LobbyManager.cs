using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour
{
    [Header("Lobby UI")]
    [SerializeField] private Button createLobbyButton;
    [SerializeField] private Button listLobbiesButton;

    [Header("Player Name UI")]
    [SerializeField] private TMP_InputField playerNameInputField;
    [SerializeField] private Button playerNameButton;
    [SerializeField] private TMP_Text greetingText;

    public static string LocalPlayerName = "Player";
    public static Color LocalPlayerColor = Color.white;
    public static Lobby CurrentLobby;
    public static string CurrentVivoxChannel;

    private void Awake()
    {
        createLobbyButton.onClick.AddListener(CreateLobby);
        listLobbiesButton.onClick.AddListener(ListLobbies);

        if (playerNameButton != null)
        {
            playerNameButton.onClick.AddListener(OnConfirmPlayerName);
        }

        SetButtonsInteractive(false);
    }

    private async void Start()
    {
        LocalPlayerName = "Player" + UnityEngine.Random.Range(0, 9999);

        if (playerNameInputField != null)
        {
            playerNameInputField.text = LocalPlayerName;
        }

        UpdateGreetingText();

        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        SetButtonsInteractive(true);
    }

    public void SetButtonsInteractive(bool value)
    {
        if (createLobbyButton != null) createLobbyButton.interactable = value;
        if (listLobbiesButton != null) listLobbiesButton.interactable = value;
    }

    // Se ejecuta al presionar playerNameButton
    private void OnConfirmPlayerName()
    {
        if (playerNameInputField != null)
        {
            SetLocalPlayerName(playerNameInputField.text);
        }
    }

    public void SetLocalPlayerName(string newName)
    {
        if (!string.IsNullOrWhiteSpace(newName))
        {
            LocalPlayerName = newName.Trim();
            UpdateGreetingText();
        }
    }

    private void UpdateGreetingText()
    {
        if (greetingText != null)
        {
            greetingText.text = $"Hola {LocalPlayerName}";
        }
    }

    public void SetLocalPlayerColor(Color newColor)
    {
        LocalPlayerColor = newColor;
    }

    public void SetLocalPlayerColorByHex(string hexColor)
    {
        if (ColorUtility.TryParseHtmlString(hexColor, out Color parsedColor))
        {
            LocalPlayerColor = parsedColor;
        }
        else
        {
            Debug.LogWarning($"Color HEX inválido: {hexColor}");
        }
    }

    public async void CreateLobby()
    {
        SetButtonsInteractive(false);

        try
        {
            string lobbyName = LocalPlayerName;
            int maxPlayers = 4;
            string vivoxChannelName = $"Lobby_{Guid.NewGuid():N}";

            Allocation relayAllocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
            string relayJoinCode = await RelayService.Instance.GetJoinCodeAsync(relayAllocation.AllocationId);

            NetworkManager.Singleton.GetComponent<UnityTransport>()
                .SetRelayServerData(AllocationUtils.ToRelayServerData(relayAllocation, "udp"));

            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions
            {
                IsPrivate = false,
                Player = GetPlayer(),
                Data = new Dictionary<string, DataObject>
                {
                    { "Gamemode", new DataObject(DataObject.VisibilityOptions.Public, "CapturetheFlag") },
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Public, relayJoinCode) },
                    { "VivoxChannel", new DataObject(DataObject.VisibilityOptions.Public, vivoxChannelName) }
                }
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, maxPlayers, createLobbyOptions);
            CurrentLobby = lobby;
            CurrentVivoxChannel = vivoxChannelName;

            if (VivoxChatManager.Instance != null)
            {
                await VivoxChatManager.Instance.LoginVivox();
                await Task.Delay(1000);
                await VivoxChatManager.Instance.JoinChatSession(vivoxChannelName);
            }

            if (NetworkManager.Singleton.StartHost())
            {
                NetworkManager.Singleton.SceneManager.LoadScene("GameFinal", LoadSceneMode.Single);
            }
            else
            {
                Debug.LogError("No se pudo iniciar el Host.");
                SetButtonsInteractive(true);
            }
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            SetButtonsInteractive(true);
        }
    }

    public async void ListLobbies()
    {
        SetButtonsInteractive(false);

        try
        {
            if (VivoxChatManager.Instance != null)
            {
                await VivoxChatManager.Instance.LoginVivox();
            }

            Debug.Log("ListLobbies");
            SceneManager.LoadScene("LobbyAGAR");
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            SetButtonsInteractive(true);
        }
    }

    private Player GetPlayer()
    {
        return new Player
        {
            Data = new Dictionary<string, PlayerDataObject>
            {
                { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, LocalPlayerName) }
            }
        };
    }
}