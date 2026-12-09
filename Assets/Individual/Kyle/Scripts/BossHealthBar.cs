using UnityEngine;
using UnityEngine.UI;

namespace Kyle
{
    public class BossHealthBar : MonoBehaviour
    {
        public BossController boss;
        public Image healthFill;
        public float lerpSpeed = 8f;

        private Transform vrCamera;
        private float targetFill = 1f;

        private void Awake()
        {
            if (boss == null)
                boss = GetComponentInParent<BossController>();
        }

        private void OnEnable()
        {
            if (boss == null) return;
            boss.OnHealthChanged += HandleHealthChanged;
            boss.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            if (boss == null) return;
            boss.OnHealthChanged -= HandleHealthChanged;
            boss.OnBossDefeated -= HandleBossDefeated;
        }

        private void Start()
        {
            if (Camera.main != null)
                vrCamera = Camera.main.transform;

            if (boss != null && boss.maxHealth > 0f)
            {
                targetFill = boss.currentHealth / boss.maxHealth;
                if (healthFill != null) healthFill.fillAmount = targetFill;
            }
        }

        private void LateUpdate()
        {
            if (healthFill != null)
                healthFill.fillAmount = Mathf.Lerp(healthFill.fillAmount, targetFill, lerpSpeed * Time.deltaTime);

            if (vrCamera == null && Camera.main != null)
                vrCamera = Camera.main.transform;

            if (vrCamera != null)
                transform.rotation = vrCamera.rotation;
        }

        private void HandleHealthChanged(float current, float max)
        {
            targetFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleBossDefeated()
        {
            gameObject.SetActive(false);
        }
    }
}
