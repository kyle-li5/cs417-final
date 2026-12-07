using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;

namespace Mason
{
    public class PlaygroundQuit : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private InputActionProperty interactAction;
        [SerializeField, Min(0.1f)] private float interactionDistance = 1.8f;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private bool keyboardEEnabled = true;

        [Header("Optional 3D TextMeshPro")]
        [SerializeField] private TMP_Text displayText;

        private Transform viewer;
        private bool ownsAction;

        private void OnEnable()
        {
            // Never disable a shared action on this component's behalf.
            if (interactAction.action != null && !interactAction.action.enabled)
            {
                interactAction.action.Enable();
                ownsAction = true;
            }
        }

        private void OnDisable()
        {
            if (ownsAction && interactAction.action != null)
                interactAction.action.Disable();
            ownsAction = false;
        }

        private void Start()
        {
            XROrigin xrOrigin = FindAnyObjectByType<XROrigin>();
            viewer = xrOrigin != null && xrOrigin.Camera != null
                ? xrOrigin.Camera.transform
                : Camera.main != null ? Camera.main.transform : null;
        }

        private void Update()
        {
            if (viewer == null && Camera.main != null)
                viewer = Camera.main.transform;
            if (viewer == null) return;

            Vector3 target = interactionPoint != null ? interactionPoint.position : transform.position;
            bool nearby = Vector3.Distance(viewer.position, target) <= interactionDistance;
            if (displayText != null)
                displayText.text = nearby ? "Press INTERACT (E) to quit" : "QUIT";

            if (!nearby) return;
            bool pressed = (interactAction.action != null && interactAction.action.WasPressedThisFrame())
                || (keyboardEEnabled && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
            if (pressed) QuitGame();
        }

        public void QuitGame()
        {
            Debug.Log("PlaygroundQuit: Quit requested.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
