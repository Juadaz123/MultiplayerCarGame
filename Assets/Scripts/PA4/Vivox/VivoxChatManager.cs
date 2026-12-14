using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;
using UnityEngine.UI;

public class VivoxChatManager : MonoBehaviour
{
    public static VivoxChatManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private Button loginButton;
    [SerializeField] private Button joinChannelButton;
    [SerializeField] private TMP_InputField messageInputField;
    [SerializeField] private TMP_Text chatDisplayText;
    [SerializeField] private ScrollRect scrollRect;

    [Header("Channel Settings")]
    [SerializeField] private string defaultChannelName = "GeneralChat";
    [SerializeField] private bool autoConnectOnStart = true;

    [Header("Chat Settings")]
    [SerializeField] private int maxMessages = 25;

    private readonly Queue<string> messageQueue = new Queue<string>();
    private Coroutine scrollCoroutine;
    private string currentChannelName;
    private bool isVivoxInitialized;

    public event Action<string> OnChatReceived;
    public static event Action<string, string> OnPlayerMessageReceived;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (loginButton != null)
            loginButton.onClick.AddListener(async () => await LoginVivox());

        if (joinChannelButton != null)
            joinChannelButton.onClick.AddListener(async () => await JoinChatSession(currentChannelName ?? defaultChannelName));

        if (messageInputField != null)
        {
            messageInputField.onSubmit.AddListener(OnMessageSubmit);
            messageInputField.interactable = false;
        }
    }

    private async void Start()
    {
        if (autoConnectOnStart)
        {
            await AutoConnectLobbyChat();
        }
    }

    public async Task AutoConnectLobbyChat()
    {
        await LoginVivox();

        string channelToJoin = defaultChannelName;

        if (!string.IsNullOrWhiteSpace(LobbyManager.CurrentVivoxChannel))
        {
            channelToJoin = LobbyManager.CurrentVivoxChannel;
        }
        else if (LobbyManager.CurrentLobby != null &&
                 LobbyManager.CurrentLobby.Data != null &&
                 LobbyManager.CurrentLobby.Data.TryGetValue("VivoxChannel", out var channelData))
        {
            channelToJoin = channelData.Value;
        }

        await JoinChatSession(channelToJoin);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (VivoxService.Instance != null)
        {
            VivoxService.Instance.LoggedIn -= OnLogin;
            VivoxService.Instance.ChannelMessageReceived -= OnMessageReceive;
        }
    }

    public async Task LoginVivox()
    {
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            if (!isVivoxInitialized)
            {
                await VivoxService.Instance.InitializeAsync();
                isVivoxInitialized = true;
            }

            VivoxService.Instance.LoggedIn -= OnLogin;
            VivoxService.Instance.ChannelMessageReceived -= OnMessageReceive;
            VivoxService.Instance.LoggedIn += OnLogin;
            VivoxService.Instance.ChannelMessageReceived += OnMessageReceive;

            if (VivoxService.Instance.IsLoggedIn)
            {
                return;
            }

            string nickName = !string.IsNullOrWhiteSpace(LobbyManager.LocalPlayerName)
                ? LobbyManager.LocalPlayerName
                : await AuthenticationService.Instance.GetPlayerNameAsync();

            LoginOptions loginOptions = new LoginOptions
            {
                DisplayName = nickName
            };

            await VivoxService.Instance.LoginAsync(loginOptions);
            Debug.Log($"Te logeaste a Vivox como: {nickName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al iniciar sesión en Vivox: {e}");
        }
    }

    private void OnLogin()
    {
        Debug.Log("Vivox Logged In");
    }

    public async Task JoinChatSession(string channelName)
    {
        if (string.IsNullOrWhiteSpace(channelName))
        {
            channelName = defaultChannelName;
        }

        if (!VivoxService.Instance.IsLoggedIn)
        {
            Debug.LogWarning("No se puede unir al canal: Vivox no ha iniciado sesión.");
            return;
        }

        try
        {
            await VivoxService.Instance.LeaveAllChannelsAsync();
            await VivoxService.Instance.JoinGroupChannelAsync(channelName, ChatCapability.TextOnly);
            currentChannelName = channelName;

            if (messageInputField != null)
            {
                messageInputField.interactable = true;
            }

            AddMessageToChat($"<i>Conectado al chat: {channelName}</i>");
            Debug.Log($"Joined Channel {channelName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al unirse al canal Vivox: {e}");
        }
    }

    private void OnMessageReceive(VivoxMessage message)
    {
        string senderName = message.SenderDisplayName;
        string messageText = message.MessageText;
        string formattedMessage = $"{senderName}: {messageText}";

        OnChatReceived?.Invoke(formattedMessage);
        OnPlayerMessageReceived?.Invoke(message.SenderPlayerId, messageText);
        AddMessageToChat(formattedMessage);
    }

    private async void OnMessageSubmit(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        await SendChatMessage(message, currentChannelName);

        messageInputField.text = string.Empty;
        messageInputField.ActivateInputField();
    }

    public async Task SendChatMessage(string message, string channelName = null)
    {
        string targetChannel = !string.IsNullOrWhiteSpace(channelName)
            ? channelName
            : (!string.IsNullOrWhiteSpace(currentChannelName) ? currentChannelName : defaultChannelName);

        if (!VivoxService.Instance.IsLoggedIn || string.IsNullOrEmpty(message))
        {
            Debug.LogWarning("Not logged in OR empty message");
            return;
        }

        try
        {
            ChatMetadata metadataPayload = new ChatMetadata
            {
                PlayerID = VivoxService.Instance.SignedInPlayerId
            };

            MessageOptions messageOptions = new MessageOptions
            {
                Metadata = JsonUtility.ToJson(metadataPayload)
            };

            await VivoxService.Instance.SendChannelTextMessageAsync(targetChannel, message, messageOptions);
        }
        catch (Exception e)
        {
            Debug.LogError(e);
        }
    }

    private void AddMessageToChat(string message)
    {
        messageQueue.Enqueue(message);

        while (messageQueue.Count > maxMessages)
        {
            messageQueue.Dequeue();
        }

        if (chatDisplayText != null)
        {
            chatDisplayText.text = string.Join("\n", messageQueue);
        }

        if (scrollRect != null)
        {
            if (scrollCoroutine != null)
            {
                StopCoroutine(scrollCoroutine);
            }

            scrollCoroutine = StartCoroutine(ScrollToBottom());
        }
    }

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();

        if (scrollRect.content != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        }

        scrollRect.verticalNormalizedPosition = 0f;
        scrollCoroutine = null;
    }

    [Serializable]
    private struct ChatMetadata
    {
        public string PlayerID;
    }
}