using System.Collections;
using UnityEngine;

public class ZT_FogStageEffect : MonoBehaviour
{
    [Header("Per stage (index = distortion stage)")]
    [SerializeField] private Color[] stageSkyColors;
    [SerializeField] private Color[] stageLightColors;
    [SerializeField] private float[] stageDensities;
    [SerializeField] private Light mainLight;
    [SerializeField] private string skyColorProperty = "_HorizonColor";

    [Header("Transition")]
    [SerializeField] private float transitionTime = 2f;

    private Coroutine running;
    void OnEnable()
    {
        if (ZT_EnvironmentManager.Instance == null) return;
        ZT_EnvironmentManager.Instance.DistortionStageChanged += OnStageChanged;
    }

    void OnDisable()
    {
        if (ZT_EnvironmentManager.Instance == null) return;
        ZT_EnvironmentManager.Instance.DistortionStageChanged -= OnStageChanged;
    }
    void Start()
    {
        int stage = ZT_EnvironmentManager.Instance != null ? ZT_EnvironmentManager.Instance.DistortionStage : 0;
        ApplyInstant(Mathf.Clamp(stage, 0, stageDensities.Length - 1));
    }


    void ApplyInstant(int i)
    {
        RenderSettings.fogDensity = stageDensities[i];
        mainLight.color = stageLightColors[i];
        SetSkyColor(stageSkyColors[i]);
    }

    void OnStageChanged(int stage)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(FadeTo(Mathf.Clamp(stage, 0, stageDensities.Length - 1)));
    }

    IEnumerator FadeTo(int i)
    {
        Color fromLight = mainLight.color;
        float fromDensity = RenderSettings.fogDensity;
        Color fromSky = RenderSettings.skybox.GetColor(skyColorProperty);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / transitionTime;
            SetSkyColor(Color.Lerp(fromLight, stageLightColors[i], t));
            RenderSettings.fogDensity = Mathf.Lerp(fromDensity, stageDensities[i], t);
            mainLight.color = Color.Lerp(fromLight, stageLightColors[i], t);
            yield return null;
        }
        running = null;
    }

    //set sky color
    void SetSkyColor(Color c)
    {
        if (RenderSettings.skybox != null) RenderSettings.skybox.SetColor(skyColorProperty, c);
    }


}
