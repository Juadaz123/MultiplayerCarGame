using Unity.Netcode;
using UnityEngine;

public class FoodSpawner : NetworkBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject foodPrefab;
    [SerializeField] private float minSpawnTime = 1f;
    [SerializeField] private float maxSpawnTime = 3f;

    [Header("Spawn Area")]
    [SerializeField] private Collider2D spawnAreaCollider;
    [SerializeField] private int maxPositionAttempts = 30;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        if (spawnAreaCollider == null)
        {
            spawnAreaCollider = GetComponent<Collider2D>();
        }

        StartSpawning();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            CancelInvoke(nameof(SpawnFood));
        }
    }

    private void StartSpawning()
    {
        Invoke(nameof(SpawnFood), GetRandomTime());
    }

    private void SpawnFood()
    {
        if (!IsServer) return;

        if (spawnAreaCollider != null)
        {
            Vector3 spawnPosition = GetRandomPointInsideCollider();
            SpawnFoodOnServer(spawnPosition);
        }

        Invoke(nameof(SpawnFood), GetRandomTime());
    }

    private Vector3 GetRandomPointInsideCollider()
    {
        Bounds bounds = spawnAreaCollider.bounds;

        for (int i = 0; i < maxPositionAttempts; i++)
        {
            Vector2 randomPoint = new Vector2(
                Random.Range(bounds.min.x, bounds.max.x),
                Random.Range(bounds.min.y, bounds.max.y)
            );

            // Verifica que el punto esté realmente dentro del Collider2D
            if (spawnAreaCollider.OverlapPoint(randomPoint))
            {
                return new Vector3(randomPoint.x, randomPoint.y, 0f);
            }
        }

        // Respaldo seguro si no encontró un punto tras los intentos máximos
        return new Vector3(bounds.center.x, bounds.center.y, 0f);
    }

    private void SpawnFoodOnServer(Vector3 spawnPosition)
    {
        GameObject food = Instantiate(foodPrefab, spawnPosition, Quaternion.identity);
        if (food.TryGetComponent(out NetworkObject networkObject))
        {
            networkObject.Spawn(true);
        }
        else
        {
            Destroy(food);
        }
    }

    private float GetRandomTime()
    {
        return Random.Range(minSpawnTime, maxSpawnTime);
    }
}