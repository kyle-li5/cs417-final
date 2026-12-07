using UnityEngine;

namespace Mason
{
    // Attach to the ROOT of each spell orb prefab, alongside its spell script.
    // GestureRecognizer sends AttachToHand to both components.
    public class PushToThrow : MonoBehaviour
    {
        [Header("Spell Method (on the same GameObject)")]
        [Tooltip("Fireball: Launch | Teleport: ThrowOrb | Shockwave: Throw")]
        [SerializeField] private string throwMethodName = "Throw";

        [Header("Push Detection")]
        [Tooltip("Speed away from the player's body needed to complete the push (m/s).")]
        [SerializeField] private float minimumOutwardSpeed = 0.75f;
        [Tooltip("Acceleration away from the body needed to start a push (m/s squared).")]
        [SerializeField] private float minimumOutwardAcceleration = 2.5f;
        [Tooltip("Outward movement after the push begins (meters).")]
        [SerializeField] private float minimumPushDistance = 0.055f;
        [Tooltip("Maximum time from initial acceleration to completed push (seconds).")]
        [SerializeField] private float pushWindowSeconds = 0.55f;
        [Tooltip("Ignore movements immediately after spawning (seconds).")]
        [SerializeField] private float armDelaySeconds = 0.20f;
        [Tooltip("How far the hand must be horizontally from the player's body (meters).")]
        [SerializeField] private float minimumHandDistanceFromBody = 0.08f;
        [Range(0.01f, 1f)]
        [SerializeField] private float velocitySmoothing = 0.65f;

        [Header("Diagnostics")]
        [SerializeField] private bool debugPush = false;

        private Transform hand;
        private Transform head;
        private Vector3 lastRelativeHandPosition;
        private Vector3 filteredVelocity;
        private Vector3 pushDirection;
        private Vector3 pushStartPosition;
        private float lastOutwardSpeed;
        private float attachTime;
        private float pushStartTime = -1f;
        private float nextDebugTime;
        private bool fired;

        public void AttachToHand(Transform controller)
        {
            if (controller == null)
            {
                Debug.LogWarning("PushToThrow: AttachToHand received a null controller.");
                return;
            }

            hand = controller;
            head = Camera.main != null ? Camera.main.transform : null;
            if (head == null)
                Debug.LogWarning("PushToThrow: Main Camera not found; walking may activate the throw. Tag the XR camera MainCamera.");

            // Use hand position relative to the headset, not world-space movement.
            // Walking with the hand held still therefore produces ~zero push speed.
            lastRelativeHandPosition = RelativeHandPosition();
            filteredVelocity = Vector3.zero;
            lastOutwardSpeed = 0f;
            pushStartTime = -1f;
            attachTime = Time.time;
            nextDebugTime = Time.time;
            fired = false;

            if (debugPush)
                Debug.Log($"PushToThrow ARMED on {name}. Waiting {armDelaySeconds:F2}s. Method: {throwMethodName}");
        }

        private Vector3 RelativeHandPosition()
        {
            // Stay in world-axis coordinates so head rotation does not turn
            // a stationary hand into artificial velocity. Only translate
            // by the current head position to cancel player locomotion.
            if (head != null)
                return hand.position - head.position;

            // Without a headset reference, fall back to the controller's
            // world position. In VR, assign Main Camera the MainCamera tag.
            return hand.position;
        }

        private void LateUpdate()
        {
            if (fired || hand == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 currentPosition = RelativeHandPosition();
            Vector3 velocity = (currentPosition - lastRelativeHandPosition) / dt;
            lastRelativeHandPosition = currentPosition;
            filteredVelocity = Vector3.Lerp(filteredVelocity, velocity, velocitySmoothing);

            Vector3 outward = Vector3.ProjectOnPlane(
                currentPosition, Vector3.up);
            float distanceFromBody = outward.magnitude;

            if (Time.time - attachTime < armDelaySeconds ||
                distanceFromBody < minimumHandDistanceFromBody)
            {
                pushStartTime = -1f;
                lastOutwardSpeed = 0f;
                return;
            }

            outward.Normalize();
            float outwardSpeed = Vector3.Dot(filteredVelocity, outward);
            float acceleration = (outwardSpeed - lastOutwardSpeed) / dt;
            lastOutwardSpeed = outwardSpeed;

            if (debugPush && Time.time >= nextDebugTime)
            {
                Debug.Log($"PushToThrow {name}: outward speed={outwardSpeed:F2} m/s, accel={acceleration:F1} m/s², distFromBody={distanceFromBody:F2} m, pushActive={pushStartTime >= 0f}");
                nextDebugTime = Time.time + 0.35f;
            }

            if (pushStartTime < 0f)
            {
                // Start a push only with rising outward motion.
                // The window is anchored to the movement's beginning.
                if (acceleration >= minimumOutwardAcceleration &&
                    outwardSpeed >= 0.10f)
                {
                    pushStartTime = Time.time;
                    pushStartPosition = currentPosition;
                    pushDirection = outward;
                    if (debugPush) Debug.Log($"PushToThrow {name}: push STARTED");
                }
                else
                {
                    return;
                }
            }

            float elapsed = Time.time - pushStartTime;
            if (elapsed > pushWindowSeconds || outwardSpeed < -0.15f)
            {
                if (debugPush) Debug.Log($"PushToThrow {name}: push expired / moved inward");
                pushStartTime = -1f;
                return;
            }

            // Measure displacement along the original outward direction.
            float pushedDistance = Vector3.Dot(currentPosition - pushStartPosition, pushDirection);
            if (outwardSpeed < minimumOutwardSpeed || pushedDistance < minimumPushDistance)
                return;

            fired = true;
            Debug.Log($"PushToThrow TRIGGERED on {name}: speed={outwardSpeed:F2} m/s, distance={pushedDistance:F2} m; calling {throwMethodName}()");
            gameObject.SendMessage(throwMethodName, SendMessageOptions.RequireReceiver);
        }
    }
}
