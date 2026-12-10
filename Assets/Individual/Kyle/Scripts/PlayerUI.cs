using UnityEngine;
using Rowland;
using UnityEngine.UI;

namespace Kyle {
    public class PlayerUI : MonoBehaviour
    {
        [SerializeField] public Image healthFill;
        [SerializeField] public Image manaFill;
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            
        }

        private void LateUpdate()
            {
                float targetHealthFill = PlayerStats.Instance.getHealth() > 0f ? Mathf.Clamp01((float)(PlayerStats.Instance.getHealth() / PlayerStats.Instance.getMaxHealth())) : 0f;
                if (healthFill != null)
                    healthFill.fillAmount = Mathf.Lerp(healthFill.fillAmount, targetHealthFill, 8f * Time.deltaTime);
                float targetManaFill = PlayerStats.Instance.getMana() > 0f ? Mathf.Clamp01((float)(PlayerStats.Instance.getMana() / PlayerStats.Instance.getMaxMana())) : 0f;
                if (manaFill != null)
                    manaFill.fillAmount = Mathf.Lerp(manaFill.fillAmount, targetManaFill, 8f * Time.deltaTime);
            }
    }
}