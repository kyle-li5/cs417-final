using System.Collections;
using UnityEngine;

namespace Mason
{
    public class ShockwaveDummy : MonoBehaviour, IStunnable
    {
        [Header("Feedback")]
        [SerializeField] private Color stunnedColor = Color.cyan;
        [SerializeField] private AudioClip stunSound;
        [SerializeField] private TutorialManager tutorialManager;

        private Renderer dummyRenderer;
        private Color originalColor;
        private Vector3 originalScale;
        private AudioSource audioSource;
        private bool completed;
        private Coroutine stunCoroutine;

        private void Awake()
        {
            dummyRenderer = GetComponent<Renderer>();
            if (dummyRenderer != null) originalColor = dummyRenderer.material.color;
            originalScale = transform.localScale;
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            if (tutorialManager == null)
                tutorialManager = FindAnyObjectByType<TutorialManager>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Physical projectiles are not valid for this station; only a shockwave stun is.
            if (collision.gameObject.GetComponentInParent<Fireball>() != null ||
                collision.gameObject.GetComponentInParent<Teleport>() != null)
                tutorialManager?.ReportWrongSpell("Shockwave");
        }

        public void Stun(float duration)
        {
            if (stunCoroutine != null) StopCoroutine(stunCoroutine);
            stunCoroutine = StartCoroutine(StunEffect(duration));
            if (completed) return;
            if (tutorialManager != null && !tutorialManager.CompleteShockwave()) return;
            completed = true;
            Debug.Log("Shockwave training challenge completed!");
        }

        private IEnumerator StunEffect(float duration)
        {
            if (dummyRenderer != null) dummyRenderer.material.color = stunnedColor;
            if (stunSound != null) audioSource.PlayOneShot(stunSound);
            transform.localScale = originalScale * 1.15f;
            yield return new WaitForSeconds(duration);
            if (dummyRenderer != null) dummyRenderer.material.color = originalColor;
            transform.localScale = originalScale;
            stunCoroutine = null;
        }

        private void OnDisable()
        {
            if (dummyRenderer != null) dummyRenderer.material.color = originalColor;
            transform.localScale = originalScale;
        }
    }
}
