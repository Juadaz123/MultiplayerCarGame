
using UnityEngine;

public class PartAttachment : MonoBehaviour
{
    [Header("Punto donde se sostienen las piezas")]
    public Transform holdPoint;

    [Header("Estado")]
    [SerializeField] private GameObject heldPart;

    public bool IsHolding => heldPart != null;

    public GameObject HeldPart => heldPart;

    public void PickUpPart(GameObject part)
    {
        if (part == null || IsHolding)
            return;

        WheelController wheel = part.GetComponent<WheelController>();

        if (wheel == null || wheel.IsAttached)
            return;

        heldPart = part;

        Rigidbody rb = part.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = true;
        }

        Collider col = part.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
        }

        if (holdPoint != null)
        {
            part.transform.SetParent(holdPoint);
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
        }

        Debug.Log("Pieza recogida: " + part.name);
    }

    public void DropPart()
    {
        if (!IsHolding)
            return;

        Rigidbody rb = heldPart.GetComponent<Rigidbody>();
        Collider col = heldPart.GetComponent<Collider>();

        heldPart.transform.SetParent(null);

        if (rb != null)
        {
            rb.isKinematic = false;
        }

        if (col != null)
        {
            col.enabled = true;
        }

        Debug.Log("Pieza soltada: " + heldPart.name);

        heldPart = null;
    }

    public void AttachPart(Transform attachmentPoint)
    {
        if (!IsHolding || attachmentPoint == null)
            return;

        WheelController wheel = heldPart.GetComponent<WheelController>();

        if (wheel == null)
            return;

        VehicleController vehicle = attachmentPoint.GetComponentInParent<VehicleController>();

        if (vehicle == null || !vehicle.TryAttachWheel(heldPart, attachmentPoint))
            return;

        heldPart = null;
    }
}
