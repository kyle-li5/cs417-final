using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ZT_SkyRiverLine : MonoBehaviour
{
    [Header("River shape")]
    [SerializeField] private float length = 200f;
    [SerializeField] private float wave = 15f;
    [SerializeField] private float waves = 2f;
    [SerializeField] private float drop = 0f;
    [SerializeField] private int segments = 100;

    [Header("Grow over time")]
    [SerializeField] private float maxLength = 2000f;
    [SerializeField] private float secondsToFull = 900f;

    [Header("Particle")]
    [SerializeField] private ParticleSystem fallingMotes;
    [SerializeField] private float minMotes = 2f;
    [SerializeField] private float maxMotes = 120f;

    private float startLength;
    private ZT_EnvironmentManager env;
    private static float growth;

    void Start()
    {
        env = ZT_EnvironmentManager.Instance;
        startLength = length;
    }

    void Update()
    {
        if (env == null) return;
        growth = Mathf.Min(growth + Time.deltaTime / secondsToFull, 1f);
        float p = growth;
        length = Mathf.Lerp(startLength, maxLength, p);
        Build();
        var shape = fallingMotes.shape;
        shape.scale = new Vector3(length, wave * 2f, 1f);

        var emission = fallingMotes.emission;
        emission.rateOverTime = Mathf.Lerp(minMotes, maxMotes, p);
    }

    [ContextMenu("Build River")]
    void Build()
    {
        var line = GetComponent<LineRenderer>();
        line.loop = false;
        line.useWorldSpace = false;
        line.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float t = i / (segments - 1f);
            float x = (t - 0.5f) * length;
            float y = Mathf.Sin(t * Mathf.PI * 2f * waves) * wave;
            float z = t * drop;
            line.SetPosition(i, new Vector3(x, y, z));
        }
    }
}