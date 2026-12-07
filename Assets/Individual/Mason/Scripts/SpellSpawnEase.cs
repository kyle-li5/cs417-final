
using System.Collections;
using UnityEngine;

namespace Mason
{
    public class SpellSpawnEase : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float duration = 0.35f;

        private Vector3 originalScale;

        private void Awake()
        {
            if (visualRoot == null)
            {
                Debug.LogWarning(
                    "SpellSpawnEase: Assign Visual Root.");
                enabled = false;
                return;
            }

            originalScale = visualRoot.localScale;
        }

        private void Start()
        {
            StartCoroutine(AnimateSpawn());
        }

        private IEnumerator AnimateSpawn()
        {
            visualRoot.localScale =
                originalScale * 0.01f;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / Mathf.Max(0.01f, duration));

                // Cubic ease-out.
                float eased = 1f -
                    Mathf.Pow(1f - t, 3f);

                visualRoot.localScale =
                    originalScale * Mathf.Lerp(0.01f, 1f, eased);

                yield return null;
            }

            visualRoot.localScale = originalScale;
        }
    }
}
