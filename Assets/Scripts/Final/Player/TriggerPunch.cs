using System.Collections.Generic;
using UnityEngine;

public class TriggerPunch : MonoBehaviour
{
    [SerializeField] private BoxCollider punchCollider;
    [SerializeField] private float stunDuration = 2f;

    private PlayerStateMachine _ownerStateMachine;
    private readonly HashSet<ulong> _hitTargets = new();

    private void Awake()
    {
        _ownerStateMachine = GetComponentInParent<PlayerStateMachine>();

        if (punchCollider != null)
        {
            punchCollider.isTrigger = true;
            punchCollider.enabled = false;
        }
    }

    /// <summary>Llamar desde Animation Event en el frame de impacto del clip Punch.</summary>
    public void EnablePunchHitbox()
    {
        if (_ownerStateMachine == null || !_ownerStateMachine.IsServer) return;

        _hitTargets.Clear();
        if (punchCollider != null) punchCollider.enabled = true;
    }

    /// <summary>Llamar desde Animation Event al finalizar la ventana de impacto.</summary>
    public void DisablePunchHitbox()
    {
        if (punchCollider != null) punchCollider.enabled = false;
        _hitTargets.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_ownerStateMachine == null || !_ownerStateMachine.IsServer) return;
        if (punchCollider == null || !punchCollider.enabled) return;

        PlayerStateMachine targetStateMachine = other.GetComponentInParent<PlayerStateMachine>();
        if (targetStateMachine == null || targetStateMachine == _ownerStateMachine) return;

        ulong targetId = targetStateMachine.NetworkObjectId;
        if (!_hitTargets.Add(targetId)) return;

        targetStateMachine.ApplyStun(stunDuration);
    }
}