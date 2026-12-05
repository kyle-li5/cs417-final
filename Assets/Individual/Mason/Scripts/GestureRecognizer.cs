using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using Rowland;

namespace Mason
{
    [Serializable]
    public class SpellDefinition
    {
        public string spellName;
        public GameObject prefab;
        public List<Vector3> points = new List<Vector3>();
    }

    public class GestureRecognizer : MonoBehaviour
    {
        private enum ProjectionMode { FixedPlane, CylinderUnwrapped }

        [Header("References")]
        [SerializeField] private Transform controller;
        [SerializeField] private Transform controllerTip; // Optional: child placed at the casting tip
        [SerializeField] private Transform head;          // XR Main Camera
        [SerializeField] private Transform spawnPoint;

        [Header("Stable Stroke Particles")]
        [SerializeField] private ParticleSystem strokeParticles;
        [SerializeField] private Material strokeMaterial;
        [SerializeField, Min(0.002f)] private float strokeSpacing = 0.009f;
        [SerializeField, Min(0.002f)] private float strokeSize = 0.018f;
        [SerializeField, Min(1f)] private float strokeLifetime = 30f;
        [SerializeField, Min(100)] private int maxStrokeParticles = 2000;
        [SerializeField] private InputActionProperty drawAction;

        [Header("Magical Stroke Movement")]
        [SerializeField] private bool magicalDrift = true;
        [SerializeField, Range(0f, 0.05f)] private float driftRadius = 0.012f;
        [SerializeField, Range(0.1f, 5f)] private float driftSpeed = 1.4f;
        [SerializeField] private bool shimmer = true;
        [SerializeField, Range(0f, 0.5f)] private float shimmerAmount = 0.15f;

        [Header("Spells")]
        [SerializeField] private List<SpellDefinition> spells = new List<SpellDefinition>();

        [Header("Drawing")]
        [SerializeField, Min(0f)] private float tipForwardOffset = 0.28f;
        [SerializeField, Min(0.001f)] private float minPointDistance = 0.01f;

        [Header("Recognition")]
        [SerializeField] private ProjectionMode vrProjection = ProjectionMode.CylinderUnwrapped;
        [SerializeField, Min(0.1f)] private float cylinderRadius = 0.7f;
        [SerializeField, Min(2)] private int sampleCount = 64;
        [SerializeField, Min(0f)] private float recognitionThreshold = 0.25f;

        [Header("Depth-Based Stroke Color")]
        [SerializeField] private bool colorByDepth = true;
        [SerializeField] private Color nearColor = new Color(1f, 0.38f, 0.08f, 1f);
        [SerializeField] private Color farColor = new Color(1f, 0.78f, 0.30f, 1f);
        [SerializeField, Min(0.01f)] private float depthColorRange = 0.3f;

        [Header("Keyboard Testing")]
        [SerializeField] private bool testMode = true;
        [SerializeField, Min(0f)] private float testSpeed = 1f;
        [SerializeField] private bool registerTestSpells = true;

        private readonly List<Vector3> worldPoints = new List<Vector3>();
        private readonly List<Vector3> projectedPoints = new List<Vector3>();
        private readonly Dictionary<string, List<Vector3>> templates =
            new Dictionary<string, List<Vector3>>();

        private bool drawing;
        private Vector3 frameOrigin;
        private Vector3 frameForward;
        private Vector3 frameRight;
        private Vector3 startPosition;
        private float previousAngle;
        private float unwrappedAngle;
        private float startDepth;
        private Mesh strokeMesh;
        private Vector3 lastStrokePoint;
        private bool hasStrokePoint;

        // Every particle keeps its original WORLD position. Visual movement is
        // a small sinusoidal displacement around that immutable anchor.
        private struct StrokeAnchor
        {
            public Vector3 position;
            public float phase;
            public float baseSize;
        }

        private readonly Dictionary<uint, StrokeAnchor> strokeAnchors =
            new Dictionary<uint, StrokeAnchor>();
        private ParticleSystem.Particle[] particleBuffer;
        private uint nextParticleId = 1;
        private GameObject ownedParticleHost;

