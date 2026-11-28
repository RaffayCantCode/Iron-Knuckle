#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Lightweight procedural particle burst spawner for punch sparks, guard breaks,
    /// blood/hit bursts, and movement dust so no external texture asset is needed.
    /// </summary>
    public class FxSpawner : MonoBehaviour
    {
        private Vector3 velocity;
        private float lifetime;
        private float elapsed;
        private Vector3 initialScale;
        private static Mesh sharedCubeMesh;
        private static Shader cachedShader;

        public static void Burst(Vector3 position, Color color, int count = 12)
        {
            EnsureResources();
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject("FxSpark");
                p.transform.position = position;
                float size = Random.Range(0.09f, 0.22f);
                p.transform.localScale = Vector3.one * size;
                p.transform.rotation = Random.rotation;

                MeshFilter mf = p.AddComponent<MeshFilter>();
                mf.sharedMesh = sharedCubeMesh;

                MeshRenderer mr = p.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                Material mat = new Material(cachedShader);
                mat.color = color;
                mr.material = mat;

                FxSpawner fx = p.AddComponent<FxSpawner>();
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.85f + 0.25f;
                fx.velocity = dir.normalized * Random.Range(2.2f, 6.8f);
                fx.lifetime = Random.Range(0.22f, 0.45f);
                fx.initialScale = p.transform.localScale;
            }
        }

        private static void EnsureResources()
        {
            if (sharedCubeMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sharedCubeMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
            }
            if (cachedShader == null)
            {
                cachedShader = Shader.Find("Universal Render Pipeline/Lit");
                if (cachedShader == null) cachedShader = Shader.Find("Standard");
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
                Destroy(gameObject);
            }
        }
    }
}
