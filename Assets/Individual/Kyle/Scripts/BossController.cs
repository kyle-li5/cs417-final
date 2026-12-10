using System;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Mason;
using System.Collections.Generic;
using UnityEngine.XR;
using Rowland;

namespace Kyle
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class BossController : MonoBehaviour, ISpellTarget, IStunnable
    {
        [Header("References")]
        public Transform player;
        public Animator animator;
        public Transform castPoint;
        public Renderer bossRenderer;
        public Transform[] patrolWaypoints;
        public GestureDrawer playerGestureDrawer;
        public Transform handHoldPoint;
        public CharacterController playerController;
        public float knockbackDistance = 1.5f;
        public float knockbackDuration = 0.18f;

        private Coroutine knockbackRoutine;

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
        public float orbChargeDuration = 0.8f;
        public float orbChargeScaleMultiplier = 1.3f;
        public float orbSpawnDelay = 0.4f;
        public Vector3 handOrbOffset = new Vector3(0f, 0.15f, 0.15f);

        private GameObject chargeOrb;

        [Header("Modifier Stats")]
        public float aggroRange = 18f;
        public float attackRange = 14f;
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
        public float phaseTwoRoarDuration = 5.4f;
        public float phaseTwoAgonyDuration = 3.7f;
        public GameObject phaseTwoEffect;
        public ParticleSystem phaseTwoShockwavePrefab;
        [ColorUsage(true, true)]
        public Color phaseTwoEmissionColor = new Color(2.5f, 0.1f, 0.1f);
        public float phaseTwoStompDelay = 1.6f;

        public float minAuraEmissionRate = 15f;
        public float maxAuraEmissionRate = 95f;
        private ParticleSystem auraPs;

        private bool isTransitioning;

        public GameObject[] phaseTwoVisuals;
        public float phaseTwoOutlineThickness = 0.03f;

        [Header("Enraged")]
        [ColorUsage(true, true)]
        public Color enragedPulseColor = new Color(4.0f, 1.2f, 0.2f);
        public float enragedPulseSpeed = 10f;
        public float enragedAnimSpeed = 1.18f;
        public ParticleSystem enragedBurstPrefab;

        private Material bossBodyMat;
        private Material bossOutlineMat;

        [Header("Melee & Death")]
        public float meleeStandOffDistance = 6.5f;
        public float meleeRange = 8.5f;
        public float meleeHitRadius = 3.5f;
        public float jumpSlamMinRange = 5.5f;
        public float jumpSlamMaxRange = 11f;
        public float meleeDamage = 20f;
        public float slamDamage = 35f;
        public float slamRadius = 4f;
        public float deathDestroyDelay = 4.58f;
        public AudioClip meleeClip;
        public AudioClip slamClip;
        public AudioClip deathClip;
        public ParticleSystem slamParticlePrefab;

        private bool isDead;

        [Header("Poise & Stun")]
        public float maxPoise = 100f;
        public float currentPoise = 0f;
        public float staggerDuration = 2.16f;
        public float poiseDecayDelay = 5f;
        public float poiseDecayRate = 12f;
        public AudioClip stunClip;

        private float stunTimer;
        private float lastHitTime;

        [Header("Flags")]
        [SerializeField] private bool isPatrolling; // default state
        [SerializeField] private bool isChasing; // too far
        [SerializeField] private bool isRetreating; // too close + taking damage
        [SerializeField] private bool isStrafing; // optimal range
        [SerializeField] private bool isGuarding;
        [SerializeField] private bool isPhaseTwo; // < 50% hp
        [SerializeField] private bool isEnraged; // < 20% hp
        [SerializeField] private bool isStaggered;
        [SerializeField] private bool isStunned;
        [SerializeField] private bool isAttacking;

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
        private Coroutine attackRoutine;

        private GameObject heldRock;
        private bool rockReleased;
        private bool orbsReleased;
        private bool isEnragedSlamming; 
        private bool jumpSlamImpacted;

        public event Action<ElementType, Vector3> OnElementHit;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            audioSource = GetComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            currentHealth = maxHealth;
            agent.speed = baseSpeed;
            agent.stoppingDistance = 0.5f;

            if (bossRenderer != null)
            {
                Material[] mats = bossRenderer.materials;
                if (mats.Length > 0) bossBodyMat = mats[0];
                if (mats.Length > 1) bossOutlineMat = mats[1];
            }

            if (telegraphParticle != null && !telegraphParticle.gameObject.scene.IsValid())
            {
                Transform socket = handHoldPoint != null ? handHoldPoint : (castPoint != null ? castPoint : transform);
                telegraphParticle = Instantiate(telegraphParticle, socket);
                telegraphParticle.transform.localPosition = Vector3.zero;
                telegraphParticle.transform.localRotation = Quaternion.identity;
            }

            if (phaseTwoEffect != null && !phaseTwoEffect.scene.IsValid())
            {
                phaseTwoEffect = Instantiate(phaseTwoEffect, transform);
                phaseTwoEffect.transform.localPosition = Vector3.zero;
                phaseTwoEffect.transform.localRotation = Quaternion.identity;
                phaseTwoEffect.SetActive(false);
            }

            if (phaseTwoEffect != null)
            {
                auraPs = phaseTwoEffect.GetComponentInChildren<ParticleSystem>(true);
            }
        }

        private void Start()
        {
            if (player == null && Camera.main != null)
            {
                player = Camera.main.transform;
                if (playerController == null)
                    playerController = player.GetComponentInParent<CharacterController>();
            }
            if (bossRenderer != null) bossRenderer.material.color = Color.grey;
        }

        private void Update()
        {
            if (isDead || currentHealth <= 0f || player == null) return;

            UpdateStatTrackingFlags();

            if (isEnraged && !isDead)
            {
                float pulse = (Mathf.Sin(Time.time * enragedPulseSpeed) + 1f) * 0.5f;
                if (bossBodyMat != null)
                    bossBodyMat.SetColor("_EmissionColor", Color.Lerp(phaseTwoEmissionColor, enragedPulseColor, pulse));
                if (bossOutlineMat != null)
                    bossOutlineMat.SetFloat("_Thickness", Mathf.Lerp(phaseTwoOutlineThickness, phaseTwoOutlineThickness * 1.5f, pulse));
            }

            if (auraPs != null && phaseTwoEffect != null && phaseTwoEffect.activeInHierarchy)
            {
                float poiseRatio = maxPoise > 0f ? Mathf.Clamp01(currentPoise / maxPoise) : 0f;
                float baseFloor = isEnraged ? maxAuraEmissionRate * 0.6f : minAuraEmissionRate;
                var emission = auraPs.emission;
                emission.rateOverTime = Mathf.Lerp(baseFloor, maxAuraEmissionRate, poiseRatio);
            }

            if (animator != null)
            {
                Vector3 localVel = transform.InverseTransformDirection(agent.velocity);
                float strafeDir = Mathf.Clamp(localVel.x / Mathf.Max(0.1f, agent.speed), -1f, 1f);
                animator.SetFloat("StrafeDir", strafeDir, 0.1f, Time.deltaTime);
                animator.SetFloat("MoveSpeed", agent.velocity.magnitude);
            }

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

            // stagger poise decay
            if (!isStaggered && !isStunned && currentPoise > 0f && Time.time - lastHitTime >= poiseDecayDelay)
            {
                currentPoise = Mathf.Max(0f, currentPoise - poiseDecayRate * Time.deltaTime);
            }

            // phase 2 transition
            if (isTransitioning)
            {
                agent.isStopped = true;
                FacePlayer(4f);
                return;
            }

            // stunned from Mason's shockwave
            if (isStunned)
            {
                agent.isStopped = true;
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                    SetFlag(ref isStunned, false, "IsStunned", Color.white, null);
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
            float dist = HorizontalDistance(transform.position, player.position);

            // path following
            if (dist > aggroRange && patrolWaypoints.Length > 0)
            {
                ClearCombatMovementFlags();
                SetFlag(ref isPatrolling, true, "IsPatrolling", Color.gray, stateShiftClip);
                FollowPatrolPath();
                return;
            }

            if (isPatrolling)
            {
                SetFlag(ref isPatrolling, false, "IsPatrolling", Color.white, null);
                attackCooldown = Mathf.Max(attackCooldown, 1.0f);
            }

            FacePlayer();

            // react to player spells
            if (playerGestureDrawer != null)
            {
                playerIsDrawingSpell = playerGestureDrawer.IsDrawing;
            }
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
            if (attackCooldown <= 0f && dist <= attackRange)
            {
                if (isPhaseTwo && dist <= meleeRange)
                {
                    attackRoutine = StartCoroutine(PerformMeleeAttack(useJumpSlam: false));
                    return;
                }

                if (isEnraged)
                {
                    if (dist >= jumpSlamMinRange && dist <= jumpSlamMaxRange)
                    {
                        attackRoutine = StartCoroutine(PerformMeleeAttack(useJumpSlam: true));
                    }
                }
                else
                {
                    attackRoutine = StartCoroutine(PerformRangedAttack());
                    return;
                }
            }

            // pathing
            float targetSpeed = isEnraged ? enragedSpeed : (isPhaseTwo ? phaseTwoSpeed : baseSpeed);
            agent.speed = slowTimer > 0f ? targetSpeed * 0.5f : targetSpeed;

            // phase 2 & enraged chase aggressively. phase 1 retreats when too close
            float retreatThreshold = isPhaseTwo ? meleeStandOffDistance * 0.7f : optimalMinRange;
            if (dist < retreatThreshold)
            {
                SetFlag(ref isRetreating, true, "IsRetreating", Color.yellow, stateShiftClip);
                SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
                SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);
                RetreatFromPlayer();
            }
            else if (isEnraged || dist > optimalMaxRange || (isPhaseTwo && dist > meleeRange && attackCooldown <= 1.0f))
            {
                if (dist > meleeStandOffDistance)
                {
                    SetFlag(ref isChasing, true, "IsChasing", Color.red, stateShiftClip);
                    SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
                    SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);

                    Vector3 dirFromPlayer = (transform.position - player.position);
                    dirFromPlayer.y = 0f;
                    Vector3 standOffTarget = player.position + dirFromPlayer.normalized * meleeStandOffDistance;
                    agent.SetDestination(standOffTarget);
                }
                else
                {
                    ClearCombatMovementFlags();
                    agent.ResetPath();
                }
            }
            else
            {
                SetFlag(ref isStrafing, true, "IsStrafing", Color.magenta, stateShiftClip);
                SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
                SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
                StrafeAroundPlayer();
            }
        }
        private void TriggerVRHaptics(float amplitude, float duration)
        {
            var controllers = new List<UnityEngine.XR.InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, controllers);

            foreach (var device in controllers)
            {
                if (device.TryGetHapticCapabilities(out HapticCapabilities caps) && caps.supportsImpulse)
                {
                    device.SendHapticImpulse(0u, Mathf.Clamp01(amplitude), duration);
                }
            }
        }

        private float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private IEnumerator PerformRangedAttack()
        {
            SetFlag(ref isAttacking, true, null, Color.green, null);
            ClearCombatMovementFlags();

            if (telegraphClip != null) audioSource.PlayOneShot(telegraphClip);
            if (telegraphParticle != null)
            {
                telegraphParticle.gameObject.SetActive(true);
                telegraphParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                telegraphParticle.Play(true);
            }

            if (!isPhaseTwo)
            {
                rockReleased = false;
                if (animator != null) animator.SetTrigger("CastRock");

                float timeout = 0f;
                while (!rockReleased && timeout < 3.5f)
                {
                    timeout += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                orbsReleased = false;
                if (animator != null) animator.SetTrigger("CastOrb");

                float delay = 0f;
                while (delay < orbSpawnDelay && !orbsReleased)
                {
                    delay += Time.deltaTime;
                    yield return null;
                }

                if (!orbsReleased && isAttacking && !isDead && !isStaggered && !isStunned)
                {
                    Transform socket = handHoldPoint != null ? handHoldPoint : castPoint;
                    Vector3 targetLocalScale = Vector3.one;

                    GameObject prefab = phaseTwoProjectile != null ? phaseTwoProjectile : phaseOneProjectile;
                    if (prefab != null && socket != null)
                    {
                        Vector3 spawnPos = socket.TransformPoint(handOrbOffset);
                        chargeOrb = Instantiate(prefab, spawnPos, socket.rotation);

                        if (chargeOrb.TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
                        if (chargeOrb.TryGetComponent(out Collider col)) col.enabled = false;
                        if (chargeOrb.TryGetComponent(out BossProjectile proj)) proj.enabled = false;

                        chargeOrb.transform.SetParent(socket, true);
                        targetLocalScale = chargeOrb.transform.localScale * orbChargeScaleMultiplier;
                        chargeOrb.transform.localScale = Vector3.zero;
                    }

                    float elapsed = 0f;
                    while (!orbsReleased && elapsed < 3.0f)
                    {
                        elapsed += Time.deltaTime;

                        if (chargeOrb != null)
                        {
                            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, orbChargeDuration));
                            float eased = 1f - Mathf.Pow(1f - t, 3f);
                            chargeOrb.transform.localScale = Vector3.Lerp(Vector3.zero, targetLocalScale, eased);
                            chargeOrb.transform.Rotate(Vector3.up, 180f * Time.deltaTime, Space.Self);
                        }

                        yield return null;
                    }
                }

                ClearChargeOrb();
            }

            float recoveryTime = isPhaseTwo ? 0.85f : 1.4f;
            yield return new WaitForSeconds(recoveryTime);

            attackCooldown = isPhaseTwo ? 2.2f : 3.5f;
            SetFlag(ref isAttacking, false, null, Color.white, null);
        }

        private IEnumerator PerformMeleeAttack(bool useJumpSlam)
        {
            SetFlag(ref isAttacking, true, null, Color.green, null);
            ClearCombatMovementFlags();

            if (useJumpSlam)
            {
                jumpSlamImpacted = false;
                if (animator != null) animator.SetTrigger("JumpAttack");
                if (telegraphClip != null) audioSource.PlayOneShot(telegraphClip);

                Vector3 startPos = transform.position;
                Vector3 toPlayer = player.position - startPos;
                toPlayer.y = 0f;

                Vector3 targetPos = toPlayer.magnitude > meleeStandOffDistance
                    ? player.position - toPlayer.normalized * meleeStandOffDistance
                    : startPos;
                targetPos.y = startPos.y;

                float jumpDuration = 0.85f;
                float elapsed = 0f;
                while (elapsed < jumpDuration)
                {
                    elapsed += Time.deltaTime;
                    Vector3 nextPos = Vector3.Lerp(startPos, targetPos, elapsed / jumpDuration);
                    if (agent != null && agent.isOnNavMesh)
                        agent.Warp(nextPos);
                    else
                        transform.position = nextPos;
                    yield return null;
                }
                
                float impactTimeout = 0f;
                while (!jumpSlamImpacted && impactTimeout < 2.0f)
                {
                    impactTimeout += Time.deltaTime;
                    yield return null;
                }

                if (slamClip != null) audioSource.PlayOneShot(slamClip);
                TriggerVRHaptics(0.5f, 0.15f);

                if (slamParticlePrefab != null)
                {
                    ParticleSystem slamVfx = Instantiate(slamParticlePrefab, transform.position, Quaternion.identity);
                    ShockwaveRing ring = slamVfx.GetComponentInChildren<ShockwaveRing>();
                    if (ring != null)
                    {
                        ring.endRadius = slamRadius;
                        ring.ConfigureHit(player, slamDamage, HandleShockwaveHit);
                    }
                }

                //if (HorizontalDistance(transform.position, player.position) <= slamRadius)
                //    Debug.Log($"Boss Jump Slam hit player for {slamDamage}!");

                yield return new WaitForSeconds(0.8f);
            }
            else
            {
                string trigger = UnityEngine.Random.value > 0.5f ? "Punch" : "Swipe";
                if (animator != null) animator.SetTrigger(trigger);
                if (meleeClip != null) audioSource.PlayOneShot(meleeClip);

                yield return new WaitForSeconds(0.55f);

                Vector3 strikeCenter = transform.position + transform.forward * (meleeStandOffDistance * 0.85f);
                if (HorizontalDistance(strikeCenter, player.position) <= meleeHitRadius)
                {
                    PushPlayerBack(knockbackDistance * 0.6f);
                    PlayerStats.Instance.changeHealth(-meleeDamage);
                }

                yield return new WaitForSeconds(0.8f);
            }

            isEnragedSlamming = false;
            attackCooldown = isEnraged ? 1.5f : 2.0f;
            SetFlag(ref isAttacking, false, null, Color.white, null);
        }

        public void TakeSpellDamage(float amount, ElementType element, Vector3 hitPoint)
        {
            ApplyDamageInternal(amount, element, hitPoint, applyPoise: true);
        }

        private void ApplyDamageInternal(float amount, ElementType element, Vector3 hitPoint, bool applyPoise)
        {
            if (isDead || isTransitioning || currentHealth <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            lastHitTime = Time.time;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnElementHit?.Invoke(element, hitPoint);

            if (PlayerStats.Instance.getPoints() < maxHealth - currentHealth) {
                PlayerStats.Instance.setPoints((int)(maxHealth - currentHealth));
                Debug.Log("added points");
            }

            if (hitClip != null) audioSource.PlayOneShot(hitClip);
            if (hitParticlePrefab != null)
                Instantiate(hitParticlePrefab, hitPoint, Quaternion.identity);

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            if (element == ElementType.Ice)
                slowTimer = 3.0f;

            bool willEnterPhaseTwo = !isPhaseTwo && (currentHealth / maxHealth) <= 0.5f;
            bool willEnrage = !isEnraged && (currentHealth / maxHealth) <= 0.2f;

            if (willEnterPhaseTwo || willEnrage)
            {
                currentPoise = 0f;
                UpdateStatTrackingFlags();
                return;
            }

            if (applyPoise && !isStaggered && !isStunned && !isEnragedSlamming)
            {
                currentPoise += GetPoiseDamage(element, amount);
                if (currentPoise >= maxPoise)
                {
                    currentPoise = 0f;
                    TriggerStagger(staggerDuration);
                }
            }
        }
        private float GetPoiseDamage(ElementType element, float rawDamage)
        {
            return element switch
            {
                ElementType.Earth => 50f,
                ElementType.Lightning => 35f,
                ElementType.Fire => 25f,
                ElementType.Ice => 20f,
                _ => rawDamage * 0.4f
            };
        }

        private void TriggerStagger(float duration)
        {
            if (isDead || isTransitioning || isStunned || isEnragedSlamming) return;

            CancelActiveAttack();
            staggerTimer = duration;
            SetFlag(ref isStaggered, true, "IsStaggered", Color.blue, staggerClip);

            if (animator != null) animator.SetTrigger("Stagger");
        }

        public void SetPlayerDrawingSpell(bool isDrawing) => playerIsDrawingSpell = isDrawing;

        private void UpdateStatTrackingFlags()
        {
            if (isDead || isTransitioning) return;

            float hpRatio = currentHealth / maxHealth;

            if (!isPhaseTwo && hpRatio <= 0.5f)
            {
                //SetFlag(ref isPhaseTwo, true, "IsPhaseTwo", new Color(1f, 0.4f, 0f), phaseTwoClip);
                //OnPhaseTwoStarted?.Invoke();
                StartCoroutine(EnterPhaseTwoRoutine());
                return;
            }

            if (!isEnraged && hpRatio <= 0.2f)
            {
                SetFlag(ref isEnraged, true, "IsEnraged", Color.red, enragedClip);
                OnEnragedStarted?.Invoke();
                TriggerVRHaptics(0.9f, 0.7f);

                if (animator != null)
                {
                    animator.ResetTrigger("Stagger");
                    animator.speed = enragedAnimSpeed;
                }
                if (enragedBurstPrefab != null)
                    Instantiate(enragedBurstPrefab, transform.position + Vector3.up * 4.5f, Quaternion.identity);

                CancelActiveAttack();
                SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);
                SetFlag(ref isStunned, false, "IsStunned", Color.white, null);

                isEnragedSlamming = true;
                attackCooldown = 0f;
                attackRoutine = StartCoroutine(PerformMeleeAttack(useJumpSlam: true));

                if (auraPs != null)
                {
                    var main = auraPs.main;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 13f);
                }
            }
        }

        private IEnumerator EnterPhaseTwoRoutine()
        {
            SetFlag(ref isStunned, false, "IsStunned", Color.white, null);
            SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);

            isTransitioning = true;

            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }
            ClearHeldRock();
            ClearChargeOrb();

            SetFlag(ref isAttacking, false, null, Color.white, null);
            ClearCombatMovementFlags();
            agent.isStopped = true;
            agent.ResetPath();

            if (animator != null)
            {
                animator.ResetTrigger("Stagger");
                animator.SetTrigger("Agony");
            }
            yield return new WaitForSeconds(phaseTwoAgonyDuration);

            SetFlag(ref isPhaseTwo, true, "IsPhaseTwo", new Color(1f, 0.4f, 0f), phaseTwoClip);
            OnPhaseTwoStarted?.Invoke();
            if (animator != null) animator.SetTrigger("Roar");

            yield return new WaitForSeconds(phaseTwoStompDelay);

            TriggerVRHaptics(0.75f, 1.5f);

            if (phaseTwoShockwavePrefab != null)
            {
                ParticleSystem stompVfx = Instantiate(phaseTwoShockwavePrefab, transform.position, Quaternion.identity);
                ShockwaveRing ring = stompVfx.GetComponentInChildren<ShockwaveRing>();
                if (ring != null)
                {
                    ring.ConfigureHit(player, 0f, HandlePhaseTwoStompArrival);
                }
            }

            if (phaseTwoEffect != null)
            {
                phaseTwoEffect.SetActive(true);
                foreach (var ps in phaseTwoEffect.GetComponentsInChildren<ParticleSystem>(true))
                    ps.Play(true);
            }

            foreach (GameObject vfx in phaseTwoVisuals)
            {
                if (vfx != null) vfx.SetActive(true);
            }

            if (bossBodyMat != null) bossBodyMat.EnableKeyword("_EMISSION");

            float remainingRoar = Mathf.Max(0.5f, phaseTwoRoarDuration - phaseTwoStompDelay);
            float elapsed = 0f;
            while (elapsed < remainingRoar)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / (remainingRoar * 0.6f));

                if (bossBodyMat != null)
                    bossBodyMat.SetColor("_EmissionColor", Color.Lerp(Color.black, phaseTwoEmissionColor, t));
                if (bossOutlineMat != null)
                    bossOutlineMat.SetFloat("_Thickness", Mathf.Lerp(0f, phaseTwoOutlineThickness, t));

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

        public void OnGrabRock()
        {
            if (!isAttacking || isDead || isStaggered || isStunned || isTransitioning) return;
            if (phaseOneProjectile == null || heldRock != null) return;

            Transform socket = handHoldPoint != null ? handHoldPoint : castPoint;
            heldRock = Instantiate(phaseOneProjectile, socket.position, socket.rotation);
            heldRock.transform.SetParent(socket, true);

            if (heldRock.TryGetComponent(out Rigidbody rb)) rb.isKinematic = true;
            if (heldRock.TryGetComponent(out Collider col)) col.enabled = false;
            if (heldRock.TryGetComponent(out BossProjectile proj)) proj.enabled = false;
        }

        public void OnReleaseRock()
        {
            rockReleased = true;
            if (!isAttacking || isDead || isStaggered || isStunned || isTransitioning)
            {
                ClearHeldRock();
                return;
            }
            if (heldRock == null) return;

            heldRock.transform.SetParent(null, true);
            heldRock.transform.localScale = phaseOneProjectile.transform.localScale;

            Vector3 dir = (player.position - heldRock.transform.position).normalized;

            if (heldRock.TryGetComponent(out Collider col)) col.enabled = true;
            if (heldRock.TryGetComponent(out BossProjectile proj)) proj.enabled = true;
            if (heldRock.TryGetComponent(out Rigidbody rb))
            {
                rb.isKinematic = false;
                rb.linearVelocity = dir * projectileSpeed;
            }

            heldRock = null;
        }
        private void ClearHeldRock()
        {
            if (heldRock != null)
            {
                Destroy(heldRock);
                heldRock = null;
            }
        }
        private void ClearChargeOrb()
        {
            if (chargeOrb != null)
            {
                Destroy(chargeOrb);
                chargeOrb = null;
            }
        }

        public void OnCastOrbs()
        {
            orbsReleased = true;
            ClearChargeOrb();
            if (isDead || isStaggered || isStunned) return;

            GameObject prefab = phaseTwoProjectile != null ? phaseTwoProjectile : phaseOneProjectile;
            if (prefab == null) return;

            Transform spawn = handHoldPoint != null ? handHoldPoint : castPoint;
            Vector3 baseDir = (player.position - spawn.position).normalized;
            float[] spreadAngles = new[] { -15f, 0f, 15f };

            foreach (float angle in spreadAngles)
            {
                Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * baseDir;
                GameObject proj = Instantiate(prefab, spawn.position, Quaternion.LookRotation(shotDir));

                if (proj.TryGetComponent<Rigidbody>(out Rigidbody rb))
                    rb.linearVelocity = shotDir * projectileSpeed;
            }
        }

        public void Stun(float duration)
        {
            if (isDead || isTransitioning || currentHealth <= 0f) return;

            // no poise damage
            ApplyDamageInternal(10f, ElementType.Lightning, transform.position, applyPoise: false);
            if (isDead) return;

            TriggerStun(duration);
        }

        private void TriggerStun(float duration)
        {
            if (isDead || isTransitioning) return;

            CancelActiveAttack();

            SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);

            stunTimer = duration;
            SetFlag(ref isStunned, true, "IsStunned", Color.blue, stunClip != null ? stunClip : staggerClip);
        }

        private void CancelActiveAttack()
        {
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }
            ClearHeldRock();
            ClearChargeOrb();
            SetFlag(ref isAttacking, false, null, Color.white, null);
            ClearCombatMovementFlags();

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private void HandleShockwaveHit(float damage)
        {
            TriggerVRHaptics(1.0f, 0.3f);
            PushPlayerBack(knockbackDistance);
            Debug.Log($"Boss Jump Slam wave hit player for {damage}!");
        }
        private void HandlePhaseTwoStompArrival(float damage)
        {
            TriggerVRHaptics(0.95f, 0.4f);
            if (damage > 0f)
                Debug.Log($"Boss Phase 2 Stomp wave hit player for {damage}!");
        }
        public void OnJumpSlamImpact()
        {
            jumpSlamImpacted = true;
        }

        private void Die()
        {
            if (animator != null) animator.speed = 1f;
            SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);

            isDead = true;
            isTransitioning = false;
            SetFlag(ref isAttacking, false, null, Color.white, null);

            if (attackRoutine != null) StopCoroutine(attackRoutine);
            ClearHeldRock();
            ClearChargeOrb();

            ClearCombatMovementFlags();
            SetFlag(ref isStaggered, false, "IsStaggered", Color.white, null);
            SetFlag(ref isGuarding, false, "IsGuarding", Color.white, null);
            SetFlag(ref isPatrolling, false, "IsPatrolling", Color.white, null);

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            agent.enabled = false;
            foreach (Collider col in GetComponentsInChildren<Collider>())
                col.enabled = false;

            if (animator != null) animator.SetTrigger("Die");
            if (deathClip != null) audioSource.PlayOneShot(deathClip);

            OnBossDefeated?.Invoke();
            Destroy(gameObject, deathDestroyDelay);
        }

        private void PushPlayerBack(float distance)
        {
            if (player == null) return;

            Transform rigRoot = playerController != null ? playerController.transform : player.root;

            Vector3 pushDir = player.position - transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;
            pushDir.Normalize();

            if (knockbackRoutine != null) StopCoroutine(knockbackRoutine);
            knockbackRoutine = StartCoroutine(KnockbackRoutine(rigRoot, pushDir, distance, knockbackDuration));
        }

        private IEnumerator KnockbackRoutine(Transform rigRoot, Vector3 dir, float distance, float duration)
        {
            float elapsed = 0f;
            float moved = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));

                float eased = 1f - Mathf.Pow(1f - t, 2f);
                float targetDist = distance * eased;
                float step = targetDist - moved;
                moved = targetDist;

                Vector3 delta = dir * step;
                if (playerController != null && playerController.enabled)
                    playerController.Move(delta);
                else
                    rigRoot.position += delta;

                yield return null;
            }

            knockbackRoutine = null;
        }

        private void SetFlag(ref bool flag, bool value, string animBool, Color cueColor, AudioClip clip)
        {
            if (flag == value) return;
            flag = value;

            if (animator != null && !string.IsNullOrEmpty(animBool))
                animator.SetBool(animBool, value);

            if (value)
            {
                // if (bossRenderer != null) bossRenderer.material.color = cueColor;
                if (clip != null) audioSource.PlayOneShot(clip);
            }
        }

        private void ClearCombatMovementFlags()
        {
            SetFlag(ref isChasing, false, "IsChasing", Color.white, null);
            SetFlag(ref isRetreating, false, "IsRetreating", Color.white, null);
            SetFlag(ref isStrafing, false, "IsStrafing", Color.white, null);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, meleeStandOffDistance);

            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, meleeRange);

            Gizmos.color = Color.red;
            Vector3 strikeCenter = transform.position + transform.forward * (meleeStandOffDistance * 0.85f);
            Gizmos.DrawWireSphere(strikeCenter, meleeHitRadius);
        }
    }
}