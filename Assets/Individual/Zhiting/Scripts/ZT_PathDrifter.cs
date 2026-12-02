using UnityEngine;

public class ZT_PathDrifter : MonoBehaviour
{
    [SerializeField] private Transform center;
    [SerializeField] private float radius = 60f;
    [SerializeField] private float height = 20f;
    [SerializeField] private float waveHeight = 5f;
    [SerializeField] private int waves = 3;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float startAngle = 0f;

    private float angle;

    private bool frozen;

    [Header("Path change (set by flags)")]
    [SerializeField] private float changeSmoothing = 1.5f;

    private float targetRadiusScale = 1f, targetSpeedScale = 1f, targetHeightOffset = 0f;
    private float radiusScale = 1f, speedScale = 1f, heightOffset = 0f;

    void Start()
    {
        angle = startAngle;
        transform.position = PointOnPath(angle);
    }

    public void SetTargets (float radius, float speed, float height)
    {
        targetRadiusScale = radius;
        targetSpeedScale = speed;
        targetHeightOffset = height;
    }

    public void SetFrozen (bool value)
    {
        frozen = value;
    }

    void Update()
    {
        if (frozen) return;
        float k = changeSmoothing * Time.deltaTime;
        radiusScale = Mathf.Lerp(radiusScale, targetRadiusScale, k);
        speedScale = Mathf.Lerp(speedScale, targetSpeedScale, k);
        heightOffset = Mathf.Lerp(heightOffset, targetHeightOffset, k);
        
        angle += speed * speedScale * Time.deltaTime;

        Vector3 newPos = PointOnPath(angle);

        Vector3 dir = newPos - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);

        transform.position = newPos;
    }

    Vector3 PointOnPath(float a)
    {
        float rad = a * Mathf.Deg2Rad;
        float y = height + heightOffset + Mathf.Sin(rad * waves) * waveHeight;
        Vector3 c = center != null ? center.position : Vector3.zero;
        return c + new Vector3(Mathf.Cos(rad) * radius * radiusScale, y, Mathf.Sin(rad) * radius * radiusScale);
    }
}
