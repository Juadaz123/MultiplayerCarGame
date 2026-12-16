
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Referencias")]
    public PartAttachment partAttachment;
    public VehicleController vehicle;

    [Header("Configuración")]
    public float interactionDistance = 2.5f;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            Interact();
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (partAttachment != null)
            {
                partAttachment.DropPart();
            }
        }
    }

    private void Interact()
    {
        if (partAttachment == null || vehicle == null)
            return;

        // Si llevamos una rueda, intentamos instalarla.
        if (partAttachment.IsHolding)
        {
            TryAttachWheel();
            return;
        }

        // Buscar colliders cercanos al jugador.
        Collider[] nearbyColliders = Physics.OverlapSphere(
            transform.position,
            interactionDistance
        );

        WheelController nearestWheel = null;
        float nearestDistance = interactionDistance;

        foreach (Collider col in nearbyColliders)
        {
            WheelController wheel =
                col.GetComponentInParent<WheelController>();

            if (wheel == null)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                wheel.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestWheel = wheel;
            }
        }

        // Recoger o retirar la rueda más cercana.
        if (nearestWheel != null)
        {
            if (nearestWheel.IsAttached)
            {
                if (vehicle.TryDetachWheel(nearestWheel.gameObject))
                {
                    partAttachment.PickUpPart(nearestWheel.gameObject);
                }
            }
            else
            {
                partAttachment.PickUpPart(nearestWheel.gameObject);
            }

            return;
        }

        Debug.Log("No hay ninguna rueda suficientemente cerca.");
    }

    private void TryAttachWheel()
    {
        Transform nearestSlot = null;
        float nearestDistance = interactionDistance;

        // Buscar el espacio vacío más cercano.
        for (int i = 0; i < vehicle.wheelSlots.Length; i++)
        {
            Transform slot = vehicle.wheelSlots[i];

            if (slot == null)
                continue;

            if (vehicle.GetWheelAt(i) != null)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                slot.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestSlot = slot;
            }
        }

        if (nearestSlot != null)
        {
            partAttachment.AttachPart(nearestSlot);
        }
        else
        {
            Debug.Log("Acércate a un espacio vacío del vehículo.");
        }
    }
}
