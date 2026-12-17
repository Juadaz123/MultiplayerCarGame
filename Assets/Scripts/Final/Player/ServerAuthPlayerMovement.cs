using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class ServerAuthPlayerMovement : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float minMoveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private bool rotateTowardsMovement = true;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody rb;
    private PlayerStateMachine stateMachine;
    private MultiplayerControlMap inputActions;

    private Vector2 serverMoveInput;
    private Vector3 currentMoveDirection;

    public bool IsGrounded { get; private set; }
    public bool IsMoving => currentMoveDirection.sqrMagnitude > 0.01f;
    public bool IsHolding { get; private set; }
    public bool IsFightMode { get; private set; }
    public bool CanMove { get; set; } = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        stateMachine = GetComponent<PlayerStateMachine>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            inputActions = new MultiplayerControlMap();
            inputActions.Player.Enable();

            inputActions.Player.Jump.performed += OnJumpPerformed;
            inputActions.Player.FightMode.performed += OnFightModePerformed;
            inputActions.Player.PrimaryAction.performed += OnPrimaryActionPerformed;
        }

        if (IsServer)
        {
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && inputActions != null)
        {
            inputActions.Player.Jump.performed -= OnJumpPerformed;
            inputActions.Player.FightMode.performed -= OnFightModePerformed;
            inputActions.Player.PrimaryAction.performed -= OnPrimaryActionPerformed;
            inputActions.Player.Disable();
            inputActions.Dispose();
        }
    }

    /// <summary>Reduce la velocidad de movimiento en el servidor respetando el mínimo.</summary>
    public void DecreaseSpeed(float amount)
    {
        if (!IsServer) return;
        moveSpeed = Mathf.Max(minMoveSpeed, moveSpeed - amount);
    }

    private void Update()
    {
        if (!IsOwner || !Application.isFocused || inputActions == null) return;

        Vector2 moveInput = inputActions.Player.Move.ReadValue<Vector2>();
        UpdateKeyboardInputServerRpc(moveInput);
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        CheckGround();
        MoveOnServer();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (Application.isFocused) RequestJumpServerRpc();
    }

    private void OnFightModePerformed(InputAction.CallbackContext ctx)
    {
        if (Application.isFocused) ToggleFightModeServerRpc();
    }

    private void OnPrimaryActionPerformed(InputAction.CallbackContext ctx)
    {
        if (Application.isFocused) RequestPrimaryActionServerRpc();
    }

    
    [ServerRpc]
    private void UpdateKeyboardInputServerRpc(Vector2 inputDir)
    {
        if (inputDir.sqrMagnitude > 1.01f) inputDir.Normalize();
        serverMoveInput = inputDir;
    }

    [ServerRpc]
    private void RequestJumpServerRpc()
    {
        if (!CanMove || !IsGrounded) return;

        Vector3 vel = rb.linearVelocity;
        vel.y = 0f;
        rb.linearVelocity = vel;
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        stateMachine?.TriggerJump();
    }

    [ServerRpc]
    private void ToggleFightModeServerRpc()
    {
        if (!CanMove) return;

        IsFightMode = !IsFightMode;
        if (IsFightMode) IsHolding = false;
    }

    /// <summary>Ejecuta puño si está en modo pelear; de lo contrario alterna sostener.</summary>
    [ServerRpc]
    private void RequestPrimaryActionServerRpc()
    {
        if (!CanMove) return;

        if (IsFightMode)
            stateMachine?.TriggerPunch();
        else
            IsHolding = !IsHolding;
    }

    private void CheckGround()
    {
        Vector3 origin = groundCheckPoint != null
            ? groundCheckPoint.position
            : transform.position + Vector3.up * 0.1f;

        IsGrounded = Physics.CheckSphere(origin, groundCheckRadius, groundLayer);
    }

    /// <summary>Aplica movimiento físico y rotación autoritativa en el plano XZ.</summary>
    private void MoveOnServer()
    {
        if (!CanMove)
        {
            currentMoveDirection = Vector3.zero;
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        currentMoveDirection = serverMoveInput.sqrMagnitude > 0.001f
            ? new Vector3(serverMoveInput.x, 0f, serverMoveInput.y)
            : Vector3.zero;

        Vector3 targetVelocity = currentMoveDirection * moveSpeed;
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);

        if (rotateTowardsMovement && currentMoveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(currentMoveDirection);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }
}
