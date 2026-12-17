using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

[RequireComponent(typeof(NetworkAnimator))]
public class PlayerAnimationController : NetworkBehaviour
{
    private Animator animator;
    private NetworkAnimator networkAnimator;

    private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
    private static readonly int IsHoldingHash = Animator.StringToHash("IsHolding");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsStunnedHash = Animator.StringToHash("IsStunned");
    private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
    private static readonly int PunchTriggerHash = Animator.StringToHash("Punch");

    private void Awake()
    {
        networkAnimator = GetComponent<NetworkAnimator>();
        animator = networkAnimator.Animator != null
            ? networkAnimator.Animator
            : GetComponentInChildren<Animator>();
    }

    /// <summary>Actualiza los parámetros continuos de locomoción y estado en el servidor.</summary>
    public void UpdateLocomotionParams(bool isGrounded, bool isHolding)
    {
        if (!IsServer || animator == null) return;

        animator.SetBool(IsGroundedHash, isGrounded);
        animator.SetBool(IsHoldingHash, isHolding);
    }

    public void SetRunning(bool value)
    {
        if (!IsServer || animator == null) return;
        animator.SetBool(IsRunningHash, value);
    }

    public void SetHolding(bool value)
    {
        if (!IsServer || animator == null) return;
        animator.SetBool(IsHoldingHash, value);
    }

    public void SetStunned(bool value)
    {
        if (!IsServer || animator == null) return;
        animator.SetBool(IsStunnedHash, value);
    }

    /// <summary>Dispara el trigger de salto sincronizado por NetworkAnimator.</summary>
    public void TriggerJump()
    {
        if (!IsServer || networkAnimator == null) return;
        networkAnimator.SetTrigger(JumpTriggerHash);
    }

    /// <summary>Dispara el trigger de golpe sincronizado por NetworkAnimator.</summary>
    public void TriggerPunch()
    {
        if (!IsServer || networkAnimator == null) return;
        networkAnimator.SetTrigger(PunchTriggerHash);
    }
}
