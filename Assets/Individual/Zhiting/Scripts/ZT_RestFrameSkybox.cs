using UnityEngine;

public class ZT_RestFrameSkybox : MonoBehaviour
{
    [SerializeField] private Transform xrOrigin;

    private Material sky;

    void Awake()
    {
        if (RenderSettings.skybox == null) return;
        sky = new Material(RenderSettings.skybox);
        RenderSettings.skybox = sky;
    }

    void LateUpdate()
    {
        if (sky == null || xrOrigin == null) return;
        sky.SetFloat("_Rotation", xrOrigin.eulerAngles.y);
    }
}
