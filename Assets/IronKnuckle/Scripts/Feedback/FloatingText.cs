#pragma warning disable CS0649
using TMPro;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Object-Pooled 3D floating damage numbers and combat callouts using a single
    /// TextMeshPro SDF component (half the GameObjects & razor-sharp vector text on all phones).
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        private static ObjectPool<FloatingText> pool;
        private static Transform poolRoot;
        private static Camera cachedCam;

        private TextMeshPro tmpMesh;
        private Color baseColor;
        private float baseFontSize = 2.8f;
        private float lifetime = 0.55f;
        private float elapsed;
        private Vector3 floatVelocity;

        public static void ResetPool()
        {
            pool = null;
            poolRoot = null;
            cachedCam = null;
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
                pool = new ObjectPool<FloatingText>(CreateTextObject, poolRoot, 20);
            }
        }

        private static FloatingText CreateTextObject()
        {
            GameObject go = new GameObject("FloatingText");
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = UILabel.DisplayTmpFont;
            if (font != null) tmp.font = font;
            if (UILabel.DisplayOutlineMaterial != null) tmp.fontSharedMaterial = UILabel.DisplayOutlineMaterial;
            tmp.fontSize = 2.8f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.richText = false;
            tmp.sortingOrder = 60;

            FloatingText ft = go.AddComponent<FloatingText>();
            ft.tmpMesh = tmp;
            return ft;
        }

        private void Activate(Vector3 worldPos, string text, Color color, float scale)
        {
            Vector2 jitter = Random.insideUnitCircle * 0.25f;
            transform.position = worldPos + new Vector3(jitter.x, 0f, jitter.y);
            transform.localScale = Vector3.one;

            tmpMesh.text = text;
            tmpMesh.fontSize = baseFontSize * scale;
            tmpMesh.color = color;

            baseColor = color;
            elapsed = 0f;
            lifetime = 0.55f;
            floatVelocity = new Vector3(Random.Range(-0.25f, 0.25f), 1.35f, Random.Range(-0.15f, 0.25f));
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            transform.position += floatVelocity * dt;
            floatVelocity = Vector3.Lerp(floatVelocity, Vector3.up * 0.5f, dt * 5f);

            if (cachedCam == null) cachedCam = Camera.main;
            if (cachedCam != null)
            {
                transform.rotation = cachedCam.transform.rotation;
            }

            float t = Mathf.Clamp01(elapsed / lifetime);
            float pop = t < 0.16f ? Mathf.Lerp(0.6f, 1.05f, t / 0.16f) : Mathf.Lerp(1.05f, 0.82f, (t - 0.16f) / 0.84f);
            transform.localScale = Vector3.one * pop;

            if (tmpMesh != null)
            {
                Color c = baseColor;
                c.a = 1f - t * t;
                tmpMesh.color = c;
            }

            if (elapsed >= lifetime)
            {
                if (pool != null) pool.Release(this);
                else gameObject.SetActive(false);
            }
        }
    }
}
