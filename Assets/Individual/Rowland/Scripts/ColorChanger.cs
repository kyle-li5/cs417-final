using UnityEngine;

public class ColorChanger : MonoBehaviour
{
    [Header("Base Color")]
    [SerializeField] private Color objectColor = Color.white;

    [Header("Emission")]
    [SerializeField] private bool enableEmission = false;
    [ColorUsage(true, true)]
    [SerializeField] private Color emissionColor = Color.black;

    private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor"); // URP
    private static readonly int MainColorID = Shader.PropertyToID("_Color");     // Built-in
    private static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock _propBlock;

    private void OnValidate()
    {
        ApplyColor();
    }

    private void Start()
    {
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (!TryGetComponent<Renderer>(out var meshRenderer) || meshRenderer.sharedMaterial == null)
            return;

        // Initialize the property block if needed
        _propBlock ??= new MaterialPropertyBlock();

        // Pull any existing overrides on this renderer so we don't wipe them out
        meshRenderer.GetPropertyBlock(_propBlock);

        // 1. Set Base Color on the block
        if (meshRenderer.sharedMaterial.HasProperty(BaseColorID))
            _propBlock.SetColor(BaseColorID, objectColor);
        else if (meshRenderer.sharedMaterial.HasProperty(MainColorID))
            _propBlock.SetColor(MainColorID, objectColor);

        // 2. Set Emission on the block
        // Note: Enable Emission on your base Material asset once so the shader variant compiles
        _propBlock.SetColor(EmissionColorID, enableEmission ? emissionColor : Color.black);

        // Apply the block exclusively to this single renderer
        meshRenderer.SetPropertyBlock(_propBlock);
    }
}
