using Unity.Netcode;
using UnityEngine;

public class PlayerScale : NetworkBehaviour
{
    [SerializeField] private float initialScale = 1f;
    private float sizeAdvantageMultiplier = 1.2f;

    private readonly NetworkVariable<float> currentScale = new NetworkVariable<float>(
        1f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private bool isEliminated = false;

    public float CurrentScale => currentScale.Value;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            currentScale.Value = initialScale;
            isEliminated = false;
        }

        ApplyScale(currentScale.Value);
        currentScale.OnValueChanged += OnScaleChanged;
    }

    public override void OnNetworkDespawn()
    {
        currentScale.OnValueChanged -= OnScaleChanged;

        if (IsOwner && LosePanel.Instance != null)
        {
            LosePanel.Instance.ShowPanel();
        }
    }

    private void OnScaleChanged(float previousValue, float newValue)
    {
        ApplyScale(newValue);
    }

    private void ApplyScale(float scale)
    {
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    public void AddScale(float amount)
    {
        if (!IsServer) return;
        currentScale.Value += amount;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer || isEliminated) return;
        if (!collision.CompareTag("Player")) return;

        if (!collision.TryGetComponent(out PlayerScale otherPlayer)) return;
        if (otherPlayer == this || otherPlayer.isEliminated) return;

        if (currentScale.Value >= otherPlayer.CurrentScale * sizeAdvantageMultiplier)
        {
            otherPlayer.isEliminated = true;
            AddScale(otherPlayer.CurrentScale);
            otherPlayer.NetworkObject.Despawn(true);
        }
    }
}