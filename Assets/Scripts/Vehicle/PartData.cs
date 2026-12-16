
using UnityEngine;

[CreateAssetMenu(fileName = "NewPartData", menuName = "Vehicle/Part Data")]
public class PartData : ScriptableObject
{
    [Header("Identificación")]
    public string partName;

    [Header("Prefab")]
    public GameObject partPrefab;

    [Header("Características")]
    public int maxHealth = 100;
    public float weight = 1f;
    public float carrySpeed = 5f;

    [Header("Tipo de pieza")]
    public PartType partType;
}

public enum PartType
{
    Wheel,
    Chassis,
    Other
}
