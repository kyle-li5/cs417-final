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
    public event Action BossEnraged;
    public event Action<float> BossHealthChanged;
    public float BossHealth { get; private set; } = 1f;


    //player status
    public event Action<bool> PlayerLowHealthChanged;
    private bool playerLowHealth;

    [Header("Testing")]
    [SerializeField] private Transform testSpellPoint;


    [Header("Entry")]
    [SerializeField] private float entryDelay = 1f;

    [Header("Long-term progress")]
    [SerializeField] private float[] thresholds = { 0.3f, 0.6f };
    [SerializeField, Range(0f, 1f)] private float testBestProgress = 0f;
    public int MaxStage => thresholds.Length + 1;
    private static int lastShownStage = 0;
    private static float bestProgress;
    public int TargetStage { get; private set; }

    // play death
    public event Action PlayerDied;


    private static float playTime;
    public float PlayTime => playTime;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Env] Duplicate EnvironmentManager, destroying this one.");
            Destroy(this);
            return;
        }
        Instance = this;
        TargetStage = StageFromProgress(Mathf.Max(bestProgress, testBestProgress));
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

    public void TriggerBossEnraged()
    {
        BossEnraged?.Invoke();
    }

    public void SetPlayerLowHealth(bool low)
    {
        if (playerLowHealth == low) return;
        playerLowHealth = low;
        PlayerLowHealthChanged?.Invoke(low);
    }

    public void ReportBossHealth(float current, float max)
    {
        BossHealth = Mathf.Clamp01(current / max);
        Debug.Log($"[Env] Boss health -> {BossHealth:0.00}");
        BossHealthChanged?.Invoke(BossHealth);
        bestProgress = Mathf.Max(bestProgress, 1f - BossHealth);
    }

    void Update()
    {
        playTime += Time.deltaTime;
#if UNITY_EDITOR
        HandleTestKeys();
#endif
    }

#if UNITY_EDITOR
    void HandleTestKeys()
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
        if (kb.eKey.wasPressedThisFrame) TriggerBossEnraged();
        if (kb.jKey.wasPressedThisFrame) ReportBossHealth(BossHealth - 0.1f, 1f);

        // Spells
        Vector3 p = testSpellPoint != null ? testSpellPoint.position : transform.position;
        if (kb.fKey.wasPressedThisFrame) TriggerSpellCast("Fireball", p);
        if (kb.iKey.wasPressedThisFrame) TriggerSpellCast("Ice", p);
        if (kb.lKey.wasPressedThisFrame) TriggerSpellCast("Shockwave", p);
        if (kb.gKey.wasPressedThisFrame) TriggerSpellCast("Teleport", p);

        // player
        if (kb.dKey.wasPressedThisFrame) TriggerPlayerDied();
        if (kb.hKey.wasPressedThisFrame) SetPlayerLowHealth(!playerLowHealth);
        if (kb.tKey.wasPressedThisFrame) playTime += 120f;
    }
#endif


}
