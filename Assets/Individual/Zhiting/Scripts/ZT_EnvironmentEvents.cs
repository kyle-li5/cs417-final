using UnityEngine;
using UnityEngine.Events;

public class ZT_EnvironmentEvents : MonoBehaviour
{
    [SerializeField] private UnityEvent onStageChanged;
    [SerializeField] private UnityEvent onBossPhaseChanged;
    [SerializeField] private UnityEvent onBossDefeated;

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env == null) return;
        env.DistortionStageChanged += StageChanged;
        env.BossPhaseChanged += BossPhaseChanged;
        env.BossDefeated += BossDefeated;
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env == null) return;
        env.DistortionStageChanged -= StageChanged;
        env.BossPhaseChanged -= BossPhaseChanged;
        env.BossDefeated -= BossDefeated;
    }

    void StageChanged(int stage) => onStageChanged.Invoke();
    void BossPhaseChanged(int phase) => onBossPhaseChanged.Invoke();
    void BossDefeated() => onBossDefeated.Invoke();
}