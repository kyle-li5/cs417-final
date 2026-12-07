using UnityEngine;

public class ZT_TextReveal : MonoBehaviour
{
    [SerializeField] private GameObject[] memories;
    [SerializeField] private float secondsPerMemory = 360f;
    private static float forgotten = 1f;

    private ZT_EnvironmentManager env;
    private int shown;

    void Start()
    {
        env = ZT_EnvironmentManager.Instance;
    }

    void Update()
    {
        if (env == null) return;

        forgotten += Time.deltaTime / secondsPerMemory;

        int count = Mathf.Min(Mathf.FloorToInt(forgotten), memories.Length);
        while (shown < count)
        {
            memories[shown].SetActive(true);
            shown++;
        }
    }


}