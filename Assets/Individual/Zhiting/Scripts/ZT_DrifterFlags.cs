using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ZT_PathDrifter))]
public class ZT_DrifterFlags : MonoBehaviour
{
    [Header("Flags")]
    [SerializeField] private bool closingIn;
    [SerializeField] private bool frozen;
    [SerializeField] private bool fleeingLight;
    [SerializeField] private bool scattered;

    [SerializeField] private float freezeDuration = 3f;
    [SerializeField] private float fleeDuration = 5f;


    [Header("Cue: swell")]
    [SerializeField] private float swellAmount = 0.25f;
    [SerializeField] private float cueDuration = 1.2f;

    private ZT_PathDrifter drifter;
    private Vector3 baseScale;
    private float freezeTimer, fleeTimer;
    private Coroutine cueRunning;

    void Awake()
    {
        drifter = GetComponent<ZT_PathDrifter>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env == null) return;
        env.BossPhaseChanged += OnBossPhase;
        env.SpellCast += OnSpell;
        env.BossDefeated += OnBossDefeated;
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env == null) return;
        env.BossPhaseChanged -= OnBossPhase;
        env.SpellCast -= OnSpell;
        env.BossDefeated -= OnBossDefeated;
    }

    void OnBossPhase(int phase)
    {
        if(phase > 0 && !closingIn) 
        {
            closingIn = true; Cue(); 
        }
    }

    void OnSpell(string type, Vector3 pos)
    {
        if (type == "Ice") freezeTimer = freezeDuration;
        if (type == "Fireball") fleeTimer = fleeDuration;
    }

    void OnBossDefeated()
    {
        if (!scattered)
        {
            scattered = true;
            Cue();
        }
    }

    void Update()
    {
        if (freezeTimer > 0f) freezeTimer -= Time.deltaTime;
        if (fleeTimer > 0f) fleeTimer -= Time.deltaTime;

        bool nowFrozen = freezeTimer > 0f;
        if (nowFrozen && !frozen) Cue();
        frozen = nowFrozen;

        bool nowFleeing = fleeTimer > 0f;
        if (nowFleeing && !fleeingLight) Cue();
        fleeingLight = nowFleeing;

        drifter.SetFrozen(frozen);
        ApplyPath();
    }

    void ApplyPath()
    {
        float radius = 1f, speed = 1f, height = 0f;

        if (closingIn) radius = 0.6f;
        if (fleeingLight) speed = -2f;
        if (scattered)
        {
            radius = 3f;
            speed = 4f;
        }

        drifter.SetTargets(radius, speed, height);
    }

    //swell
    void Cue()
    {
        if (cueRunning != null) StopCoroutine(cueRunning);
        cueRunning = StartCoroutine(CueRoutine());
    }

    IEnumerator CueRoutine()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / cueDuration;
            float pulse = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            transform.localScale = baseScale * (1f + pulse * swellAmount);
            yield return null;
        }

        transform.localScale = baseScale;
        cueRunning = null;
    }

}
