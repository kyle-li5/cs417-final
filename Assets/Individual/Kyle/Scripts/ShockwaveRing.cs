using System;
using UnityEngine;

namespace Kyle
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ShockwaveRing : MonoBehaviour
    {
        [Header("Expansion")]
        public float startRadius = 1.2f;
        public float endRadius = 10f;
        public float duration = 0.65f;
        [Range(0.05f, 0.6f)]
        public float bandThickness = 0.25f;
        public float outerLipHeight = 0.45f;
        public float floorOffset = 0.06f;

        [Header("Hit Detection")]
        public bool enableHitDetection = true;
        public float hitBandWidth = 1.2f;
        public bool canJumpOver = false;
        public float maxHitHeadHeight = 2.1f;

        [Header("Appearance")]
        [ColorUsage(true, true)]
        public Color hdrColor = new Color(3.5f, 0.35f, 0.1f, 1f);
        public int segments = 48;
        public bool destroyOnComplete = false;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propBlock;
        private float elapsed;

        // Hit tracking state
        private Transform target;
        private float hitDamage;
        private Action<float> onHitCallback;
        private float previousRadius;
        private bool hasHitTarget;
        private bool isFirstCheck;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            propBlock = new MaterialPropertyBlock();
            GetComponent<MeshFilter>().sharedMesh = BuildRingMesh(segments, bandThickness, floorOffset, outerLipHeight);
        }

        private void OnEnable()
        {
            elapsed = 0f;
            previousRadius = startRadius;
            hasHitTarget = false;
            isFirstCheck = true;
            UpdateRing(0f);
        }

        public void ConfigureHit(Transform targetTransform, float damage, Action<float> onHit = null)
        {
            target = targetTransform;
            hitDamage = damage;
            onHitCallback = onHit;
            hasHitTarget = false;
            isFirstCheck = true;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            UpdateRing(t);

            if (t >= 1f)
            {
                if (destroyOnComplete)
                    Destroy(gameObject);
                else
                    gameObject.SetActive(false);
            }
        }

        private void UpdateRing(float t)
        {
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            float currentRadius = Mathf.Lerp(startRadius, endRadius, easeOut);

            float heightScale = Mathf.Lerp(1f, 0.35f, t);
            transform.localScale = new Vector3(currentRadius, heightScale, currentRadius);

            float fade = 1f - Mathf.Pow(t, 2f);
            Color c = hdrColor;
            c.r *= fade;
            c.g *= fade;
            c.b *= fade;
            c.a *= fade;

            meshRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, c);
            meshRenderer.SetPropertyBlock(propBlock);

            CheckWaveHit(currentRadius);
            previousRadius = currentRadius;
        }

        private void CheckWaveHit(float currentRadius)
        {
            if (!enableHitDetection || hasHitTarget || target == null) return;

            Vector3 a = transform.position;
            Vector3 b = target.position;
            float dist = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

            float innerEdge = isFirstCheck ? 0f : Mathf.Max(0f, previousRadius - hitBandWidth);
            isFirstCheck = false;

            if (dist >= innerEdge && dist <= currentRadius)
            {
                if (canJumpOver)
                {
                    float heightAboveFloor = target.position.y - transform.position.y;
                    if (heightAboveFloor > maxHitHeadHeight)
                        return;
                }

                hasHitTarget = true;
                if (onHitCallback != null)
                    onHitCallback.Invoke(hitDamage);
                else
                    Debug.Log($"ShockwaveRing hit {target.name} for {hitDamage}!");
            }
        }

        private static Mesh BuildRingMesh(int segs, float thickness, float innerY, float outerY)
        {
            Mesh mesh = new Mesh { name = "ShockwaveRingMesh" };

            int vertCount = (segs + 1) * 2;
            Vector3[] verts = new Vector3[vertCount];
            Color[] colors = new Color[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segs * 6];

            float innerR = Mathf.Clamp01(1f - thickness);

            for (int i = 0; i <= segs; i++)
            {
                float frac = (float)i / segs;
                float angle = frac * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                int v = i * 2;
                verts[v] = new Vector3(cos * innerR, innerY, sin * innerR);
                colors[v] = new Color(1f, 1f, 1f, 0f);
                uvs[v] = new Vector2(frac, 0f);

                verts[v + 1] = new Vector3(cos, outerY, sin);
                colors[v + 1] = Color.white;
                uvs[v + 1] = new Vector2(frac, 1f);

                if (i < segs)
                {
                    int tIdx = i * 6;
                    tris[tIdx] = v;
                    tris[tIdx + 1] = v + 1;
                    tris[tIdx + 2] = v + 2;

                    tris[tIdx + 3] = v + 2;
                    tris[tIdx + 4] = v + 1;
                    tris[tIdx + 5] = v + 3;
                }
            }

            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}