using UnityEngine;

public class ZT_ArenaRingBuilder : MonoBehaviour
{
    [SerializeField] private GameObject[] pieces;
    [SerializeField] private float radius = 20f;
    [SerializeField] private float pieceWidth = 4f;
    [SerializeField] private float height = 0f;

    [Header("Broken look")]
    [SerializeField, Range(0f, 1f)] private float missingChance = 0.2f;
    [SerializeField] private float maxSink = 2f;
    [SerializeField] private float maxTilt = 6f;

    [SerializeField] private float yawOffset = 0f;
    [SerializeField] private int seed = 1;

    [ContextMenu("Build Ring")]
    void Build()
    {
        Clear();
        Random.InitState(seed);

        int count = Mathf.Max(3, Mathf.RoundToInt(2f * Mathf.PI * radius / pieceWidth));

        for (int i = 0; i < count; i++)
        {
            if (Random.value < missingChance) continue;

            float rad = i * Mathf.PI * 2f / count;
            float y = height - Random.Range(0f, maxSink);
            Vector3 pos = transform.position + new Vector3(Mathf.Cos(rad) * radius, y, Mathf.Sin(rad) * radius);

            Vector3 toCenter = transform.position - pos;
            toCenter.y = 0f;
            Quaternion faceCenter = Quaternion.LookRotation(toCenter);
            Quaternion tilt = Quaternion.Euler(Random.Range(-maxTilt, maxTilt), yawOffset, Random.Range(-maxTilt, maxTilt));

            GameObject prefab = pieces[Random.Range(0, pieces.Length)];
            Instantiate(prefab, pos, faceCenter * tilt, transform);
        }
    }

    [ContextMenu("Clear")]
    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}