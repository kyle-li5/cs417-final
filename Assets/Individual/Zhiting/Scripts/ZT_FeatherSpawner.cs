using UnityEngine;

public class ZT_FeatherSpawner : MonoBehaviour
{
    [SerializeField] private ZT_FallingFeather featherPrefab;
    [SerializeField] private int count = 40;

    [Header("Sky area (circle around this object)")]
    [SerializeField] private float skyRadius = 30f;
    [SerializeField] private float minHeight = 15f;
    [SerializeField] private float maxHeight = 35f;

    [Header("Landing")]
    [SerializeField] private float arenaRadius = 20f;
    [SerializeField] private float floorY = 0f;
    [SerializeField] private float voidBottomY = -30f;

    void Start()
    {
        for (int n = 0; n < count; n++)
        {
            ZT_FallingFeather f = Instantiate(featherPrefab, transform);
            f.Init(this, true);
        }
    }
}