        private void Awake()
        {
            SetupStrokeParticles();
            RebuildTemplates();
        }

        private void Start()
        {
            if (registerTestSpells)
                RegisterTestSpells();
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
            var action = drawAction.action;
            if (action != null && action.WasPressedThisFrame())
                BeginDrawing();

            MoveTestController();

            if (drawing)
                RecordPoint();

            if (action != null && action.WasReleasedThisFrame())
                EndDrawing();
        }

        private void LateUpdate()
        {
            AnimateStrokeParticles();
        }

        private Vector3 TipPosition()
        {
            Transform tip = controllerTip != null ? controllerTip : controller;
            if (tip == null) return transform.position;

            // Offset always applies, even when a Controller Tip is assigned.
            // The tip's local +Z is the drawing ray direction.
            return tip.position + tip.forward * tipForwardOffset;
        }

        private void BeginDrawing()
        {
            if (controller == null || strokeParticles == null)
            {
                Debug.LogWarning("GestureRecognizer needs a Controller and stroke particles.");
                return;
            }

            worldPoints.Clear();
            projectedPoints.Clear();
            strokeParticles.Clear(true);
            strokeAnchors.Clear();
            nextParticleId = 1;
            hasStrokePoint = false;

            // Capture headset direction ONE time at gesture start.
            // No continuous head tracking is used for recognition.
            Transform referenceHead = head != null ? head : Camera.main != null ? Camera.main.transform : null;
            frameOrigin = referenceHead != null ? referenceHead.position : Vector3.zero;
            frameForward = referenceHead != null
                ? Vector3.ProjectOnPlane(referenceHead.forward, Vector3.up).normalized
                : Vector3.forward;
            if (frameForward.sqrMagnitude < 0.001f)
                frameForward = Vector3.forward;
            frameRight = Vector3.Cross(Vector3.up, frameForward).normalized;

            startPosition = TipPosition();
            startDepth = Vector3.Dot(startPosition - frameOrigin, frameForward);
            previousAngle = CylindricalAngle(startPosition);
            unwrappedAngle = previousAngle;
            drawing = true;
            RecordPoint();
        }

        private float CylindricalAngle(Vector3 worldPosition)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(worldPosition - frameOrigin, Vector3.up);
            return Mathf.Atan2(Vector3.Dot(horizontal, frameRight),
                               Vector3.Dot(horizontal, frameForward));
        }

