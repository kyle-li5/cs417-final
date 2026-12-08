using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;

namespace Mason
{
    public class PlaygroundSecret : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private InputActionProperty interactAction;
        [SerializeField, Min(0.1f)] private float interactionDistance = 1.4f;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private bool keyboardEEnabled = true;

        [Header("Secret Reveal")]
        [Tooltip("A hidden GameObject, such as a glowing spellbook or bonus statue. It is hidden on Start and revealed on interaction.")]
        [SerializeField] private GameObject hiddenReward;
        [SerializeField] private AudioClip revealSound;
        [SerializeField, Range(0f, 1f)] private float revealVolume = 0.8f;

        [Header("Optional 3D TextMeshPro")]
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private string discoveryHint = "Something feels strange here... Press INTERACT (E)";
        [SerializeField] private string discoveredText = "SECRET DISCOVERED!";

        private Transform viewer;
        private bool discovered;
        private bool ownsAction;

        private void OnEnable()
        {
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

            // Keep the secret concealed until the player actually discovers it.
            if (hiddenReward != null)
                hiddenReward.SetActive(false);
            UpdateHint(false);
        }

        private void Update()
        {
            if (viewer == null && Camera.main != null)
                viewer = Camera.main.transform;
            if (viewer == null) return;

            Vector3 target = interactionPoint != null ? interactionPoint.position : transform.position;
            bool nearby = Vector3.Distance(viewer.position, target) <= interactionDistance;
            UpdateHint(nearby);

            if (!nearby || discovered) return;
            bool pressed = (interactAction.action != null && interactAction.action.WasPressedThisFrame())
                || (keyboardEEnabled && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
            if (pressed) RevealSecret();
        }

        public void RevealSecret()
        {
            if (discovered) return;
            discovered = true;

            if (hiddenReward != null)
                hiddenReward.SetActive(true);

            if (revealSound != null)
                AudioSource.PlayClipAtPoint(revealSound, transform.position, revealVolume);

            Debug.Log("PlaygroundSecret: Hidden secret discovered and reward revealed.");
            UpdateHint(true);
        }

        private void UpdateHint(bool nearby)
        {
            if (hintText == null) return;
            hintText.text = discovered ? discoveredText : nearby ? discoveryHint : "";
        }
    }
}
