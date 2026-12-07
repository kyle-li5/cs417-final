using UnityEngine;

public class ZT_ProximityCue : MonoBehaviour
{
    [SerializeField] private AudioSource cue;
    [SerializeField] private float radius = 3f;

    private Transform player;
    private bool inside;

    void Start()
    {
        player = Camera.main.transform;
    }

    void Update()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        bool nowInside = offset.magnitude < radius;

        if (nowInside && !inside) cue.Play();
        if (!nowInside && inside) cue.Stop();
        inside = nowInside;
    }
}