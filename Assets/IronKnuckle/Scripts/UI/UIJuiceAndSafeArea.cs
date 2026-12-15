#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.EventSystems;

namespace IronKnuckle
{
    /// <summary>
    /// Adapts a full-screen UI container to Android & iOS Screen.safeArea
    /// so top resource bars, HUD health bars, and bottom navigation docks never clip
    /// behind camera punch-holes, display notches, or gesture home indicators.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaPanel : MonoBehaviour
    {
        private RectTransform rt;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            rt = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            if (rt == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Tactile 3D arcade button press squash, spring release overshoot, and optional idle CTA pulse.
    /// Runs on unscaledDeltaTime so it stays snappy even when Time.timeScale == 0 (Pause / Upgrade / End).
    /// </summary>
    public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool idlePulse;
        public float pulseAmplitude = 0.032f;
        public float pulseSpeed = 3.2f;

        private bool isPressed;
        private float currentScale = 1f;
        private float springBoost;

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            springBoost = 0f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isPressed) springBoost = 0.055f;
            isPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPressed = false;
        }

        private void OnDisable()
        {
            isPressed = false;
            currentScale = 1f;
            springBoost = 0f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float baseTarget = isPressed ? 0.92f : (1f + springBoost);
            if (!isPressed && idlePulse)
            {
                baseTarget += Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude;
            }

            currentScale = Mathf.Lerp(currentScale, baseTarget, dt * 18f);
            springBoost = Mathf.MoveTowards(springBoost, 0f, dt * 0.45f);
            transform.localScale = Vector3.one * currentScale;
        }
    }

    /// <summary>Smooth cartoon spring pop-in animation played automatically whenever a modal opens.</summary>
    public class UIModalPopIn : MonoBehaviour
    {
        public float delay;
        private float elapsed;
        private bool animating;

        private void OnEnable()
        {
            elapsed = -delay;
            animating = true;
            transform.localScale = Vector3.one * 0.80f;
        }

        private void Update()
        {
            if (!animating) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (elapsed < 0f)
            {
                transform.localScale = Vector3.one * 0.80f;
                return;
            }

            const float dur = 0.24f;
            float t = Mathf.Clamp01(elapsed / dur);
            // Smooth spring overshoot: 0.80 -> 1.04 -> 1.00
            float s = t < 0.72f
                ? Mathf.Lerp(0.80f, 1.045f, Mathf.Sin((t / 0.72f) * Mathf.PI * 0.5f))
                : Mathf.Lerp(1.045f, 1.0f, (t - 0.72f) / 0.28f);
            transform.localScale = Vector3.one * s;

            if (t >= 1f)
            {
                transform.localScale = Vector3.one;
                animating = false;
            }
        }
    }

    /// <summary>Slowly rotates celebratory sunburst rays behind the Victory banner on unscaled time.</summary>
    public class UISpinSlow : MonoBehaviour
    {
        public float degreesPerSecond = 20f;

        private void Update()
        {
            transform.Rotate(0f, 0f, -degreesPerSecond * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }
    }
}
