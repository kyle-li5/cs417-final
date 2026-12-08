using UnityEngine;

namespace Mason
{
    public class TeleportTarget : MonoBehaviour
    {
        [Header("Feedback")]
        [SerializeField] private Color successColor = Color.green;
        [SerializeField] private AudioClip successSound;
        [SerializeField] private TutorialManager tutorialManager;

        private Renderer targetRenderer;
        private AudioSource audioSource;
        private bool completed;

        private void Awake()
        {
            targetRenderer = GetComponent<Renderer>();
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            if (tutorialManager == null)
                tutorialManager = FindAnyObjectByType<TutorialManager>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (completed) return;
            if (collision.gameObject.GetComponentInParent<Teleport>() == null)
            {
                // Only an actual projectile from another spell counts as a wrong attempt.
                bool wrongOrb = collision.gameObject.GetComponentInParent<Fireball>() != null ||
                                collision.gameObject.GetComponentInParent<Teleport>() != null ||
                                collision.gameObject.GetComponentInParent<Shockwave>() != null;
                if (wrongOrb && tutorialManager != null)
                    tutorialManager.ReportWrongSpell("Teleport");
                return;
            }
            if (tutorialManager != null && !tutorialManager.CompleteTeleport()) return;

            completed = true;
            if (targetRenderer != null) targetRenderer.material.color = successColor;
            if (successSound != null) audioSource.PlayOneShot(successSound);
            Debug.Log("Teleport training challenge completed!");
        }
    }
}
