using UnityEngine;

namespace Mason
{
    // Add this component to the ROOT of a throwable spell prefab.
    // GestureRecognizer already calls AttachToHand on every component
    // on the root through SendMessage.
    public class PushToThrow : MonoBehaviour
    {
        [Header("Throw Method On This GameObject")]
        [Tooltip("Fireball: Launch; Teleport: ThrowOrb; Shockwave: Throw")]
        [SerializeField] private string throwMethodName = "Throw";

        [Header("Push Detection")]
        [SerializeField] private float minimumOutwardSpeed = 1.3f;
        [SerializeField] private float minimumOutwardAcceleration = 6f;
        [SerializeField] private float minimumPushDistance = 0.12f;
        [SerializeField] private float pushWindowSeconds = 0.30f;
        [SerializeField] private float armDelaySeconds = 0.25f;
        [SerializeField] private float minimumHandDistanceFromBody = 0.15f;
        [Range(0.01f, 1f)]
        [SerializeField] private float velocitySmoothing = 0.45f;

        private Transform hand;
        private Transform head;
        private Vector3 lastHandPosition;
        private Vector3 filteredVelocity;
        private float lastOutwardSpeed;
        private float attachedAt;
        private float impulseStartedAt = -1f;
        private Vector3 impulseStartPosition;
        private bool fired;

        public void AttachToHand(Transform controller)
        {
            if (controller == null) return;

            hand = controller;
            head = Camera.main != null ? Camera.main.transform : null;
            lastHandPosition = hand.position;
            filteredVelocity = Vector3.zero;
            lastOutwardSpeed = 0f;
            attachedAt = Time.time;
            impulseStartedAt = -1f;
            fired = false;
        }

        private void LateUpdate()
        {
            if (fired || hand == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 currentPosition = hand.position;
            Vector3 measuredVelocity = (currentPosition - lastHandPosition) / dt;
            lastHandPosition = currentPosition;
            filteredVelocity = Vector3.Lerp(filteredVelocity, measuredVelocity, velocitySmoothing);

            // Horizontal direction from the player's body toward the hand.
            // It is independent of which compass direction the player faces.
            Vector3 bodyPosition = head != null ? head.position : hand.position - hand.forward;
            Vector3 outward = Vector3.ProjectOnPlane(currentPosition - bodyPosition, Vector3.up);

            if (Time.time - attachedAt < armDelaySeconds ||
                outward.magnitude < minimumHandDistanceFromBody)
            {
                impulseStartedAt = -1f;
                lastOutwardSpeed = 0f;
                return;
            }

            outward.Normalize();
            float outwardSpeed = Vector3.Dot(filteredVelocity, outward);
            float outwardAcceleration = (outwardSpeed - lastOutwardSpeed) / dt;
            lastOutwardSpeed = outwardSpeed;

            // A sudden outward acceleration starts a short timing window.
            if (outwardAcceleration >= minimumOutwardAcceleration &&
                outwardSpeed > 0.15f && impulseStartedAt < 0f)
            {
                impulseStartedAt = Time.time;
                impulseStartPosition = currentPosition;
            }

            if (impulseStartedAt < 0f) return;

            if (Time.time - impulseStartedAt > pushWindowSeconds || outwardSpeed < -0.1f)
            {
                impulseStartedAt = -1f;
                return;
            }

            float pushDistance = Vector3.Dot(currentPosition - impulseStartPosition, outward);
            if (outwardSpeed >= minimumOutwardSpeed && pushDistance >= minimumPushDistance)
            {
                fired = true;
                Debug.Log($"Push-to-throw activated: speed {outwardSpeed:F2} m/s, travel {pushDistance:F2} m");
                gameObject.SendMessage(throwMethodName, SendMessageOptions.RequireReceiver);
            }
        }
    }
}
