
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Rowland;

namespace Mason
{
    public class GestureRecognizer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform controller;
        [SerializeField] private InputActionProperty drawAction;
        [SerializeField] private LineRenderer lineRenderer;

        [Header("Drawing")]
        [SerializeField] private float minPointDistance = 0.01f;

        [Header("Recognition")]
        [SerializeField] private int sampleCount = 64;
        [SerializeField] private float recognitionThreshold = 0.25f;

        [Header("Spell Prefabs")]
        [SerializeField] private GameObject fireballPrefab;
        [SerializeField] private GameObject teleportPrefab;
        [SerializeField] private GameObject shockwavePrefab;
        [SerializeField] private Transform spawnPoint;

        [Header("Testing")]
        [SerializeField] private bool testMode = true;
        [SerializeField] private float testSpeed = 1f;

        [SerializeField] private bool unlockAllSpells = true;

        private readonly List<Vector3> points = new List<Vector3>();
        private Dictionary<string, List<Vector3>> templates;
        private bool isDrawing;

        private void Awake()
        {
            templates = new Dictionary<string, List<Vector3>>
            {
                { "Fireball", Normalize(CreateCircle()) },
                { "Teleport", Normalize(CreateTriangle()) },
                { "Shockwave", Normalize(CreateZigzag()) }
            };
        }

        private void AddTestSpells()
        {
            var dictionary = SpellDictionary.Instance;

            if (dictionary == null)
                return;

            var field = typeof(SpellDictionary).GetField(
                "spells",
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance
            );

            var spells = (Dictionary<string, (bool unlocked, bool persistant)>)
                field.GetValue(dictionary);

            spells["Fireball"] = (true, false);
            spells["Teleport"] = (true, false);
            spells["Shockwave"] = (true, false);

            Debug.Log("Test spells registered!");
        }


        private void Start()
        {
            if (testMode)
                AddTestSpells();
            if (unlockAllSpells && SpellDictionary.Instance != null)
            {
                SpellDictionary.Instance.setAll(true);
                Debug.Log("Testing mode: All non-persistent spells unlocked!");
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
            {
                RecordPoint();
            }

            if (drawAction.action != null &&
                drawAction.action.WasReleasedThisFrame())
            {
                StopDrawing();
            }
        }

        private void StartDrawing()
        {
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
                Vector3.Distance(points[points.Count - 1], position)
                    < minPointDistance)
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
            List<Vector3> normalized = Normalize(points);

            string bestSpell = null;
            float bestDistance = float.MaxValue;

            foreach (var template in templates)
            {
                float distance = GestureDistance(normalized, template.Value);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestSpell = template.Key;
                }
            }

            if (bestDistance <= recognitionThreshold)
            {
                Debug.Log($"Recognized: {bestSpell} (distance: {bestDistance:F3})");
                SpawnSpell(bestSpell);
            }
            else
            {
                Debug.Log($"Unknown gesture (closest: {bestSpell}, distance: {bestDistance:F3})");
            }
        }

        private float GestureDistance(List<Vector3> a, List<Vector3> b)
        {
            float total = 0f;

            for (int i = 0; i < a.Count; i++)
            {
                total += Vector3.Distance(a[i], b[i]);
            }

            return total / a.Count;
        }

        private List<Vector3> Normalize(List<Vector3> input)
        {
            List<Vector3> result = Resample(input, sampleCount);

            // Center gesture around the origin.
            Vector3 center = Vector3.zero;

            foreach (Vector3 point in result)
                center += point;

            center /= result.Count;

            for (int i = 0; i < result.Count; i++)
                result[i] -= center;

            // Normalize size while preserving proportions.
            float maxDistance = 0f;

            foreach (Vector3 point in result)
                maxDistance = Mathf.Max(maxDistance, point.magnitude);

            if (maxDistance > 0.0001f)
            {
                for (int i = 0; i < result.Count; i++)
                    result[i] /= maxDistance;
            }

            return result;
        }

        private List<Vector3> Resample(List<Vector3> input, int count)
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

            // Compute cumulative path lengths.
            List<float> lengths = new List<float> { 0f };

            for (int i = 1; i < input.Count; i++)
            {
                float distance = Vector3.Distance(input[i - 1], input[i]);
                lengths.Add(lengths[i - 1] + distance);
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
                float target = totalLength * i / (count - 1);

                while (segment < input.Count - 2 &&
                    lengths[segment + 1] < target)
                {
                    segment++;
                }

                float segmentLength = lengths[segment + 1] - lengths[segment];

                float t = segmentLength > 0.0001f
                    ? (target - lengths[segment]) / segmentLength
                    : 0f;

                result.Add(Vector3.Lerp(input[segment], input[segment + 1], t));
            }

            return result;
        }

        private List<Vector3> CreateCircle()
        {
            // Fireball: Up, then Right
            return new List<Vector3>
            {
                new Vector3(0, 0, 0),
                new Vector3(0, 1, 0),
                new Vector3(1, 1, 0)
            };
        }

        private List<Vector3> CreateTriangle()
        {
            // Teleport: Right, then Down
            return new List<Vector3>
            {
                new Vector3(0, 0, 0),
                new Vector3(1, 0, 0),
                new Vector3(1, -1, 0)
            };
        }

        private List<Vector3> CreateZigzag()
        {
            // Shockwave: Up, then diagonally down-right
            return new List<Vector3>
            {
                new Vector3(0, 0, 0),
                new Vector3(0, 1, 0),
                new Vector3(1, 0, 0)
            };
        }

        private void SpawnSpell(string spellName)
        {
            if (SpellDictionary.Instance == null)
            {
                Debug.LogWarning("No SpellDictionary found in the scene!");
                return;
            }

            if (!SpellDictionary.Instance.isUnlocked(spellName))
            {
                Debug.Log($"{spellName} is locked!");
                return;
            }

            GameObject prefab = spellName switch
            {
                "Fireball" => fireballPrefab,
                "Teleport" => teleportPrefab,
                "Shockwave" => shockwavePrefab,
                _ => null
            };

            if (prefab == null)
            {
                Debug.LogWarning($"No prefab assigned for {spellName}");
                return;
            }

            if (spawnPoint == null)
            {
                Debug.LogWarning("No spell spawn point assigned!");
                return;
            }

            Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        }


        private void TestMovement()
        {
            if (!testMode || !isDrawing || controller == null)
                return;

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            float x = (keyboard.dKey.isPressed ? 1f : 0f)
                    - (keyboard.aKey.isPressed ? 1f : 0f);

            float y = (keyboard.wKey.isPressed ? 1f : 0f)
                    - (keyboard.sKey.isPressed ? 1f : 0f);

            float z = (keyboard.eKey.isPressed ? 1f : 0f)
                    - (keyboard.qKey.isPressed ? 1f : 0f);

            Vector3 movement = new Vector3(x, y, z).normalized;

            controller.position += movement * testSpeed * Time.deltaTime;
        }
    }
}
