using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mason
{
    // Only converts a completed stroke into a matching spell name.
    public class GestureRecognizer : MonoBehaviour
    {
        private enum ProjectionMode { FixedPlane, CylinderUnwrapped }

        [Header("References")]
        [SerializeField] private GestureDrawer drawer;
        [SerializeField] private SpellCaster spellCaster;

        [Header("Recognition")]
        [SerializeField] private ProjectionMode vrProjection = ProjectionMode.CylinderUnwrapped;
        [SerializeField, Min(0.1f)] private float cylinderRadius = 0.7f;
        [SerializeField, Min(2)] private int sampleCount = 64;
        [SerializeField, Min(0f)] private float recognitionThreshold = 0.25f;

        [Header("Recognition Audio")]
        [SerializeField] private AudioClip recognizedSound;
        [SerializeField] private AudioClip unrecognizedSound;
        [SerializeField, Range(0f, 1f)] private float feedbackVolume = 0.8f;

        public event Action<string> SpellRecognized;
        public event Action GestureRejected;

        private readonly Dictionary<string, List<Vector3>> templates =
            new Dictionary<string, List<Vector3>>();
        private Vector3 frameOrigin;
        private Vector3 frameForward;
        private Vector3 frameRight;
        private Vector3 startPosition;
        private float previousAngle;
        private float unwrappedAngle;
        private bool testMode;

        private void Awake()
        {
            if (drawer == null) drawer = GetComponent<GestureDrawer>();
            if (spellCaster == null) spellCaster = GetComponent<SpellCaster>();
        }

        private void OnEnable()
        {
            if (drawer == null) drawer = GetComponent<GestureDrawer>();
            if (drawer != null) drawer.GestureCompleted += OnGestureCompleted;
        }

        private void OnDisable()
        {
            if (drawer != null) drawer.GestureCompleted -= OnGestureCompleted;
        }

        private void Start() => RebuildTemplates();

        private void OnGestureCompleted(List<Vector3> points,
            Vector3 origin, Vector3 forward, Vector3 right, Vector3 startingPoint)
        {
            frameOrigin = origin;
            frameForward = forward;
            frameRight = right;
            startPosition = startingPoint;
            testMode = drawer != null && drawer.TestMode;
            previousAngle = CylindricalAngle(startPosition);
            unwrappedAngle = previousAngle;

            if (templates.Count == 0) RebuildTemplates();
            if (templates.Count == 0)
            {
                Debug.LogWarning("No valid spell templates. Configure Spells on SpellCaster.");
                PlayRecognitionSound(unrecognizedSound, startingPoint);
                GestureRejected?.Invoke();
                return;
            }

            List<Vector3> projectedPoints = new List<Vector3>();
            foreach (Vector3 point in points)
                projectedPoints.Add(ProjectPoint(point));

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
                PlayRecognitionSound(recognizedSound, startingPoint);
                SpellRecognized?.Invoke(winner);
                spellCaster?.Cast(winner);
            }
            else
            {
                Debug.Log($"Unknown gesture; closest: {winner} (distance {best:F3})");
                PlayRecognitionSound(unrecognizedSound, startingPoint);
                GestureRejected?.Invoke();
            }
        }

        private void PlayRecognitionSound(AudioClip clip, Vector3 worldPosition)
        {
            if (clip == null)
                return;

            // Independent AudioSource persists if another spell spawns or
            // the user immediately begins another drawing.
            GameObject host = new GameObject("Gesture Feedback - " + clip.name);
            host.transform.position = worldPosition;
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.volume = feedbackVolume;
            source.spatialBlend = 1f;
            source.minDistance = 1f;
            source.maxDistance = 20f;
            source.Play();
            Destroy(host, clip.length + 0.2f);
        }

        public void RebuildTemplates()
        {
            templates.Clear();
            if (spellCaster == null) return;
            foreach (SpellDefinition spell in spellCaster.Spells)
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
    }
}
