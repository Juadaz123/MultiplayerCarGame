using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public enum PlayerStateType
{
    Idle,
    Running,
    Jump,
    Punch,
    Holding,
    Stunned
}

public interface IPlayerState
{
    void Enter();
    void Update();
    void Exit();
}

[RequireComponent(typeof(ServerAuthPlayerMovement))]
[RequireComponent(typeof(PlayerAnimationController))]
public class PlayerStateMachine : NetworkBehaviour
{
    [Header("State Timings")]
    [SerializeField] private float punchDuration = 0.6f;

    private ServerAuthPlayerMovement movement;
    private PlayerAnimationController animController;
    private TriggerPunch triggerPunch;

    private Dictionary<PlayerStateType, IPlayerState> states;
    private IPlayerState currentStateInstance;
    private float stateTimer;

    private readonly NetworkVariable<PlayerStateType> currentState = new(
        PlayerStateType.Idle,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public PlayerStateType CurrentState => currentState.Value;
    public ServerAuthPlayerMovement Movement => movement;
    public PlayerAnimationController AnimController => animController;

    private void Awake()
    {
        movement = GetComponent<ServerAuthPlayerMovement>();
        animController = GetComponent<PlayerAnimationController>();
        triggerPunch = GetComponentInChildren<TriggerPunch>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        states = new Dictionary<PlayerStateType, IPlayerState>
        {
            { PlayerStateType.Idle, new IdleState(this) },
            { PlayerStateType.Running, new RunningState(this) },
            { PlayerStateType.Jump, new JumpState(this) },
            { PlayerStateType.Punch, new PunchState(this) },
            { PlayerStateType.Holding, new HoldingState(this) },
            { PlayerStateType.Stunned, new StunnedState(this) }
        };

        ChangeState(PlayerStateType.Idle);
    }

    private void Update()
    {
        if (!IsServer || currentStateInstance == null) return;

        animController.UpdateLocomotionParams(movement.IsGrounded, movement.IsHolding);

        if (stateTimer > 0f) stateTimer -= Time.deltaTime;

        currentStateInstance.Update();
    }

    /// <summary>Cambia el estado activo en el servidor y ejecuta Enter/Exit.</summary>
    public void ChangeState(PlayerStateType newState)
    {
        if (!IsServer) return;
        if (currentStateInstance != null && currentState.Value == newState) return;

        currentStateInstance?.Exit();
        currentState.Value = newState;
        currentStateInstance = states[newState];
        currentStateInstance.Enter();
    }

    /// <summary>Aplica aturdimiento autoritativo desde cualquier sistema de combate o trampa.</summary>
    public void ApplyStun(float duration)
    {
        if (!IsServer) return;
        stateTimer = duration;
        ChangeState(PlayerStateType.Stunned);
    }

    public void TriggerJump()
    {
        if (!IsServer || currentState.Value == PlayerStateType.Stunned) return;
        ChangeState(PlayerStateType.Jump);
    }

    public void TriggerPunch()
    {
        if (!IsServer || currentState.Value == PlayerStateType.Stunned || currentState.Value == PlayerStateType.Punch) return;
        stateTimer = punchDuration;
        ChangeState(PlayerStateType.Punch);
    }

    public bool IsTimerFinished() => stateTimer <= 0f;

    public PlayerStateType ResolveLocomotionState()
    {
        if (movement.IsHolding) return PlayerStateType.Holding;
        return movement.IsMoving ? PlayerStateType.Running : PlayerStateType.Idle;
    }

    private class IdleState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        public IdleState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter() => sm.AnimController.SetRunning(false);

        public void Update()
        {
            if (sm.Movement.IsHolding) sm.ChangeState(PlayerStateType.Holding);
            else if (sm.Movement.IsMoving) sm.ChangeState(PlayerStateType.Running);
        }

        public void Exit() { }
    }

    private class RunningState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        public RunningState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter() => sm.AnimController.SetRunning(true);

        public void Update()
        {
            if (sm.Movement.IsHolding) sm.ChangeState(PlayerStateType.Holding);
            else if (!sm.Movement.IsMoving) sm.ChangeState(PlayerStateType.Idle);
        }

        public void Exit() => sm.AnimController.SetRunning(false);
    }

    private class HoldingState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        public HoldingState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter() => sm.AnimController.SetHolding(true);

        public void Update()
        {
            sm.AnimController.SetRunning(sm.Movement.IsMoving);

            if (!sm.Movement.IsHolding)
                sm.ChangeState(sm.Movement.IsMoving ? PlayerStateType.Running : PlayerStateType.Idle);
        }

        public void Exit()
        {
            sm.AnimController.SetHolding(false);
            sm.AnimController.SetRunning(false);
        }
    }

    private class JumpState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        private bool leftGround;
        public JumpState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter()
        {
            leftGround = false;
            sm.AnimController.TriggerJump();
        }

        public void Update()
        {
            if (!sm.Movement.IsGrounded) leftGround = true;

            if (leftGround && sm.Movement.IsGrounded)
                sm.ChangeState(sm.ResolveLocomotionState());
        }

        public void Exit() { }
    }

    private class PunchState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        public PunchState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter()
        {
            sm.Movement.CanMove = false;
            sm.AnimController.TriggerPunch();
        }

        public void Update()
        {
            if (sm.IsTimerFinished())
                sm.ChangeState(sm.ResolveLocomotionState());
        }

        public void Exit()
        {
            sm.triggerPunch?.DisablePunchHitbox();
            sm.Movement.CanMove = true;
        }
    }

    private class StunnedState : IPlayerState
    {
        private readonly PlayerStateMachine sm;
        public StunnedState(PlayerStateMachine sm) => this.sm = sm;

        public void Enter() => sm.AnimController.SetStunned(true);

        public void Update()
        {
            if (sm.IsTimerFinished())
                sm.ChangeState(sm.ResolveLocomotionState());
        }

        public void Exit() => sm.AnimController.SetStunned(false);
    }
}
