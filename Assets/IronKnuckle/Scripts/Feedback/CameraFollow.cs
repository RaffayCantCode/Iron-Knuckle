#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Top-down corridor camera follower with smooth damping and punchy screen shake.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        private static CameraFollow instance;

        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 15.5f, -7.5f);
        [SerializeField] private float followLerpSpeed = 9f;

        private float shakeTimer;
        private float shakeDuration;
        private float shakeMagnitude;

        private void Awake()
        {
            instance = this;
        }

        public static void Shake(float magnitude, float duration)
        {
            if (instance == null) return;
            if (magnitude >= instance.shakeMagnitude || instance.shakeTimer <= 0f)
            {
                instance.shakeMagnitude = magnitude;
            }
            instance.shakeDuration = Mathf.Max(0.05f, duration);
            instance.shakeTimer = Mathf.Max(instance.shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            {
                target = GameManager.Instance.Player.transform;
            }
            if (target == null) return;

            Vector3 desired = target.position + offset;
            Vector3 smoothed = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followLerpSpeed * Time.unscaledDeltaTime));

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float damper = Mathf.Clamp01(shakeTimer / shakeDuration);
                Vector2 rand = Random.insideUnitCircle * (shakeMagnitude * damper);
                smoothed += new Vector3(rand.x, 0f, rand.y);
            }

            transform.position = smoothed;
        }
    }
}