        private Vector3 ProjectPoint(Vector3 position)
        {
            if (testMode || vrProjection == ProjectionMode.FixedPlane)
            {
                // Orthographic projection onto a vertical plane, ignoring depth.
                Vector3 relative = position - startPosition;
                return new Vector3(Vector3.Dot(relative, frameRight), relative.y, 0f);
            }

            // Cylinder centered on the player's position when drawing started.
            // Unwrap its horizontal angle into a distance on a flat plane.
            float angle = CylindricalAngle(position);
            float delta = Mathf.DeltaAngle(previousAngle * Mathf.Rad2Deg,
                                          angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            unwrappedAngle += delta;
            previousAngle = angle;
            return new Vector3(cylinderRadius * unwrappedAngle,
                               position.y - frameOrigin.y, 0f);
        }

        private void RecordPoint()
        {
            Vector3 position = TipPosition();
            if (worldPoints.Count > 0 &&
                Vector3.Distance(worldPoints[worldPoints.Count - 1], position) < minPointDistance)
                return;

            worldPoints.Add(position);
            projectedPoints.Add(ProjectPoint(position));
            AddStrokeParticles(position);
        }

        private Color ColorAtDepth(Vector3 position)
        {
            float depth = Vector3.Dot(position - frameOrigin, frameForward) - startDepth;
            float t = Mathf.InverseLerp(-depthColorRange, depthColorRange, depth);
            return Color.Lerp(nearColor, farColor, t);
        }

        // Create a world-space particle emitter that is NOT parented to
        // the headset, controller, or XR Origin. Each particle is a tiny 3D
        // octahedron, not a camera-facing billboard or ribbon.
        private void SetupStrokeParticles()
        {
            if (strokeParticles == null)
            {
                ownedParticleHost = new GameObject("SpellStroke_WorldSpace");
                ownedParticleHost.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                strokeParticles = ownedParticleHost.AddComponent<ParticleSystem>();
            }

            // Detach a manually assigned emitter too, so it cannot inherit
            // headset/controller transform changes.
            strokeParticles.transform.SetParent(null, true);
            strokeParticles.transform.localScale = Vector3.one;

            var main = strokeParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.startSpeed = 0f;
            main.startLifetime = strokeLifetime;
            main.startSize = strokeSize;
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.maxParticles = Mathf.Max(100, maxStrokeParticles);
            particleBuffer = new ParticleSystem.Particle[Mathf.Max(100, maxStrokeParticles)];

            var emission = strokeParticles.emission;
            emission.enabled = false; // Emit manually at each sampled world point
            var shape = strokeParticles.shape;
            shape.enabled = false;
            var velocity = strokeParticles.velocityOverLifetime;
            velocity.enabled = false;
            var noise = strokeParticles.noise;
            noise.enabled = false;
            var force = strokeParticles.forceOverLifetime;
            force.enabled = false;
            var inherit = strokeParticles.inheritVelocity;
            inherit.enabled = false;

            var renderer = strokeParticles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            strokeMesh = CreateOctahedronMesh();
            renderer.mesh = strokeMesh;

            // Recommended: URP/Particles/Unlit material with an opaque,
            // vertex-color-compatible shader and white base color.
            if (strokeMaterial != null)
                renderer.sharedMaterial = strokeMaterial;
            else
                Debug.LogWarning("Assign a visible unlit Stroke Material to GestureRecognizer.");

            strokeParticles.Play(true);
            strokeParticles.Clear(true);
        }

        private static Mesh CreateOctahedronMesh()
        {
            Mesh mesh = new Mesh { name = "SpellStrokeOctahedron" };
            mesh.vertices = new Vector3[]
            {
                new Vector3(0, 0.5f, 0), new Vector3(0, -0.5f, 0),
                new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 0, 0),
                new Vector3(0, 0, 0.5f), new Vector3(0, 0, -0.5f)
            };
            mesh.triangles = new int[]
            {
                0,4,2, 0,3,4, 0,5,3, 0,2,5,
                1,2,4, 1,4,3, 1,3,5, 1,5,2
            };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void AddStrokeParticles(Vector3 position)
        {
            if (!hasStrokePoint)
            {
                EmitStrokeParticle(position);
                lastStrokePoint = position;
                hasStrokePoint = true;
                return;
            }

            float distance = Vector3.Distance(lastStrokePoint, position);
            int segments = Mathf.Max(1, Mathf.CeilToInt(distance / strokeSpacing));
            for (int i = 1; i <= segments; i++)
            {
                Vector3 sample = Vector3.Lerp(lastStrokePoint, position, i / (float)segments);
                EmitStrokeParticle(sample);
            }
            lastStrokePoint = position;
        }

        private void EmitStrokeParticle(Vector3 position)
        {
            if (strokeParticles.particleCount >= maxStrokeParticles)
                return;

            uint particleId = nextParticleId++;
            float phase = particleId * 2.399963f; // varied, repeatable phase
            strokeAnchors[particleId] = new StrokeAnchor
            {
                position = position,
                phase = phase,
                baseSize = strokeSize
            };

            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = Vector3.zero,
                startSize = strokeSize,
                startLifetime = strokeLifetime,
                startColor = colorByDepth ? ColorAtDepth(position) : nearColor,
                randomSeed = particleId
            };
            strokeParticles.Emit(emit, 1);
        }

