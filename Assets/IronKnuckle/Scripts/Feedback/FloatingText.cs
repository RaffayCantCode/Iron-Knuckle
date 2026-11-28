#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Spawns 3D floating damage numbers and status popups ("-10", "INTERRUPTED!",
    /// "GUARD BROKEN!", "+$15") that drift upward and fade out.
    /// </summary>
    public class FloatingText : MonoBehaviour
    {
        private TextMesh textMesh;
        private Color baseColor;
        private float lifetime = 0.85f;
        private float elapsed;
        private Vector3 floatVelocity;

        public static void Spawn(Vector3 worldPos, string text, Color color, float scale = 1f)
        {
            GameObject go = new GameObject("FloatingText_" + text);
            Vector2 jitter = Random.insideUnitCircle * 0.25f;
            go.transform.position = worldPos + new Vector3(jitter.x, 0f, jitter.y);

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.09f * scale;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sortingOrder = 50;

            FloatingText ft = go.AddComponent<FloatingText>();
            ft.textMesh = tm;
            ft.baseColor = color;
            ft.floatVelocity = new Vector3(Random.Range(-0.35f, 0.35f), 2.1f, Random.Range(-0.2f, 0.35f));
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
                Destroy(gameObject);
            }
        }
    }
}
