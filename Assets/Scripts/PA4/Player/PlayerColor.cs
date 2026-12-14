using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerColor : NetworkBehaviour
{
    public static readonly List<PlayerColor> ActivePlayers = new List<PlayerColor>();

    [SerializeField] private SpriteRenderer spriteRenderer;

    private readonly NetworkVariable<Color> playerColor = new NetworkVariable<Color>(
        Color.white,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public Color CurrentColor => playerColor.Value;

    public override void OnNetworkSpawn()
    {
        if (!ActivePlayers.Contains(this))
        {
            ActivePlayers.Add(this);
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        playerColor.OnValueChanged += OnColorChanged;

        if (IsOwner)
        {
            SetColorServerRpc(LobbyManager.LocalPlayerColor);
        }

        ApplyColor(playerColor.Value);
    }

    public override void OnNetworkDespawn()
    {
        ActivePlayers.Remove(this);
        playerColor.OnValueChanged -= OnColorChanged;
    }

    public override void OnDestroy()
    {
        ActivePlayers.Remove(this);
        base.OnDestroy();
    }

    private void OnColorChanged(Color previousValue, Color newValue)
    {
        ApplyColor(newValue);
    }

    private void ApplyColor(Color color)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
    }

    public void RequestColorChange(Color newColor)
    {
        if (IsOwner)
        {
            LobbyManager.LocalPlayerColor = newColor;
            SetColorServerRpc(newColor);
        }
    }

    [ServerRpc]
    private void SetColorServerRpc(Color newColor)
    {
        playerColor.Value = newColor;
    }
}