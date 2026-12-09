using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

public class ZT_Ending : MonoBehaviour
{
    [Header("Player & light")]
    [SerializeField] private Transform xrOrigin;
    [SerializeField] private Volume whiteVolume;
    [SerializeField] private GameObject[] disableOnEnding;

    [Header("Timing")]
    [SerializeField] private float startDelay = 2f;
    [SerializeField] private float duration = 10f;
    [SerializeField] private float riseHeight = 6f;
    [SerializeField, Range(0f, 1f)] private float soundFadeStart = 0.8f;

    [Header("Music")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private string reverbParam = "MusicReverb";
    [SerializeField] private AudioSource[] musicSources;
    [SerializeField] private float endMusicVolume = 1f;

    private ZT_EnvironmentManager env;
    private bool started;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.BossDefeated += OnBossDefeated;
    }

    void OnDisable()
    {
        if (env != null) env.BossDefeated -= OnBossDefeated;
    }

    void Start()
    {
        whiteVolume.weight = 0f;
        mixer.SetFloat(reverbParam, -10000f);
    }

    void OnBossDefeated()
    {
        if (started) return;
        started = true;
        StartCoroutine(Ending());
    }

    IEnumerator Ending()
    {
        yield return new WaitForSeconds(startDelay);

        foreach (GameObject g in disableOnEnding)
            if (g != null) g.SetActive(false);

        Vector3 startPos = xrOrigin.position;

        float[] startVolumes = new float[musicSources.Length];
        for (int i = 0; i < musicSources.Length; i++)
            startVolumes[i] = musicSources[i].volume;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;


            xrOrigin.position = startPos + Vector3.up * riseHeight * Mathf.SmoothStep(0f, 1f, t);


            whiteVolume.weight = t * t;

            mixer.SetFloat(reverbParam, Mathf.Lerp(-2500f, -500f, t));
            for (int i = 0; i < musicSources.Length; i++)
            {
                if (musicSources[i].isPlaying)
                    musicSources[i].volume = Mathf.Lerp(startVolumes[i], endMusicVolume, t);
            }

            float fade = Mathf.Clamp01((t - soundFadeStart) / (1f - soundFadeStart));
            AudioListener.volume = 1f - fade;

            yield return null;
        }

        EndGame();
    }

    void EndGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}