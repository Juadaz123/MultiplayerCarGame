
using UnityEngine;
using System;

public class PartHealth : MonoBehaviour
{
    [Header("Datos de la pieza")]
    public PartData partData;

    [Header("Vida")]
    [SerializeField] private int currentHealth;

    [Header("Daño por colisión")]
    public float minimumImpactSpeed = 2f;
    public int damagePerSpeed = 10;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => partData != null ? partData.maxHealth : 0;
    public bool IsDestroyed { get; private set; }

    public event Action<PartHealth> OnPartDestroyed;

    private void Awake()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (partData == null)
        {
            Debug.LogWarning("No se ha asignado PartData a " + gameObject.name);
            return;
        }

        currentHealth = partData.maxHealth;
        IsDestroyed = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsDestroyed)
            return;

        float impactSpeed = collision.relativeVelocity.magnitude;

        if (impactSpeed < minimumImpactSpeed)
            return;

        int damage = Mathf.RoundToInt(
            (impactSpeed - minimumImpactSpeed) * damagePerSpeed
        );

        TakeDamage(damage);
    }

    public void TakeDamage(int damage)
    {
        if (IsDestroyed || damage <= 0)
            return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(0, currentHealth);

        Debug.Log(gameObject.name + " recibió " + damage +
                  " de daño. Vida: " + currentHealth);

        if (currentHealth <= 0)
        {
            DestroyPart();
        }
    }

    private void DestroyPart()
    {
        if (IsDestroyed)
            return;

        IsDestroyed = true;

        Debug.Log(gameObject.name + " ha sido destruida.");

        OnPartDestroyed?.Invoke(this);

        Destroy(gameObject);
    }

    public void Repair(int amount)
    {
        if (IsDestroyed || amount <= 0)
            return;

        currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
    }

    /*
     *
     * NOTAS PARA INTEGRACIÓN MULTIPLAYER - NETCODE FOR GAMEOBJECTS
     * 
     *
     * Juan:
     *
     * 1. Sustituir currentHealth por:
     *
     *    NetworkVariable<int> currentHealth
     *
     * 2. Configurar permisos:
     *    - Read: Everyone
     *    - Write: Server
     *
     * 3. Inicializar la vida desde el servidor utilizando:
     *    partData.maxHealth
     *
     * 4. TakeDamage debe ejecutarse en el servidor.
     *    Los clientes no deben modificar directamente la vida.
     *
     * 5. Repair también debe ejecutarse en el servidor.
     *
     * 6. Utilizar OnValueChanged para actualizar la interfaz
     *    de vida en los clientes cuando corresponda.
     *
     * 7. La destrucción de la pieza debe coordinarse con
     *    NetworkObject y el sistema de spawn/despawn de Netcode.
     *
     * IMPORTANTE:
     * Esta clase todavía no implementa NetworkBehaviour
     * ni NetworkVariable. Es la versión local preparada
     * para qque se realice la integración autoritativa.
     */
}
