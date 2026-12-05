#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Object-Pooled procedural particle burst spawner (Assignment 4 Requirement 7).
    /// Reuses spark GameObjects and MaterialPropertyBlocks instead of calling Instantiate/Destroy,
    /// keeping GC allocations near zero during intense corridor brawls.
    /// </summary>
    public class FxSpawner : MonoBehaviour
    {
        private static ObjectPool<FxSpawner> pool;
        private static Transform poolRoot;
        private static Mesh sharedCubeMesh;
        private static Material sharedMaterial;
        private static MaterialPropertyBlock propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MeshRenderer meshRenderer;
        private Vector3 velocity;
        private float lifetime;
        private float elapsed;
        private Vector3 initialScale;

        public static void ResetPool()
        {
            pool = null;
            poolRoot = null;
        }

        public static void Burst(Vector3 position, Color color, int count = 12)
        {
            EnsurePool();
            for (int i = 0; i < count; i++)
            {
                FxSpawner fx = pool.Get();
                fx.Activate(position, color);
            }
        }

        private static void EnsurePool()
        {
            if (sharedCubeMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sharedCubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            if (sharedMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                sharedMaterial = new Material(sh);
            }
            if (propBlock == null) propBlock = new MaterialPropertyBlock();

            if (poolRoot == null)
            {
                GameObject rootObj = new GameObject("Pool_FxSparks");
                poolRoot = rootObj.transform;
                pool = new ObjectPool<FxSpawner>(CreateSpark, poolRoot, 60);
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
            mr.sharedMaterial = sharedMaterial;

            FxSpawner fx = p.AddComponent<FxSpawner>();
            fx.meshRenderer = mr;
            return fx;
        }

        private void Activate(Vector3 position, Color color)
        {
            transform.position = position;
            float size = Random.Range(0.09f, 0.22f);
            initialScale = Vector3.one * size;
            transform.localScale = initialScale;
            transform.rotation = Random.rotation;

            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.85f + 0.25f;
            velocity = dir.normalized * Random.Range(2.2f, 6.8f);
            lifetime = Random.Range(0.22f, 0.45f);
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
                if (pool != null) pool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
