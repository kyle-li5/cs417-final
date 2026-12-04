using UnityEngine;
using UnityEngine.InputSystem;

namespace Mason
{
    public class Fireball : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float launchSpeed = 12f;
        [SerializeField] private float lifetime = 5f;
        [SerializeField] private Vector3 handOffset = new Vector3(0, 0.15f, 0.2f);

        [Header("Input")]
        [SerializeField] private InputActionProperty launchAction;

        private Rigidbody rb;
        private bool launched = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
        }

        private void OnEnable()
        {
            launchAction.action?.Enable();
        }

        private void OnDisable()
        {
            launchAction.action?.Disable();
        }

        public void AttachToHand(Transform hand)
        {
            transform.SetParent(hand);

            transform.localPosition = handOffset;
            transform.localRotation = Quaternion.identity;

            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private void Update()
        {
            if (!launched &&
                launchAction.action != null &&
                launchAction.action.WasPressedThisFrame())
            {
                Launch();
            }
        }

        private void Launch()
        {
            launched = true;

            Vector3 direction = transform.forward;

            transform.SetParent(null, true);

            rb.isKinematic = false;
            rb.useGravity = false;

            rb.linearVelocity = direction * launchSpeed;

            Destroy(gameObject, lifetime);

            Debug.Log("Fireball launched!");
        }
    }
}