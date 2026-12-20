#pragma warning disable CS0649
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Iron Knuckle's Signature "Boxing-Punch" Level Transition:
    /// A bold cartoon red boxing glove punches straight at the camera (0.20s ease-in, scale 0.2 -> 3.8),
    /// slams the screen with an arcade golden starburst + shockwave ring + flash + damped camera shake +
    /// punchy impact SFX while swapping scenes behind the impact, then snaps cleanly out (~0.26s)
    /// straight into live gameplay (~0.70s total, running on unscaled time).
    /// </summary>
    public class BoxingPunchTransition : MonoBehaviour
    {
        public static BoxingPunchTransition Instance { get; private set; }

        public bool IsPlaying { get; private set; }
        public string CurrentPhase { get; private set; } = "Idle";

        private Canvas overlayCanvas;
        private CanvasGroup rootGroup;
        private RectTransform shakeContainer;
        private Image backdropImg;
        private Image starburstImg;
        private Image shockwaveImg;
        private Image impactFlashImg;
        private RectTransform gloveRoot;
        private Image gloveShadowImg;
        private Image gloveMainImg;
        private UILabel chapterStampLabel;
        private CanvasGroup stampGroup;
        private Coroutine activeRoutine;

        public static BoxingPunchTransition GetOrCreate()
        {
            if (Instance != null) return Instance;
            BoxingPunchTransition existing = FindFirstObjectByType<BoxingPunchTransition>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("BoxingPunchTransition_Overlay");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<BoxingPunchTransition>();
            if (Instance.overlayCanvas == null) Instance.BuildOverlayUI();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (overlayCanvas == null) BuildOverlayUI();
        }

        private static Sprite LoadSpriteSafe(string resourcePath)
        {
            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void BuildOverlayUI()
        {
            if (overlayCanvas != null) return;
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 500;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            rootGroup = gameObject.AddComponent<CanvasGroup>();
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;

            // Oversized shake container so 20px screen shake never reveals edge gaps
            GameObject containerObj = new GameObject("ShakeContainer", typeof(RectTransform));
            containerObj.transform.SetParent(transform, false);
            shakeContainer = containerObj.GetComponent<RectTransform>();
            shakeContainer.anchorMin = Vector2.zero;
            shakeContainer.anchorMax = Vector2.one;
            shakeContainer.offsetMin = new Vector2(-48f, -48f);
            shakeContainer.offsetMax = new Vector2(48f, 48f);

            Sprite white = ProceduralUISprites.WhiteSprite;

            // 1. Arcade deep-navy impact backdrop
            backdropImg = CreateImg("Backdrop", shakeContainer, white, new Color(0.05f, 0.09f, 0.22f, 0f));
            StretchFull(backdropImg.rectTransform);

            // 2. Spinning fiery golden starburst
            Sprite sunburst = ProceduralUISprites.VictorySunburst;
            starburstImg = CreateImg("Starburst", shakeContainer, sunburst != null ? sunburst : white, new Color(1f, 0.78f, 0.14f, 0f));
            starburstImg.preserveAspect = true;
            SetCentered(starburstImg.rectTransform, Vector2.zero, new Vector2(1150f, 1150f));

            // 3. Expanding crisp radial shockwave ring
            Sprite ring = ProceduralUISprites.JoystickBaseRing;
            shockwaveImg = CreateImg("ShockwaveRing", shakeContainer, ring != null ? ring : white, new Color(1f, 0.92f, 0.45f, 0f));
            shockwaveImg.preserveAspect = true;
            SetCentered(shockwaveImg.rectTransform, Vector2.zero, new Vector2(560f, 560f));

            // 4. Giant cartoon Boxing Glove punching straight toward the camera!
            GameObject gloveObj = new GameObject("BoxingGlove_Root", typeof(RectTransform));
            gloveObj.transform.SetParent(shakeContainer, false);
            gloveRoot = gloveObj.GetComponent<RectTransform>();
            SetCentered(gloveRoot, Vector2.zero, new Vector2(360f, 360f));

            Sprite gloveSprite = LoadSpriteSafe("UI/Icons/Icon_Glove");
            if (gloveSprite == null) gloveSprite = LoadSpriteSafe("UI/Icons/Icon_Punch");
            if (gloveSprite == null) gloveSprite = white;

            gloveShadowImg = CreateImg("GloveShadow", gloveRoot, gloveSprite, new Color(0.05f, 0.06f, 0.14f, 0.85f));
            gloveShadowImg.preserveAspect = true;
            SetCentered(gloveShadowImg.rectTransform, new Vector2(14f, -14f), new Vector2(360f, 360f));

            gloveMainImg = CreateImg("GloveMain", gloveRoot, gloveSprite, new Color(0.95f, 0.14f, 0.20f, 1f));
            gloveMainImg.preserveAspect = true;
            SetCentered(gloveMainImg.rectTransform, Vector2.zero, new Vector2(360f, 360f));

            // 5. Chapter Title Impact Stamp
            chapterStampLabel = UILabel.Create("ChapterStamp", shakeContainer, "FIGHT!", 54f, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.28f), true);
            SetCentered(chapterStampLabel.rectTransform, new Vector2(0f, -430f), new Vector2(960f, 120f));
            chapterStampLabel.raycastTarget = false;
            stampGroup = chapterStampLabel.gameObject.AddComponent<CanvasGroup>();
            stampGroup.alpha = 0f;

            // 6. Peak-impact white-gold flash overlay
            impactFlashImg = CreateImg("ImpactFlash", shakeContainer, white, new Color(1f, 0.96f, 0.72f, 0f));
            StretchFull(impactFlashImg.rectTransform);

            gameObject.SetActive(false);
        }

        public Coroutine PlayLevelTransition(string chapterTitle, Func<IEnumerator> onScreenCoveredAsync)
        {
            if (overlayCanvas == null) BuildOverlayUI();
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            gameObject.SetActive(true);
            activeRoutine = StartCoroutine(TransitionRoutine(chapterTitle, onScreenCoveredAsync));
            return activeRoutine;
        }

        private IEnumerator TransitionRoutine(string chapterTitle, Func<IEnumerator> onScreenCoveredAsync)
        {
            IsPlaying = true;
            CurrentPhase = "PunchIn";
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = true;
            shakeContainer.anchoredPosition = Vector2.zero;

            if (chapterStampLabel != null)
            {
                chapterStampLabel.text = string.IsNullOrEmpty(chapterTitle) ? "FIGHT!" : chapterTitle;
            }
            stampGroup.alpha = 0f;
            backdropImg.color = new Color(0.05f, 0.09f, 0.22f, 0f);
            starburstImg.color = new Color(1f, 0.78f, 0.14f, 0f);
            shockwaveImg.color = new Color(1f, 0.92f, 0.45f, 0f);
            impactFlashImg.color = new Color(1f, 0.96f, 0.72f, 0f);
            gloveMainImg.color = new Color(0.95f, 0.14f, 0.20f, 1f);
            gloveShadowImg.color = new Color(0.05f, 0.06f, 0.14f, 0.85f);

            // ----------------------------------------------------------------
            // PHASE 1: PUNCH TOWARD CAMERA (~0.20s snappy ease-in, scale 0.2 -> 3.8)
            // ----------------------------------------------------------------
            const float punchInDur = 0.20f;
            float elapsed = 0f;
            Vector2 startOffset = new Vector2(160f, -210f);
            Vector2 impactOffset = new Vector2(0f, 24f);

            while (elapsed < punchInDur)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / punchInDur);
                float easeIn = t * t * (1.25f - 0.25f * t); // snappy accelerating punch!

                float scale = Mathf.Lerp(0.20f, 3.80f, easeIn);
                gloveRoot.localScale = Vector3.one * scale;
                gloveRoot.anchoredPosition = Vector2.Lerp(startOffset, impactOffset, easeIn);
                gloveRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-26f, 8f, easeIn));

                float bgA = Mathf.Clamp01((t - 0.35f) / 0.65f) * 0.96f;
                backdropImg.color = new Color(0.05f, 0.09f, 0.22f, bgA);

                float burstA = Mathf.Clamp01((t - 0.50f) / 0.50f) * 0.65f;
                starburstImg.color = new Color(1f, 0.78f, 0.14f, burstA);
                starburstImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.15f, 1.35f, easeIn);
                starburstImg.rectTransform.Rotate(0f, 0f, -120f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));

                yield return null;
            }

            // ----------------------------------------------------------------
            // PHASE 2: SCREEN IMPACT! (Starburst + Shockwave + Flash + Shake + Scene Swap)
            // ----------------------------------------------------------------
            CurrentPhase = "Impact";
            gloveRoot.localScale = Vector3.one * 3.80f;
            gloveRoot.anchoredPosition = impactOffset;
            gloveRoot.localRotation = Quaternion.Euler(0f, 0f, 8f);
            backdropImg.color = new Color(0.05f, 0.09f, 0.22f, 0.98f);
            starburstImg.color = new Color(1f, 0.80f, 0.16f, 0.92f);
            starburstImg.rectTransform.localScale = Vector3.one * 1.95f;
            shockwaveImg.color = new Color(1f, 0.95f, 0.50f, 0.95f);
            shockwaveImg.rectTransform.localScale = Vector3.one * 0.65f;
            impactFlashImg.color = new Color(1f, 0.96f, 0.74f, 0.85f);
            stampGroup.alpha = 1f;
            chapterStampLabel.rectTransform.localScale = Vector3.one * 1.35f;

            SfxPlayer.Play(SfxType.ImpactBoom);
            SfxPlayer.Play(SfxType.PunchHeavy);

            // Start impact VFX burst + crisp damped shake while running the level load/swap behind it
            Coroutine impactVfx = StartCoroutine(ImpactFeedbackRoutine(0.24f));
            float impactStartTime = Time.unscaledTime;

            if (onScreenCoveredAsync != null)
            {
                yield return StartCoroutine(onScreenCoveredAsync());
            }

            // Guarantee a crisp minimum impact hold (~0.24s) so the punch impact always reads cleanly
            while (Time.unscaledTime - impactStartTime < 0.24f)
            {
                yield return null;
            }
            if (impactVfx != null) StopCoroutine(impactVfx);
            shakeContainer.anchoredPosition = Vector2.zero;

            // ----------------------------------------------------------------
            // PHASE 3: SNAP / FADE OUT STRAIGHT INTO LIVE GAMEPLAY (~0.26s)
            // ----------------------------------------------------------------
            CurrentPhase = "Reveal";
            rootGroup.blocksRaycasts = false;
            const float revealDur = 0.26f;
            float r = 0f;
            while (r < revealDur)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                r += dt;
                float t = Mathf.Clamp01(r / revealDur);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                rootGroup.alpha = 1f - easeOut;
                gloveRoot.localScale = Vector3.one * Mathf.Lerp(3.80f, 4.65f, easeOut);
                starburstImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.35f, 2.85f, easeOut);
                starburstImg.rectTransform.Rotate(0f, 0f, -90f * dt);
                impactFlashImg.color = new Color(1f, 0.96f, 0.74f, 0f);

                yield return null;
            }

            rootGroup.alpha = 0f;
            CurrentPhase = "Idle";
            IsPlaying = false;
            activeRoutine = null;
            gameObject.SetActive(false);
        }

        private IEnumerator ImpactFeedbackRoutine(float dur)
        {
            float elapsed = 0f;
            while (elapsed < dur)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, dur));
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                // Crisp damped arcade impact shake
                float shakeMag = 20f * (1f - t);
                shakeContainer.anchoredPosition = new Vector2(
                    Mathf.Sin(elapsed * 95f) * shakeMag,
                    Mathf.Cos(elapsed * 112f) * shakeMag * 0.75f);

                // Expanding shockwave ring & starburst punch
                shockwaveImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.65f, 3.60f, easeOut);
                shockwaveImg.color = new Color(1f, 0.95f, 0.50f, (1f - t) * 0.95f);

                starburstImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.95f, 2.35f, easeOut);
                starburstImg.rectTransform.Rotate(0f, 0f, -80f * dt);

                // Peak impact flash fades crisply
                float flashA = Mathf.Clamp01(1f - t * 2.2f) * 0.85f;
                impactFlashImg.color = new Color(1f, 0.96f, 0.74f, flashA);

                // Chapter title slams from 1.35 -> 1.0
                if (chapterStampLabel != null)
                {
                    float stampS = Mathf.Lerp(1.35f, 1.0f, Mathf.Clamp01(t * 2.5f));
                    chapterStampLabel.rectTransform.localScale = Vector3.one * stampS;
                }

                yield return null;
            }
            shakeContainer.anchoredPosition = Vector2.zero;
        }

        private static Image CreateImg(string name, Transform parent, Sprite sprite, Color col)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetCentered(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
