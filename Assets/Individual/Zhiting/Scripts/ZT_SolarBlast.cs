using System.Collections;
using UnityEngine;

public class ZT_SolarBlast : MonoBehaviour
{
    [SerializeField] private GameObject blast;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float maxScale = 60f;

    private ZT_EnvironmentManager env;
    private Material mat;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.BossDefeated += Play;
    }

    void OnDisable()
    {
        if (env != null) env.BossDefeated -= Play;
    }

    void Start()
    {
        mat = blast.GetComponent<Renderer>().material;
        blast.SetActive(false);
    }

    void Play()
    {
        StartCoroutine(Blast());
    }

    IEnumerator Blast()
    {
        blast.SetActive(true);
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = t / duration;
            blast.transform.localScale = new Vector3(p * maxScale, p * maxScale, 1f);
            mat.SetFloat("_Fade", 1f - p);
            yield return null;
        }
        blast.SetActive(false);
    }
}