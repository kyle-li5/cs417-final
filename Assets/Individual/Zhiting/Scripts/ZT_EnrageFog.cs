using System.Collections;
using UnityEngine;

public class ZT_EnrageFog : MonoBehaviour
{
    [SerializeField] private Color enragedFogColor = new Color(0.45f, 0.05f, 0.05f);
    [SerializeField] private float fadeTime = 1.5f;

    private ZT_EnvironmentManager env;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.BossEnraged += OnEnraged;
    }

    void OnDisable()
    {
        if (env != null) env.BossEnraged -= OnEnraged;
    }

    void OnEnraged()
    {
        StartCoroutine(Fade());
    }

    IEnumerator Fade()
    {
        Color from = RenderSettings.fogColor;
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            RenderSettings.fogColor = Color.Lerp(from, enragedFogColor, t / fadeTime);
            yield return null;
        }
    }
}