using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mason
{
    // Kyle can implement this interface on the boss controller.
    // Stun should pause the boss's movement and attacks for the given duration.
    public interface IStunnable
    {
        void Stun(float duration);
    }

    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Shockwave : MonoBehaviour
    {
        [Header("Throwing")]
        [SerializeField] private InputActionProperty throwAction;
        [SerializeField] private Vector3 handOffset = new Vector3(0f, 0.15f, 0.2f);
        [SerializeField] private float forwardSpeed = 9f;
        [SerializeField] private float upwardSpeed = 2f;
        [SerializeField] private float handVelocityMultiplier = 0.5f;
        [SerializeField] private float maxHandSpeed = 5f;
        [SerializeField] private float lifetimeAfterThrow = 8f;

        [Header("Shockwave")]
        [SerializeField] private float blastRadius = 3f;
        [SerializeField] private float stunDuration = 2f;
        [SerializeField] private float blastVisualDuration = 0.5f;
        [SerializeField] private GameObject blastEffectPrefab;

        private Rigidbody rb;
        private SphereCollider orbCollider;
        private SpellFeedback feedback;
        private Transform hand;
        private Vector3 previousHandPosition;
        private Vector3 handVelocity;
        private bool held;
        private bool launched;
        private bool exploded;
        private Coroutine lifetimeCoroutine;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            orbCollider = GetComponent<SphereCollider>();
            feedback = GetComponent<SpellFeedback>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private void OnEnable()
        {
            throwAction.action?.Enable();
        }

        private void OnDisable()
        {
            throwAction.action?.Disable();
        }

        // Called by SpellCaster when this orb is spawned.
        public void AttachToHand(Transform controller)
        {
            if (controller == null)
            {
                Debug.LogWarning("Shockwave: no controller supplied.");
                return;
            }

            hand = controller;
            held = true;
            launched = false;
            exploded = false;
            handVelocity = Vector3.zero;
            previousHandPosition = hand.position;

            rb.isKinematic = true;
            rb.useGravity = false;
            orbCollider.enabled = false;

            transform.SetParent(hand, false);
            transform.localPosition = handOffset;
            transform.localRotation = Quaternion.identity;

            feedback?.OnSpawn();
        }

        private void Update()
        {
            if (!held || hand == null || exploded)
                return;

            // Estimate hand velocity for a more natural throw.
            if (Time.deltaTime > 0.0001f)
            {
                Vector3 measuredVelocity =
                    (hand.position - previousHandPosition) / Time.deltaTime;
                handVelocity = Vector3.ClampMagnitude(measuredVelocity, maxHandSpeed);
            }
            previousHandPosition = hand.position;

            if (throwAction.action != null && throwAction.action.WasPressedThisFrame())
                Throw();
        }

        public void Throw()
        {
            if (!held || hand == null || exploded)
                return;

            Vector3 launchVelocity =
                hand.forward * forwardSpeed +
                Vector3.up * upwardSpeed +
                handVelocity * handVelocityMultiplier;

            held = false;
            launched = true;

            transform.SetParent(null, true);
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = launchVelocity;
            orbCollider.enabled = true;

            // Prevent immediate collisions with the hand's colliders.
            foreach (Collider handCollider in hand.GetComponentsInChildren<Collider>())
            {
                if (handCollider != null && handCollider.enabled)
                    Physics.IgnoreCollision(orbCollider, handCollider, true);
            }

            feedback?.OnThrow();

            lifetimeCoroutine = StartCoroutine(ExpireAfterDelay());
            Debug.Log("Shockwave thrown!");
        }

        private IEnumerator ExpireAfterDelay()
        {
            yield return new WaitForSeconds(lifetimeAfterThrow);
            if (!exploded)
                Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!launched || exploded)
                return;

            Vector3 center = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;

            Explode(center);
        }

        private void Explode(Vector3 center)
        {
            if (exploded)
                return;

            exploded = true;
            launched = false;

            if (lifetimeCoroutine != null)
            {
                StopCoroutine(lifetimeCoroutine);
                lifetimeCoroutine = null;
            }

            // One stun per target, even when the boss has multiple colliders.
            HashSet<IStunnable> stunnedTargets = new HashSet<IStunnable>();
            Collider[] hits = Physics.OverlapSphere(
                center, blastRadius, ~0, QueryTriggerInteraction.Collide);

            foreach (Collider hit in hits)
            {
                MonoBehaviour[] behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                foreach (MonoBehaviour behaviour in behaviours)
                {
                    if (behaviour is IStunnable target && stunnedTargets.Add(target))
                    {
                        target.Stun(stunDuration);
                        Debug.Log($"Shockwave stunned {behaviour.gameObject.name}!");
                    }
                }
            }

            feedback?.OnImpact(center);
            SpawnBlastVisual(center);

            //environmental feedback
            ZT_EnvironmentManager.Instance?.TriggerSpellCast("Shockwave", center);

            Destroy(gameObject);
        }

        private void SpawnBlastVisual(Vector3 center)
        {
            if (blastEffectPrefab != null)
            {
                GameObject effect = Instantiate(blastEffectPrefab, center, Quaternion.identity);
                Destroy(effect, Mathf.Max(0.1f, blastVisualDuration));
                return;
            }

            // Simple placeholder effect: expand a copy of the orb's material.
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Shockwave Blast Visual";
            sphere.transform.position = center;
            Destroy(sphere.GetComponent<Collider>());

            Renderer source = GetComponentInChildren<Renderer>();
            Renderer visual = sphere.GetComponent<Renderer>();
            if (source != null)
                visual.sharedMaterial = source.sharedMaterial;

            sphere.transform.localScale = Vector3.one * 0.1f;
            ShockwaveBlastVisual animator = sphere.AddComponent<ShockwaveBlastVisual>();
            animator.Initialize(blastRadius, blastVisualDuration);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.65f, 0.25f, 1f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, blastRadius);
        }
    }

    // Automatically animates the simple built-in blast visual.
    public class ShockwaveBlastVisual : MonoBehaviour
    {
        private float radius;
        private float duration;
        private float elapsed;

        public void Initialize(float blastRadius, float seconds)
        {
            radius = Mathf.Max(0.1f, blastRadius);
            duration = Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float diameter = Mathf.Lerp(0.1f, radius * 2f, t);
            transform.localScale = Vector3.one * diameter;
            if (t >= 1f)
                Destroy(gameObject);
        }
    }
}
