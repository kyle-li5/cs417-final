
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using Rowland;

namespace Mason
{
    [System.Serializable]
    public class SpellDefinition
    {
        public string spellName;
        public GameObject prefab;
        public List<Vector3> points = new List<Vector3>();
    }

    public class GestureRecognizer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform controller;
        [SerializeField] private InputActionProperty drawAction;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Transform spawnPoint;

        [Header("Spells")]
        [SerializeField] private List<SpellDefinition> spells =
            new List<SpellDefinition>();

        [Header("Drawing")]
        [SerializeField] private float minPointDistance = 0.01f;

        [Header("Recognition")]
        [SerializeField] private int sampleCount = 64;
        [SerializeField] private float recognitionThreshold = 0.25f;

        [Header("Testing")]
        [SerializeField] private bool testMode = true;
        [SerializeField] private float testSpeed = 1f;
        [SerializeField] private bool unlockAllSpells = true;

        private readonly List<Vector3> points = new List<Vector3>();

        private Dictionary<string, List<Vector3>> templates;
        private bool isDrawing;

        private void Awake()
        {
            templates = new Dictionary<string, List<Vector3>>();

            foreach (SpellDefinition spell in spells)
            {
                if (string.IsNullOrWhiteSpace(spell.spellName) ||
                    spell.points == null ||
                    spell.points.Count < 2)
                {
                    continue;
                }

                if (templates.ContainsKey(spell.spellName))
                {
                    Debug.LogWarning(
                        $"Duplicate spell name: {spell.spellName}");
                    continue;
                }

                templates.Add(
                    spell.spellName,
                    Normalize(spell.points)
                );
            }
        }

        private void Start()
        {
            if (testMode)
                AddTestSpells();

            if (unlockAllSpells &&
                SpellDictionary.Instance != null)
            {
                SpellDictionary.Instance.setAll(true);
            }
        }

        private void OnEnable()
        {
            drawAction.action?.Enable();
        }

        private void OnDisable()
        {
            drawAction.action?.Disable();
        }

        private void Update()
        {
            if (drawAction.action != null &&
                drawAction.action.WasPressedThisFrame())
            {
                StartDrawing();
            }

            TestMovement();

            if (isDrawing)
                RecordPoint();

            if (drawAction.action != null &&
                drawAction.action.WasReleasedThisFrame())
            {
                StopDrawing();
            }
        }

        private void StartDrawing()
        {
            if (controller == null || lineRenderer == null)
            {
                Debug.LogWarning(
                    "Missing controller or LineRenderer.");
                return;
            }

            points.Clear();
            lineRenderer.positionCount = 0;

            isDrawing = true;
            RecordPoint();

            Debug.Log("Started drawing");
        }

        private void RecordPoint()
        {
            if (controller == null)
                return;

            Vector3 position = controller.position;

            if (points.Count > 0 &&
                Vector3.Distance(
                    points[points.Count - 1],
                    position) < minPointDistance)
            {
                return;
            }

            points.Add(position);

            lineRenderer.positionCount = points.Count;
            lineRenderer.SetPosition(points.Count - 1, position);
        }

        private void StopDrawing()
        {
            if (!isDrawing)
                return;

            isDrawing = false;

            if (points.Count < 2)
            {
                Debug.Log("Not enough points");
                return;
            }

            RecognizeGesture();
        }

        private void RecognizeGesture()
        {
            if (templates.Count == 0)
            {
                Debug.LogWarning("No valid spell templates!");
                return;
            }

            List<Vector3> normalized = Normalize(points);

            string bestSpell = null;
            float bestDistance = float.MaxValue;

            foreach (var template in templates)
            {
                float distance = GestureDistance(
                    normalized,
                    template.Value
                );

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestSpell = template.Key;
                }
            }

