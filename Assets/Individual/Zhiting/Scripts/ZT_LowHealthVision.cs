using UnityEngine;
using UnityEngine.Rendering;

public class ZT_LowHealthVision : MonoBehaviour
{
    [SerializeField] private Volume lowHealthVolume;
    [SerializeField] private float fadeSpeed = 1f;

    private ZT_EnvironmentManager env;
    private bool low;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.PlayerLowHealthChanged += OnLowHealthChanged;
    }

    void OnDisable()
    {
        if (env != null) env.PlayerLowHealthChanged -= OnLowHealthChanged;
    }

    void Start()
    {
        lowHealthVolume.weight = 0f;
    }

    void OnLowHealthChanged(bool isLow)
    {
        low = isLow;
    }

    void Update()
    {
        float target = low ? 1f : 0f;
        lowHealthVolume.weight = Mathf.MoveTowards(lowHealthVolume.weight, target, fadeSpeed * Time.deltaTime);
    }
}