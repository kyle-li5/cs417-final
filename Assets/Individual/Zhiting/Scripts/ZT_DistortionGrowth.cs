using UnityEngine;

public class ZT_DistortionGrowth : MonoBehaviour
{

    [SerializeField] private Renderer[] places;
    [SerializeField] private float maxStrength = 0.5f;
    [SerializeField] private float secondsToFull = 900f;
    [SerializeField] private float overlap = 2f;

    private ZT_EnvironmentManager env;
    private Material[] mats;
    private static float distortion;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic()
    {
        distortion = 0f;
    }

    void Start()
    {
        env = ZT_EnvironmentManager.Instance;
        mats = new Material[places.Length];
        for (int i = 0; i < places.Length; i++)
        {
            mats[i] = places[i].material;
            mats[i].SetFloat("_Amount", 0f);
        }
        Shader.SetGlobalFloat("_ZT_Distortion", maxStrength);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat("_ZT_Distortion", 0f);
    }

    void Update()
    {
        if (env == null) return;

        distortion = Mathf.Min(distortion + Time.deltaTime / secondsToFull, 1f);
        float slots = (places.Length - 1) + overlap;
        float s = distortion * slots;

        for (int i = 0; i < mats.Length; i++)
        {
            float amount = Mathf.Clamp01((s - i) / overlap);
            mats[i].SetFloat("_Amount", amount * amount);
        }
    }
}
