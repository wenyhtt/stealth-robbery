using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Guard : MonoBehaviour
{
    private enum State { Idle, Patrol, Chase }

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

    private NavMeshAgent agent;
    private State state;
    private Vector3 spawnPosition;
    private float stateTimer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPosition = transform.position;
    }

    private void Start()
    {
        FindPlayer();
        SetState(State.Idle);
    }

    private void Update()
    {
        if (playerTransform == null) FindPlayer();
        if (!agent.isOnNavMesh) return;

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
        agent.speed = newState == State.Chase ? chaseSpeed : walkSpeed;
        agent.stoppingDistance = newState == State.Chase ? stoppingDistance : reachThreshold;

        if (newState == State.Idle)
        {
            stateTimer = idleDuration;
            agent.ResetPath();
        }
        else if (newState == State.Patrol)
        {
            stateTimer = 0f;
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        bool moving = agent.velocity.sqrMagnitude > 0.01f;
        animator.SetBool("isMoving", moving);
        animator.SetBool("isRun", moving && state == State.Chase);
    }
}
