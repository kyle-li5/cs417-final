using UnityEngine;

namespace Kyle
{
    public class BossProjectile : MonoBehaviour, ISpellTarget
    {
        [Header("Health")]
        public float maxProjectileHealth = 25f;
        public float projectileHealth;

        [Header("Stats")]
        public float maxLifetime = 6f;
        public float remainingLifetime;
        public float scaleGrowthRate = 0.15f;

        [Header("Player Interaction")]
        public float damageToPlayer = 15f;
        public string playerTag = "Player";

        [Header("Multimodal Feedback")]
        public ParticleSystem destroyVfxPrefab;
        public AudioClip destroyClip;

        private bool isDestroyed;

        private void Awake()
        {
            projectileHealth = maxProjectileHealth;
            remainingLifetime = maxLifetime;
        }

        private void Update()
        {
            if (isDestroyed) return;

            remainingLifetime -= Time.deltaTime;
            if (scaleGrowthRate > 0f)
                transform.localScale += Vector3.one * (scaleGrowthRate * Time.deltaTime);

            if (remainingLifetime <= 0f)
                Die(transform.position, playFeedback: false);
        }

        public void TakeSpellDamage(float amount, ElementType element, Vector3 hitPoint)
        {
            if (isDestroyed) return;

            projectileHealth = Mathf.Max(0f, projectileHealth - amount);

            if (projectileHealth <= 0f)
                Die(hitPoint, playFeedback: true);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isDestroyed) return;

            if (other.GetComponentInParent<BossController>() != null ||
                other.GetComponent<BossProjectile>() != null)
                return;

            if (other.CompareTag(playerTag))
            {
                // Decoupled call so it compiles even before Rowland's PlayerHealth script is merged
                other.SendMessageUpwards("TakeDamage", damageToPlayer, SendMessageOptions.DontRequireReceiver);
                Die(transform.position, playFeedback: true);
                return;
            }

            // check mason's projectiles
            if (other.GetComponent<Mason.Fireball>() != null || other.GetComponent<Mason.Shockwave>() != null)
            {
                TakeSpellDamage(maxProjectileHealth, ElementType.Fire, transform.position);
                Destroy(other.gameObject);
                return;
            }

            if (!other.isTrigger)
                Die(transform.position, playFeedback: true);
        }

        private void Die(Vector3 pos, bool playFeedback)
        {
            isDestroyed = true;

            if (playFeedback)
            {
                if (destroyVfxPrefab != null)
                    Instantiate(destroyVfxPrefab, pos, Quaternion.identity);

                if (destroyClip != null)
                    AudioSource.PlayClipAtPoint(destroyClip, pos);
            }

            Destroy(gameObject);
        }
    }
}