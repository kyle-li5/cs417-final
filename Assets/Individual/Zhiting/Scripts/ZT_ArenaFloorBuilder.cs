using UnityEngine;

public class ZT_ArenaFloorBuilder : MonoBehaviour
{
    [SerializeField] private GameObject[] tiles;
    [SerializeField] private float radius = 18f;
    [SerializeField] private float tileSize = 3f;
    [SerializeField] private float height = 0f;
    [SerializeField, Range(0f, 1f)] private float missingChance = 0.05f;
    [SerializeField] private int seed = 1;

    [ContextMenu("Build Floor")]
    void Build()
    {
        Clear();
        Random.InitState(seed);

        int n = Mathf.CeilToInt(radius / tileSize);

        for (int x = -n; x <= n; x++)
        {
            for (int z = -n; z <= n; z++)
            {
                Vector3 offset = new Vector3(x * tileSize, height, z * tileSize);
                if (new Vector2(offset.x, offset.z).magnitude > radius) continue;
                if (Random.value < missingChance) continue;

                GameObject prefab = tiles[Random.Range(0, tiles.Length)];
                Instantiate(prefab, transform.position + offset, Quaternion.identity, transform);
            }
        }
    }

    [ContextMenu("Clear")]
    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}