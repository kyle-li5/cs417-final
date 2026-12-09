using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;

namespace Mason
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Teleport : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionProperty throwAction;
        [SerializeField] private bool allowKeyboardT = true;

        [Header("Throw")]
        [SerializeField] private Vector3 handOffset = new Vector3(0f, 0.15f, 0.2f);
        [SerializeField] private float forwardSpeed = 9f;
        [SerializeField] private float upwardSpeed = 2.5f;
        [SerializeField] private float handVelocityMultiplier = 0.5f;
        [SerializeField] private float maximumHandVelocity = 5f;
        [SerializeField] private float lifetimeAfterThrow = 8f;

        [Header("Landing Preview")]
        [SerializeField] private bool showLandingPreview = true;
        [SerializeField] private GameObject previewPrefab;
        [SerializeField] private float previewStep = 0.05f;
        [SerializeField] private float previewDuration = 3f;

        private Rigidbody rb;
        private SphereCollider orbCollider;
        private SpellFeedback feedback;
        private Transform hand;
        private XROrigin xrOrigin;
        private Transform playerHead;
        private GameObject preview;
        private bool thrown;
        private bool finished;
        private Vector3 lastHandPosition;
        private Vector3 handVelocity;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            orbCollider = GetComponent<SphereCollider>();
            feedback = GetComponent<SpellFeedback>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void OnEnable() => throwAction.action?.Enable();
        private void OnDisable() => throwAction.action?.Disable();

        private void Start()
        {
            xrOrigin = FindAnyObjectByType<XROrigin>();
            if (xrOrigin != null && xrOrigin.Camera != null)
                playerHead = xrOrigin.Camera.transform;
            else if (Camera.main != null)
                playerHead = Camera.main.transform;
        }

        // Called by SpellCaster.SendMessage("AttachToHand", controller).
        public void AttachToHand(Transform controller)
        {
            if (controller == null)
            {
                Debug.LogWarning("Teleport: no controller supplied.");
                return;
            }

            hand = controller;
            transform.SetParent(hand, false);
            transform.localPosition = handOffset;
            transform.localRotation = Quaternion.identity;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            orbCollider.enabled = false;
            lastHandPosition = hand.position;
            handVelocity = Vector3.zero;
            thrown = false;
            finished = false;

            if (showLandingPreview)
                CreatePreview();

            feedback?.OnSpawn();
        }

        private void Update()
        {
            if (finished || thrown || hand == null)
                return;

            // Sample the controller's movement for optional throwing momentum.
            if (Time.deltaTime > 0.0001f)
            {
                Vector3 instantaneous =
                    (hand.position - lastHandPosition) / Time.deltaTime;
                handVelocity = Vector3.Lerp(
                    handVelocity, instantaneous, 0.35f);
            }
            lastHandPosition = hand.position;

            if (preview != null)
                UpdatePreview();

            bool inputPressed = throwAction.action != null &&
                                throwAction.action.WasPressedThisFrame();
            bool keyboardPressed = allowKeyboardT && Keyboard.current != null &&
                                   Keyboard.current.tKey.wasPressedThisFrame;
            if (inputPressed || keyboardPressed)
                ThrowOrb();
        }

        private Vector3 ThrowVelocity()
        {
            Vector3 momentum = Vector3.ClampMagnitude(
                handVelocity, maximumHandVelocity) * handVelocityMultiplier;
            return hand.forward * forwardSpeed + Vector3.up * upwardSpeed + momentum;
        }

        // Public so PushToThrow can invoke this method.
        public void ThrowOrb()
        {
            if (thrown || finished || hand == null)
                return;

            Vector3 velocity = ThrowVelocity();
            thrown = true;
            transform.SetParent(null, true);
            orbCollider.enabled = true;
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = velocity;

            if (preview != null)
            {
                Destroy(preview);
                preview = null;
            }

            feedback?.OnThrow();

            Destroy(gameObject, lifetimeAfterThrow);
            Debug.Log("Teleport orb thrown");
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!thrown || finished) return;

            // Teleport at the first thing the orb hits, regardless of layer.
            if (collision.contactCount > 0)
                TeleportPlayer(collision.GetContact(0).point);
        }

        private void TeleportPlayer(Vector3 landingPoint)
        {
            if (xrOrigin == null || playerHead == null)
            {
                Debug.LogWarning("Missing XR Origin or headset camera");
                return;
            }

            finished = true;

            // Play the impact/teleport sound at the landing location.
            feedback?.OnImpact(landingPoint);

            // Align the headset's horizontal position with the landing point,
            // but keep the player's standing eye height unchanged.
            Transform origin = xrOrigin.transform;
            Vector3 delta = new Vector3(
                landingPoint.x - playerHead.position.x,
                landingPoint.y - origin.position.y,
                landingPoint.z - playerHead.position.z);

            CharacterController characterController =
                origin.GetComponent<CharacterController>();
            bool controllerWasEnabled = characterController != null &&
                                        characterController.enabled;
            if (controllerWasEnabled)
                characterController.enabled = false;

            origin.position += delta;

            if (controllerWasEnabled)
                characterController.enabled = true;

            Debug.Log("Teleported to " + landingPoint);

            //environmental feedback
            ZT_EnvironmentManager.Instance?.TriggerSpellCast("Teleport", landingPoint);

            Destroy(gameObject);
        }

        private void CreatePreview()
        {
            if (preview != null) return;

            if (previewPrefab != null)
            {
                preview = Instantiate(previewPrefab);
            }
            else
            {
                preview = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                preview.name = "Teleport Landing Preview";
                preview.transform.localScale = new Vector3(0.35f, 0.015f, 0.35f);
                Renderer renderer = preview.GetComponent<Renderer>();
                if (renderer != null)
                    renderer.material.color = Color.cyan;
            }

            preview.name = "Teleport Landing Preview";
            foreach (Collider collider in preview.GetComponentsInChildren<Collider>())
                Destroy(collider);
            preview.SetActive(false);
        }

        private void UpdatePreview()
        {
            if (preview == null) return;

            // Approximation: ballistic arc without drag, based on initial speed.
            // Cast segments so preview stops at obstacles/ground.
            Vector3 start = transform.position;
            Vector3 velocity = ThrowVelocity();
            Vector3 gravity = Physics.gravity;
            float step = Mathf.Max(0.02f, previewStep);
            float duration = Mathf.Max(step, previewDuration);
            float sphereRadius = orbCollider.radius *
                Mathf.Max(transform.lossyScale.x,
                          transform.lossyScale.y,
                          transform.lossyScale.z);
            sphereRadius = Mathf.Max(0.01f, sphereRadius);
            bool foundHit = false;
            Vector3 point = Vector3.zero;

            for (float t = step; t <= duration + 0.001f; t += step)
            {
                float previousTime = t - step;
                Vector3 from = start + velocity * previousTime +
                               gravity * (0.5f * previousTime * previousTime);
                Vector3 to = start + velocity * t + gravity * (0.5f * t * t);
                Vector3 direction = to - from;
                float distance = direction.magnitude;
                if (distance < 0.0001f) continue;

                if (Physics.SphereCast(from, sphereRadius,
                    direction / distance, out RaycastHit hit,
                    distance, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                {
                    foundHit = true;
                    point = hit.point;
                    break;
                }
            }

            preview.SetActive(foundHit);
            if (foundHit)
                preview.transform.position = point + Vector3.up * 0.025f;
        }

        private void OnDestroy()
        {
            if (preview != null)
                Destroy(preview);
        }
    }
}
