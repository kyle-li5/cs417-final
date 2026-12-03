using UnityEngine;

public class ZT_FallingFeather : MonoBehaviour
{
    [SerializeField] private float fallSpeed = 0.6f;
    [SerializeField] private float swayAmount = 0.5f;
    [SerializeField] private float swaySpeed = 1f;

    private ZT_FeatherSpawner spawner;
    private float phase;

    //frozen status
    private float swayTime;

    // shockwave
    private Vector3 pushVelocity;


    void Start()
    {
        spawner = GetComponentInParent<ZT_FeatherSpawner>();
        phase = Random.Range(0f, 100f);
        fallSpeed *= Random.Range(0.7f, 1.3f);
    }

    void Update()
    {
        if (spawner == null || spawner.IsFrozen) return;

        Vector3 p = transform.position;

        p.y -= fallSpeed * Time.deltaTime;

        swayTime += Time.deltaTime;
        float t = swayTime * swaySpeed + phase;
        p.x += Mathf.Sin(t) * swayAmount * Time.deltaTime;

        p += pushVelocity * Time.deltaTime;
        pushVelocity *= 1f - 2f * Time.deltaTime;

        transform.position = p;
        transform.rotation = Quaternion.Euler(Mathf.Sin(t) * 30f, 0f, Mathf.Cos(t) * 30f);

        if (p.y < spawner.BottomY)
        {
            Vector2 c = Random.insideUnitCircle * spawner.AreaRadius;
            Vector3 center = spawner.transform.position;
            transform.position = center + new Vector3(c.x, spawner.TopY, c.y);
        }
    }

    public void Push(Vector3 velocity)
    {
        pushVelocity += velocity;
    }
}