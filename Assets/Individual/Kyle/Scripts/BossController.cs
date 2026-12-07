using System;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
public class BossController : MonoBehaviour, ISpellTarget
{
    [Header("References")]
    public Transform player;
    public Animator animator;
    public Transform castPoint;
    public Renderer bossRenderer;
    public Transform[] patrolWaypoints;

    public bool playerIsDrawingSpell; // linked to spell system

    [Header("Attacks")]
    public GameObject phaseOneProjectile; // rock
    public GameObject phaseTwoProjectile; // magic ball
    public ParticleSystem hitParticlePrefab;
    public ParticleSystem telegraphParticle;

    [Header("Stats")]
    public float maxHealth = 1000f;
    public float currentHealth;
    public float staggerTimer = 0f;
    public float attackCooldown = 3.5f;

    [Header("Modifier Stats")]
    public float aggroRange = 18f;
    public float optimalMinRange = 5f;
    public float optimalMaxRange = 10f;
    public float baseSpeed = 3.5f;
    public float phaseTwoSpeed = 5.5f;
    public float enragedSpeed = 7.0f;
    public float projectileSpeed = 12f;

    [Header("Audio")]
    public AudioClip phaseTwoClip;
    public AudioClip enragedClip;
    public AudioClip guardClip;
    public AudioClip staggerClip;
    public AudioClip stateShiftClip;
    public AudioClip telegraphClip;
    public AudioClip hitClip;

    [Header("Phase 2")]
    public float phaseTwoRoarDuration = 2.5f;
    public GameObject phaseTwoEffect;
    public ParticleSystem phaseTwoShockwavePrefab;
    [ColorUsage(true, true)]
    public Color phaseTwoEmissionColor = new Color(2.5f, 0.1f, 0.1f);

    private bool isTransitioning;

    public GameObject[] phaseTwoVisuals;
    public float phaseTwoOutlineThickness = 0.03f;

    [Header("Flags")]
    [SerializeField] private bool isPatrolling; // default state
    [SerializeField] private bool isChasing; // too far
    [SerializeField] private bool isRetreating; // too close + taking damage
    [SerializeField] private bool isStrafing; // optimal range
    [SerializeField] private bool isGuarding;
    [SerializeField] private bool isPhaseTwo; // < 50% hp
    [SerializeField] private bool isEnraged; // < 20% hp
    [SerializeField] private bool isStaggered;

    public event Action<float, float> OnHealthChanged;
    public event Action OnPhaseTwoStarted;
    public event Action OnEnragedStarted;
    public event Action OnBossDefeated;

    public NavMeshAgent agent;
    private AudioSource audioSource;
    private int currentWaypointIndex;
    private float strafeDirection = 1f;
    private float strafeFlipTimer;
    private float slowTimer;
    private bool isAttacking;
    private Coroutine attackRoutine;

