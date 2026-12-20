#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Stylized radial anime speedlines + high-contrast gold/white impact frame overlay
    /// for rare, hype Flawless-KO finishers. Keeps the center of the arena 100% readable
    /// with zero solid color slabs, synced with hit-stop, camera punch-zoom, and ImpactBoom SFX.
    /// </summary>
    public class ImpactFrameController : MonoBehaviour
    {
        public const float CooldownSeconds = 14.0f;
        public const float ActiveDuration = 0.20f;

        private static ImpactFrameController instance;
        private static float lastTriggerTime = -99f;

        private Canvas overlayCanvas;
        private Image radialBurstImg;
        private Image flashTintImg;
        private RectTransform radialRt;
        private float activeTimer;
        private bool isShowing;

        public static bool IsActive => instance != null && instance.isShowing;

        public static void ResetState()
        {
            lastTriggerTime = -99f;
            if (instance != null)
            {
                instance.StopImmediate();
            }
        }

        /// <summary>
        /// Triggers the stylized Impact Frame if off cooldown. Returns true if triggered.
        /// </summary>
        public static bool TryTriggerFlawlessKO(Vector3 worldPos)
        {
            if (Time.unscaledTime - lastTriggerTime < CooldownSeconds)
            {
                return false;
            }

            EnsureInstance();
            if (instance == null || !instance.EnsureOverlay())
            {
                return false;
            }

            lastTriggerTime = Time.unscaledTime;
            instance.PlayAt(worldPos);
            return true;
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            GameObject go = new GameObject("ImpactFrameController");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ImpactFrameController>();
        }

        private bool EnsureOverlay()
        {
            if (overlayCanvas != null) return true;

            GameObject canvasGo = new GameObject("ImpactFrame_Canvas");
            canvasGo.transform.SetParent(transform, false);
            overlayCanvas = canvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 150;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Subtle full-screen warm-gold/white contrast flash (max 0.22 alpha so arena stays 100% readable)
            GameObject flashGo = new GameObject("ImpactFlashTint", typeof(RectTransform));
            flashGo.transform.SetParent(canvasGo.transform, false);
            RectTransform fRt = flashGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            flashTintImg = flashGo.AddComponent<Image>();
            flashTintImg.sprite = ProceduralUISprites.WhiteSprite;
            flashTintImg.color = new Color(1f, 0.94f, 0.72f, 0f);
            flashTintImg.raycastTarget = false;

            // Crisp radial anime speedlines burst (center stays open & readable)
            GameObject burstGo = new GameObject("AnimeSpeedlinesBurst", typeof(RectTransform));
            burstGo.transform.SetParent(canvasGo.transform, false);
            radialRt = burstGo.GetComponent<RectTransform>();
            radialRt.anchorMin = new Vector2(0.5f, 0.5f);
            radialRt.anchorMax = new Vector2(0.5f, 0.5f);
            radialRt.sizeDelta = new Vector2(2200f, 2200f);
            radialBurstImg = burstGo.AddComponent<Image>();
            radialBurstImg.sprite = ProceduralUISprites.VictorySunburst;
            radialBurstImg.color = new Color(1f, 0.92f, 0.45f, 0f);
            radialBurstImg.raycastTarget = false;

            canvasGo.SetActive(false);
            return true;
        }

        private void PlayAt(Vector3 worldPos)
        {
            overlayCanvas.gameObject.SetActive(true);
            isShowing = true;
            activeTimer = ActiveDuration;
            if (radialRt != null)
            {
                radialRt.localScale = Vector3.one * 0.92f;
                radialRt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }
            UpdateVisuals(0f);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.HitStop(0.11f);
            }
            SfxPlayer.Play(SfxType.ImpactBoom);
            CameraFollow.PunchZoom(1.4f, 0.22f);
            CameraFollow.Shake(0.32f, 0.16f);
        }

        private void UpdateVisuals(float t)
        {
            // Sharp punch-in then smooth fade out over ActiveDuration
            float alphaCurve = t < 0.22f ? Mathf.Lerp(0.45f, 1.0f, t / 0.22f) : Mathf.Pow(1f - Mathf.Clamp01((t - 0.22f) / 0.78f), 1.4f);
            if (flashTintImg != null)
            {
                flashTintImg.color = new Color(1f, 0.94f, 0.72f, 0.20f * alphaCurve);
            }
            if (radialBurstImg != null)
            {
                radialBurstImg.color = new Color(1f, 0.90f, 0.36f, 0.65f * alphaCurve);
            }
            if (radialRt != null)
            {
                radialRt.localScale = Vector3.one * Mathf.Lerp(0.92f, 1.18f, t);
                radialRt.Rotate(0f, 0f, 140f * Time.unscaledDeltaTime);
            }
        }

        private void StopImmediate()
        {
            isShowing = false;
            activeTimer = 0f;
            if (overlayCanvas != null)
            {
                overlayCanvas.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (!isShowing) return;
            activeTimer -= Time.unscaledDeltaTime;
            float t = 1f - Mathf.Clamp01(activeTimer / ActiveDuration);
            if (activeTimer <= 0f)
            {
                StopImmediate();
            }
            else
            {
                UpdateVisuals(t);
            }
        }
    }
}