        private void AnimateStrokeParticles()
        {
            if (strokeParticles == null || (!magicalDrift && !shimmer))
                return;

            if (particleBuffer == null || particleBuffer.Length < maxStrokeParticles)
                particleBuffer = new ParticleSystem.Particle[maxStrokeParticles];

            int count = strokeParticles.GetParticles(particleBuffer);
            float time = Time.time;

            for (int i = 0; i < count; i++)
            {
                var particle = particleBuffer[i];
                if (!strokeAnchors.TryGetValue(particle.randomSeed, out StrokeAnchor anchor))
                    continue;

                // No random walk: a bounded orbit around the ORIGINAL point.
                if (magicalDrift)
                {
                    float t = time * driftSpeed;
                    Vector3 offset = new Vector3(
                        Mathf.Sin(t + anchor.phase),
                        Mathf.Sin(t * 0.77f + anchor.phase * 1.37f),
                        Mathf.Sin(t * 1.19f + anchor.phase * 0.63f)
                    );
                    particle.position = anchor.position +
                        Vector3.ClampMagnitude(offset, 1f) * driftRadius;
                }
                else
                {
                    particle.position = anchor.position;
                }

                if (shimmer)
                {
                    float pulse = Mathf.Sin(time * driftSpeed * 2.2f + anchor.phase);
                    particle.startSize = anchor.baseSize * (1f + shimmerAmount * pulse);
                }
                else
                {
                    particle.startSize = anchor.baseSize;
                }

                particleBuffer[i] = particle;
            }

            if (count > 0)
                strokeParticles.SetParticles(particleBuffer, count);
        }

        private void OnDestroy()
        {
            if (strokeMesh != null)
                Destroy(strokeMesh);
            if (ownedParticleHost != null)
                Destroy(ownedParticleHost);
        }

        private void EndDrawing()
        {
            if (!drawing) return;
            RecordPoint();
            drawing = false;

            if (projectedPoints.Count < 2)
            {
                Debug.Log("Gesture too short.");
                return;
            }

            if (templates.Count == 0)
            {
                Debug.LogWarning("No valid spell templates. Configure Spells in the Inspector.");
                return;
            }

            List<Vector3> normalized = Normalize(projectedPoints);
            string winner = null;
            float best = float.MaxValue;
            foreach (var template in templates)
            {
                float distance = GestureDistance(normalized, template.Value);
                if (distance < best)
                {
                    best = distance;
                    winner = template.Key;
                }
            }

            if (winner != null && best <= recognitionThreshold)
            {
                Debug.Log($"Recognized {winner} (distance {best:F3})");
                SpawnSpell(winner);
            }
            else
            {
                Debug.Log($"Unknown gesture; closest: {winner} (distance {best:F3})");
            }
        }

        private void RebuildTemplates()
        {
            templates.Clear();
            foreach (SpellDefinition spell in spells)
            {
                if (spell == null || string.IsNullOrWhiteSpace(spell.spellName) ||
                    spell.points == null || spell.points.Count < 2)
                    continue;
                if (templates.ContainsKey(spell.spellName))
                {
                    Debug.LogWarning($"Duplicate spell name: {spell.spellName}");
                    continue;
                }
                templates.Add(spell.spellName, Normalize(spell.points));
            }
        }

        private float GestureDistance(List<Vector3> a, List<Vector3> b)
        {
            float total = 0f;
            for (int i = 0; i < a.Count; i++)
                total += Vector3.Distance(a[i], b[i]);
            return total / a.Count;
        }

        private List<Vector3> Normalize(List<Vector3> input)
        {
            List<Vector3> result = Resample(input, Mathf.Max(2, sampleCount));
            if (result.Count == 0) return result;

            Vector3 center = Vector3.zero;
            foreach (Vector3 p in result) center += p;
            center /= result.Count;
            for (int i = 0; i < result.Count; i++) result[i] -= center;

            float maxRadius = 0f;
            foreach (Vector3 p in result) maxRadius = Mathf.Max(maxRadius, p.magnitude);
            if (maxRadius > 0.0001f)
                for (int i = 0; i < result.Count; i++) result[i] /= maxRadius;
            return result;
        }

