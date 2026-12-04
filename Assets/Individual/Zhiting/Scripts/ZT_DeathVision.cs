using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class ZT_DeathVision : MonoBehaviour
{
    [SerializeField] private Volume deathVolume;
    [SerializeField] private float fadeTime = 1.5f;

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.PlayerDied += OnPlayerDied;
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.PlayerDied -= OnPlayerDied;
    }

    void Start()
    {
        if (deathVolume != null) deathVolume.weight = 0f;
    }

    void OnPlayerDied()
    {
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeTime;
            deathVolume.weight = Mathf.Clamp01(t);
            yield return null;
        }
    }
}