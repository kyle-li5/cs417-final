using System.Collections;
using UnityEngine;

public class ZT_MusicScore : MonoBehaviour
{
    [SerializeField] private AudioClip[] stageTracks;
    [SerializeField] private AudioSource sourceA;
    [SerializeField] private AudioSource sourceB;
    [SerializeField] private float fadeTime = 2f;
    [SerializeField] private float volume = 1f;

    private AudioSource current;
    private Coroutine running;

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.DistortionStageChanged += OnStageChanged;
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.DistortionStageChanged -= OnStageChanged;
    }

    void Start()
    {
        current = sourceA;
        int stage = ZT_EnvironmentManager.Instance != null ? ZT_EnvironmentManager.Instance.DistortionStage : 0;
        current.clip = ClipFor(stage);
        current.volume = volume;
        current.Play();
    }

    AudioClip ClipFor(int stage)
    {
        int i = Mathf.Clamp(stage, 0, stageTracks.Length - 1);
        return stageTracks[i];
    }

    void OnStageChanged(int stage)
    {
        AudioClip clip = ClipFor(stage);
        if (current.clip == clip) return;

        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Crossfade(clip));
    }

    IEnumerator Crossfade(AudioClip clip)
    {
        AudioSource from = current;
        AudioSource to = (current == sourceA) ? sourceB : sourceA;
        current = to;

        to.clip = clip;
        to.volume = 0f;
        to.Play();

        float fromStart = from.volume;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeTime;
            from.volume = Mathf.Lerp(fromStart, 0f, t);
            to.volume = Mathf.Lerp(0f, volume, t);
            yield return null;
        }

        from.Stop();
        to.volume = volume;
        running = null;
    }
}