    public event Action<ElementType, Vector3> OnElementHit;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        audioSource.spatialBlend = 1f; // Spatialized audio
        currentHealth = maxHealth;
        agent.speed = baseSpeed;
    }

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (currentHealth <= 0f || player == null) return;

        UpdateStatTrackingFlags();

        if (attackCooldown > 0f && !isAttacking)
        {
            attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);
        }

        // ice slow
        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
        }

        // behaviors ranked by priority

        // phase 2 transition
        if (isTransitioning)
        {
            agent.isStopped = true;
            FacePlayer(4f);
            return;
        }

        // stagger
        if (isStaggered)
        {
            agent.isStopped = true;
            staggerTimer -= Time.deltaTime;
            if (staggerTimer <= 0f)
                SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);
            return;
        }

        // attacking
        if (isAttacking)
        {
            agent.isStopped = true;
            FacePlayer(8f);
            return;
        }

        agent.isStopped = false;
        float dist = Vector3.Distance(transform.position, player.position);

        // path following
        if (dist > aggroRange && patrolWaypoints.Length > 0)
        {
            ClearCombatMovementFlags();
            SetFlag(ref isPatrolling, true, "IsPatrolling", Color.gray, stateShiftClip);
            FollowPatrolPath();
            return;
        }

        SetFlag(ref isPatrolling, false, "IsPatrolling", Color.white, null);
        FacePlayer();

        // react to player spells
        if (playerIsDrawingSpell && !isEnraged)
        {
            ClearCombatMovementFlags();
            SetFlag(ref isGuarding, true, "IsGuarding", Color.cyan, guardClip);
            agent.speed = baseSpeed * 0.4f;
            StrafeAroundPlayer(); // Evades/guards while player draws
            return;
        }
        SetFlag(ref isGuarding, false, "IsGuarding", Color.white, null);

        // attack cooldown
        if (attackCooldown <= 0f && dist <= aggroRange)
        {
            attackRoutine = StartCoroutine(PerformRangedAttack());
            return;
        }

        // pathing
        float targetSpeed = isEnraged ? enragedSpeed : (isPhaseTwo ? phaseTwoSpeed : baseSpeed);
        agent.speed = slowTimer > 0f ? targetSpeed * 0.5f : targetSpeed;

        if (isEnraged || dist > optimalMaxRange)
        {
            SetFlag(ref isChasing, true, "IsChasing", Color.red, stateShiftClip);
            SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
            SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);
            agent.SetDestination(player.position);
        }
        else if (dist < optimalMinRange)
        {
            SetFlag(ref isRetreating, true, "IsRetreating", Color.yellow, stateShiftClip);
            SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
            SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);
            RetreatFromPlayer();
        }
        else
        {
            SetFlag(ref isStrafing, true, "IsStrafing", Color.magenta, stateShiftClip);
            SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
            SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
            StrafeAroundPlayer();
        }
    }
    private IEnumerator PerformRangedAttack()
    {
        isAttacking = true;
        ClearCombatMovementFlags();

        // windup/indicator time to attack
        float telegraphTime = isPhaseTwo ? 0.9f : 1.3f;
        if (animator != null) animator.SetTrigger("CastRanged");
        if (telegraphClip != null) audioSource.PlayOneShot(telegraphClip);
        if (telegraphParticle != null) telegraphParticle.Play();

        yield return new WaitForSeconds(telegraphTime);

        // spawn projectile
        GameObject prefab = (isPhaseTwo && phaseTwoProjectile != null) ? phaseTwoProjectile : phaseOneProjectile;
        if (prefab != null)
        {
            Transform spawn = castPoint != null ? castPoint : transform;
            Vector3 baseDir = (player.position - spawn.position).normalized;

            // phase 1 one shot, phase 2 three shot
            float[] spreadAngles = isPhaseTwo ? new[] { -15f, 0f, 15f } : new[] { 0f };

            foreach (float angle in spreadAngles)
            {
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * baseDir;
                GameObject proj = Instantiate(prefab, spawn.position, Quaternion.LookRotation(shotDir));

                if (proj.TryGetComponent<Rigidbody>(out Rigidbody rb))
                    rb.linearVelocity = shotDir * projectileSpeed;
            }
        }

        // recovery time
        float recoveryTime = isPhaseTwo ? 1.3f : 1.8f;
        yield return new WaitForSeconds(recoveryTime);

        attackCooldown = isPhaseTwo ? 2.2f : 3.5f;
        isAttacking = false;
    }

    public void TakeSpellDamage(float amount, ElementType element, Vector3 hitPoint)
    {
        if (currentHealth <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnElementHit?.Invoke(element, hitPoint);

        if (hitClip != null) audioSource.PlayOneShot(hitClip);
        if (hitParticlePrefab != null)
            Instantiate(hitParticlePrefab, hitPoint, Quaternion.identity);

        switch (element)
        {
            case ElementType.Fire:
                if (animator != null) animator.SetTrigger("HitFire");
                break;
            case ElementType.Ice:
                slowTimer = 3.0f;
                if (animator != null) animator.SetTrigger("HitIce");
                break;
            case ElementType.Lightning:
                TriggerStagger(2.0f);
                break;
            case ElementType.Earth:
                if (animator != null) animator.SetTrigger("HitHeavy");
                break;
        }

        if (currentHealth <= 0f)
        {
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            OnBossDefeated?.Invoke();
            Destroy(gameObject, 2f);
        }
    }

    private void TriggerStagger(float duration)
    {
        if (isTransitioning) return;

        if (attackRoutine != null) StopCoroutine(attackRoutine);
        isAttacking = false;
        staggerTimer = duration;
        SetFlag(ref isStaggered, true, "IsStaggered", Color.blue, staggerClip);
    }

    public void SetPlayerDrawingSpell(bool isDrawing) => playerIsDrawingSpell = isDrawing;

    private void UpdateStatTrackingFlags()
    {
        float hpRatio = currentHealth / maxHealth;

        if (!isPhaseTwo && hpRatio <= 0.5f)
        {
            //SetFlag(ref isPhaseTwo, true, "IsPhaseTwo", new Color(1f, 0.4f, 0f), phaseTwoClip);
            //OnPhaseTwoStarted?.Invoke();
            StartCoroutine(EnterPhaseTwoRoutine());
        }

        if (!isEnraged && hpRatio <= 0.2f)
        {
            SetFlag(ref isEnraged, true, "IsEnraged", Color.red, enragedClip);
            OnEnragedStarted?.Invoke();
        }
    }

    private IEnumerator EnterPhaseTwoRoutine()
    {
        isTransitioning = true;

        // phase 2 visual effects
        foreach (GameObject vfx in phaseTwoVisuals)
        {
            if (vfx != null) vfx.SetActive(true);
        }

        Material outlineMat = (bossRenderer != null && bossRenderer.materials.Length > 1)
            ? bossRenderer.materials[1]
            : null;


        if (attackRoutine != null) StopCoroutine(attackRoutine);
        isAttacking = false;
        ClearCombatMovementFlags();
        agent.isStopped = true;
        agent.ResetPath();

        SetFlag(ref isPhaseTwo, true, "IsPhaseTwo", new Color(1f, 0.4f, 0f), phaseTwoClip);
        OnPhaseTwoStarted?.Invoke();

        if (animator != null) animator.SetTrigger("Roar");
        if (phaseTwoShockwavePrefab != null)
            Instantiate(phaseTwoShockwavePrefab, transform.position, Quaternion.identity);

        if (phaseTwoEffect != null)
            phaseTwoEffect.SetActive(true);

        Material mat = bossRenderer != null ? bossRenderer.material : null;
        if (mat != null) mat.EnableKeyword("_EMISSION");

        float elapsed = 0f;
        while (elapsed < phaseTwoRoarDuration)
        {
            elapsed += Time.deltaTime;
            if (mat != null)
            {
                float t = Mathf.Clamp01(elapsed / (phaseTwoRoarDuration * 0.6f));
                mat.SetColor("_EmissionColor", Color.Lerp(Color.black, phaseTwoEmissionColor, t));
                if (outlineMat != null)
                    outlineMat.SetFloat("_Thickness", Mathf.Lerp(0f, phaseTwoOutlineThickness, t));
            }
            yield return null;
        }

        attackCooldown = 0.5f;
        isTransitioning = false;
    }

    private void FollowPatrolPath()
    {
        agent.SetDestination(patrolWaypoints[currentWaypointIndex].position);
        if (!agent.pathPending && agent.remainingDistance < 1.0f)
            currentWaypointIndex = (currentWaypointIndex + 1) % patrolWaypoints.Length;
    }

    private void RetreatFromPlayer()
    {
        Vector3 awayDir = (transform.position - player.position).normalized;
        Vector3 targetPos = transform.position + awayDir * 4f;
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    private void StrafeAroundPlayer()
    {
        strafeFlipTimer -= Time.deltaTime;
        if (strafeFlipTimer <= 0f)
        {
            strafeDirection *= -1f;
            strafeFlipTimer = UnityEngine.Random.Range(2f, 4f);
        }

        Vector3 toPlayer = (player.position - transform.position).normalized;
        Vector3 sideDir = Vector3.Cross(Vector3.up, toPlayer) * strafeDirection;
        Vector3 targetPos = transform.position + sideDir * 4f;
        if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    // may replace with specific turning animations later
    private void FacePlayer(float turnSpeed = 6f)
    {
        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0f;
        if (dir != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }
    }

    private void SetFlag(ref bool flag, bool value, string animBool, Color cueColor, AudioClip clip)
    {
        if (flag == value) return;
        flag = value;

        if (animator != null && !string.IsNullOrEmpty(animBool))
            animator.SetBool(animBool, value);

        if (value)
        {
            if (bossRenderer != null) bossRenderer.material.color = cueColor;
            if (clip != null) audioSource.PlayOneShot(clip);
        }
    }

    private void ClearCombatMovementFlags()
    {
        SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
        SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
        SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);
    }
}