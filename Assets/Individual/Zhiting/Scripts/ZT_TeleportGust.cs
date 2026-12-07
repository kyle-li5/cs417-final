using System.Collections;
using UnityEngine;

public class ZT_TeleportGust : MonoBehaviour
{
    [SerializeField] private ZT_FeatherSpawner spawner;
    [SerializeField] private string teleportSpell = "Teleport";
    [SerializeField] private float radius = 4f;
    [SerializeField] private float strength = 6f;
    [SerializeField] private float delay = 0.2f;

    private ZT_EnvironmentManager env;

    void OnEnable()
    {
        env = ZT_EnvironmentManager.Instance;
        if (env != null) env.SpellCast += OnSpell;
    }

    void OnDisable()
    {
        if (env != null) env.SpellCast -= OnSpell;
    }

    void OnSpell(string type, Vector3 position)
    {
        if (type != teleportSpell) return;
        StartCoroutine(Gust());
    }

    IEnumerator Gust()
    {
        yield return new WaitForSeconds(delay);
        spawner.PushAround(Camera.main.transform.position, radius, strength);
    }
}