using UnityEngine;

public class ZT_DistortionStrength : MonoBehaviour
{

    [SerializeField] private float[] stageStrength = { 0f, 0f, 0.06f, 0.1f };

    private ZT_EnvironmentManager env;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.DistortionStageChanged += Apply;
    }

    void OnDisable()
    {
        if (env != null) env.DistortionStageChanged -= Apply;
    }

    void Start()
    {
        int stage = env != null ? env.TargetStage : 0;
        Apply(stage);
    }

    void Apply(int stage)
    {
        int i = Mathf.Clamp(stage, 0, stageStrength.Length - 1);
        Shader.SetGlobalFloat("_ZT_Distortion", stageStrength[i]);
    }
}
