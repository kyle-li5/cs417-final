using UnityEngine;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort; // Remove .Locomotion.Comfort if using XRI 2.x

public class VRComfortSettings : MonoBehaviour
{
    [Header("UI Sliders")]
    [SerializeField] private Slider heightOffsetSlider;
    [SerializeField] private Slider vignetteApertureSlider;
    [SerializeField] private Slider vignetteFeatheringSlider;

    private XROrigin xrOrigin;
    private TunnelingVignetteController vignetteController;

    private void Awake()
    {
        CacheReferences();
    }

    private void OnEnable()
    {
        // Re-check references in case the Canvas started disabled before XR Origin spawned
        CacheReferences();

        SyncAndBindHeightSlider();
        SyncAndBindVignetteSliders();
    }

    private void OnDisable()
    {
        // Unbind listeners when disabled to prevent duplicate events on re-enable
        if (heightOffsetSlider != null)
            heightOffsetSlider.onValueChanged.RemoveListener(SetCameraHeightOffset);

        if (vignetteApertureSlider != null)
            vignetteApertureSlider.onValueChanged.RemoveListener(SetVignetteAperture);

        if (vignetteFeatheringSlider != null)
            vignetteFeatheringSlider.onValueChanged.RemoveListener(SetVignetteFeathering);
    }

    private void CacheReferences()
    {
        if (xrOrigin == null)
        {
            xrOrigin = FindFirstObjectByType<XROrigin>();
        }

        if (vignetteController == null)
        {
            if (xrOrigin != null && xrOrigin.Camera != null)
            {
                vignetteController = xrOrigin.Camera.GetComponentInChildren<TunnelingVignetteController>(true);
            }

            if (vignetteController == null)
            {
                vignetteController = FindFirstObjectByType<TunnelingVignetteController>();
            }
        }
    }

    private void SyncAndBindHeightSlider()
    {
        if (heightOffsetSlider == null) return;

        if (xrOrigin == null)
        {
            Debug.LogWarning("VRComfortSettings: No XROrigin found in the scene.");
            return;
        }

        heightOffsetSlider.SetValueWithoutNotify(xrOrigin.CameraYOffset);
        heightOffsetSlider.onValueChanged.AddListener(SetCameraHeightOffset);
    }

    private void SyncAndBindVignetteSliders()
    {
        if (vignetteController == null)
        {
            Debug.LogWarning("VRComfortSettings: No TunnelingVignetteController found in the scene.");
            return;
        }

        if (vignetteApertureSlider != null)
        {
            vignetteApertureSlider.minValue = 0.2f;
            vignetteApertureSlider.maxValue = 1.0f;
            vignetteApertureSlider.SetValueWithoutNotify(vignetteController.defaultParameters.apertureSize);
            vignetteApertureSlider.onValueChanged.AddListener(SetVignetteAperture);
        }

        if (vignetteFeatheringSlider != null)
        {
            vignetteFeatheringSlider.minValue = 0f;
            vignetteFeatheringSlider.maxValue = 1f;
            vignetteFeatheringSlider.SetValueWithoutNotify(vignetteController.defaultParameters.featheringEffect);
            vignetteFeatheringSlider.onValueChanged.AddListener(SetVignetteFeathering);
        }
    }

    public void SetCameraHeightOffset(float offset)
    {
        if (xrOrigin != null)
        {
            xrOrigin.CameraYOffset = offset;
        }
    }

    public void SetVignetteAperture(float size)
    {
        if (vignetteController != null)
        {
            vignetteController.defaultParameters.apertureSize = size;
        }
    }

    public void SetVignetteFeathering(float feathering)
    {
        if (vignetteController != null)
        {
            vignetteController.defaultParameters.featheringEffect = feathering;
        }
    }
}
