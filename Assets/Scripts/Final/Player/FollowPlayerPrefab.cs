using Unity.Netcode;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FollowPlayerPrefab : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        AssignCamera();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AssignCamera();
    }

    private void AssignCamera()
    {
        CinemachineCamera followCamera = FindFirstObjectByType<CinemachineCamera>();

        if (followCamera != null)
        {
            followCamera.Follow = transform;
            followCamera.LookAt = transform;
        }
    }
}