        private List<Vector3> Resample(List<Vector3> input, int count)
        {
            List<Vector3> output = new List<Vector3>();
            if (input.Count == 0) return output;
            if (input.Count == 1)
            {
                for (int i = 0; i < count; i++) output.Add(input[0]);
                return output;
            }

            List<float> lengths = new List<float> { 0f };
            for (int i = 1; i < input.Count; i++)
                lengths.Add(lengths[i - 1] + Vector3.Distance(input[i - 1], input[i]));
            float total = lengths[lengths.Count - 1];
            if (total < 0.0001f)
            {
                for (int i = 0; i < count; i++) output.Add(input[0]);
                return output;
            }

            int segment = 0;
            for (int i = 0; i < count; i++)
            {
                float target = total * i / (count - 1);
                while (segment < input.Count - 2 && lengths[segment + 1] < target)
                    segment++;
                float span = lengths[segment + 1] - lengths[segment];
                float t = span > 0.0001f ? (target - lengths[segment]) / span : 0f;
                output.Add(Vector3.Lerp(input[segment], input[segment + 1], t));
            }
            return output;
        }

        private void SpawnSpell(string name)
        {
            if (SpellDictionary.Instance == null)
            {
                Debug.LogWarning("SpellDictionary not present in scene.");
                return;
            }
            if (!SpellDictionary.Instance.isUnlocked(name))
            {
                Debug.Log($"{name} is locked.");
                return;
            }

            SpellDefinition definition = spells.Find(s => s.spellName == name);
            if (definition == null || definition.prefab == null)
            {
                Debug.LogWarning($"Missing prefab for {name}.");
                return;
            }
            Transform at = spawnPoint != null ? spawnPoint : controller;
            if (at == null) return;

            GameObject spawned = Instantiate(definition.prefab, at.position, at.rotation);
            if (controller != null)
                spawned.SendMessage("AttachToHand", controller, SendMessageOptions.DontRequireReceiver);
            Debug.Log($"Spawned {name}");
        }

        private void MoveTestController()
        {
            if (!testMode || controller == null || Keyboard.current == null) return;
            Keyboard k = Keyboard.current;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                    - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                    - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            float z = (k.eKey.isPressed ? 1f : 0f) - (k.qKey.isPressed ? 1f : 0f);
            controller.position += new Vector3(x, y, z).normalized * testSpeed * Time.deltaTime;
        }

        private void RegisterTestSpells()
        {
            SpellDictionary dictionary = SpellDictionary.Instance;
            if (dictionary == null)
            {
                Debug.LogWarning("No SpellDictionary for test registration.");
                return;
            }

            // Temporary workaround until Rowland exposes a registration API.
            FieldInfo field = typeof(SpellDictionary).GetField("spells",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var registered = field?.GetValue(dictionary)
                as Dictionary<string, (bool unlocked, bool persistant)>;
            if (registered == null)
            {
                Debug.LogWarning("SpellDictionary internals changed; test registration skipped.");
                return;
            }
            foreach (SpellDefinition spell in spells)
                if (spell != null && !string.IsNullOrWhiteSpace(spell.spellName))
                    registered[spell.spellName] = (true, false);
        }

        [ContextMenu("Populate Example Spells")]
        private void PopulateExampleSpells()
        {
            if (spells == null) spells = new List<SpellDefinition>();
            if (spells.Count > 0)
            {
                Debug.LogWarning("Spell list is not empty; examples not added.");
                return;
            }
            spells.Add(new SpellDefinition { spellName = "Fireball", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,1,0)
            }});
            spells.Add(new SpellDefinition { spellName = "Teleport", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,-1,0)
            }});
            spells.Add(new SpellDefinition { spellName = "Shockwave", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,0,0)
            }});
            Debug.Log("Example spells added; assign their prefabs in the Inspector.");
        }
    }
}
