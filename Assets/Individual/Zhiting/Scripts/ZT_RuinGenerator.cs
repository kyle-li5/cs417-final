using UnityEngine;

public class ZT_RuinGenerator : MonoBehaviour
{
    [SerializeField] private GameObject[] patches;
    [SerializeField] private int sectors = 8;
    [SerializeField] private float minRange = 30f;
    [SerializeField] private float maxRange = 80f;
    [SerializeField] private float minHeight = -5f;
    [SerializeField] private float maxHeight = 50f;
    [SerializeField, Range(0f, 1f)] private float fillChance = 0.75f;

    void Start()
    {
        if (patches.Length == 0) return;
        float step = 360f / sectors;
        for (int s=0; s<sectors; s++)
        {
            if (Random.value > fillChance) continue;

            GameObject patch = patches[Random.Range(0, patches.Length)];

            float rad = s * step * Mathf.Deg2Rad;
            float r = Random.Range(minRange, maxRange);
            float y = Random.Range(minHeight, maxHeight);
            Vector3 pos = transform.position + new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
            Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 36f), 0f);
            Instantiate(patch, pos, rot, transform);
        }
    }
}
