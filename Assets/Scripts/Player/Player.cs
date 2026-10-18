using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 10f;
    public float rotationSpeed = 10f;

    [Header("Input")]
    [SerializeField] private InputActionReference moveActionReference;
    [SerializeField] private InputActionReference sprintActionReference;

    private Rigidbody rb;
    private Vector3 movement;
    private bool isSprinting;
    [SerializeField] private Animator animator;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Prevent the player from falling over
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void OnEnable()
    {
        moveActionReference.action.Enable();
        sprintActionReference.action.Enable();
    }

    private void OnDisable()
    {
        moveActionReference.action.Disable();
        sprintActionReference.action.Disable();
    }

    private void Update()
    {
        // Read input every frame (input is frame-based, not physics-based)
        Vector2 input = moveActionReference.action.ReadValue<Vector2>();
        movement = new Vector3(input.x, 0f, input.y);
        isSprinting = sprintActionReference.action.IsPressed();
    }

    private void FixedUpdate()
    {
        // Apply movement in FixedUpdate for consistent physics
        float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;
        rb.MovePosition(rb.position + movement * currentSpeed * Time.fixedDeltaTime);

        // Rotate player to face movement direction
        if (movement != Vector3.zero)
        {
            animator.SetBool("isMoving", true);
            animator.SetBool("isRun", isSprinting);

            Quaternion targetRotation = Quaternion.LookRotation(movement);
            rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime);
        }
        else
        {
            animator.SetBool("isMoving", false);
            animator.SetBool("isRun", false);
        }
    }
}
