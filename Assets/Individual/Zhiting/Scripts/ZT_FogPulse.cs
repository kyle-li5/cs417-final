using System.Collections;
using UnityEngine;

public class ZT_FogPulse : MonoBehaviour
{
    [SerializeField] private Color pulseColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private float duration = 1.5f;

    private Coroutine running;

    public void Pulse()
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(PulseRoutine());
    }

    IEnumerator PulseRoutine()
    {
        Color baseColor = RenderSettings.fogColor;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            RenderSettings.fogColor = Color.Lerp(baseColor, pulseColor, k);
            yield return null;
        }
        RenderSettings.fogColor = baseColor;
        running = null;
    }
}