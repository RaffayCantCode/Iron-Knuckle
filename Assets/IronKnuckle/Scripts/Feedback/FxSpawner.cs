#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Object-Pooled procedural combat FX spawner (Assignment 4 Requirement 7):
    /// 1) Directional punch sparks (Burst)
    /// 2) Stylized directional flying blood droplets (BloodSpray)
    /// 3) Persistent elastic-pop multi-lobe floor blood splatters (BloodSplat)
    /// 4) Crisp hollow expanding 3D neon shockwave rings (ShockwaveRing)
    /// All pools recycle GameObjects & MaterialPropertyBlocks for near-zero GC during combat.
    /// </summary>
    public class FxSpawner : MonoBehaviour
    {
        private static ObjectPool<FxSpawner> sparkPool;
        private static ObjectPool<BloodDropletFX> bloodDropPool;
        private static ObjectPool<BloodSplatFX> bloodSplatPool;
        private static ObjectPool<ShockwaveRingFX> ringPool;
        private static Transform poolRoot;

        private static Mesh sharedCubeMesh;
        private static Mesh sharedSphereMesh;
        private static Mesh sharedCylinderMesh;
        private static Mesh sharedRingMesh;
        private static Material sharedLitMaterial;
        private static Material sharedGlossBloodMaterial;
        private static Material sharedRingMaterial;
        private static MaterialPropertyBlock propBlock;
        private static int splatLayerOrder;
        private static readonly System.Collections.Generic.Queue<BloodSplatFX> activeSplats = new System.Collections.Generic.Queue<BloodSplatFX>();

        // Tunable Combat Readability Constants (keep combat crisp & unobscured on 9:16 mobile)
        public const float SparkScaleMult = 0.48f;
        public const int MaxSparkBurstCount = 12;
        public const float BloodDropScaleMult = 0.50f;
        public const int MaxBloodSprayCount = 6;
        public const float SplatScaleMult = 0.45f;
        public const float SplatHoldMin = 2.0f;
        public const float SplatHoldMax = 3.0f;
        public const float SplatFadeDur = 0.65f;
        public const int MaxActiveSplats = 10;
        public const float RingRadiusScale = 0.55f;
        public const float MaxRingRadius = 2.2f;
        public const float RingDuration = 0.20f;
        public const float RingAlpha = 0.45f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MeshRenderer meshRenderer;
        private Vector3 velocity;
        private float lifetime;
        private float elapsed;
        private Vector3 initialScale;

        public static void ResetPool()
        {
            sparkPool = null;
            bloodDropPool = null;
            bloodSplatPool = null;
            ringPool = null;
            poolRoot = null;
            splatLayerOrder = 0;
            activeSplats.Clear();
        }

        public static void Burst(Vector3 position, Color color, int count = 12)
        {
            EnsurePools();
            int clamped = Mathf.Min(count, MaxSparkBurstCount);
            for (int i = 0; i < clamped; i++)
            {
                FxSpawner fx = sparkPool.Get();
                fx.Activate(position, color);
            }
        }

        /// <summary>Spawns stylized crimson blood droplets arcing sharply in the punch hit direction.</summary>
        public static void BloodSpray(Vector3 position, Vector3 hitDir, int count = 12)
        {
            EnsurePools();
            Vector3 flatDir = hitDir;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude < 0.01f) flatDir = Random.onUnitSphere;
            flatDir.y = 0f;
            flatDir.Normalize();

            int clamped = Mathf.Min(count, MaxBloodSprayCount);
            for (int i = 0; i < clamped; i++)
            {
                BloodDropletFX drop = bloodDropPool.Get();
                drop.Activate(position, flatDir);
            }
        }

        /// <summary>Spawns a compact, elastic-popping floor blood splatter that fades quickly to keep the floor readable.</summary>
        public static void BloodSplat(Vector3 groundPos, float scale = 1.0f)
        {
            EnsurePools();
            while (activeSplats.Count >= MaxActiveSplats)
            {
                BloodSplatFX oldest = activeSplats.Dequeue();
                if (oldest != null && oldest.gameObject.activeSelf)
                {
                    bloodSplatPool.Release(oldest);
                }
            }
            BloodSplatFX splat = bloodSplatPool.Get();
            float yOffset = 0.018f + (splatLayerOrder++ % 14) * 0.0014f;
            splat.Activate(new Vector3(groundPos.x, yOffset, groundPos.z), scale * SplatScaleMult);
            activeSplats.Enqueue(splat);
        }

        /// <summary>Spawns a crisp hollow expanding 3D neon energy ring (for Shockwaves, Thunder, Unlocks).</summary>
        public static void ShockwaveRing(Vector3 position, float maxRadius, Color color)
        {
            EnsurePools();
            ShockwaveRingFX ring = ringPool.Get();
            ring.Activate(position, maxRadius, color);
        }

        private static void EnsurePools()
        {
            if (sharedCubeMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sharedCubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            if (sharedSphereMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sharedSphereMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            if (sharedCylinderMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sharedCylinderMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            if (sharedRingMesh == null)
            {
                sharedRingMesh = BuildHollowRingMesh(32, 0.88f, 1.0f);
            }
            if (sharedLitMaterial == null)
            {
                sharedLitMaterial = new Material(StylizedArtFactory.LitShader);
                if (sharedLitMaterial.HasProperty("_Smoothness")) sharedLitMaterial.SetFloat("_Smoothness", 0.35f);
            }
            if (sharedGlossBloodMaterial == null)
            {
                sharedGlossBloodMaterial = new Material(StylizedArtFactory.LitShader);
                if (sharedGlossBloodMaterial.HasProperty("_Smoothness")) sharedGlossBloodMaterial.SetFloat("_Smoothness", 0.82f);
                if (sharedGlossBloodMaterial.HasProperty("_Metallic")) sharedGlossBloodMaterial.SetFloat("_Metallic", 0.05f);
            }
            if (sharedRingMaterial == null)
            {
                sharedRingMaterial = new Material(StylizedArtFactory.SpriteShader);
            }
            if (propBlock == null) propBlock = new MaterialPropertyBlock();

            if (poolRoot == null)
            {
                GameObject rootObj = new GameObject("Pool_FxSystem");
                poolRoot = rootObj.transform;
                sparkPool = new ObjectPool<FxSpawner>(CreateSpark, poolRoot, 60);
                bloodDropPool = new ObjectPool<BloodDropletFX>(CreateBloodDroplet, poolRoot, 70);
                bloodSplatPool = new ObjectPool<BloodSplatFX>(CreateBloodSplat, poolRoot, 42);
                ringPool = new ObjectPool<ShockwaveRingFX>(CreateShockwaveRing, poolRoot, 12);
            }
        }

        private static FxSpawner CreateSpark()
        {
            GameObject p = new GameObject("FxSpark");
            MeshFilter mf = p.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedCubeMesh;

            MeshRenderer mr = p.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = sharedLitMaterial;

            FxSpawner fx = p.AddComponent<FxSpawner>();
            fx.meshRenderer = mr;
            return fx;
        }

        private static BloodDropletFX CreateBloodDroplet()
        {
            GameObject p = new GameObject("FxBloodDrop");
            MeshFilter mf = p.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedSphereMesh;

            MeshRenderer mr = p.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = sharedGlossBloodMaterial;

            BloodDropletFX fx = p.AddComponent<BloodDropletFX>();
            fx.Init(mr, bloodDropPool);
            return fx;
        }

        private static BloodSplatFX CreateBloodSplat()
        {
            GameObject root = new GameObject("FxBloodSplat");
            MeshRenderer[] lobes = new MeshRenderer[5];

            // Organic stylized multi-lobe blood puddle: central pool + 4 randomized satellite splash droplets!
            Vector3[] offsets = new Vector3[]
            {
                Vector3.zero,
                new Vector3( 0.42f, 0.001f,  0.22f),
                new Vector3(-0.36f, 0.001f,  0.30f),
                new Vector3( 0.18f, 0.001f, -0.44f),
                new Vector3(-0.46f, 0.001f, -0.18f)
            };
            Vector3[] scales = new Vector3[]
            {
                new Vector3(0.86f, 0.012f, 0.78f),
                new Vector3(0.36f, 0.011f, 0.32f),
                new Vector3(0.30f, 0.011f, 0.38f),
                new Vector3(0.24f, 0.010f, 0.22f),
                new Vector3(0.22f, 0.010f, 0.26f)
            };

            for (int i = 0; i < lobes.Length; i++)
            {
                GameObject lobe = new GameObject("Lobe_" + i);
                lobe.transform.SetParent(root.transform, false);
                lobe.transform.localPosition = offsets[i];
                lobe.transform.localScale = scales[i];

                MeshFilter mf = lobe.AddComponent<MeshFilter>();
                mf.sharedMesh = sharedCylinderMesh;

                MeshRenderer mr = lobe.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.sharedMaterial = sharedGlossBloodMaterial;
                lobes[i] = mr;
            }

            BloodSplatFX fx = root.AddComponent<BloodSplatFX>();
            fx.Init(lobes, bloodSplatPool);
            return fx;
        }

        private static ShockwaveRingFX CreateShockwaveRing()
        {
            GameObject p = new GameObject("FxShockwaveRing");
            MeshFilter mf = p.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedRingMesh;

            MeshRenderer mr = p.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = sharedRingMaterial;

            ShockwaveRingFX fx = p.AddComponent<ShockwaveRingFX>();
            fx.Init(mr, ringPool);
            return fx;
        }

        private static Mesh BuildHollowRingMesh(int segments, float innerR, float outerR)
        {
            // Clean double-sided flat ring + crisp raised outer energy rim so shrinking Y collapses smoothly!
            Mesh mesh = new Mesh { name = "ProceduralShockwaveRing" };
            Vector3[] verts = new Vector3[segments * 4];
            int[] tris = new int[segments * 12];

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                verts[i * 4 + 0] = new Vector3(cos * innerR, 0.02f, sin * innerR);
                verts[i * 4 + 1] = new Vector3(cos * outerR, 0.02f, sin * outerR);
                verts[i * 4 + 2] = new Vector3(cos * outerR, 0.06f, sin * outerR);
                verts[i * 4 + 3] = new Vector3(cos * innerR, 0.05f, sin * innerR);

                int next = (i + 1) % segments;
                int t = i * 12;
                // Flat glowing ground ring face (clockwise from +Y so normal faces UP +Y!)
                tris[t + 0] = i * 4 + 0;
                tris[t + 1] = next * 4 + 1;
                tris[t + 2] = i * 4 + 1;
                tris[t + 3] = i * 4 + 0;
                tris[t + 4] = next * 4 + 0;
                tris[t + 5] = next * 4 + 1;
                // Outer vertical neon wave wall (facing outward)
                tris[t + 6] = i * 4 + 1;
                tris[t + 7] = next * 4 + 2;
                tris[t + 8] = i * 4 + 2;
                tris[t + 9] = i * 4 + 1;
                tris[t + 10] = next * 4 + 1;
                tris[t + 11] = next * 4 + 2;
            }

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private void Activate(Vector3 position, Color color)
        {
            transform.position = position;
            float size = Random.Range(0.09f, 0.20f) * SparkScaleMult;
            initialScale = Vector3.one * size;
            transform.localScale = initialScale;
            transform.rotation = Random.rotation;

            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.85f + 0.25f;
            velocity = dir.normalized * Random.Range(2.0f, 5.2f);
            lifetime = Random.Range(0.14f, 0.28f);
            elapsed = 0f;

            if (meshRenderer != null)
            {
                propBlock.SetColor(BaseColorId, color);
                propBlock.SetColor(ColorId, color);
                meshRenderer.SetPropertyBlock(propBlock);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            velocity += Vector3.down * 14f * Time.deltaTime;
            transform.Rotate(360f * Time.deltaTime, 240f * Time.deltaTime, 0f);

            float t = Mathf.Clamp01(elapsed / lifetime);
            transform.localScale = Vector3.Lerp(initialScale, Vector3.zero, t);

            if (elapsed >= lifetime)
            {
                if (sparkPool != null) sparkPool.Release(this);
                else gameObject.SetActive(false);
            }
        }

        internal static void SetRendererColor(MeshRenderer mr, Color c)
        {
            if (mr == null) return;
            if (propBlock == null) propBlock = new MaterialPropertyBlock();
            propBlock.SetColor(BaseColorId, c);
            propBlock.SetColor(ColorId, c);
            mr.SetPropertyBlock(propBlock);
        }
    }

    /// <summary>Stretched velocity-aligned stylized crimson blood droplet arcing off impacts.</summary>
    public class BloodDropletFX : MonoBehaviour
    {
        private MeshRenderer meshRenderer;
        private ObjectPool<BloodDropletFX> ownerPool;
        private Vector3 velocity;
        private float baseWidth;
        private float lifetime;
        private float elapsed;
        private bool hitFloor;

        public void Init(MeshRenderer mr, ObjectPool<BloodDropletFX> pool)
        {
            meshRenderer = mr;
            ownerPool = pool;
        }

        public void Activate(Vector3 position, Vector3 hitDir)
        {
            transform.position = position + Random.insideUnitSphere * 0.12f;
            baseWidth = Random.Range(0.08f, 0.16f) * FxSpawner.BloodDropScaleMult;
            hitFloor = false;
            elapsed = 0f;
            lifetime = Random.Range(0.18f, 0.32f);

            // Cone spray mostly forward in the punch direction with juicy upward arc!
            Vector3 spread = hitDir * Random.Range(3.2f, 7.8f)
                + new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(2.4f, 6.2f), Random.Range(-2.2f, 2.2f));
            velocity = spread;

            // Varied rich comic-stylized crimson tones
            float shade = Random.value;
            Color col = shade < 0.35f
                ? new Color(0.86f, 0.05f, 0.09f)
                : (shade < 0.72f ? new Color(0.64f, 0.03f, 0.06f) : new Color(0.98f, 0.14f, 0.16f));
            FxSpawner.SetRendererColor(meshRenderer, col);
            transform.localScale = new Vector3(baseWidth, baseWidth, baseWidth * 2.2f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (!hitFloor)
            {
                velocity += Vector3.down * 19.5f * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;

                if (velocity.sqrMagnitude > 0.05f)
                {
                    transform.rotation = Quaternion.LookRotation(velocity.normalized);
                    float stretch = Mathf.Clamp(1.3f + velocity.magnitude * 0.24f, 1.2f, 3.2f);
                    transform.localScale = new Vector3(baseWidth, baseWidth, baseWidth * stretch);
                }

                if (transform.position.y <= 0.035f)
                {
                    hitFloor = true;
                    transform.position = new Vector3(transform.position.x, 0.025f, transform.position.z);
                    transform.rotation = Quaternion.identity;
                    transform.localScale = new Vector3(baseWidth * 1.9f, 0.015f, baseWidth * 1.9f);
                    elapsed = Mathf.Max(elapsed, lifetime - 0.16f);
                }
            }
            else
            {
                float rem = Mathf.Clamp01((lifetime - elapsed) / 0.16f);
                transform.localScale = new Vector3(baseWidth * 1.9f * rem, 0.015f, baseWidth * 1.9f * rem);
            }

            if (elapsed >= lifetime)
            {
                if (ownerPool != null) ownerPool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }

    /// <summary>Elastic-popping persistent multi-lobe floor blood splatter decal (pooled).</summary>
    public class BloodSplatFX : MonoBehaviour
    {
        private MeshRenderer[] lobes;
        private ObjectPool<BloodSplatFX> ownerPool;
        private float targetScale;
        private float elapsed;
        private float holdDuration;

        public void Init(MeshRenderer[] lobeRenderers, ObjectPool<BloodSplatFX> pool)
        {
            lobes = lobeRenderers;
            ownerPool = pool;
        }

        public void Activate(Vector3 pos, float scale)
        {
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            targetScale = scale * Random.Range(0.88f, 1.12f);
            elapsed = 0f;
            holdDuration = Random.Range(FxSpawner.SplatHoldMin, FxSpawner.SplatHoldMax);
            transform.localScale = Vector3.zero;

            Color mainCol = new Color(Random.Range(0.56f, 0.76f), 0.03f, 0.06f);
            Color rimCol  = new Color(Random.Range(0.76f, 0.92f), 0.06f, 0.09f);
            if (lobes != null)
            {
                for (int i = 0; i < lobes.Length; i++)
                {
                    FxSpawner.SetRendererColor(lobes[i], i == 0 ? mainCol : rimCol);
                }
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            const float popDur = 0.12f;
            float fadeDur = FxSpawner.SplatFadeDur;

            if (elapsed < popDur)
            {
                // Elastic overshoot pop-in on the arena tiles!
                float t = elapsed / popDur;
                float overshoot = Mathf.Sin(t * Mathf.PI * 0.78f) * 1.16f;
                float s = targetScale * Mathf.Clamp(overshoot, 0.05f, 1.16f);
                transform.localScale = new Vector3(s, 1f, s);
            }
            else if (elapsed < popDur + holdDuration)
            {
                transform.localScale = new Vector3(targetScale, 1f, targetScale);
            }
            else
            {
                float fadeT = Mathf.Clamp01((elapsed - (popDur + holdDuration)) / fadeDur);
                float s = targetScale * (1f - fadeT * fadeT);
                transform.localScale = new Vector3(s, 1f, s);
                if (fadeT >= 1f)
                {
                    if (ownerPool != null) ownerPool.Release(this);
                    else gameObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>Fast-expanding hollow 3D neon energy ring for Shockwaves, Thunder, and Room Unlocks.</summary>
    public class ShockwaveRingFX : MonoBehaviour
    {
        private MeshRenderer meshRenderer;
        private ObjectPool<ShockwaveRingFX> ownerPool;
        private float maxRadius;
        private float elapsed;
        private float duration;
        private Color baseColor;

        public void Init(MeshRenderer mr, ObjectPool<ShockwaveRingFX> pool)
        {
            meshRenderer = mr;
            ownerPool = pool;
        }

        public void Activate(Vector3 pos, float radius, Color color)
        {
            transform.position = pos;
            transform.rotation = Quaternion.identity;
            maxRadius = Mathf.Clamp(radius * FxSpawner.RingRadiusScale, 0.5f, FxSpawner.MaxRingRadius);
            elapsed = 0f;
            duration = FxSpawner.RingDuration;
            baseColor = color;
            baseColor.a = FxSpawner.RingAlpha;
            transform.localScale = new Vector3(0.22f, 1f, 0.22f);
            FxSpawner.SetRendererColor(meshRenderer, baseColor);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            float r = Mathf.Lerp(0.24f, maxRadius, ease);
            transform.localScale = new Vector3(r, Mathf.Lerp(1.0f, 0.2f, t), r);
            Color faded = baseColor;
            faded.a = baseColor.a * (1f - t);
            FxSpawner.SetRendererColor(meshRenderer, faded);

            if (elapsed >= duration)
            {
                if (ownerPool != null) ownerPool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
