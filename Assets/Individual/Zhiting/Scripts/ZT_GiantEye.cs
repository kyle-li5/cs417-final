using UnityEngine;
using UnityEngine.Rendering;

public class ZT_GiantEye : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private GameObject visual;
    [SerializeField] private Transform eyeball;
    [SerializeField] private Renderer eyeRenderer;
    [SerializeField] private AudioSource appearSound;

    [Header("Appear")]
    [SerializeField] private float appearAtHealth = 0.4f;

    [Header("Expression (boss health)")]
    [SerializeField] private Material goldMaterial;
    [SerializeField] private Material redMaterial;
    [SerializeField] private float goldAtHealth = 0.25f;
    [SerializeField] private float redAtHealth = 0.1f;

    [Header("Tracking")]
    [SerializeField] private float gazeAngle = 10f;
    [SerializeField] private float turnSpeed = 1.5f;
    [SerializeField] private float faceAngle = 5f;

    [Header("Stare back")]
    [SerializeField] private float stareDelay = 1f;
    [SerializeField] private AudioSource tinnitus;
    [SerializeField] private Volume dizzyVolume;
    [SerializeField] private float effectInSpeed = 0.5f;
    [SerializeField] private float effectOutSpeed = 0.3f;

    [Header("Secret")]
    [SerializeField] private float secretTime = 5f;
    [SerializeField] private GameObject secret;

    private ZT_EnvironmentManager env;
    private Transform player;
    private Quaternion restRotation;
    private Quaternion lookRotation;
    private bool appeared;
    private float stareTimer;
    private bool staringBack;
    private bool secretRevealed;
    private bool defeated;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.BossHealthChanged += OnBossHealth;
        if (env != null) env.BossDefeated += OnBossDefeated;
    }

    void OnDisable()
    {
        if (env != null) env.BossHealthChanged -= OnBossHealth;
        if (env != null) env.BossDefeated -= OnBossDefeated;
    }

    void Start()
    {
        player = Camera.main.transform;
        restRotation = eyeball.rotation;
        lookRotation = eyeball.rotation;
        visual.SetActive(false);
        dizzyVolume.weight = 0f;
        tinnitus.volume = 0f;
        tinnitus.Play();
        secret.SetActive(false);
    }

    void OnBossHealth(float health)
    {
        if (!defeated && !appeared && health <= appearAtHealth)
        {
            appeared = true;
            visual.SetActive(true);
            appearSound.Play();
        }

        if (health <= redAtHealth) eyeRenderer.sharedMaterial = redMaterial;
        else if (health <= goldAtHealth) eyeRenderer.sharedMaterial = goldMaterial;
    }

    void Update()
    {
        if (!appeared) return;


        Vector3 toEye = eyeball.position - player.position;
        bool looking = Vector3.Angle(player.forward, toEye) < gazeAngle;


        Quaternion towardPlayer = Quaternion.LookRotation(-toEye);
        Quaternion target = looking ? towardPlayer : restRotation;
        lookRotation = Quaternion.Slerp(lookRotation, target, turnSpeed * Time.deltaTime);
        eyeball.rotation = lookRotation;


        bool facing = Quaternion.Angle(lookRotation, towardPlayer) < faceAngle;
        stareTimer = (looking && facing) ? stareTimer + Time.deltaTime : 0f;
        staringBack = stareTimer >= stareDelay;

        if (!secretRevealed && stareTimer >= secretTime)
        {
            secretRevealed = true;
            secret.SetActive(true);
        }


        float goal = staringBack ? 1f : 0f;
        float speed = staringBack ? effectInSpeed : effectOutSpeed;
        dizzyVolume.weight = Mathf.MoveTowards(dizzyVolume.weight, goal, speed * Time.deltaTime);
        tinnitus.volume = dizzyVolume.weight;
    }

    void OnBossDefeated()
    {
        defeated = true;
        appeared = false;
        visual.SetActive(false);
        dizzyVolume.weight = 0f;
        tinnitus.volume = 0f;
    }
}