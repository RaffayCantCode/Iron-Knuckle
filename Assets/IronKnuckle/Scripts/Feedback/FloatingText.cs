#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Object-Pooled 3D floating damage numbers and combat callouts (Assignment 4 Requirement 7).
    /// Reuses TextMesh GameObjects instead of allocating new objects on every punch.
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        private static ObjectPool<FloatingText> pool;
        private static Transform poolRoot;

        private TextMesh textMesh;
        private Color baseColor;
        private float lifetime = 0.85f;
        private float elapsed;
        private Vector3 floatVelocity;

        public static void ResetPool()
        {
            pool = null;
            poolRoot = null;
        }

        public static void Spawn(Vector3 worldPos, string text, Color color, float scale = 1f)
        {
            EnsurePool();
            FloatingText ft = pool.Get();
            ft.Activate(worldPos, text, color, scale);
        }

        private static void EnsurePool()
        {
            if (poolRoot == null)
            {
                GameObject rootObj = new GameObject("Pool_FloatingText");
                poolRoot = rootObj.transform;
                pool = new ObjectPool<FloatingText>(CreateTextObject, poolRoot, 24);
            }
        }

        private static FloatingText CreateTextObject()
        {
            GameObject go = new GameObject("FloatingText");
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.fontSize = 48;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sortingOrder = 50;

            FloatingText ft = go.AddComponent<FloatingText>();
            ft.textMesh = tm;
            return ft;
        }

        private void Activate(Vector3 worldPos, string text, Color color, float scale)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.25f;
            transform.position = worldPos + new Vector3(jitter.x, 0f, jitter.y);
            transform.localScale = Vector3.one;

            textMesh.text = text;
            textMesh.characterSize = 0.085f * scale;
            textMesh.color = color;

            baseColor = color;
            elapsed = 0f;
            lifetime = 0.85f;
            floatVelocity = new Vector3(Random.Range(-0.35f, 0.35f), 2.1f, Random.Range(-0.2f, 0.35f));
        }

        private void LateUpdate()
        {
            elapsed += Time.deltaTime;
            transform.position += floatVelocity * Time.deltaTime;
            floatVelocity = Vector3.Lerp(floatVelocity, Vector3.up * 0.8f, Time.deltaTime * 4f);

            Camera cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = cam.transform.rotation;
            }

            float t = Mathf.Clamp01(elapsed / lifetime);
            float pop = t < 0.18f ? Mathf.Lerp(0.5f, 1.2f, t / 0.18f) : Mathf.Lerp(1.2f, 0.9f, (t - 0.18f) / 0.82f);
            transform.localScale = Vector3.one * pop;

            if (textMesh != null)
            {
                Color c = baseColor;
                c.a = 1f - Mathf.Pow(t, 2f);
                textMesh.color = c;
            }

            if (elapsed >= lifetime)
            {
                if (pool != null) pool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
