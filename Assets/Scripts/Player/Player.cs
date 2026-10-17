using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 10f;

    [Header("Input")]
    [SerializeField] private InputActionReference moveActionReference;

    private Rigidbody rb;
    private Vector3 movement;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Prevent the player from falling over
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void OnEnable()
    {
        moveActionReference.action.Enable();
    }

    private void OnDisable()
    {
        moveActionReference.action.Disable();
    }

    private void Update()
    {
        // Read input every frame (input is frame-based, not physics-based)
        Vector2 input = moveActionReference.action.ReadValue<Vector2>();
        movement = new Vector3(input.x, 0f, input.y);
    }

    private void FixedUpdate()
    {
        // Apply movement in FixedUpdate for consistent physics
        rb.MovePosition(rb.position + movement * moveSpeed * Time.fixedDeltaTime);

        // Rotate player to face movement direction
        if (movement != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);
            rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
        }
    }
}
