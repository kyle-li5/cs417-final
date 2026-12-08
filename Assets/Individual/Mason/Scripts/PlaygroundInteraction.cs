using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

namespace Mason
{
    /// <summary>
    /// Place on an interactable pedestal/portal. Move within range and press the configured
    /// controller action (or E on a keyboard). For Exit, the first press shows the
    /// progress summary and the second press loads the boss scene.
    /// </summary>
    public class PlaygroundInteraction : MonoBehaviour
    {
        public enum InteractionType { RestartPlayground, ExitToBoss }

        [Header("Interaction")]
        [SerializeField] private InteractionType interactionType;
        [SerializeField] private InputActionProperty interactAction;
        [SerializeField] private float interactionDistance = 1.8f;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private bool keyboardEEnabled = true;

        [Header("Scene Setup")]
        [SerializeField] private TutorialManager tutorialManager;
        [SerializeField] private string bossSceneName = "BossArena";

        [Header("One 3D TextMeshPro Display")]
        [Tooltip("Drag one 3D Text - TextMeshPro object here (not a Canvas).")]
        [SerializeField] private TMP_Text displayText;

        private Transform viewer;
        private bool showingSummary;

        private void OnEnable()
        {
            interactAction.action?.Enable();
        }

        private void OnDisable()
        {
            interactAction.action?.Disable();
            showingSummary = false;
            if (displayText != null) displayText.text = "";
        }

        private void Start()
        {
            if (tutorialManager == null)
                tutorialManager = FindAnyObjectByType<TutorialManager>();
            XROrigin origin = FindAnyObjectByType<XROrigin>();
            viewer = origin != null && origin.Camera != null
                ? origin.Camera.transform
                : (Camera.main != null ? Camera.main.transform : null);
            if (displayText != null) displayText.text = "";
        }

        private void Update()
        {
            if (viewer == null)
            {
                if (Camera.main != null) viewer = Camera.main.transform;
                else return;
            }

            Transform point = interactionPoint != null ? interactionPoint : transform;
            bool inRange = Vector3.Distance(viewer.position, point.position) <= interactionDistance;

            RefreshDisplay(inRange);

            if (!inRange) return;
            bool pressed = interactAction.action?.WasPressedThisFrame() == true ||
                (keyboardEEnabled && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
            if (pressed) Interact();
        }

        private void RefreshDisplay(bool inRange)
        {
            if (displayText == null) return;

            if (interactionType == InteractionType.RestartPlayground)
            {
                displayText.text = inRange ? "Press INTERACT (E) to restart training" : "";
                return;
            }

            bool complete = tutorialManager == null || tutorialManager.TrainingComplete;
            if (!complete)
            {
                displayText.text = "";
                return;
            }

            if (showingSummary)
            {
                int count = tutorialManager != null ? tutorialManager.CompletedChallenges : 3;
                displayText.text = $"TRAINING COMPLETE: {count}/3\n" +
                    "Fireball target: DONE\nTeleport platform: DONE\nShockwave dummy: DONE\n" +
                    "Carry forward: all 3 spells.\nReset: training target progress.\n" +
                    "Press INTERACT (E) again to enter the boss arena.";
            }
            else
            {
                displayText.text = inRange ? "Press INTERACT (E) to view training summary" : "Training complete! Approach the portal.";
            }
        }

        // Public method also supports a Unity UI Button OnClick and XR interaction event.
        public void Interact()
        {
            if (interactionType == InteractionType.RestartPlayground)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }

            if (tutorialManager != null && !tutorialManager.TrainingComplete)
            {
                tutorialManager.ShowHint("Complete all three training challenges before leaving.");
                return;
            }

            if (!showingSummary)
            {
                showingSummary = true;
                RefreshDisplay(true);
                return;
            }

            if (string.IsNullOrWhiteSpace(bossSceneName))
            {
                Debug.LogError("PlaygroundInteraction: set Boss Scene Name in Inspector.");
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(bossSceneName))
            {
                Debug.LogError($"PlaygroundInteraction: scene '{bossSceneName}' is not in the Build Profiles scene list.");
                return;
            }
            SceneManager.LoadScene(bossSceneName);
        }
    }
}