            if (bestSpell != null &&
                bestDistance <= recognitionThreshold)
            {
                Debug.Log(
                    $"Recognized: {bestSpell} " +
                    $"(distance: {bestDistance:F3})"
                );

                SpawnSpell(bestSpell);
            }
            else
            {
                Debug.Log(
                    $"Unknown gesture " +
                    $"(closest: {bestSpell}, " +
                    $"distance: {bestDistance:F3})"
                );
            }
        }

        private void SpawnSpell(string spellName)
        {
            if (SpellDictionary.Instance == null)
            {
                Debug.LogWarning(
                    "No SpellDictionary in the scene!");
                return;
            }

            if (!SpellDictionary.Instance.isUnlocked(spellName))
            {
                Debug.Log($"{spellName} is locked!");
                return;
            }

            SpellDefinition definition =
                spells.Find(s => s.spellName == spellName);

            if (definition == null || definition.prefab == null)
            {
                Debug.LogWarning(
                    $"Missing prefab for {spellName}");
                return;
            }

            if (spawnPoint == null)
            {
                Debug.LogWarning("Missing spawn point!");
                return;
            }

            GameObject spawned = Instantiate(
                definition.prefab,
                spawnPoint.position,
                spawnPoint.rotation
            );

            // Let the spawned spell initialize itself.
            // A spell can optionally implement:
            // public void AttachToHand(Transform hand)
            if (controller != null)
            {
                spawned.SendMessage(
                    "AttachToHand",
                    controller,
                    SendMessageOptions.DontRequireReceiver
                );
            }

            Debug.Log($"Spawned {spellName}");
        }

        private float GestureDistance(
            List<Vector3> a,
            List<Vector3> b)
        {
            float total = 0f;

            for (int i = 0; i < a.Count; i++)
                total += Vector3.Distance(a[i], b[i]);

            return total / a.Count;
        }

        private List<Vector3> Normalize(List<Vector3> input)
        {
            List<Vector3> result =
                Resample(input, Mathf.Max(2, sampleCount));

            if (result.Count == 0)
                return result;

            Vector3 center = Vector3.zero;

            foreach (Vector3 point in result)
                center += point;

            center /= result.Count;

            for (int i = 0; i < result.Count; i++)
                result[i] -= center;

            float maxDistance = 0f;

            foreach (Vector3 point in result)
                maxDistance = Mathf.Max(
                    maxDistance,
                    point.magnitude
                );

            if (maxDistance > 0.0001f)
            {
                for (int i = 0; i < result.Count; i++)
                    result[i] /= maxDistance;
            }

            return result;
        }

        private List<Vector3> Resample(
            List<Vector3> input,
            int count)
        {
            List<Vector3> result = new List<Vector3>();

            if (input.Count == 0)
                return result;

            if (input.Count == 1)
            {
                for (int i = 0; i < count; i++)
                    result.Add(input[0]);

                return result;
            }

            List<float> lengths = new List<float> { 0f };

            for (int i = 1; i < input.Count; i++)
            {
                float distance = Vector3.Distance(
                    input[i - 1],
                    input[i]
                );

                lengths.Add(
                    lengths[i - 1] + distance
                );
            }

            float totalLength = lengths[lengths.Count - 1];

            if (totalLength < 0.0001f)
            {
                for (int i = 0; i < count; i++)
                    result.Add(input[0]);

                return result;
            }

            int segment = 0;

            for (int i = 0; i < count; i++)
            {
                float target =
                    totalLength * i / (count - 1);

                while (segment < input.Count - 2 &&
                       lengths[segment + 1] < target)
                {
                    segment++;
                }

                float segmentLength =
                    lengths[segment + 1] - lengths[segment];

                float t = segmentLength > 0.0001f
                    ? (target - lengths[segment]) /
                      segmentLength
                    : 0f;

                result.Add(Vector3.Lerp(
                    input[segment],
                    input[segment + 1],
                    t
                ));
            }

            return result;
        }

        private void TestMovement()
        {
            if (!testMode || controller == null)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            float x =
                (keyboard.dKey.isPressed ||
                 keyboard.rightArrowKey.isPressed ? 1f : 0f)
                -
                (keyboard.aKey.isPressed ||
                 keyboard.leftArrowKey.isPressed ? 1f : 0f);

            float y =
                (keyboard.wKey.isPressed ||
                 keyboard.upArrowKey.isPressed ? 1f : 0f)
                -
                (keyboard.sKey.isPressed ||
                 keyboard.downArrowKey.isPressed ? 1f : 0f);

            float z =
                (keyboard.eKey.isPressed ? 1f : 0f)
                -
                (keyboard.qKey.isPressed ? 1f : 0f);

            Vector3 movement =
                new Vector3(x, y, z).normalized;

            controller.position +=
                movement * testSpeed * Time.deltaTime;
        }

        private void AddTestSpells()
        {
            SpellDictionary dictionary =
                SpellDictionary.Instance;

            if (dictionary == null)
                return;

            // Temporary testing workaround.
            // Rowland's dictionary does not currently
            // expose a public method for adding spells.
            FieldInfo field = typeof(SpellDictionary).GetField(
                "spells",
                BindingFlags.NonPublic |
                BindingFlags.Instance
            );

            if (field == null)
            {
                Debug.LogWarning(
                    "Could not access SpellDictionary field.");
                return;
            }

            var registeredSpells = field.GetValue(dictionary)
                as Dictionary<string, (bool unlocked, bool persistant)>;

            if (registeredSpells == null)
                return;

            foreach (SpellDefinition spell in spells)
            {
                if (string.IsNullOrWhiteSpace(spell.spellName))
                    continue;

                registeredSpells[spell.spellName] =
                    (true, false);
            }

            Debug.Log("Test spells registered!");
        }

        [ContextMenu("Populate Example Spells")]
        private void PopulateExampleSpells()
        {
            if (spells == null)
                spells = new List<SpellDefinition>();

            if (spells.Count > 0)
            {
                Debug.LogWarning(
                    "Spell list is not empty. " +
                    "Examples were not added.");
                return;
            }

            spells.Add(new SpellDefinition
            {
                spellName = "Fireball",
                points = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(0, 1, 0),
                    new Vector3(1, 1, 0)
                }
            });

            spells.Add(new SpellDefinition
            {
                spellName = "Teleport",
                points = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(1, 0, 0),
                    new Vector3(1, -1, 0)
                }
            });

            spells.Add(new SpellDefinition
            {
                spellName = "Shockwave",
                points = new List<Vector3>
                {
                    new Vector3(0, 0, 0),
                    new Vector3(0, 1, 0),
                    new Vector3(1, 0, 0)
                }
            });

            Debug.Log("Example spell patterns added.");
        }
    }
}
