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
            if (safe.width <= 1f || safe.height <= 1f)
            {
                safe = new Rect(0f, 0f, Screen.width, Screen.height);
            }
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x = Mathf.Clamp01(anchorMin.x / Screen.width);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / Screen.height);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / Screen.width);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / Screen.height);

            if (anchorMax.x - anchorMin.x < 0.25f || anchorMax.y - anchorMin.y < 0.25f)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
            }

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Tactile 3D arcade button press squash, spring release overshoot, optional idle CTA pulse,
    /// and external scaleMultiplier (so HUD stance selection never conflicts with button press juice!).
    /// Runs on unscaledDeltaTime so it stays snappy even when Time.timeScale == 0.
    /// </summary>
    public class UIButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool idlePulse;
        public float pulseAmplitude = 0.032f;
        public float pulseSpeed = 3.2f;
        public float scaleMultiplier = 1f;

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
            if (isPressed) springBoost = 0.06f;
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
            transform.localScale = Vector3.one * scaleMultiplier;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float baseTarget = isPressed ? 0.93f : (1f + springBoost);
            if (!isPressed && idlePulse)
            {
                baseTarget += Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude;
            }

            currentScale = Mathf.Lerp(currentScale, baseTarget * scaleMultiplier, dt * 18f);
            springBoost = Mathf.MoveTowards(springBoost, 0f, dt * 0.48f);
            transform.localScale = Vector3.one * currentScale;
        }
    }

    /// <summary>Smooth cartoon spring pop-in animation (0.88 -> 1.02 -> 1.0) played automatically whenever a modal opens.</summary>
    public class UIModalPopIn : MonoBehaviour
    {
        public float delay;
        private float elapsed;
        private bool animating;

        private void OnEnable()
        {
            elapsed = -delay;
            animating = true;
            transform.localScale = Vector3.one * 0.88f;
        }

        private void Update()
        {
            if (!animating) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (elapsed < 0f)
            {
                transform.localScale = Vector3.one * 0.88f;
                return;
            }

            const float dur = 0.20f;
            float t = Mathf.Clamp01(elapsed / dur);
            float s = t < 0.68f
                ? Mathf.Lerp(0.88f, 1.02f, Mathf.Sin((t / 0.68f) * Mathf.PI * 0.5f))
                : Mathf.Lerp(1.02f, 1.0f, (t - 0.68f) / 0.32f);
            transform.localScale = Vector3.one * s;

            if (t >= 1f)
            {
                transform.localScale = Vector3.one;
                animating = false;
            }
        }
    }

    /// <summary>
    /// Snappy directional horizontal/vertical slide + fade (~0.18s unscaled time) whenever a menu screen activates.
    /// Zero abrupt snaps between HOME | MAP | UPGRADES | STORE | SETTINGS and modals!
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIScreenTransition : MonoBehaviour
    {
        public float duration = 0.18f;
        public float slideY = -16f;
        public float slideXDistance = 88f;

        private CanvasGroup cg;
        private RectTransform rt;
        private float elapsed;
        private bool animating;
        private int slideDir; // -1 = from left, +1 = from right, 0 = vertical rise
        private Vector2 startOffset;

        public void SetSlideDirection(int dir)
        {
            slideDir = Mathf.Clamp(dir, -1, 1);
        }

        private void Awake()
        {
            cg = GetComponent<CanvasGroup>();
            rt = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            if (cg == null) cg = GetComponent<CanvasGroup>();
            if (rt == null) rt = GetComponent<RectTransform>();
            elapsed = 0f;
            animating = true;
            startOffset = slideDir != 0
                ? new Vector2(slideDir * slideXDistance, 0f)
                : new Vector2(0f, slideY);
            if (cg != null) cg.alpha = 0f;
            if (rt != null) rt.anchoredPosition = startOffset;
        }

        private void OnDisable()
        {
            animating = false;
            elapsed = 0f;
            if (cg != null) cg.alpha = 1f;
            if (rt != null) rt.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (!animating) return;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (cg != null) cg.alpha = ease;
            if (rt != null) rt.anchoredPosition = Vector2.Lerp(startOffset, Vector2.zero, ease);

            if (t >= 1f)
            {
                if (cg != null) cg.alpha = 1f;
                if (rt != null) rt.anchoredPosition = Vector2.zero;
                animating = false;
            }
        }
    }

    /// <summary>
    /// Brawl Stars / Clash Royale style spring-elevated Bottom Nav tab:
    /// active tab lifts +18px above the dock rim and pops to 1.08x scale!
    /// </summary>
    public class UINavTabSpring : MonoBehaviour
    {
        public float baseY;
        public float activeLiftY = 18f;
        public float activeScale = 1.08f;

        private RectTransform rt;
        private bool isActive;

        public void SetActiveState(bool active)
        {
            isActive = active;
            if (rt == null) rt = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float targetY = isActive ? (baseY + activeLiftY) : baseY;
            float targetScale = isActive ? activeScale : 0.96f;

            Vector2 pos = rt.anchoredPosition;
            pos.y = Mathf.Lerp(pos.y, targetY, dt * 16f);
            rt.anchoredPosition = pos;

            float s = Mathf.Lerp(rt.localScale.x, targetScale, dt * 16f);
            rt.localScale = Vector3.one * s;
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

    /// <summary>
    /// Deterministic full-bleed aspect-preserving cover fitter for full-screen portrait splash art.
    /// Never collapses to 0x0 on Frame 0 before Canvas layout (unlike AspectRatioFitter) and works cleanly
    /// with localScale animations across 16:9, 19.5:9, 20:9, and 21:9 screens.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UIFullBleedCover : MonoBehaviour
    {
        public float sourceAspect = 9f / 16f;

        private RectTransform rt;
        private RectTransform parentRt;
        private Vector2 lastParentSize = Vector2.zero;

        private void OnEnable()
        {
            rt = GetComponent<RectTransform>();
            parentRt = transform.parent as RectTransform;
            ApplyCover();
        }

        private void Update()
        {
            if (parentRt == null) parentRt = transform.parent as RectTransform;
            if (parentRt == null) return;
            Vector2 sz = parentRt.rect.size;
            if (sz.x > 1f && sz.y > 1f && sz != lastParentSize)
            {
                ApplyCover();
            }
        }

        public void ApplyCover()
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            if (parentRt == null) parentRt = transform.parent as RectTransform;
            if (rt == null || parentRt == null) return;

            float pw = parentRt.rect.width;
            float ph = parentRt.rect.height;
            if (pw <= 1f || ph <= 1f)
            {
                // Fallback before first layout pass: guarantee visible full portrait rect (never 0x0!)
                pw = 1080f;
                ph = 1920f;
            }
            else
            {
                lastParentSize = new Vector2(pw, ph);
            }

            float safeAspect = Mathf.Clamp(sourceAspect, 0.35f, 2.5f);
            float parentAspect = pw / ph;
            float targetW, targetH;
            if (parentAspect > safeAspect)
            {
                targetW = pw;
                targetH = pw / safeAspect;
            }
            else
            {
                targetH = ph;
                targetW = ph * safeAspect;
            }

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(targetW, targetH);
        }
    }
}
