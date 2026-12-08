using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mason
{
    // Collects controller strokes and renders their world-space particle trail.
    // Does not know about spell names or prefabs.
    public class GestureDrawer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform controller;
        [SerializeField] private Transform controllerTip;
        [SerializeField] private Transform head;
        [SerializeField] private InputActionProperty drawAction;

        [Header("Stable Stroke Particles")]
        [SerializeField] private ParticleSystem strokeParticles;
        [SerializeField] private Material strokeMaterial;
        [SerializeField, Min(0.002f)] private float strokeSpacing = 0.009f;
        [SerializeField, Min(0.002f)] private float strokeSize = 0.018f;
        [SerializeField, Min(1f)] private float strokeLifetime = 30f;
        [SerializeField, Min(100)] private int maxStrokeParticles = 2000;

        [Header("Magical Stroke Movement")]
        [SerializeField] private bool magicalDrift = true;
        [SerializeField, Range(0f, 0.05f)] private float driftRadius = 0.012f;
        [SerializeField, Range(0.1f, 5f)] private float driftSpeed = 1.4f;
        [SerializeField] private bool shimmer = true;
        [SerializeField, Range(0f, 0.5f)] private float shimmerAmount = 0.15f;

        [Header("Drawing")]
        [SerializeField, Min(0f)] private float tipForwardOffset = 0.28f;
        [SerializeField, Min(0.001f)] private float minPointDistance = 0.01f;

        [Header("Depth-Based Stroke Color")]
        [SerializeField] private bool colorByDepth = true;
        [SerializeField] private Color nearColor = new Color(1f, 0.38f, 0.08f, 1f);
        [SerializeField] private Color farColor = new Color(1f, 0.78f, 0.30f, 1f);
        [SerializeField, Min(0.01f)] private float depthColorRange = 0.3f;

        [Header("Gesture Completion Burst")]
        [SerializeField] private bool burstOnFinish = true;
        [SerializeField, Min(0.05f)] private float burstDuration = 0.55f;
        [SerializeField, Min(0f)] private float burstSpeed = 1.5f;
        [SerializeField, Range(0f, 1f)] private float burstRandomness = 0.4f;

        [Header("Keyboard Testing")]
        [SerializeField] private bool testMode = true;
        [SerializeField, Min(0f)] private float testSpeed = 1f;

        private readonly List<Vector3> worldPoints = new List<Vector3>();
        private bool drawing;
        private Vector3 frameOrigin;
        private Vector3 frameForward;
        private Vector3 frameRight;
        private Vector3 startPosition;
        private float startDepth;
        private Mesh strokeMesh;
        private Vector3 lastStrokePoint;
        private bool hasStrokePoint;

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

        public bool IsDrawing => drawing;

        public bool TestMode => testMode;
        public event Action<List<Vector3>, Vector3, Vector3, Vector3, Vector3> GestureCompleted;
        // Event args: recorded world points, frame origin, frame forward, frame right, starting tip position.

        private void Awake() => SetupStrokeParticles();
        private void OnEnable() => drawAction.action?.Enable();
        private void OnDisable() => drawAction.action?.Disable();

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

        private void LateUpdate() => AnimateStrokeParticles();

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
                Debug.LogWarning("GestureDrawer needs a Controller and stroke particles.");
                return;
            }

            ClearDrawing();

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
            drawing = true;
            RecordPoint();
        }

        private void RecordPoint()
        {
            Vector3 position = TipPosition();
            if (worldPoints.Count > 0 &&
                Vector3.Distance(worldPoints[worldPoints.Count - 1], position) < minPointDistance)
                return;

            worldPoints.Add(position);
            AddStrokeParticles(position);
        }

        private Color ColorAtDepth(Vector3 position)
        {
            float depth = Vector3.Dot(position - frameOrigin, frameForward) - startDepth;
            float t = Mathf.InverseLerp(-depthColorRange, depthColorRange, depth);
            return Color.Lerp(nearColor, farColor, t);
        }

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
                Debug.LogWarning("Assign a visible unlit Stroke Material to GestureDrawer.");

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
            if (!drawing)
                return;

            RecordPoint();
            drawing = false;

            if (worldPoints.Count < 2)
            {
                Debug.Log("Gesture too short.");
                FinishStroke();
                return;
            }

            // Recognition uses a copy, independent of the particles.
            GestureCompleted?.Invoke(new List<Vector3>(worldPoints),
                frameOrigin, frameForward, frameRight, startPosition);

            FinishStroke();
        }

        private void FinishStroke()
        {
            // Copy the existing visible particles to a separate temporary emitter.
            // The original drawing can then be cleared immediately.
            if (burstOnFinish)
                ReleaseStrokeParticles();

            ClearDrawing();
        }

        private void ReleaseStrokeParticles()
        {
            if (strokeParticles == null || strokeMesh == null)
                return;

            int count = strokeParticles.particleCount;
            if (count == 0)
                return;

            var particles = new ParticleSystem.Particle[count];
            count = strokeParticles.GetParticles(particles);
            if (count == 0)
                return;

            Vector3 center = Vector3.zero;
            for (int i = 0; i < count; i++)
                center += particles[i].position;
            center /= count;

            // An independent world-space ParticleSystem so the next stroke
            // can begin while this one is still dispersing.
            GameObject host = new GameObject("SpellGesture_Burst");
            host.SetActive(false);
            ParticleSystem burst = host.AddComponent<ParticleSystem>();

            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = Mathf.Max(100, count);
            main.startLifetime = burstDuration;

            var emission = burst.emission;
            emission.enabled = false;
            var shape = burst.shape;
            shape.enabled = false;

            ParticleSystemRenderer renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = strokeMesh;
            renderer.sharedMaterial = strokeMaterial != null
                ? strokeMaterial
                : strokeParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial;

            float duration = Mathf.Max(0.05f, burstDuration);
            float speed = Mathf.Max(0f, burstSpeed);
            for (int i = 0; i < count; i++)
            {
                Vector3 outward = particles[i].position - center;
                if (outward.sqrMagnitude < 0.0001f)
                    outward = UnityEngine.Random.onUnitSphere;
                else
                    outward.Normalize();

                Vector3 direction = Vector3.Lerp(
                    outward, UnityEngine.Random.onUnitSphere, burstRandomness).normalized;
                particles[i].velocity = direction * speed * UnityEngine.Random.Range(0.7f, 1.3f);
                particles[i].startLifetime = duration;
                particles[i].remainingLifetime = duration;
            }

            host.SetActive(true);
            burst.Play();
            burst.SetParticles(particles, count);
            StartCoroutine(FadeBurst(burst, duration));
        }

        private IEnumerator FadeBurst(ParticleSystem burst, float duration)
        {
            int maxCount = Mathf.Max(1, burst.main.maxParticles);
            var particles = new ParticleSystem.Particle[maxCount];
            float elapsed = 0f;

            while (burst != null && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float fraction = Mathf.Clamp01(elapsed / duration);
                int count = burst.GetParticles(particles);

                for (int i = 0; i < count; i++)
                {
                    // Shrinking is visible even with opaque particle materials.
                    // Alpha fade also works when the material supports transparency.
                    particles[i].startSize = strokeSize * (1f - fraction);
                    Color color = particles[i].startColor;
                    color.a = 1f - fraction;
                    particles[i].startColor = color;
                }

                burst.SetParticles(particles, count);
                yield return null;
            }

            if (burst != null)
                Destroy(burst.gameObject);
        }

        private void ClearDrawing()
        {
            worldPoints.Clear();
            if (strokeParticles != null)
                strokeParticles.Clear(true);
            strokeAnchors.Clear();
            nextParticleId = 1;
            hasStrokePoint = false;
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
    }
}
