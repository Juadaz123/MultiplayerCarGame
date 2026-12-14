using Unity.Netcode;
using UnityEngine;

public class Food : NetworkBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float scaleIncrease = 0.1f;
    [SerializeField] private float speedDecrease = 0.1f;

    private bool isConsumed = false;

    private readonly NetworkVariable<Color> foodColor = new NetworkVariable<Color>(
        Color.white,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            // Color aleatorio con alpha fijo en 1f
            foodColor.Value = new Color(Random.value, Random.value, Random.value, 1f);
        }

        ApplyColor(foodColor.Value);
        foodColor.OnValueChanged += OnColorChanged;
    }

    public override void OnNetworkDespawn()
    {
        foodColor.OnValueChanged -= OnColorChanged;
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

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer || isConsumed) return;
        if (!collision.CompareTag("Player")) return;

        isConsumed = true;

        if (collision.TryGetComponent(out PlayerScale playerScale))
        {
            playerScale.AddScale(scaleIncrease);
        }

        if (collision.TryGetComponent(out ServerAuthPlayerMovement playerMovement))
        {
            playerMovement.DecreaseSpeed(speedDecrease);
        }

        NetworkObject.Despawn(true);
    }
}