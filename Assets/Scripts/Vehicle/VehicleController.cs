
using UnityEngine;

public class VehicleController : MonoBehaviour
{
    [Header("Puntos de montaje")]
    public Transform[] wheelSlots = new Transform[4];

    [Header("Estado de las ruedas")]
    [SerializeField] private GameObject[] installedWheels = new GameObject[4];

    [Header("Daño por impacto")]
    public float minimumImpactSpeed = 2f;
    public float damagePerSpeed = 10f;

    public int InstalledWheelCount
    {
        get
        {
            int count = 0;

            foreach (GameObject wheel in installedWheels)
            {
                if (wheel != null)
                    count++;
            }

            return count;
        }
    }

    public bool IsVehicleComplete => InstalledWheelCount == 4;

    private void Awake()
    {
        if (wheelSlots == null || wheelSlots.Length != 4)
            Debug.LogWarning("El vehículo necesita exactamente 4 puntos de montaje.");
    }

    // Detectar impactos del vehículo.
    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;

        if (impactSpeed < minimumImpactSpeed)
            return;

        float damage = (impactSpeed - minimumImpactSpeed) * damagePerSpeed;

        Debug.Log("¡El vehículo recibió un impacto! Daño: " + damage);

        DamageInstalledWheels(damage);
    }

    // Aplicar daño a todas las ruedas instaladas.
    private void DamageInstalledWheels(float damage)
    {
        foreach (GameObject wheel in installedWheels)
        {
            if (wheel == null)
                continue;

            PartHealth health = wheel.GetComponent<PartHealth>();

            if (health != null)
            {
                health.TakeDamage(Mathf.RoundToInt(damage));
            }
        }
    }

    public bool TryAttachWheel(GameObject wheelObject, Transform slot)
    {
        if (wheelObject == null || slot == null)
            return false;

        int slotIndex = System.Array.IndexOf(wheelSlots, slot);

        if (slotIndex < 0)
        {
            Debug.LogWarning("Este punto no pertenece al vehículo.");
            return false;
        }

        if (installedWheels[slotIndex] != null)
        {
            Debug.Log("Este espacio ya tiene una rueda.");
            return false;
        }

        WheelController wheel = wheelObject.GetComponent<WheelController>();

        if (wheel == null || wheel.IsAttached)
            return false;

        if (wheel.wheelData == null ||
            wheel.wheelData.partType != PartType.Wheel)
            return false;

        Rigidbody rb = wheelObject.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Collider col = wheelObject.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = true;
        }

        wheelObject.transform.SetParent(slot);
        wheelObject.transform.localPosition = Vector3.zero;
        wheelObject.transform.localRotation = Quaternion.identity;

        installedWheels[slotIndex] = wheelObject;

        wheel.Attach();

        PartHealth health = wheelObject.GetComponent<PartHealth>();

        if (health != null)
        {
            health.OnPartDestroyed += HandleWheelDestroyed;
        }

        Debug.Log(
            "Rueda instalada en " + slot.name +
            ". Total: " + InstalledWheelCount + "/4"
        );

        if (IsVehicleComplete)
        {
            Debug.Log("¡El vehículo tiene sus cuatro ruedas!");
        }

        return true;
    }

    private void HandleWheelDestroyed(PartHealth destroyedPart)
    {
        for (int i = 0; i < installedWheels.Length; i++)
        {
            if (installedWheels[i] == destroyedPart.gameObject)
            {
                installedWheels[i] = null;

                Debug.Log("El vehículo ha perdido una rueda.");

                Debug.Log(
                    "Ruedas restantes: " + InstalledWheelCount + "/4"
                );

                break;
            }
        }
    }

    public GameObject GetWheelAt(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= installedWheels.Length)
            return null;

        return installedWheels[slotIndex];
    }

    public bool TryDetachWheel(GameObject wheelObject)
    {
        if (wheelObject == null)
            return false;

        for (int i = 0; i < installedWheels.Length; i++)
        {
            if (installedWheels[i] != wheelObject)
                continue;

            WheelController wheel = wheelObject.GetComponent<WheelController>();

            if (wheel == null)
                return false;

            PartHealth health = wheelObject.GetComponent<PartHealth>();

            if (health != null)
                health.OnPartDestroyed -= HandleWheelDestroyed;

            installedWheels[i] = null;

            wheel.Detach();

            wheelObject.transform.SetParent(null);

            Rigidbody rb = wheelObject.GetComponent<Rigidbody>();

            if (rb != null)
                rb.isKinematic = false;

            Collider col = wheelObject.GetComponent<Collider>();

            if (col != null)
                col.enabled = true;

            Debug.Log("Rueda retirada del vehículo: " + wheelObject.name);

            return true;
        }

        return false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            DamageInstalledWheels(25f);
            Debug.Log("Prueba de daño ejecutada.");
        }
    }
}
