using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[DefaultExecutionOrder(-100)]
public class ZT_EnvironmentManager : MonoBehaviour
{
    public static ZT_EnvironmentManager Instance { get; private set; }

    [Header("Distortion stage")]
    [SerializeField] private int distortionStage;
    public int DistortionStage => distortionStage;
    public event Action<int> DistortionStageChanged;

    [Header("boss phase")]
    [SerializeField] private int bossPhase;
    public int BossPhase => bossPhase;
    public event Action<int> BossPhaseChanged;

    public event Action<string, Vector3> SpellCast;
    public event Action BossDefeated;

    [Header("Testing")]
    [SerializeField] private Transform testSpellPoint;


    [Header("Entry")]
    [SerializeField] private float entryDelay = 1f;

    [Header("Long-term progress")]
    [SerializeField] private float[] thresholds = { 0.3f, 0.6f };
    [SerializeField, Range(0f, 1f)] private float testBestProgress = 0f;
    public int MaxStage => thresholds.Length + 1;
    private static int lastShownStage = 0;
    public int TargetStage { get; private set; }

    // play death
    public event Action PlayerDied;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Env] Duplicate EnvironmentManager, destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;
        TargetStage = StageFromProgress(testBestProgress);
    }

    IEnumerator Start()
    {
        int target = TargetStage;
        distortionStage = lastShownStage;
        if (target > lastShownStage)
            yield return new WaitForSeconds(entryDelay);
        SetDistortionStage(target);
    }

    int StageFromProgress(float progress)
    {
        int stage = 0;
        foreach(float t in thresholds)
        {
            if (progress >= t) stage++;
        }
        return stage;
    }


    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetDistortionStage(int stage)
    {
        stage = Mathf.Clamp(stage, 0, MaxStage);
        if (distortionStage == stage) return;
        distortionStage = stage;
        lastShownStage = distortionStage;
        Debug.Log($"[Env] Distortion stage -> {distortionStage}");
        DistortionStageChanged?.Invoke(distortionStage);
    }

    public void SetBossPhase(int phase)
    {
        phase = Mathf.Clamp(phase, 0, 3);
        if (bossPhase == phase) return;
        bossPhase = phase;
        Debug.Log($"[Env] Boss phase -> {bossPhase}");
        BossPhaseChanged?.Invoke(bossPhase);
    }

    public void TriggerSpellCast(string spellType, Vector3 position)
    {
        Debug.Log($"[Env] Spell cast: {spellType} at {position}");
        SpellCast?.Invoke(spellType, position);
    }

    public void TriggerBossDefeated()
    {
        Debug.Log("[Env] Boss defeated");
        BossDefeated?.Invoke();
        SetDistortionStage(MaxStage);
    }

    public void TriggerPlayerDied()
    {
        Debug.Log("[Env] Player died");
        PlayerDied?.Invoke();
    }

#if UNITY_EDITOR
    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // distortion stage
        if (kb.digit1Key.wasPressedThisFrame) SetDistortionStage(1);
        if (kb.digit2Key.wasPressedThisFrame) SetDistortionStage(2);
        if (kb.digit3Key.wasPressedThisFrame) SetDistortionStage(3);
        if (kb.digit0Key.wasPressedThisFrame) SetDistortionStage(0);

        // Boss
        if (kb.bKey.wasPressedThisFrame) SetBossPhase(bossPhase + 1);
        if (kb.kKey.wasPressedThisFrame) TriggerBossDefeated();

        // Spells
        Vector3 p = testSpellPoint != null ? testSpellPoint.position : transform.position;
        if (kb.fKey.wasPressedThisFrame) TriggerSpellCast("Fire", p);
        if (kb.iKey.wasPressedThisFrame) TriggerSpellCast("Ice", p);
        if (kb.lKey.wasPressedThisFrame) TriggerSpellCast("Lightning", p);

        // player die
        if (kb.dKey.wasPressedThisFrame) TriggerPlayerDied();

    }
#endif
}
