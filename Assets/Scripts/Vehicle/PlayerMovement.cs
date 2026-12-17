
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 120f;

    [Header("Gravedad")]
    public float gravity = -20f;

    private CharacterController controller;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        // Girar con A y D.
        float rotation = 0f;

        if (Input.GetKey(KeyCode.A))
            rotation = -1f;

        if (Input.GetKey(KeyCode.D))
            rotation = 1f;

        transform.Rotate(
            Vector3.up,
            rotation * rotationSpeed * Time.deltaTime
        );

        // W avanza y S retrocede.
        float forward = 0f;

        if (Input.GetKey(KeyCode.W))
            forward = 1f;

        if (Input.GetKey(KeyCode.S))
            forward = -1f;

        // Gravedad.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 movement = transform.forward * forward * moveSpeed;
        movement.y = verticalVelocity;

        controller.Move(movement * Time.deltaTime);
    }
}
