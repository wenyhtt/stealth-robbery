using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Guard : MonoBehaviour
{
    // ----------------------------------------------------------------
    // Inspector: Perception
    // ----------------------------------------------------------------

    [Header("Player Reference")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private string playerTag = "Player";

    [Header("Vision")]
    [SerializeField] private float visionRange = 10f;
    [SerializeField, Range(0f, 360f)] private float fieldOfView = 120f;
    [SerializeField] private float eyeHeight = 1.5f;

    [Header("Hearing")]
    [SerializeField] private float hearingRange = 12f;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField, Range(0f, 1f)] private float occlusionDampen = 0.5f;

    // ----------------------------------------------------------------
    // Inspector: Movement
    // ----------------------------------------------------------------

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float wanderRadius = 6f;
    [SerializeField] private float idleDuration = 2.5f;
    [SerializeField] private float reachThreshold = 0.5f;
    [SerializeField] private float wanderTimeout = 5f;

    // ----------------------------------------------------------------
    // Inspector: Fuzzy Timing
    // ----------------------------------------------------------------

    [Header("Fuzzy Alertness Dynamics")]
    [Tooltip("How fast alertness rises when stimuli are present (per second)")]
    [SerializeField] private float alertnessRiseRate = 1.5f;

    [Tooltip("How fast alertness decays when stimuli are gone (per second)")]
    [SerializeField] private float alertnessDecayRate = 0.25f;

    [Tooltip("Seconds before a sound memory fades to zero")]
    [SerializeField] private float soundMemoryDuration = 3f;

    // ----------------------------------------------------------------
    // Inspector: Visual Indicators
    // ----------------------------------------------------------------

    [Header("Alert Visual Indicators")]
    [Tooltip("GameObject shown above head when investigating (e.g. '?' sprite)")]
    [SerializeField] private GameObject questionMark;

    [Tooltip("GameObject shown above head when chasing / 100% alert (e.g. '!' sprite)")]
    [SerializeField] private GameObject exclamationMark;

    [Tooltip("Rotate indicators to always face the main camera")]
    [SerializeField] private bool billboardIndicators = true;

    // ----------------------------------------------------------------
    // Inspector: Audio & Animation
    // ----------------------------------------------------------------

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip alertClip;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    // ----------------------------------------------------------------
    // Inspector: Debug (read-only in play mode)
    // ----------------------------------------------------------------

    [Header("Debug (Read Only)")]
    [SerializeField] private float currentAlertness;
    [SerializeField] private float visualClarity;
    [SerializeField] private float soundIntensity;
    [SerializeField] private GuardFuzzyBrain.Behavior currentBehavior;

    // ----------------------------------------------------------------
    // Private state
    // ----------------------------------------------------------------

    private NavMeshAgent agent;
    private Vector3 spawnPosition;
    private Vector3 lastKnownDisturbance;
    private float idleTimer;
    private float patrolTimer;
    private bool isPatrolling;
    private bool hasDisturbanceTarget;
    private GuardFuzzyBrain.Behavior previousBehavior;

    // Sound memory: tracks the strongest recent sound
    private float peakSoundIntensity;
    private float soundAge;

    // ----------------------------------------------------------------
    // Unity Lifecycle
    // ----------------------------------------------------------------

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPosition = transform.position;
    }

    private void OnEnable()  => SoundSystem.RegisterGuard(this);
    private void OnDisable() => SoundSystem.UnregisterGuard(this);

    private void Start()
    {
        FindPlayer();
        agent.speed = walkSpeed;
        agent.stoppingDistance = reachThreshold;
        idleTimer = idleDuration;

        // Start with indicators hidden
        if (questionMark != null) questionMark.SetActive(false);
        if (exclamationMark != null) exclamationMark.SetActive(false);
    }

    private void Update()
    {
        if (GameOverController.IsGameOver || NextLevelController.IsLevelComplete) return;
        if (playerTransform == null) FindPlayer();
        if (!agent.isOnNavMesh) return;

        // --- 1. Gather crisp sensor readings ---
        visualClarity = ComputeVisualClarity();
        UpdateSoundMemory();

        // --- 2. Run fuzzy inference ---
        GuardFuzzyBrain.Inputs inputs;
        inputs.visualClarity   = visualClarity;
        inputs.soundIntensity  = soundIntensity;
        inputs.currentAlertness = currentAlertness;

        GuardFuzzyBrain.Decision decision = GuardFuzzyBrain.Evaluate(inputs);

        // --- 3. Smooth alertness dynamics ---
        float target = decision.targetAlertness;
        if (target > currentAlertness)
            currentAlertness = Mathf.MoveTowards(currentAlertness, target, alertnessRiseRate * Time.deltaTime);
        else
            currentAlertness = Mathf.MoveTowards(currentAlertness, target, alertnessDecayRate * Time.deltaTime);

        // Re-derive behavior from smoothed alertness
        currentBehavior = GuardFuzzyBrain.BehaviorFromAlertness(currentAlertness);

        // --- 4. Act on behavior ---
        agent.speed = Mathf.Lerp(agent.speed, decision.targetSpeed, 4f * Time.deltaTime);

        switch (currentBehavior)
        {
            case GuardFuzzyBrain.Behavior.Chase:
                HandleChase();
                break;
            case GuardFuzzyBrain.Behavior.Investigate:
                HandleInvestigate();
                break;
            default:
                HandlePatrol();
                break;
        }

        // --- 5. Play alert sound on behavior transitions ---
        if (currentBehavior != previousBehavior)
        {
            if (currentBehavior == GuardFuzzyBrain.Behavior.Chase ||
                currentBehavior == GuardFuzzyBrain.Behavior.Investigate)
            {
                PlayAlertSound();
            }
            previousBehavior = currentBehavior;
        }

        // --- 6. Update visuals ---
        UpdateIndicators();
        UpdateAnimator();
    }

    // ----------------------------------------------------------------
    // Perception
    // ----------------------------------------------------------------

    /// <summary>
    /// Returns a continuous [0..1] value representing how clearly
    /// the guard can see the player right now.
    /// Factors in distance, angle, and line-of-sight occlusion.
    /// </summary>
    private float ComputeVisualClarity()
    {
        if (playerTransform == null) return 0f;

        Vector3 origin = transform.position + Vector3.up * eyeHeight;
        Vector3 target = playerTransform.position + Vector3.up * eyeHeight;
        Vector3 toPlayer = target - origin;
        float distance = toPlayer.magnitude;

        // Too far
        if (distance > visionRange) return 0f;

        // Check angle
        Vector3 flatDir = Vector3.ProjectOnPlane(toPlayer, Vector3.up);
        float angle = Vector3.Angle(transform.forward, flatDir);
        float halfFOV = fieldOfView * 0.5f;
        if (angle > halfFOV) return 0f;

        // Check line of sight (ignore trigger volumes such as ExitTrigger)
        if (!Physics.Raycast(origin, toPlayer.normalized, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            return 0f;
        if (hit.transform != playerTransform && !hit.transform.IsChildOf(playerTransform))
            return 0f;

        // Continuous clarity: geometric mean keeps peripheral/mid-range sight responsive
        float distanceFactor = Mathf.Clamp01(1f - (distance / visionRange));
        float angleFactor    = Mathf.Clamp01(1f - (angle / halfFOV));
        float clarity = Mathf.Sqrt(distanceFactor * angleFactor);

        // Remember where we last saw the player
        lastKnownDisturbance = playerTransform.position;
        hasDisturbanceTarget = true;

        return clarity;
    }

    /// <summary>
    /// Called by <see cref="SoundSystem"/> when a noise is emitted nearby.
    /// Converts the noise into a [0..1] intensity and stores it as memory.
    /// </summary>
    public void OnHearNoise(Vector3 noisePosition, float noiseRadius)
    {
        // Skip if already in full visual chase
        if (currentBehavior == GuardFuzzyBrain.Behavior.Chase && visualClarity > 0.5f) return;

        Vector3 earPosition = transform.position + Vector3.up * eyeHeight;
        float distance = Vector3.Distance(earPosition, noisePosition);
        float effectiveRadius = Mathf.Min(noiseRadius, hearingRange);

        // Wall occlusion dampens the effective radius
        if (obstacleMask != 0 && Physics.Linecast(earPosition, noisePosition, obstacleMask, QueryTriggerInteraction.Ignore))
            effectiveRadius *= occlusionDampen;

        // Too far to hear
        if (distance > effectiveRadius) return;

        // Convert to [0..1] intensity: louder when closer
        float intensity = 1f - (distance / effectiveRadius);

        // Keep the strongest recent sound
        if (intensity > peakSoundIntensity)
        {
            peakSoundIntensity = intensity;
            soundAge = 0f;
            lastKnownDisturbance = noisePosition;
            hasDisturbanceTarget = true;
        }
    }

    /// <summary>
    /// Decays the sound memory over time so guards don't remember
    /// forever. Updates the public <see cref="soundIntensity"/> field.
    /// </summary>
    private void UpdateSoundMemory()
    {
        if (peakSoundIntensity > 0f)
        {
            soundAge += Time.deltaTime;
            float fade = 1f - Mathf.Clamp01(soundAge / soundMemoryDuration);
            soundIntensity = peakSoundIntensity * fade;

            if (soundIntensity < 0.01f)
            {
                peakSoundIntensity = 0f;
                soundIntensity = 0f;
            }
        }
        else
        {
            soundIntensity = 0f;
        }
    }

    // ----------------------------------------------------------------
    // Behavior Handlers
    // ----------------------------------------------------------------

    private void HandleChase()
    {
        if (playerTransform == null) return;

        agent.isStopped = false;
        agent.stoppingDistance = stoppingDistance;
        agent.SetDestination(playerTransform.position);

        // Game over if close enough
        if (Vector3.Distance(transform.position, playerTransform.position) <= stoppingDistance + 0.25f)
            GameOverController.Show();
    }

    private void HandleInvestigate()
    {
        agent.isStopped = false;
        agent.stoppingDistance = reachThreshold;

        if (hasDisturbanceTarget)
        {
            // Walk to the last known disturbance (only update destination when target shifts)
            if (NavMesh.SamplePosition(lastKnownDisturbance, out NavMeshHit hit, 2f, agent.areaMask) &&
                (!agent.hasPath || (agent.destination - hit.position).sqrMagnitude > 0.04f))
            {
                agent.SetDestination(hit.position);
            }

            // Clear target once we arrive
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
                hasDisturbanceTarget = false;
        }
        else
        {
            // No target; stand and look around (idle until alertness decays to patrol)
            agent.isStopped = true;
        }
    }

    private void HandlePatrol()
    {
        agent.stoppingDistance = reachThreshold;
        hasDisturbanceTarget = false;

        if (isPatrolling)
        {
            patrolTimer += Time.deltaTime;
            if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance) ||
                patrolTimer >= wanderTimeout)
            {
                isPatrolling = false;
                idleTimer = idleDuration;
                agent.isStopped = true;
            }
        }
        else
        {
            // Idle countdown then pick a new wander point
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
                TryStartPatrol();
        }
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
                isPatrolling = true;
                patrolTimer = 0f;
                agent.isStopped = false;
                return;
            }
        }

        // Could not find a valid point; retry after idle
        idleTimer = idleDuration;
    }

    // ----------------------------------------------------------------
    // Visual Indicators  ( ? and ! )
    // ----------------------------------------------------------------

    private void UpdateIndicators()
    {
        bool showQuestion    = currentBehavior == GuardFuzzyBrain.Behavior.Investigate;
        bool showExclamation = currentBehavior == GuardFuzzyBrain.Behavior.Chase;

        if (questionMark != null && questionMark.activeSelf != showQuestion)
            questionMark.SetActive(showQuestion);

        if (exclamationMark != null && exclamationMark.activeSelf != showExclamation)
            exclamationMark.SetActive(showExclamation);

        // Billboard: rotate indicators to face the camera
        if (billboardIndicators && Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            if (questionMark != null && showQuestion)
                questionMark.transform.rotation = cam.rotation;
            if (exclamationMark != null && showExclamation)
                exclamationMark.transform.rotation = cam.rotation;
        }
    }

    // ----------------------------------------------------------------
    // Animation & Audio
    // ----------------------------------------------------------------

    private void UpdateAnimator()
    {
        if (animator == null) return;
        bool moving = agent.velocity.sqrMagnitude > 0.01f;
        animator.SetBool("isMoving", moving);
        animator.SetBool("isRun", moving && currentBehavior == GuardFuzzyBrain.Behavior.Chase);
    }

    private void PlayAlertSound()
    {
        if (audioSource != null && alertClip != null)
            audioSource.PlayOneShot(alertClip);
    }

    // ----------------------------------------------------------------
    // Helpers
    // ----------------------------------------------------------------

    private void FindPlayer()
    {
        if (playerTransform == null && !string.IsNullOrEmpty(playerTag))
        {
            GameObject player = GameObject.FindWithTag(playerTag);
            if (player != null) playerTransform = player.transform;
        }
    }

    // ----------------------------------------------------------------
    // Editor Gizmos
    // ----------------------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;

        // Vision range (green)
        Gizmos.color = new Color(0f, 1f, 0f, 0.15f);
        Gizmos.DrawWireSphere(eyePos, visionRange);

        // Hearing range (yellow)
        Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
        Gizmos.DrawWireSphere(eyePos, hearingRange);
    }
}
