
using UnityEngine;

public class WheelController : MonoBehaviour
{
    [Header("Configuración")]
    public PartData wheelData;

    [Header("Estado")]
    [SerializeField] private bool isAttached;

    private PartHealth partHealth;

    public bool IsAttached => isAttached;
    public float Weight => wheelData != null ? wheelData.weight : 0f;
    public float CarrySpeed => wheelData != null ? wheelData.carrySpeed : 0f;

    private void Awake()
    {
        partHealth = GetComponent<PartHealth>();

        if (wheelData == null && partHealth != null)
            wheelData = partHealth.partData;
    }

    public void Attach()
    {
        if (isAttached)
            return;

        isAttached = true;

        Debug.Log(gameObject.name + " se ha acoplado al vehículo.");
    }

    public void Detach()
    {
        if (!isAttached)
            return;

        isAttached = false;

        Debug.Log(gameObject.name + " se ha desacoplado del vehículo.");
    }

    public void RotateWheel(float movement)
    {
        if (!isAttached || movement == 0f)
            return;

        transform.Rotate(Vector3.right, movement, Space.Self);
    }
}
