using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Mason
{
    // Keeps all spells unlocked. Only the training stations are revealed sequentially.
    public class TutorialManager : MonoBehaviour
    {
        [Header("Training Stations")]
        [SerializeField] private GameObject fireballStation;
        [SerializeField] private GameObject teleportStation;
        [SerializeField] private GameObject shockwaveStation;

        [Header("World-Space Text (TextMeshPro)")]
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text feedbackText;

        [Header("First-Time Tutorial Popups (separate world-space objects)")]
        [SerializeField] private GameObject drawingPopup;
        [SerializeField] private GameObject launchingPopup;
        [SerializeField] private GameObject fireballPopup;
        [SerializeField] private GameObject teleportPopup;
        [SerializeField] private GameObject shockwavePopup;

        [Header("Completion Reward and Exit")]
        [Tooltip("Assign a trophy prefab to instantiate once when the third challenge is completed.")]
        [SerializeField] private GameObject achievementTrophyPrefab;
        [Tooltip("Place this empty transform at the trophy pedestal.")]
        [SerializeField] private Transform trophySpawnPoint;
        [Tooltip("The exit portal root. Hidden until all three challenges are finished.")]
        [SerializeField] private GameObject exitPortal;
        [Tooltip("Optional first-time text next to the newly opened exit.")]
        [SerializeField] private GameObject exitPopup;

        private GameObject spawnedTrophy;
        public bool TrainingComplete => stage == 3;
        public int CompletedChallenges => stage;

        [Header("Gesture Drawing (optional, enables launch popup)")]
        [SerializeField] private GestureDrawer gestureDrawer;

        [Header("Error Catching")]
        [SerializeField] private GestureRecognizer gestureRecognizer;
        [SerializeField, Min(0.2f)] private float errorMessageDuration = 4f;

        private Coroutine errorDisplay;

        private int stage; // 0 fireball, 1 teleport, 2 shockwave, 3 complete
        private bool hasFinishedFirstDrawing;

        private void OnEnable()
        {
            if (gestureDrawer == null) gestureDrawer = FindAnyObjectByType<GestureDrawer>();
            if (gestureRecognizer == null) gestureRecognizer = FindAnyObjectByType<GestureRecognizer>();
            if (gestureDrawer != null) gestureDrawer.GestureCompleted += OnGestureCompleted;
            if (gestureRecognizer != null)
            {
                gestureRecognizer.GestureRejected += OnGestureRejected;
                gestureRecognizer.SpellRecognized += OnSpellRecognized;
            }
        }

        private void OnDisable()
        {
            if (gestureDrawer != null) gestureDrawer.GestureCompleted -= OnGestureCompleted;
            if (gestureRecognizer != null)
            {
                gestureRecognizer.GestureRejected -= OnGestureRejected;
                gestureRecognizer.SpellRecognized -= OnSpellRecognized;
            }
        }

        private void Start()
        {
            stage = 0;
            hasFinishedFirstDrawing = false;
            if (fireballStation != null) fireballStation.SetActive(true);
            if (teleportStation != null) teleportStation.SetActive(false);
            if (shockwaveStation != null) shockwaveStation.SetActive(false);
            SetPopup(drawingPopup, true);
            SetPopup(launchingPopup, false);
            SetPopup(fireballPopup, true);
            SetPopup(teleportPopup, false);
            SetPopup(shockwavePopup, false);
            if (feedbackText != null) feedbackText.text = "";
            if (exitPortal != null) exitPortal.SetActive(false);
            SetPopup(exitPopup, false);
            RefreshUI();
        }

        private void OnGestureCompleted(List<Vector3> points, Vector3 origin,
            Vector3 forward, Vector3 right, Vector3 start)
        {
            if (hasFinishedFirstDrawing) return;
            hasFinishedFirstDrawing = true;
            SetPopup(drawingPopup, false);
            if (stage == 0) SetPopup(launchingPopup, true);
        }

        // Error #1: a completed gesture does not match any spell.
        private void OnGestureRejected()
        {
            ShowError("Unknown symbol! Try Fireball: UP then RIGHT; Teleport: RIGHT then DOWN; or Shockwave: UP then DOWN-RIGHT.");
        }

        // Error #3: a player correctly casts a spell for a station not yet available.
        // The spell itself remains unlocked and can still be used.
        private void OnSpellRecognized(string spellName)
        {
            if (stage == 0 &&
                (string.Equals(spellName, "Teleport", System.StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(spellName, "Shockwave", System.StringComparison.OrdinalIgnoreCase)))
                ShowError("That practice station is locked. Hit the orange FIREBALL target first; all spells are still castable.");
            else if (stage == 1 &&
                string.Equals(spellName, "Shockwave", System.StringComparison.OrdinalIgnoreCase))
                ShowError("Shockwave practice is locked. TELEPORT onto the cyan platform first.");
        }

        // Error #2: an orb with the wrong spell touches the currently active target.
        public void ReportWrongSpell(string expectedSpell)
        {
            if (stage >= 3) return;
            ShowError($"Wrong spell for this target! Use {expectedSpell} to complete the current challenge.");
        }

        private void ShowError(string message)
        {
            if (errorDisplay != null) StopCoroutine(errorDisplay);
            Announce(message);
            errorDisplay = StartCoroutine(ClearErrorAfterDelay());
        }

        private IEnumerator ClearErrorAfterDelay()
        {
            yield return new WaitForSeconds(errorMessageDuration);
            if (feedbackText != null) feedbackText.text = "";
            errorDisplay = null;
        }

        public bool CompleteFireball()
        {
            if (stage != 0) return false;
            stage = 1;
            SetPopup(drawingPopup, false);
            SetPopup(launchingPopup, false);
            SetPopup(fireballPopup, false);
            if (teleportStation != null) teleportStation.SetActive(true);
            SetPopup(teleportPopup, true);
            Announce("Fireball complete! Teleport station unlocked.");
            RefreshUI();
            return true;
        }

        public bool CompleteTeleport()
        {
            if (stage != 1) return false;
            stage = 2;
            SetPopup(teleportPopup, false);
            if (shockwaveStation != null) shockwaveStation.SetActive(true);
            SetPopup(shockwavePopup, true);
            Announce("Teleport complete! Shockwave dummy unlocked.");
            RefreshUI();
            return true;
        }

        public bool CompleteShockwave()
        {
            if (stage != 2) return false;
            stage = 3;
            SetPopup(shockwavePopup, false);
            Announce("Training complete! Achievement earned. Find the open exit portal to enter the boss arena.");
            if (achievementTrophyPrefab != null)
            {
                Vector3 position = trophySpawnPoint != null ? trophySpawnPoint.position : transform.position + Vector3.up;
                Quaternion rotation = trophySpawnPoint != null ? trophySpawnPoint.rotation : Quaternion.identity;
                spawnedTrophy = Instantiate(achievementTrophyPrefab, position, rotation);
            }
            else
            {
                Debug.LogWarning("TutorialManager: assign Achievement Trophy Prefab to show the earned trophy.");
            }
            if (exitPortal != null) exitPortal.SetActive(true);
            SetPopup(exitPopup, true);
            RefreshUI();
            return true;
        }

        public void ShowHint(string message)
        {
            Announce(message);
        }

        private void Announce(string message)
        {
            if (errorDisplay != null)
            {
                StopCoroutine(errorDisplay);
                errorDisplay = null;
            }
            if (feedbackText != null) feedbackText.text = message;
            Debug.Log("Tutorial: " + message);
        }

        private void RefreshUI()
        {
            if (progressText != null) progressText.text = $"Training: {stage}/3";
            if (objectiveText == null) return;
            switch (stage)
            {
                case 0: objectiveText.text = "1/3: Throw a FIREBALL at the orange target"; break;
                case 1: objectiveText.text = "2/3: TELEPORT to the cyan platform"; break;
                case 2: objectiveText.text = "3/3: STUN the purple dummy with SHOCKWAVE"; break;
                default: objectiveText.text = "3/3 COMPLETE: Enter the unlocked EXIT PORTAL"; break;
            }
        }

        private static void SetPopup(GameObject popup, bool visible)
        {
            if (popup != null) popup.SetActive(visible);
        }
    }
}
