using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 10f;
    public float rotationSpeed = 10f;

    [Header("Sound Emission")]
    [SerializeField] private float sprintNoiseRadius = 10f;
    [SerializeField] private float noiseInterval = 0.4f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] footstepClips;

    [Header("Input")]
    [SerializeField] private InputActionReference moveActionReference;
    [SerializeField] private InputActionReference sprintActionReference;

    private Rigidbody rb;
    private Vector3 movement;
    private bool isSprinting;
    [SerializeField] private Animator animator;

    private float noiseTimer;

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
        if (GameOverController.IsGameOver || NextLevelController.IsLevelComplete) return;

        // Read input every frame (input is frame-based, not physics-based)
        Vector2 input = moveActionReference.action.ReadValue<Vector2>();
        movement = new Vector3(input.x, 0f, input.y);
        isSprinting = sprintActionReference.action.IsPressed();

        // Emit noise when sprinting and moving
        if (isSprinting && movement != Vector3.zero)
        {
            noiseTimer -= Time.deltaTime;
            if (noiseTimer <= 0f)
            {
                SoundSystem.MakeNoise(transform.position, sprintNoiseRadius, gameObject);
                PlayFootstep();
                noiseTimer = noiseInterval;
            }
        }
        else
        {
            // Reset timer so next sprint emits immediately
            noiseTimer = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (GameOverController.IsGameOver || NextLevelController.IsLevelComplete) return;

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

    private void OnDrawGizmosSelected()
    {
        // Sprint noise radius (cyan)
        Gizmos.color = new Color(0f, 1f, 1f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, sprintNoiseRadius);
    }

    private void PlayFootstep()
    {
        if (audioSource == null || footstepClips == null || footstepClips.Length == 0) return;
        audioSource.PlayOneShot(footstepClips[Random.Range(0, footstepClips.Length)]);
    }
}
