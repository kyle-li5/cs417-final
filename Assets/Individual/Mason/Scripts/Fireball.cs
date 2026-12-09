
using UnityEngine;
using UnityEngine.InputSystem;
using Kyle;

namespace Mason
{
    public class Fireball : MonoBehaviour
    {
        [SerializeField] private float damage = 75f;

        [Header("Movement")]
        [SerializeField] private float launchSpeed = 12f;
        [SerializeField] private float lifetime = 5f;
        [SerializeField] private Vector3 handOffset =
            new Vector3(0f, 0.15f, 0.2f);

        [Header("Input")]
        [SerializeField] private InputActionProperty launchAction;

        private Rigidbody rb;
        private SpellFeedback feedback;
        private bool launched = false;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            feedback = GetComponent<SpellFeedback>();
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
            transform.SetParent(hand, false);

            transform.localPosition = handOffset;
            transform.localRotation = Quaternion.identity;

            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;

            feedback?.OnSpawn();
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

        public void Launch()
        {
            if (launched)
                return;

            launched = true;

            Vector3 direction = transform.forward;

            transform.SetParent(null, true);

            rb.isKinematic = false;
            rb.useGravity = false;
            rb.linearVelocity = direction * launchSpeed;

            feedback?.OnThrow();

            Destroy(gameObject, lifetime);

            Debug.Log("Fireball launched!");
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!launched)
                return;

            if (collision.contactCount > 0)
            {
                Vector3 impactPosition =
                    collision.GetContact(0).point;

                feedback?.OnImpact(impactPosition);
            }
            else
            {
                feedback?.OnImpact(transform.position);
            }

            Debug.Log(
                $"Fireball hit {collision.gameObject.name}");

            Vector3 hitPos = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;

            collision.collider.GetComponentInParent<ISpellTarget>()
                ?.TakeSpellDamage(damage, ElementType.Fire, hitPos);

            //environmental feedback
            ZT_EnvironmentManager.Instance?.TriggerSpellCast("Fireball", hitPos);

            Destroy(gameObject);
        }
    }
}
