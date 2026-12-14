using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Chat : MonoBehaviour
{
    [SerializeField] private GameObject chatContainer;
    [SerializeField] private TMP_InputField chatInputField;

    private InputAction toggleChatAction;

    private void Awake()
    {
        toggleChatAction = new InputAction("ToggleChat", binding: "<Keyboard>/t");
        toggleChatAction.performed += OnToggleChat;
    }

    private void OnEnable()
    {
        toggleChatAction.Enable();
    }

    private void OnDisable()
    {
        toggleChatAction.Disable();
    }

    private void OnDestroy()
    {
        toggleChatAction.performed -= OnToggleChat;
        toggleChatAction.Dispose();
    }

    private void OnToggleChat(InputAction.CallbackContext context)
    {
        // Evita ocultar el chat mientras el jugador está escribiendo
        if (chatInputField != null && chatInputField.isFocused)
        {
            return;
        }

        if (chatContainer != null)
        {
            chatContainer.SetActive(!chatContainer.activeSelf);
        }
    }
}
