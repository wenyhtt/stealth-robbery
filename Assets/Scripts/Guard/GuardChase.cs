using UnityEngine;

public class GuardChase : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("Target transform to chase. If left unassigned, the script will search for a GameObject with playerTag.")]
    [SerializeField] private Transform playerTransform;
    [Tooltip("Tag used to find the player GameObject if playerTransform is not manually assigned.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Look Settings")]
    [Tooltip("Speed at which the guard turns to face the player.")]
    [SerializeField] private float rotationSpeed = 6f;

    [Header("Chase Settings")]
    [Tooltip("Movement speed while chasing the player.")]
    [SerializeField] private float moveSpeed = 3.5f;
    [Tooltip("Distance at which the guard stops moving towards the player.")]
    [SerializeField] private float stoppingDistance = 1.5f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            // Keep guard upright when using physics
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
    }

    private void Start()
    {
        FindPlayer();
    }

    private void Update()
    {
        // Try finding player if not yet set (e.g. tag added or player spawned at runtime)
        if (playerTransform == null)
        {
            FindPlayer();
            if (playerTransform == null) return;
        }

        // When no Rigidbody is present, update rotation and movement in Update
        if (rb == null)
        {
            HandleRotation(Time.deltaTime);
            HandleMovement(Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (playerTransform == null) return;

        // When Rigidbody is present, update rotation and movement in FixedUpdate for consistent physics
        if (rb != null)
        {
            HandleRotation(Time.fixedDeltaTime);
            HandleMovementPhysics(Time.fixedDeltaTime);
        }
    }

    private void FindPlayer()
    {
        if (playerTransform != null) return;

        if (!string.IsNullOrEmpty(playerTag))
        {
            try
            {
                GameObject playerObj = GameObject.FindWithTag(playerTag);
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
            }
            catch (UnityException)
            {
                // Tag may not be defined in Tag Manager yet
            }
        }
    }

    private void HandleRotation(float deltaTime)
    {
        Vector3 targetPosition = playerTransform.position;
        Vector3 currentPosition = rb != null ? rb.position : transform.position;

        Vector3 direction = targetPosition - currentPosition;
        direction.y = 0f; // Keep rotation level on the horizontal plane

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            if (rb != null)
            {
                rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * deltaTime);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * deltaTime);
            }
        }
    }

    private void HandleMovement(float deltaTime)
    {
        Vector3 currentPosition = transform.position;
        Vector3 flatTargetPosition = new Vector3(playerTransform.position.x, currentPosition.y, playerTransform.position.z);
        float distance = Vector3.Distance(currentPosition, flatTargetPosition);

        if (distance > stoppingDistance)
        {
            Vector3 direction = (flatTargetPosition - currentPosition).normalized;
            transform.position += direction * (moveSpeed * deltaTime);
        }
    }

    private void HandleMovementPhysics(float deltaTime)
    {
        Vector3 currentPosition = rb.position;
        Vector3 flatTargetPosition = new Vector3(playerTransform.position.x, currentPosition.y, playerTransform.position.z);
        float distance = Vector3.Distance(currentPosition, flatTargetPosition);

        if (distance > stoppingDistance)
        {
            Vector3 direction = (flatTargetPosition - currentPosition).normalized;
            Vector3 targetPosition = currentPosition + direction * (moveSpeed * deltaTime);
            rb.MovePosition(targetPosition);
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Visualize stopping distance
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stoppingDistance);

        // Visualize line to player if assigned
        if (playerTransform != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, playerTransform.position);
        }
    }
}
