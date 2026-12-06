using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ZT_SkyRiverLine : MonoBehaviour
{
    [SerializeField] private float length = 200f;
    [SerializeField] private float wave = 15f;
    [SerializeField] private float waves = 2f;
    [SerializeField] private float drop = 0f;
    [SerializeField] private int segments = 100;

    [ContextMenu("Build River")]
    void Build()
    {
        var line = GetComponent<LineRenderer>();
        line.loop = false;
        line.useWorldSpace = false;
        line.positionCount = segments;

        for (int i = 0; i < segments; i++)
        {
            float t = i / (segments - 1f);
            float x = (t - 0.5f) * length;
            float y = Mathf.Sin(t * Mathf.PI * 2f * waves) * wave;
            float z = t * drop;
            line.SetPosition(i, new Vector3(x, y, z));
        }
    }
}