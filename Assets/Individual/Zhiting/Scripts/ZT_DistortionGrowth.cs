using UnityEngine;

public class ZT_DistortionGrowth : MonoBehaviour
{

    [SerializeField] private Renderer[] places;
    [SerializeField] private float maxStrength = 0.5f;
    [SerializeField] private float secondsToFull = 900f;

    private ZT_EnvironmentManager env;
    private int shown;
    private static float distortion;

    void Start()
    {
        env = ZT_EnvironmentManager.Instance;
        foreach (Renderer r in places) r.material.SetFloat("_Amount", 0f);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat("_ZT_Distortion", 0f);
    }

    void Update()
    {
        if (env == null) return;

        distortion = Mathf.Min(distortion + Time.deltaTime / secondsToFull, 1f);
        Shader.SetGlobalFloat("_ZT_Distortion", distortion * maxStrength);

        int count = Mathf.CeilToInt(distortion * places.Length);
        while (shown < count)
        {
            places[shown].material.SetFloat("_Amount", 1f);
            shown++;
        }
    }
}
