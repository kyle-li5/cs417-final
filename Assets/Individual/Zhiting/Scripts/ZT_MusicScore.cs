using System.Collections;
using UnityEngine;

public class ZT_MusicScore : MonoBehaviour
{
    [Header("Distortion Stage Change")]
    [SerializeField] private AudioClip[] stageTracks;
    [SerializeField] private AudioSource sourceA;
    [SerializeField] private AudioSource sourceB;
    [SerializeField] private float fadeTime = 2f;
    [SerializeField] private float volume = 0.75f;

    [Header("Enraged")]
    [SerializeField] private float enragedPitch = 1.15f;
    [SerializeField] private float pitchFadeTime = 2f;

    [SerializeField] private float enragedVolume = 1f;

    private AudioSource current;
    private Coroutine running;
    private Coroutine speeding;

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null)
        {
            env.DistortionStageChanged += OnStageChanged;
            env.BossEnraged += OnEnraged;
        }
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null)
        {
            env.DistortionStageChanged -= OnStageChanged;
            env.BossEnraged -= OnEnraged;
        }
        }

    void Start()
    {
        current = sourceA;
        int stage = ZT_EnvironmentManager.Instance != null ? ZT_EnvironmentManager.Instance.TargetStage : 0;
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
        if (stage >= ZT_EnvironmentManager.Instance.MaxStage) ResetPitch();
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

    void OnEnraged()
    {
        if (ZT_EnvironmentManager.Instance.DistortionStage >= ZT_EnvironmentManager.Instance.MaxStage) return;
        if (speeding != null) StopCoroutine(speeding);
        speeding = StartCoroutine(SpeedUp());
    }

    IEnumerator SpeedUp()
    {
        float fromPitch = current.pitch;
        float fromVolume = current.volume;
        float t = 0f;
        while (t < pitchFadeTime)
        {
            t += Time.deltaTime;
            float pitch = Mathf.Lerp(fromPitch, enragedPitch, t / pitchFadeTime);
            sourceA.pitch = pitch;
            sourceB.pitch = pitch;
            current.volume = Mathf.Lerp(fromVolume, enragedVolume, t / pitchFadeTime);
            yield return null;
        }
    }

    void ResetPitch()
    {
        if (speeding != null) StopCoroutine(speeding);
        sourceA.pitch = 1f;
        sourceB.pitch = 1f;
    }
}
