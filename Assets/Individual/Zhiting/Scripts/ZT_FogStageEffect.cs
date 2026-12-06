using System.Collections;
using UnityEngine;

public class ZT_FogStageEffect : MonoBehaviour
{
    [Header("Per stage (index = distortion stage)")]
    [SerializeField] private Color[] stageColors;
    [SerializeField] private float[] stageDensities;

    [Header("Transition")]
    [SerializeField] private float transitionTime = 2f;

    [Header("Sky color")]
    [SerializeField] private string skyColorProperty = "_HorizonColor";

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
        if (ZT_EnvironmentManager.Instance == null) return;
        ApplyInstant(ZT_EnvironmentManager.Instance.DistortionStage);
    }

    int ToIndex(int stage)
    {
        int last = Mathf.Min(stageColors.Length, stageDensities.Length) - 1;
        return Mathf.Clamp(stage, 0, last);
    }

    void ApplyInstant(int stage)
    {
        int i = ToIndex(stage);
        RenderSettings.fogColor = stageColors[i];
        SetSkyColor(stageColors[i]);
        RenderSettings.fogDensity = stageDensities[i];
    }

    void OnStageChanged(int stage)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(FadeTo(stage));
    }

    IEnumerator FadeTo(int stage)
    {
        int i = ToIndex(stage);

        Color fromColor = RenderSettings.fogColor;
        float fromDensity = RenderSettings.fogDensity;
        Color toColor = stageColors[i];
        float toDensity = stageDensities[i];

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / transitionTime;
            RenderSettings.fogColor = Color.Lerp(fromColor, toColor, t);
            SetSkyColor(RenderSettings.fogColor);
            RenderSettings.fogDensity = Mathf.Lerp(fromDensity, toDensity, t);
            yield return null;
        }

        RenderSettings.fogColor = toColor;
        RenderSettings.fogDensity = toDensity;
        running = null;
    }

    //set sky color
    void SetSkyColor(Color c)
    {
        if (RenderSettings.skybox != null) RenderSettings.skybox.SetColor(skyColorProperty, c);
    }


}
