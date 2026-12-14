using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ServerAuthPlayerMovement : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float minMoveSpeed = 3f;
    [SerializeField] private bool useMouseMovement = true;
    [SerializeField] private bool rotateTowardsMovement = true;

    private Camera mainCam;

    // Estado autoritativo en el servidor
    private Vector3 serverTargetPosition;
    private Vector2 serverMoveInput;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            mainCam = Camera.main;
        }

        if (IsServer)
        {
            serverTargetPosition = transform.position;
        }
    }

    public void DecreaseSpeed(float amount)
    {
        if (!IsServer) return;

        // Disminuye la velocidad sin bajar del límite mínimo (3)
        moveSpeed = Mathf.Max(minMoveSpeed, moveSpeed - amount);
    }

    private void Update()
    {
        if (IsOwner && Application.isFocused)
        {
            if (mainCam == null)
            {
                mainCam = Camera.main;
            }

            if (useMouseMovement)
            {
                ReadAndSendMouseInput();
            }
            else
            {
                ReadAndSendKeyboardInput();
            }
        }

        if (IsServer)
        {
            MoveOnServer();
        }
    }

    private void ReadAndSendMouseInput()
    {
        if (Mouse.current == null || mainCam == null) return;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        float zDistance = Mathf.Abs(mainCam.transform.position.z - transform.position.z);

        Vector3 mouseWorld = mainCam.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, zDistance));
        mouseWorld.z = 0f;

        UpdateMouseTargetServerRpc(mouseWorld);
    }

    private void ReadAndSendKeyboardInput()
    {
        if (Keyboard.current == null) return;

        float x = 0f;
        float y = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;

        Vector2 inputDir = new Vector2(x, y).normalized;
        UpdateKeyboardInputServerRpc(inputDir);
    }

    [ServerRpc]
    private void UpdateMouseTargetServerRpc(Vector3 targetPos)
    {
        targetPos.z = 0f;
        serverTargetPosition = targetPos;
    }

    [ServerRpc]
    private void UpdateKeyboardInputServerRpc(Vector2 inputDir)
    {
        if (inputDir.sqrMagnitude > 1.01f) inputDir.Normalize();
        serverMoveInput = inputDir;
    }

    private void MoveOnServer()
    {
        if (useMouseMovement)
        {
            Vector3 direction = serverTargetPosition - transform.position;
            direction.z = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    serverTargetPosition,
                    moveSpeed * Time.deltaTime
                );

                if (rotateTowardsMovement)
                {
                    transform.up = direction.normalized;
                }
            }
        }
        else
        {
            if (serverMoveInput.sqrMagnitude > 0.001f)
            {
                Vector3 move = new Vector3(serverMoveInput.x, serverMoveInput.y, 0f);
                transform.position += move * moveSpeed * Time.deltaTime;

                if (rotateTowardsMovement)
                {
                    transform.up = move.normalized;
                }
            }
        }
    }
}