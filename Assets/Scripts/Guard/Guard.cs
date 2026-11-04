using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Guard : MonoBehaviour
{
    private enum State { Idle, Patrol, Investigate, Chase }

    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Animator animator;
    [SerializeField] private float visionRange = 10f;
    [SerializeField, Range(0f, 360f)] private float fieldOfView = 120f;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private float chaseSpeed = 3.5f;
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float wanderRadius = 6f;
    [SerializeField] private float idleDuration = 2.5f;
    [SerializeField] private float reachThreshold = 0.5f;
    [SerializeField] private float wanderTimeout = 5f;

    [Header("Hearing")]
    [SerializeField] private float hearingRange = 12f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField, Range(0f, 1f)] private float occlusionDampen = 0.5f;
    [SerializeField] private float investigateSpeed = 2.5f;
    [SerializeField] private float investigateDuration = 3f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip alertClip;

    private NavMeshAgent agent;
    private State state;
    private Vector3 spawnPosition;
    private float stateTimer;
    private const float InvestigateCooldown = 3f;
    private float nextInvestigateTime;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPosition = transform.position;
    }

    private void OnEnable()
    {
        SoundSystem.RegisterGuard(this);
    }

    private void OnDisable()
    {
        SoundSystem.UnregisterGuard(this);
    }

    private void Start()
    {
        FindPlayer();
        SetState(State.Idle);
    }

    private void Update()
    {
        if (GameOverController.IsGameOver) return;

        if (playerTransform == null) FindPlayer();
        if (!agent.isOnNavMesh) return;

        if (state == State.Chase && playerTransform != null &&
            Vector3.Distance(transform.position, playerTransform.position) <= stoppingDistance + 0.25f)
        {
            GameOverController.Show();
            return;
        }

        if (CanSeePlayer())
        {
            if (state != State.Chase) SetState(State.Chase);
            agent.SetDestination(playerTransform.position);
        }
        else if (state == State.Chase)
        {
            SetState(State.Idle);
        }

        switch (state)
        {
            case State.Idle:
                if ((stateTimer -= Time.deltaTime) <= 0f) TryStartPatrol();
                break;

            case State.Patrol:
                stateTimer += Time.deltaTime;
                if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance) ||
                    stateTimer >= wanderTimeout)
                    SetState(State.Idle);
                break;

            case State.Investigate:
                stateTimer += Time.deltaTime;
                // Reached the noise point or timed out
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                {
                    // Stay and look around for investigateDuration
                    if (stateTimer >= investigateDuration)
                        SetState(State.Idle);
                }
                break;
        }

        UpdateAnimator();
    }

    private void FindPlayer()
    {
        if (playerTransform == null && !string.IsNullOrEmpty(playerTag))
        {
            GameObject player = GameObject.FindWithTag(playerTag);
            if (player != null) playerTransform = player.transform;
        }
    }

    private bool CanSeePlayer()
    {
        if (playerTransform == null) return false;

        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 toPlayer = playerTransform.position - origin;
        Vector3 direction = Vector3.ProjectOnPlane(toPlayer, Vector3.up);

        return toPlayer.sqrMagnitude <= visionRange * visionRange &&
               Vector3.Angle(transform.forward, direction) <= fieldOfView * 0.5f &&
               Physics.Raycast(origin, toPlayer.normalized, out RaycastHit hit, toPlayer.magnitude) &&
               (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform));
    }

    // ----------------------------------------------------------------
    // Sound Sensing
    // ----------------------------------------------------------------

    /// <summary>
    /// Called by <see cref="SoundSystem"/> when a noise is emitted nearby.
    /// </summary>
    public void OnHearNoise(Vector3 noisePosition, float noiseRadius)
    {
        // Already chasing and can see the player – ignore noise
        if (state == State.Chase && CanSeePlayer()) return;

        Vector3 earPosition = transform.position + Vector3.up * eyeHeight;
        float distance = Vector3.Distance(earPosition, noisePosition);

        // Effective radius considers both noise strength and guard hearing range
        float effectiveRadius = Mathf.Min(noiseRadius, hearingRange);

        // Check wall occlusion – if blocked, dampen the effective radius
        if (obstacleMask != 0 &&
            Physics.Linecast(earPosition, noisePosition, obstacleMask))
        {
            effectiveRadius *= occlusionDampen;
        }

        // Too far away to hear
        if (distance > effectiveRadius) return;

        // Find a walkable point near the noise origin
        if (Time.unscaledTime < nextInvestigateTime ||
            !NavMesh.SamplePosition(noisePosition, out NavMeshHit hit, 2f, agent.areaMask)) return;

        SetState(State.Investigate);
        agent.SetDestination(hit.position);
        nextInvestigateTime = Time.unscaledTime + InvestigateCooldown;
        Debug.Log("Guard investigate your location!");
    }

    // ----------------------------------------------------------------

    private void TryStartPatrol()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            Vector3 point = spawnPosition + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, agent.areaMask) &&
                agent.SetDestination(hit.position))
            {
                SetState(State.Patrol);
                return;
            }
        }

        stateTimer = idleDuration;
    }

    private void SetState(State newState)
    {
        state = newState;
        agent.isStopped = newState == State.Idle;

        switch (newState)
        {
            case State.Idle:
                stateTimer = idleDuration;
                agent.speed = walkSpeed;
                agent.stoppingDistance = reachThreshold;
                agent.ResetPath();
                break;

            case State.Patrol:
                stateTimer = 0f;
                agent.speed = walkSpeed;
                agent.stoppingDistance = reachThreshold;
                break;

            case State.Investigate:
                stateTimer = 0f;
                agent.speed = investigateSpeed;
                agent.stoppingDistance = reachThreshold;
                if (audioSource != null && alertClip != null)
                    audioSource.PlayOneShot(alertClip);
                break;

            case State.Chase:
                agent.speed = chaseSpeed;
                agent.stoppingDistance = stoppingDistance;
                break;
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        bool moving = agent.velocity.sqrMagnitude > 0.01f;
        animator.SetBool("isMoving", moving);
        animator.SetBool("isRun", moving && state == State.Chase);
    }

    // ----------------------------------------------------------------
    // Editor Gizmos
    // ----------------------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        // Vision range (green)
        Gizmos.color = new Color(0f, 1f, 0f, 0.15f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * eyeHeight, visionRange);

        // Hearing range (yellow)
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * eyeHeight, hearingRange);
    }
}
