using UnityEngine;
using System.Collections;

public class ZT_FeatherSpawner : MonoBehaviour
{
    [SerializeField] private GameObject featherPrefab;
    [SerializeField] private int count = 20;
    [SerializeField] private float areaRadius = 30f;
    [SerializeField] private float bottomY = 0f;
    [SerializeField] private float topY = 60f;

    [Header("Intermittent")]
    [SerializeField] private float minInterval = 8f;
    [SerializeField] private float maxInterval = 20f;
    [SerializeField] private int minBurst = 3;
    [SerializeField] private int maxBurst = 6;
    [SerializeField] private int maxFeathers = 80;

    public float AreaRadius => areaRadius;
    public float BottomY => bottomY;
    public float TopY => topY;

    //frozen effect
    private float frozenUntil = 0f;
    public bool IsFrozen => Time.time < frozenUntil;

    void Start()
    {
        for (int n = 0; n < count; n++)
            SpawnFeather(Random.Range(bottomY, topY));

        StartCoroutine(SpawnOverTime());
    }

    void SpawnFeather(float y)
    {
        Vector2 c = Random.insideUnitCircle * areaRadius;
        Vector3 pos = transform.position + new Vector3(c.x, y, c.y);
        Instantiate(featherPrefab, pos, Quaternion.identity, transform);
    }

    IEnumerator SpawnOverTime()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));

            int burst = Random.Range(minBurst, maxBurst + 1);
            for (int i = 0; i < burst; i++)
            {
                if (transform.childCount >= maxFeathers) break;
                SpawnFeather(topY);
            }
        }
    }

    public void FreezeAll(float seconds)
    {
        frozenUntil = Time.time + seconds;
    }

    public void PushhAll(float strength)
    {
        foreach(ZT_FallingFeather f in GetComponentsInChildren<ZT_FallingFeather>())
        {
            Vector3 dir = f.transform.position - transform.position;
            dir.y = 0f;
            f.Push(dir.normalized * strength);
        }
    }

    public void PushAround(Vector3 center, float radius, float strength)
    {
        foreach (ZT_FallingFeather f in GetComponentsInChildren<ZT_FallingFeather>())
        {
            Vector3 dir = f.transform.position - center;
            dir.y = 0f;
            float dist = dir.magnitude;
            if (dist > radius) continue;

            float falloff = 1f - dist / radius;
            f.Push(dir.normalized * strength * falloff);
        }
    }
}