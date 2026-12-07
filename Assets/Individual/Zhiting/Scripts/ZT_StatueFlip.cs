using UnityEngine;

public class ZT_StatueFlip : MonoBehaviour
{
    [SerializeField] private Transform statue;
    [SerializeField] private Transform hangingPose;

    [SerializeField] private int flipStage = 2;

    void Start()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null && env.TargetStage >= flipStage)
            statue.SetPositionAndRotation(hangingPose.position, hangingPose.rotation);
    }
}
