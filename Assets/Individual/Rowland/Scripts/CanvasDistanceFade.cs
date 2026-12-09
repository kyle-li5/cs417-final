using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class CanvasDistanceFade : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty to automatically use Main Camera")]
    [SerializeField] private Transform target;

    [Header("Fade Distances (in meters/units)")]
    [Tooltip("Distance at which the UI is 100% visible")]
    [SerializeField] private float fullVisibleDistance = 3f;

    [Tooltip("Distance at which the UI is completely invisible")]
    [SerializeField] private float invisibleDistance = 8f;

    [Header("Optimization")]
    [Tooltip("Disable canvas raycasts when completely invisible")]
    [SerializeField] private bool disableInteractionWhenHidden = true;

    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();

        // Default to the Main Camera if no target (like a Player or XR Origin) is assigned
        if (target == null && Camera.main != null)
        {
            target = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (target == null) return;

        float distance = Vector3.Distance(transform.position, target.position);

        // InverseLerp calculates a 0-to-1 percentage between two values.
        // Putting invisibleDistance first makes alpha = 1 when close, and 0 when far.
        float alpha = Mathf.InverseLerp(invisibleDistance, fullVisibleDistance, distance);

        _canvasGroup.alpha = alpha;

        if (disableInteractionWhenHidden)
        {
            bool isVisible = alpha > 0.01f;
            _canvasGroup.interactable = isVisible;
            _canvasGroup.blocksRaycasts = isVisible;
        }
    }
}
