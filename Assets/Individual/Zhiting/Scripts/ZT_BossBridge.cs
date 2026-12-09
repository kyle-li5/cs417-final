using UnityEngine;
using Kyle;

public class ZT_BossBridge : MonoBehaviour
{
    [SerializeField] private BossController boss;

    private ZT_EnvironmentManager env;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (boss == null) boss = FindFirstObjectByType<BossController>();
        if (boss == null) return;

        boss.OnHealthChanged += OnHealthChanged;
        boss.OnPhaseTwoStarted += OnPhaseTwo;
        boss.OnEnragedStarted += OnEnraged;
        boss.OnBossDefeated += OnDefeated;
    }

    void OnDisable()
    {
        if (boss == null) return;

        boss.OnHealthChanged -= OnHealthChanged;
        boss.OnPhaseTwoStarted -= OnPhaseTwo;
        boss.OnEnragedStarted -= OnEnraged;
        boss.OnBossDefeated -= OnDefeated;
    }

    void OnHealthChanged(float current, float max)
    {
        if (env != null) env.ReportBossHealth(current, max);
    }

    void OnPhaseTwo()
    {
        if (env != null) env.SetBossPhase(1);
    }

    void OnEnraged()
    {
        if (env != null) env.TriggerBossEnraged();
    }

    void OnDefeated()
    {
        if (env != null) env.TriggerBossDefeated();
    }
}