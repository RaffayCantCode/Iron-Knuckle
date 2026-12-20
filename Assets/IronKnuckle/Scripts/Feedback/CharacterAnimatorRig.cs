#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    public enum CharacterArchetype
    {
        PlayerBoxer,
        StreetThug,
        FastKnifeThug,
        ArmoredBouncer,
        Boss,
        SuitBodyguard,
        BloodhoundRival,
        MafiaBoss
    }

    /// <summary>
    /// Builds and animates Iron Knuckle's 3D cartoon fighters using real rigged Quaternius
    /// stylized humanoid prefabs (Resources/Models/Characters/*) with smooth Animator clips
    /// (Idle, Run, Punch, Slash, Death, Cheer), oversized cartoon boxing gloves / archetype gear
    /// attached via scale-safe bone sockets, soft painted contact shadows, MaterialPropertyBlock
    /// hit-flashes, and KO knockback tumbles.
    /// </summary>
    public class CharacterAnimatorRig : MonoBehaviour
    {
        public Transform visualRoot;
        public Transform torsoPivot;
        public Transform headPivot;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform leftHandSocket;
        public Transform rightHandSocket;

        public Renderer headbandRenderer;
        public Renderer leftGloveRenderer;
        public Renderer rightGloveRenderer;
        public GameObject armorShieldVisual;
        public GameObject evolutionTier2Visual;
        public GameObject evolutionTier3Aura;
        public GameObject shieldVisual;
        public Transform bossAuraRing;
        public Transform shieldOrbitPivot;

        private Animator rigAnimator;
        private bool usesRiggedModel;
        private bool isShowcaseMode;
        private string currentAnimState = "Idle";
        private Vector3 baseVisualScale = Vector3.one;

        private static Mesh sharedThinRingMesh;
        private static MaterialPropertyBlock flashPropBlock;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");

        private readonly List<Renderer> flashRenderers = new List<Renderer>();
        private float punchOverrideTimer;
        private BoxingStance activePunchStance;
        private bool activePunchLeft;
        private Transform[] hiddenFingerBones;
        private Transform upperArmL;
        private Transform upperArmR;
        private Transform lowerArmL;
        private Transform lowerArmR;

        private bool isWindingUp;
        private float windUpProgress;
        private bool isKnockedOut;
        private bool isEngagedGuard;
        private bool inCloseCombatRange;
        private bool isMovingNow;
        private float guardBlend;
        private float punchDuration = 0.28f;
        private bool hasCachedIdleArms;
        private Quaternion restUpperArmL;
        private Quaternion restLowerArmL;
        private Quaternion restUpperArmR;
        private Quaternion restLowerArmR;
        private float hurtRecoilTimer;
        private Rigidbody trackedRb;

        public float GuardBlend => guardBlend;
        public bool IsEngagedGuard => isEngagedGuard;

        private void Awake()
        {
            trackedRb = GetComponent<Rigidbody>();
        }

        public void SetShowcaseMode(bool showcase)
        {
            isShowcaseMode = showcase;
            if (showcase && rigAnimator != null)
            {
                PlayAnimState("Idle", 0.1f, 0.95f);
            }
        }

        private void Update()
        {
            if (isKnockedOut || visualRoot == null) return;

            if (bossAuraRing != null)
            {
                bossAuraRing.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.2f) * 0.06f;
                bossAuraRing.localScale = new Vector3(1.18f * pulse, 1f, 1.18f * pulse);
            }

            if (shieldOrbitPivot != null && shieldVisual != null && shieldVisual.activeSelf)
            {
                shieldOrbitPivot.Rotate(0f, 105f * Time.deltaTime, 0f, Space.Self);
                shieldOrbitPivot.localPosition = new Vector3(0f, 1.02f + Mathf.Sin(Time.time * 4.8f) * 0.07f, 0f);
            }

            float speed = 0f;
            if (trackedRb != null)
            {
                Vector3 v = trackedRb.linearVelocity;
                v.y = 0f;
                speed = v.magnitude;
            }
            bool moving = !isShowcaseMode && speed > 0.25f;
            isMovingNow = moving;

            bool holdingShield = armorShieldVisual != null && armorShieldVisual.activeSelf && usesRiggedModel;
            float guardTarget = 0f;
            if (isShowcaseMode)
            {
                guardTarget = 1f;
            }
            else if (isEngagedGuard)
            {
                bool farSprint = moving && !inCloseCombatRange && !isWindingUp && punchOverrideTimer <= 0f;
                guardTarget = (holdingShield || !farSprint) ? 1f : 0f;
            }
            guardBlend = Mathf.MoveTowards(guardBlend, guardTarget, Time.deltaTime * 10f);

            if (usesRiggedModel && rigAnimator != null)
            {
                UpdateRiggedAnimation(moving, speed);
            }
        }

        private void LateUpdate()
        {
            if (isKnockedOut || visualRoot == null) return;

            // Tuck underlying human hand/finger bones inside cartoon boxing gloves
            if (hiddenFingerBones != null)
            {
                Vector3 tiny = new Vector3(0.02f, 0.02f, 0.02f);
                for (int i = 0; i < hiddenFingerBones.Length; i++)
                {
                    if (hiddenFingerBones[i] != null) hiddenFingerBones[i].localScale = tiny;
                }
            }

            // Smooth hurt recoil tilt blended cleanly on visualRoot
            if (hurtRecoilTimer > 0f)
            {
                hurtRecoilTimer -= Time.deltaTime;
                float rt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(hurtRecoilTimer / 0.16f));
                Quaternion targetRecoil = Quaternion.Euler(-14f * rt, 0f, 0f);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRecoil, Mathf.Clamp01(Time.deltaTime * 22f));
                Vector3 targetSquash = new Vector3(baseVisualScale.x * (1f + 0.05f * rt), baseVisualScale.y * (1f - 0.06f * rt), baseVisualScale.z);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetSquash, Mathf.Clamp01(Time.deltaTime * 22f));
            }

            // Cache each rigged model's exact Idle rest arm pose once (before procedural guard overrides)
            if (usesRiggedModel && !hasCachedIdleArms && currentAnimState == "Idle" && upperArmL != null && upperArmR != null)
            {
                restUpperArmL = upperArmL.localRotation;
                if (lowerArmL != null) restLowerArmL = lowerArmL.localRotation;
                restUpperArmR = upperArmR.localRotation;
                if (lowerArmR != null) restLowerArmR = lowerArmR.localRotation;
                hasCachedIdleArms = true;
            }

            // Two-handed tactical Riot Shield grip + Shield Bash thrust (persistent guard -> bash -> guard!)
            bool holdingShield = armorShieldVisual != null && armorShieldVisual.activeSelf && usesRiggedModel;
            if (holdingShield)
            {
                if (hasCachedIdleArms)
                {
                    float shWeight = isEngagedGuard ? 1f : 0.85f;
                    if (upperArmL != null) upperArmL.localRotation = Quaternion.Slerp(upperArmL.localRotation, restUpperArmL, shWeight);
                    if (lowerArmL != null) lowerArmL.localRotation = Quaternion.Slerp(lowerArmL.localRotation, restLowerArmL, shWeight);
                    if (upperArmR != null) upperArmR.localRotation = Quaternion.Slerp(upperArmR.localRotation, restUpperArmR, shWeight);
                    if (lowerArmR != null) lowerArmR.localRotation = Quaternion.Slerp(lowerArmR.localRotation, restLowerArmR, shWeight);
                }

                float bashPull = isWindingUp ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(windUpProgress)) : 0f;
                float bashSnap = 0f;
                if (punchOverrideTimer > 0f)
                {
                    float t = 1f - Mathf.Clamp01(punchOverrideTimer / Mathf.Max(0.05f, punchDuration));
                    bashSnap = t < 0.35f
                        ? Mathf.Sin((t / 0.35f) * Mathf.PI * 0.5f)
                        : Mathf.Cos(((t - 0.35f) / 0.65f) * Mathf.PI * 0.5f);
                }

                float shUpperPitch = -34f + 10f * bashPull - 42f * bashSnap;
                float shLowerPitch = -56f - 10f * bashPull + 36f * bashSnap;
                if (upperArmL != null) { upperArmL.Rotate(visualRoot.right, shUpperPitch, Space.World); upperArmL.Rotate(visualRoot.up, 20f - 8f * bashSnap, Space.World); }
                if (lowerArmL != null) lowerArmL.Rotate(visualRoot.right, shLowerPitch, Space.World);
                if (upperArmR != null) { upperArmR.Rotate(visualRoot.right, shUpperPitch, Space.World); upperArmR.Rotate(visualRoot.up, -20f + 8f * bashSnap, Space.World); }
                if (lowerArmR != null) lowerArmR.Rotate(visualRoot.right, shLowerPitch, Space.World);

                float bashZ = 0.56f - 0.16f * bashPull + 0.36f * bashSnap;
                armorShieldVisual.transform.localPosition = new Vector3(0f, 1.04f + 0.03f * bashSnap, bashZ);
            }
            // Persistent Orthodox Boxing Guard -> Wind-Up Cock -> Crisp Punch Extension -> Direct Back to Guard!
            else if (guardBlend > 0.001f && usesRiggedModel)
            {
                if (hasCachedIdleArms)
                {
                    if (upperArmL != null) upperArmL.localRotation = Quaternion.Slerp(upperArmL.localRotation, restUpperArmL, guardBlend);
                    if (lowerArmL != null) lowerArmL.localRotation = Quaternion.Slerp(lowerArmL.localRotation, restLowerArmL, guardBlend);
                    if (upperArmR != null) upperArmR.localRotation = Quaternion.Slerp(upperArmR.localRotation, restUpperArmR, guardBlend);
                    if (lowerArmR != null) lowerArmR.localRotation = Quaternion.Slerp(lowerArmR.localRotation, restLowerArmR, guardBlend);
                }

                float guardPulse = Mathf.Sin(Time.time * 4.2f);
                float lUpperPitch = -24f;
                float lUpperYaw   =  16f;
                float lLowerPitch = -100f + guardPulse * 4f;
                float lLowerYaw   =  14f;

                float rUpperPitch = -18f;
                float rUpperYaw   = -18f;
                float rLowerPitch = -112f - guardPulse * 4f;
                float rLowerYaw   = -16f;

                if (isWindingUp && !isShowcaseMode)
                {
                    // Guard hand stays high protecting chin; punching hand cocks high & loaded from guard
                    float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(windUpProgress));
                    if (activePunchLeft)
                    {
                        rUpperPitch = Mathf.Lerp(-18f, -28f, pull);
                        rLowerPitch = Mathf.Lerp(-112f, -106f, pull);
                        lUpperPitch = Mathf.Lerp(-24f, 6f, pull);
                        lUpperYaw   = Mathf.Lerp(16f, -14f, pull);
                        lLowerPitch = Mathf.Lerp(-100f, -120f, pull);
                        lLowerYaw   = Mathf.Lerp(14f, 8f, pull);
                    }
                    else
                    {
                        lUpperPitch = Mathf.Lerp(-24f, -34f, pull);
                        lLowerPitch = Mathf.Lerp(-100f, -96f, pull);
                        rUpperPitch = Mathf.Lerp(-18f, 12f, pull);
                        rUpperYaw   = Mathf.Lerp(-18f, 18f, pull);
                        rLowerPitch = Mathf.Lerp(-112f, -124f, pull);
                        rLowerYaw   = Mathf.Lerp(-16f, -10f, pull);
                    }
                }
                else if (punchOverrideTimer > 0f && !isShowcaseMode)
                {
                    float t = 1f - Mathf.Clamp01(punchOverrideTimer / Mathf.Max(0.05f, punchDuration));

                    if (activePunchStance == BoxingStance.Hook)
                    {
                        // HOOK: Wide horizontal wind-up (0..0.25) -> Sweeping horizontal haymaker across center (0.25..0.58) -> Guard (0.58..1.0)
                        float wind = t < 0.25f ? Mathf.SmoothStep(0f, 1f, t / 0.25f) : (t < 0.45f ? 1f - Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.20f) : 0f);
                        float sweep = t < 0.22f ? 0f : (t < 0.56f ? Mathf.Sin(((t - 0.22f) / 0.34f) * Mathf.PI * 0.5f) : Mathf.Cos(((t - 0.56f) / 0.44f) * Mathf.PI * 0.5f));
                        if (activePunchLeft)
                        {
                            lUpperPitch = Mathf.Lerp(lUpperPitch, -88f, Mathf.Max(wind * 0.85f, sweep));
                            lUpperYaw   = Mathf.Lerp(Mathf.Lerp(lUpperYaw, -58f, wind), 58f, sweep);
                            lLowerPitch = Mathf.Lerp(lLowerPitch, -76f, Mathf.Max(wind * 0.7f, sweep));
                            lLowerYaw   = Mathf.Lerp(Mathf.Lerp(lLowerYaw, -24f, wind), 56f, sweep);
                        }
                        else
                        {
                            rUpperPitch = Mathf.Lerp(rUpperPitch, -88f, Mathf.Max(wind * 0.85f, sweep));
                            rUpperYaw   = Mathf.Lerp(Mathf.Lerp(rUpperYaw, 58f, wind), -58f, sweep);
                            rLowerPitch = Mathf.Lerp(rLowerPitch, -76f, Mathf.Max(wind * 0.7f, sweep));
                            rLowerYaw   = Mathf.Lerp(Mathf.Lerp(rLowerYaw, 24f, wind), -56f, sweep);
                        }
                    }
                    else if (activePunchStance == BoxingStance.Uppercut)
                    {
                        // UPPERCUT: Deep crouch/hip dip (0..0.28) -> Explosive sky-high rising vertical scoop (0.28..0.62) -> Guard (0.62..1.0)
                        float dip = t < 0.28f ? Mathf.Sin((t / 0.28f) * Mathf.PI * 0.5f) : (t < 0.44f ? 1f - Mathf.SmoothStep(0f, 1f, (t - 0.28f) / 0.16f) : 0f);
                        float rise = t < 0.26f ? 0f : (t < 0.60f ? Mathf.Sin(((t - 0.26f) / 0.34f) * Mathf.PI * 0.5f) : Mathf.Cos(((t - 0.60f) / 0.40f) * Mathf.PI * 0.5f));
                        if (activePunchLeft)
                        {
                            float basePitch = Mathf.Lerp(lUpperPitch, 26f, dip);
                            float baseElbow = Mathf.Lerp(lLowerPitch, -50f, dip);
                            lUpperPitch = Mathf.Lerp(basePitch, -152f, rise);
                            lUpperYaw   = Mathf.Lerp(lUpperYaw, 6f, rise);
                            lLowerPitch = Mathf.Lerp(baseElbow, -34f, rise);
                            lLowerYaw   = Mathf.Lerp(lLowerYaw, 8f, rise);
                        }
                        else
                        {
                            float basePitch = Mathf.Lerp(rUpperPitch, 26f, dip);
                            float baseElbow = Mathf.Lerp(rLowerPitch, -50f, dip);
                            rUpperPitch = Mathf.Lerp(basePitch, -152f, rise);
                            rUpperYaw   = Mathf.Lerp(rUpperYaw, -6f, rise);
                            rLowerPitch = Mathf.Lerp(baseElbow, -34f, rise);
                            rLowerYaw   = Mathf.Lerp(rLowerYaw, -8f, rise);
                        }
                    }
                    else
                    {
                        // JAB: Fast crisp straight lead-hand snap + rapid recoil back to chin
                        float jabSnap = t < 0.30f
                            ? Mathf.Sin((t / 0.30f) * Mathf.PI * 0.5f)
                            : Mathf.Cos(((t - 0.30f) / 0.70f) * Mathf.PI * 0.5f);
                        if (activePunchLeft)
                        {
                            lUpperPitch = Mathf.Lerp(lUpperPitch, -98f, jabSnap);
                            lUpperYaw   = Mathf.Lerp(lUpperYaw, 2f, jabSnap);
                            lLowerPitch = Mathf.Lerp(lLowerPitch, -8f, jabSnap);
                            lLowerYaw   = Mathf.Lerp(lLowerYaw, 0f, jabSnap);
                        }
                        else
                        {
                            rUpperPitch = Mathf.Lerp(rUpperPitch, -98f, jabSnap);
                            rUpperYaw   = Mathf.Lerp(rUpperYaw, -2f, jabSnap);
                            rLowerPitch = Mathf.Lerp(rLowerPitch, -8f, jabSnap);
                            rLowerYaw   = Mathf.Lerp(rLowerYaw, 0f, jabSnap);
                        }
                    }
                }

                if (upperArmL != null)
                {
                    upperArmL.Rotate(visualRoot.right, lUpperPitch * guardBlend, Space.World);
                    upperArmL.Rotate(visualRoot.up, lUpperYaw * guardBlend, Space.World);
                }
                if (lowerArmL != null)
                {
                    lowerArmL.Rotate(visualRoot.right, lLowerPitch * guardBlend, Space.World);
                    lowerArmL.Rotate(visualRoot.up, lLowerYaw * guardBlend, Space.World);
                }
                if (upperArmR != null)
                {
                    upperArmR.Rotate(visualRoot.right, rUpperPitch * guardBlend, Space.World);
                    upperArmR.Rotate(visualRoot.up, rUpperYaw * guardBlend, Space.World);
                }
                if (lowerArmR != null)
                {
                    lowerArmR.Rotate(visualRoot.right, rLowerPitch * guardBlend, Space.World);
                    lowerArmR.Rotate(visualRoot.up, rLowerYaw * guardBlend, Space.World);
                }
            }
        }

        private void UpdateRiggedAnimation(bool moving, float speed)
        {
            if (isWindingUp)
            {
                float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(windUpProgress));
                Vector3 targetScale = new Vector3(
                    baseVisualScale.x * (1f + 0.08f * pull),
                    baseVisualScale.y * (1f - 0.06f * pull),
                    baseVisualScale.z * (1f + 0.05f * pull));
                float yawSign = activePunchLeft ? 12f : -16f;
                Quaternion targetRot = Quaternion.Euler(-8f * pull, yawSign * pull, 0f);
                float lerpSpd = Mathf.Clamp01(Time.deltaTime * 16f);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, lerpSpd);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRot, lerpSpd);
                PlayAnimState("Idle", 0.10f, 0.65f);
                return;
            }

            if (punchOverrideTimer > 0f)
            {
                punchOverrideTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(punchOverrideTimer / Mathf.Max(0.05f, punchDuration));
                float snap = t < 0.35f
                    ? Mathf.Sin((t / 0.35f) * Mathf.PI * 0.5f)
                    : Mathf.Cos(((t - 0.35f) / 0.65f) * Mathf.PI * 0.5f);

                if (isEngagedGuard)
                {
                    PlayAnimState(moving ? "Run" : "Idle", 0.08f, moving ? Mathf.Clamp(speed * 0.24f, 0.9f, 1.6f) : 1.0f);
                }

                float followLerp = Mathf.Clamp01(Time.deltaTime * 28f);
                if (activePunchStance == BoxingStance.Uppercut)
                {
                    // Distinct UPPERCUT body motion: deep crouch/dip (0..0.28) -> explosive sky-high rising launch (0.28..0.62)
                    float dip = t < 0.28f ? Mathf.Sin((t / 0.28f) * Mathf.PI * 0.5f) : (t < 0.44f ? 1f - Mathf.SmoothStep(0f, 1f, (t - 0.28f) / 0.16f) : 0f);
                    float rise = t < 0.26f ? 0f : (t < 0.60f ? Mathf.Sin(((t - 0.26f) / 0.34f) * Mathf.PI * 0.5f) : Mathf.Cos(((t - 0.60f) / 0.40f) * Mathf.PI * 0.5f));
                    float yOff = -0.22f * dip + 0.26f * rise;
                    float pitchX = 16f * dip - 16f * rise;
                    float yawY = 22f * dip - 28f * rise;
                    Vector3 ts = new Vector3(
                        baseVisualScale.x * (1f + 0.08f * dip - 0.08f * rise),
                        baseVisualScale.y * (1f - 0.12f * dip + 0.16f * rise),
                        baseVisualScale.z * (1f + 0.06f * dip + 0.04f * rise));
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, ts, followLerp);
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, new Vector3(0f, yOff, 0.14f * rise), followLerp);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(pitchX, yawY, 0f), followLerp);
                }
                else if (activePunchStance == BoxingStance.Hook)
                {
                    // Distinct HOOK body motion: open wide wind-up (-26 deg) -> aggressive ~45 deg torso haymaker twist!
                    float side = activePunchLeft ? -1f : 1f;
                    float wind = t < 0.25f ? Mathf.SmoothStep(0f, 1f, t / 0.25f) : (t < 0.45f ? 1f - Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.20f) : 0f);
                    float sweep = t < 0.22f ? 0f : (t < 0.56f ? Mathf.Sin(((t - 0.22f) / 0.34f) * Mathf.PI * 0.5f) : Mathf.Cos(((t - 0.56f) / 0.44f) * Mathf.PI * 0.5f));
                    float hookYaw = side * (26f * wind - 46f * sweep);
                    Vector3 ts = new Vector3(
                        baseVisualScale.x * (1f + 0.09f * sweep),
                        baseVisualScale.y * (1f - 0.04f * sweep),
                        baseVisualScale.z * (1f + 0.10f * sweep));
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, ts, followLerp);
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, new Vector3(-side * 0.06f * sweep, 0f, 0.12f * sweep), followLerp);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(7f * sweep, hookYaw, -side * 8f * sweep), followLerp);
                }
                else
                {
                    // Distinct JAB body motion: crisp straight forward snap + quick recoil
                    float jabSnap = t < 0.30f
                        ? Mathf.Sin((t / 0.30f) * Mathf.PI * 0.5f)
                        : Mathf.Cos(((t - 0.30f) / 0.70f) * Mathf.PI * 0.5f);
                    Vector3 ts = new Vector3(
                        baseVisualScale.x * (1f - 0.04f * jabSnap),
                        baseVisualScale.y * (1f + 0.03f * jabSnap),
                        baseVisualScale.z * (1f + 0.11f * jabSnap));
                    visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, ts, followLerp);
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, new Vector3(0f, 0f, 0.14f * jabSnap), followLerp);
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(5f * jabSnap, (activePunchLeft ? 14f : -14f) * jabSnap, 0f), followLerp);
                }
                return;
            }

            // Smoothly restore squash/stretch & lunge back to rest
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, baseVisualScale, Time.deltaTime * 14f);
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, Vector3.zero, Time.deltaTime * 14f);

            if (isShowcaseMode)
            {
                // Athletic orthodox boxing stance & rhythmic bob on Main Menu pedestal
                float bob = Mathf.Sin(Time.time * 3.4f) * 0.025f;
                visualRoot.localPosition = new Vector3(0f, Mathf.Abs(bob), 0f);
                visualRoot.localRotation = Quaternion.Euler(4f, 22f + Mathf.Sin(Time.time * 1.6f) * 5f, 0f);
                PlayAnimState("Idle", 0.15f, 1.0f);
            }
            else if (moving)
            {
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.Euler(5f, 0f, 0f), Time.deltaTime * 12f);
                float runSpd = Mathf.Clamp(speed * 0.24f, 0.9f, 1.85f);
                PlayAnimState("Run", 0.10f, runSpd);
            }
            else if (isEngagedGuard)
            {
                // Active orthodox boxing stance with subtle rhythmic combat bob between punches
                float bob = Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * 0.022f;
                visualRoot.localPosition = new Vector3(0f, bob, 0f);
                Quaternion guardRot = Quaternion.Euler(3f, 12f + Mathf.Sin(Time.time * 2.1f) * 3f, 0f);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, guardRot, Time.deltaTime * 12f);
                PlayAnimState("Idle", 0.10f, 1.0f);
            }
            else
            {
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 12f);
                PlayAnimState("Idle", 0.12f, 1.0f);
            }
        }

        private void PlayAnimState(string stateName, float fadeDuration, float speed)
        {
            if (rigAnimator == null) return;
            rigAnimator.speed = speed;
            if (currentAnimState == stateName) return;
            currentAnimState = stateName;
            rigAnimator.CrossFadeInFixedTime(stateName, fadeDuration, 0);
        }

        public void TriggerHurtRecoil()
        {
            hurtRecoilTimer = 0.16f;
        }

        public void TriggerPunch(BoxingStance stance, bool useLeft)
        {
            activePunchStance = stance;
            activePunchLeft = useLeft;
            bool holdingShield = armorShieldVisual != null && armorShieldVisual.activeSelf && usesRiggedModel;

            // Distinct durations for Jab (fast snap), Hook (wide haymaker), and Uppercut (crouch + sky-high scoop)
            if (isEngagedGuard || holdingShield)
            {
                punchDuration = stance == BoxingStance.Jab ? 0.22f
                    : (stance == BoxingStance.Hook ? 0.32f : 0.36f);
                punchOverrideTimer = punchDuration;
                return;
            }

            punchDuration = stance == BoxingStance.Jab ? 0.22f
                : (stance == BoxingStance.Hook ? 0.32f : 0.36f);
            punchOverrideTimer = punchDuration;
            if (rigAnimator != null)
            {
                string clipState = (stance == BoxingStance.Hook || stance == BoxingStance.Uppercut) ? "Slash" : "Punch";
                currentAnimState = clipState;
                rigAnimator.speed = stance == BoxingStance.Jab ? 1.85f : 1.55f;
                rigAnimator.Play(clipState, 0, 0f);
            }
        }

        public void SetWindUpState(bool active, float progress, bool useLeft = false)
        {
            isWindingUp = active;
            windUpProgress = progress;
            if (active) activePunchLeft = useLeft;
        }

        public void SetEngagedGuard(bool engaged, bool closeCombatRange = true)
        {
            isEngagedGuard = engaged;
            inCloseCombatRange = closeCombatRange;
        }

        public void FlashTint(Color tint)
        {
            if (flashPropBlock == null) flashPropBlock = new MaterialPropertyBlock();
            // Never overwrite _BaseColor (preserves natural skin, hair, suit & glove colors!)
            // Use subtle _EmissionColor rim tint instead.
            flashPropBlock.SetColor(EmissionColorPropId, tint * 0.34f);
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null)
                {
                    Material m = flashRenderers[i].material;
                    if (m != null) m.EnableKeyword("_EMISSION");
                    flashRenderers[i].SetPropertyBlock(flashPropBlock);
                }
            }
        }

        public void RestoreBaseColors()
        {
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].SetPropertyBlock(null);
            }
        }

        /// <summary>
        /// Detaches the visual rig on KO so the defeated thug plays Death / flies back,
        /// turns pale grey via MaterialPropertyBlock (zero allocation!), and shrinks out cleanly.
        /// </summary>
        public void SpawnKnockoutTumble(Vector3 knockDir)
        {
            if (visualRoot == null) return;
            isKnockedOut = true;

            if (rigAnimator != null)
            {
                rigAnimator.speed = 1.4f;
                rigAnimator.Play("Death", 0, 0f);
            }

            GameObject corpse = new GameObject("KO_Corpse");
            corpse.transform.position = transform.position;
            corpse.transform.rotation = transform.rotation;
            visualRoot.SetParent(corpse.transform, true);

            FlashTint(new Color(0.72f, 0.75f, 0.82f));

            KnockoutCorpseFX fx = corpse.AddComponent<KnockoutCorpseFX>();
            fx.Launch(knockDir);
        }

        // ====================================================================
        // REAL RIGGED CARTOON HUMANOID FACTORY (Quaternius Smooth Characters)
        // ====================================================================
        public static CharacterAnimatorRig BuildHumanoidOn(GameObject host, CharacterArchetype archetype, Color primaryColor, float scale = 1f)
        {
            CharacterAnimatorRig rig = host.AddComponent<CharacterAnimatorRig>();

            Transform vRoot = new GameObject("VisualRoot").transform;
            vRoot.SetParent(host.transform, false);
            vRoot.localScale = Vector3.one * scale;
            rig.visualRoot = vRoot;
            rig.baseVisualScale = Vector3.one * scale;

            // Soft Circular Ground Contact Shadow (grounded dark-indigo painted blob)
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "ContactShadow";
            shadow.transform.SetParent(vRoot, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.one * (archetype == CharacterArchetype.Boss ? 1.85f : 1.42f);
            KillCollider(shadow);
            Renderer shR = shadow.GetComponent<Renderer>();
            shR.sharedMaterial = StylizedArtFactory.MakeContactShadowMaterial();
            shR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shR.receiveShadows = false;

            string prefabPath = GetPrefabPath(archetype);
            GameObject charPrefab = Resources.Load<GameObject>(prefabPath);

            Transform headBone = null;
            Transform torsoBone = null;
            Transform leftHandBone = null;
            Transform rightHandBone = null;

            if (charPrefab != null)
            {
                GameObject modelInst = Instantiate(charPrefab, vRoot);
                modelInst.name = "RiggedCharacterModel";
                modelInst.transform.localPosition = Vector3.zero;
                modelInst.transform.localRotation = Quaternion.identity;
                modelInst.transform.localScale = Vector3.one;

                rig.rigAnimator = modelInst.GetComponentInChildren<Animator>();
                rig.usesRiggedModel = rig.rigAnimator != null;

                // Register all SkinnedMeshRenderers for instant MaterialPropertyBlock hit-flash
                SkinnedMeshRenderer[] smrs = modelInst.GetComponentsInChildren<SkinnedMeshRenderer>();
                for (int i = 0; i < smrs.Length; i++)
                {
                    smrs[i].quality = SkinQuality.Bone2;
                    rig.flashRenderers.Add(smrs[i]);
                }

                // Locate skeleton sockets cleanly across Male & Female armatures
                headBone = FindBone(modelInst.transform, "Head");
                torsoBone = FindBone(modelInst.transform, "Torso") ?? FindBone(modelInst.transform, "Abdomen");
                leftHandBone = FindBone(modelInst.transform, "Palm.L") ?? FindBone(modelInst.transform, "LowerArm.L");
                rightHandBone = FindBone(modelInst.transform, "Palm.R") ?? FindBone(modelInst.transform, "LowerArm.R");
                rig.upperArmL = FindBone(modelInst.transform, "UpperArm.L");
                rig.upperArmR = FindBone(modelInst.transform, "UpperArm.R");
                rig.lowerArmL = FindBone(modelInst.transform, "LowerArm.L");
                rig.lowerArmR = FindBone(modelInst.transform, "LowerArm.R");

                if (archetype != CharacterArchetype.FastKnifeThug)
                {
                    rig.hiddenFingerBones = new Transform[]
                    {
                        leftHandBone,
                        FindBone(modelInst.transform, "MiddleHand.L"),
                        FindBone(modelInst.transform, "Fingers.L"),
                        rightHandBone,
                        FindBone(modelInst.transform, "MiddleHand.R"),
                        FindBone(modelInst.transform, "Fingers.R")
                    };
                }
            }

            // Fallback pivot transforms if any bone wasn't found
            if (torsoBone == null)
            {
                torsoBone = new GameObject("TorsoSocket").transform;
                torsoBone.SetParent(vRoot, false);
                torsoBone.localPosition = new Vector3(0f, 1.15f, 0f);
            }
            if (headBone == null)
            {
                headBone = new GameObject("HeadSocket").transform;
                headBone.SetParent(vRoot, false);
                headBone.localPosition = new Vector3(0f, 1.68f, 0f);
            }
            rig.torsoPivot = torsoBone;
            rig.headPivot = headBone;

            // Scale-safe Hand Sockets attached to LowerArm at Palm position so Palm/Fingers can be shrunk cleanly inside gloves!
            Transform leftAttach = (archetype != CharacterArchetype.FastKnifeThug && rig.lowerArmL != null) ? rig.lowerArmL : leftHandBone;
            Transform rightAttach = (archetype != CharacterArchetype.FastKnifeThug && rig.lowerArmR != null) ? rig.lowerArmR : rightHandBone;
            rig.leftHandSocket = CreateSocketAtPos("LeftHandSocket", leftAttach, leftHandBone != null ? leftHandBone.position : Vector3.zero, vRoot, new Vector3(-0.36f, 0.92f, 0.12f));
            rig.rightHandSocket = CreateSocketAtPos("RightHandSocket", rightAttach, rightHandBone != null ? rightHandBone.position : Vector3.zero, vRoot, new Vector3(0.36f, 0.92f, 0.12f));

            // Archetype Identity Gear (oversized cartoon boxing gloves, headband, weapons, armor, crown)
            BuildArchetypeGear(rig, vRoot, torsoBone, headBone, archetype);

            return rig;
        }

        private static string GetPrefabPath(CharacterArchetype archetype)
        {
            switch (archetype)
            {
                case CharacterArchetype.PlayerBoxer:
                case CharacterArchetype.BloodhoundRival: return "Models/Characters/PlayerBoxer";
                case CharacterArchetype.FastKnifeThug:   return "Models/Characters/FastKnifeThug";
                case CharacterArchetype.ArmoredBouncer:  return "Models/Characters/ArmoredBouncer";
                case CharacterArchetype.Boss:
                case CharacterArchetype.SuitBodyguard:
                case CharacterArchetype.MafiaBoss:       return "Models/Characters/BossFighter";
                default:                                 return "Models/Characters/StreetThug";
            }
        }

        private static Transform FindBone(Transform root, string exactName)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == exactName) return all[i];
            }
            return null;
        }

        private static Transform CreateSocketAtPos(string name, Transform parentBone, Vector3 worldPos, Transform fallbackParent, Vector3 fallbackLocalPos)
        {
            GameObject sock = new GameObject(name);
            if (parentBone != null)
            {
                sock.transform.position = worldPos != Vector3.zero ? worldPos : parentBone.position;
                sock.transform.rotation = fallbackParent.rotation;
                sock.transform.localScale = Vector3.one;
                sock.transform.SetParent(parentBone, true);
            }
            else
            {
                sock.transform.SetParent(fallbackParent, false);
                sock.transform.localPosition = fallbackLocalPos;
            }
            return sock.transform;
        }

        private static GameObject AttachVisualAtWorldOffset(string name, PrimitiveType type, Transform bone, Transform vRoot,
            Vector3 worldOffsetFromBone, Vector3 desiredWorldScale, Color col, float smoothness = 0.36f, float metallic = 0.04f, bool emissive = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            KillCollider(go);
            Vector3 anchorPos = bone != null ? bone.position : vRoot.position;
            go.transform.position = anchorPos + vRoot.TransformVector(worldOffsetFromBone);
            go.transform.rotation = vRoot.rotation;
            go.transform.localScale = desiredWorldScale;
            go.transform.SetParent(bone != null ? bone : vRoot, true);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, smoothness, metallic, emissive);
            }
            return go;
        }

        private static void BuildArchetypeGear(CharacterAnimatorRig rig, Transform vRoot, Transform torsoBone, Transform headBone, CharacterArchetype archetype)
        {
            if (archetype == CharacterArchetype.PlayerBoxer)
            {
                // Sleek Cartoon Boxing Gloves attached cleanly to both hand sockets!
                Color cyanGlove = new Color(0.06f, 0.78f, 0.96f);
                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, cyanGlove, true, 0.60f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, cyanGlove, false, 0.60f);

                // Tier 3 Evolution: Champion Golden Halo Ring on floor
                GameObject aura = MakeThinHollowRing("Evolution_Tier3_ChampionAura", vRoot, new Vector3(0f, 0.05f, 0f), 1.02f, new Color(1f, 0.84f, 0.16f));
                aura.SetActive(false);
                rig.evolutionTier3Aura = aura;

                // 3D Orbital Energy Aegis Guard Shield
                GameObject shieldRoot = new GameObject("CornermanShieldVisual");
                shieldRoot.transform.SetParent(vRoot, false);
                shieldRoot.transform.localPosition = Vector3.zero;
                MakeThinHollowRing("ShieldBaseHalo", shieldRoot.transform, new Vector3(0f, 0.09f, 0f), 0.92f, new Color(0.22f, 0.92f, 1f));

                Transform orbitPivot = new GameObject("ShieldOrbitPivot").transform;
                orbitPivot.SetParent(shieldRoot.transform, false);
                orbitPivot.localPosition = new Vector3(0f, 1.02f, 0f);
                rig.shieldOrbitPivot = orbitPivot;

                Color frameNavy = new Color(0.10f, 0.26f, 0.48f);
                Color coreCyan = new Color(0.24f, 0.94f, 1f);
                Color nodeGold = new Color(1f, 0.84f, 0.20f);
                for (int s = 0; s < 3; s++)
                {
                    float ang = s * 120f;
                    float rad = ang * Mathf.Deg2Rad;
                    GameObject buckler = new GameObject("AegisBuckler_" + s);
                    buckler.transform.SetParent(orbitPivot, false);
                    buckler.transform.localPosition = new Vector3(Mathf.Sin(rad) * 0.86f, 0f, Mathf.Cos(rad) * 0.86f);
                    buckler.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                    MakeSimpleChild("OuterFrame", PrimitiveType.Cube, buckler.transform, Vector3.zero, new Vector3(0.42f, 0.56f, 0.06f), frameNavy, 0.4f, 0.2f, false);
                    MakeSimpleChild("EnergyCore", PrimitiveType.Cube, buckler.transform, new Vector3(0f, 0f, 0.025f), new Vector3(0.32f, 0.44f, 0.05f), coreCyan, 0.8f, 0.1f, true);
                    MakeSimpleChild("TopCrest", PrimitiveType.Cube, buckler.transform, new Vector3(0f, 0.30f, 0.02f), new Vector3(0.20f, 0.10f, 0.07f), nodeGold, 0.7f, 0.3f, true);
                }
                shieldRoot.SetActive(false);
                rig.shieldVisual = shieldRoot;
            }
            else if (archetype == CharacterArchetype.StreetThug)
            {
                // Chunky taped street-brawler fists
                Color wrapCol = new Color(0.92f, 0.86f, 0.74f);
                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, wrapCol, true, 0.50f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, wrapCol, false, 0.50f);
            }
            else if (archetype == CharacterArchetype.FastKnifeThug)
            {
                // Sleek gleaming combat knife in right hand!
                AttachVisualAtWorldOffset("KnifeGuard", PrimitiveType.Cube, rig.rightHandSocket, vRoot,
                    new Vector3(0f, 0f, 0.12f), new Vector3(0.16f, 0.06f, 0.06f), new Color(1f, 0.82f, 0.18f), 0.7f, 0.5f);
                AttachVisualAtWorldOffset("KnifeBlade", PrimitiveType.Cube, rig.rightHandSocket, vRoot,
                    new Vector3(0f, 0f, 0.34f), new Vector3(0.06f, 0.10f, 0.44f), new Color(0.92f, 0.97f, 1f), 0.88f, 0.55f, true);
            }
            else if (archetype == CharacterArchetype.ArmoredBouncer)
            {
                // Snug glowing cyan tactical visor + Left-Forearm Mounted Tactical Riot Shield!
                AttachVisualAtWorldOffset("RiotVisor", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(0f, 0.10f, 0.17f), new Vector3(0.30f, 0.08f, 0.08f), new Color(0.22f, 0.92f, 1f), 0.8f, 0.1f, true);

                Color bouncerGlove = new Color(0.16f, 0.24f, 0.38f);
                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, bouncerGlove, true, 0.65f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, bouncerGlove, false, 0.65f);
                rig.armorShieldVisual = BuildRiotShield(vRoot);
            }
            else if (archetype == CharacterArchetype.SuitBodyguard)
            {
                // Sharp dark-suit VIP bodyguard: dark sunglasses + crimson tie + sleek black/gold knuckles
                AttachVisualAtWorldOffset("BodyguardShades", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(0f, 0.08f, 0.17f), new Vector3(0.28f, 0.06f, 0.06f), new Color(0.06f, 0.07f, 0.10f), 0.85f, 0.2f, false);
                AttachVisualAtWorldOffset("BodyguardTie", PrimitiveType.Cube, torsoBone, vRoot,
                    new Vector3(0f, 0.02f, 0.16f), new Vector3(0.08f, 0.28f, 0.04f), new Color(0.86f, 0.14f, 0.20f), 0.4f, 0.1f, false);
                Color guardGlove = new Color(0.14f, 0.16f, 0.22f);
                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, guardGlove, true, 0.56f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, guardGlove, false, 0.56f);
            }
            else if (archetype == CharacterArchetype.BloodhoundRival)
            {
                // Elite Rival Boxer (just like the player): crimson/gold boxing gloves + dark crimson trim
                Color rivalGlove = new Color(0.92f, 0.16f, 0.20f);
                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, rivalGlove, true, 0.62f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, rivalGlove, false, 0.62f);
                GameObject rivalAura = MakeThinHollowRing("RivalAura", vRoot, new Vector3(0f, 0.04f, 0f), 0.92f, new Color(0.95f, 0.25f, 0.20f));
                rig.bossAuraRing = rivalAura.transform;
            }
            else if (archetype == CharacterArchetype.MafiaBoss)
            {
                // Chairman Kang: True Mafia Crime Boss — dark fedora, shades, crimson tie, gold brass-knuckle gloves & aura
                Color bossGold = new Color(1f, 0.82f, 0.16f);
                Color fedoraDark = new Color(0.10f, 0.11f, 0.15f);
                AttachVisualAtWorldOffset("FedoraBrim", PrimitiveType.Cylinder, headBone, vRoot,
                    new Vector3(0f, 0.22f, 0f), new Vector3(0.48f, 0.025f, 0.48f), fedoraDark, 0.4f, 0.1f, false);
                AttachVisualAtWorldOffset("FedoraCrown", PrimitiveType.Cylinder, headBone, vRoot,
                    new Vector3(0f, 0.30f, 0f), new Vector3(0.30f, 0.10f, 0.32f), fedoraDark, 0.4f, 0.1f, false);
                AttachVisualAtWorldOffset("FedoraBand", PrimitiveType.Cylinder, headBone, vRoot,
                    new Vector3(0f, 0.25f, 0f), new Vector3(0.31f, 0.022f, 0.33f), new Color(0.86f, 0.14f, 0.18f), 0.4f, 0.1f, false);
                AttachVisualAtWorldOffset("MafiaShades", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(0f, 0.08f, 0.18f), new Vector3(0.28f, 0.06f, 0.06f), fedoraDark, 0.85f, 0.2f, false);
                AttachVisualAtWorldOffset("MafiaTie", PrimitiveType.Cube, torsoBone, vRoot,
                    new Vector3(0f, 0.02f, 0.17f), new Vector3(0.09f, 0.30f, 0.04f), new Color(0.88f, 0.12f, 0.18f), 0.45f, 0.1f, false);

                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, bossGold, true, 0.78f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, bossGold, false, 0.78f);

                GameObject bossAura = MakeThinHollowRing("BossCrimsonAura", vRoot, new Vector3(0f, 0.05f, 0f), 1.32f, new Color(1f, 0.22f, 0.18f));
                rig.bossAuraRing = bossAura.transform;
                rig.armorShieldVisual = BuildRiotShield(vRoot);
            }
            else if (archetype == CharacterArchetype.Boss)
            {
                // Kingpin Boss: Champion Gold Crown + Giant Spiked Gold Gauntlets + Crimson Ground Aura + Guard Shield!
                Color bossGold = new Color(1f, 0.82f, 0.16f);
                AttachVisualAtWorldOffset("BossCrownBase", PrimitiveType.Cylinder, headBone, vRoot,
                    new Vector3(0f, 0.28f, 0f), new Vector3(0.36f, 0.05f, 0.36f), bossGold, 0.75f, 0.55f, true);
                AttachVisualAtWorldOffset("CrownSpikeM", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(0f, 0.38f, 0.10f), new Vector3(0.09f, 0.20f, 0.09f), bossGold, 0.75f, 0.55f, true);
                AttachVisualAtWorldOffset("CrownSpikeL", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(-0.14f, 0.35f, 0.08f), new Vector3(0.08f, 0.15f, 0.08f), bossGold, 0.75f, 0.55f, true);
                AttachVisualAtWorldOffset("CrownSpikeR", PrimitiveType.Cube, headBone, vRoot,
                    new Vector3(0.14f, 0.35f, 0.08f), new Vector3(0.08f, 0.15f, 0.08f), bossGold, 0.75f, 0.55f, true);

                rig.leftGloveRenderer = BuildCartoonBoxingGlove(rig.leftHandSocket, vRoot, bossGold, true, 0.80f);
                rig.rightGloveRenderer = BuildCartoonBoxingGlove(rig.rightHandSocket, vRoot, bossGold, false, 0.80f);

                GameObject bossAura = MakeThinHollowRing("BossCrimsonAura", vRoot, new Vector3(0f, 0.05f, 0f), 1.32f, new Color(1f, 0.22f, 0.18f));
                rig.bossAuraRing = bossAura.transform;
                rig.armorShieldVisual = BuildRiotShield(vRoot);
            }

            // Ensure non-player archetypes without shields don't null-ref on armorShieldVisual check
            if (archetype != CharacterArchetype.PlayerBoxer && rig.armorShieldVisual == null)
            {
                rig.armorShieldVisual = BuildRiotShield(vRoot);
                rig.armorShieldVisual.SetActive(false);
            }
        }

        private static Renderer BuildCartoonBoxingGlove(Transform handSocket, Transform vRoot, Color gloveColor, bool isLeft, float sizeMult)
        {
            GameObject gloveRoot = new GameObject(isLeft ? "LeftBoxingGlove" : "RightBoxingGlove");
            gloveRoot.transform.position = handSocket.position;
            gloveRoot.transform.rotation = vRoot.rotation;
            gloveRoot.transform.localScale = Vector3.one;
            gloveRoot.transform.SetParent(handSocket, true);

            // Padded cartoon boxing glove silhouette: chunky rounded fist + thumb bulge + white taped wrist cuff!
            GameObject fist = MakeSimpleChild("GloveFist", PrimitiveType.Sphere, gloveRoot.transform,
                Vector3.zero, new Vector3(0.32f, 0.30f, 0.38f) * sizeMult, gloveColor, 0.42f, 0.06f, false);
            MakeSimpleChild("GloveThumb", PrimitiveType.Sphere, gloveRoot.transform,
                new Vector3(isLeft ? 0.12f : -0.12f, 0.02f, 0.05f) * sizeMult, new Vector3(0.16f, 0.16f, 0.20f) * sizeMult, gloveColor, 0.42f, 0.06f, false);
            MakeSimpleChild("GloveCuff", PrimitiveType.Cylinder, gloveRoot.transform,
                new Vector3(0f, 0.12f, -0.02f) * sizeMult, new Vector3(0.22f, 0.07f, 0.22f) * sizeMult, new Color(0.95f, 0.96f, 0.98f), 0.25f, 0f, false);

            return fist.GetComponent<Renderer>();
        }

        private static GameObject BuildRiotShield(Transform vRoot)
        {
            GameObject riotShield = new GameObject("ArmorGuardShield");
            riotShield.transform.SetParent(vRoot, false);
            riotShield.transform.localPosition = new Vector3(0f, 1.04f, 0.56f);
            riotShield.transform.localRotation = Quaternion.identity;

            // Badass beveled dark-steel tactical riot shield with ballistic viewport + gold/amber chevron + cyan energy edge
            Color steelFrame = new Color(0.10f, 0.15f, 0.22f);
            Color bevelSteel = new Color(0.24f, 0.30f, 0.40f);
            Color shieldNeon = new Color(0.18f, 0.90f, 1f);
            Color hazardGold = new Color(1f, 0.72f, 0.12f);

            MakeSimpleChild("ShieldPlate", PrimitiveType.Cube, riotShield.transform, Vector3.zero, new Vector3(0.76f, 0.98f, 0.07f), steelFrame, 0.55f, 0.40f, false);
            MakeSimpleChild("ShieldBevelL", PrimitiveType.Cube, riotShield.transform, new Vector3(-0.36f, 0f, 0.02f), new Vector3(0.08f, 0.96f, 0.08f), bevelSteel, 0.65f, 0.55f, false);
            MakeSimpleChild("ShieldBevelR", PrimitiveType.Cube, riotShield.transform, new Vector3(0.36f, 0f, 0.02f), new Vector3(0.08f, 0.96f, 0.08f), bevelSteel, 0.65f, 0.55f, false);
            MakeSimpleChild("ShieldTopRail", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, 0.47f, 0.025f), new Vector3(0.80f, 0.07f, 0.08f), shieldNeon, 0.75f, 0.15f, true);
            MakeSimpleChild("ShieldBotRail", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, -0.47f, 0.025f), new Vector3(0.80f, 0.07f, 0.08f), shieldNeon, 0.75f, 0.15f, true);
            MakeSimpleChild("ShieldViewport", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, 0.24f, 0.038f), new Vector3(0.52f, 0.16f, 0.05f), new Color(0.38f, 0.92f, 1f), 0.85f, 0.1f, true);
            MakeSimpleChild("ShieldChevronL", PrimitiveType.Cube, riotShield.transform, new Vector3(-0.12f, -0.10f, 0.04f), new Vector3(0.28f, 0.08f, 0.05f), hazardGold, 0.6f, 0.25f, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            MakeSimpleChild("ShieldChevronR", PrimitiveType.Cube, riotShield.transform, new Vector3(0.12f, -0.10f, 0.04f), new Vector3(0.28f, 0.08f, 0.05f), hazardGold, 0.6f, 0.25f, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            return riotShield;
        }

        private static GameObject MakeSimpleChild(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
            Color col, float smoothness, float metallic, bool emissive)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            KillCollider(go);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, smoothness, metallic, emissive);
            return go;
        }

        private static GameObject MakeThinHollowRing(string name, Transform parent, Vector3 localPos, float radius, Color col)
        {
            if (sharedThinRingMesh == null)
            {
                const int segs = 32;
                const float inner = 0.86f;
                const float outer = 1.00f;
                Mesh m = new Mesh { name = "ThinHollowHaloRing" };
                Vector3[] v = new Vector3[segs * 2];
                int[] tris = new int[segs * 6];
                for (int i = 0; i < segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    v[i * 2] = new Vector3(c * inner, 0f, s * inner);
                    v[i * 2 + 1] = new Vector3(c * outer, 0f, s * outer);
                    int next = (i + 1) % segs;
                    int t = i * 6;
                    tris[t]     = i * 2;
                    tris[t + 1] = next * 2 + 1;
                    tris[t + 2] = i * 2 + 1;
                    tris[t + 3] = i * 2;
                    tris[t + 4] = next * 2;
                    tris[t + 5] = next * 2 + 1;
                }
                m.vertices = v;
                m.triangles = tris;
                m.RecalculateNormals();
                sharedThinRingMesh = m;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(radius, 1f, radius);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedThinRingMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.6f, 0f, true);
            return go;
        }

        private static void KillCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                DestroyImmediate(c);
            }
        }
    }

    /// <summary>Tumbles a knocked-out enemy onto their back and shrinks out cleanly.</summary>
    public class KnockoutCorpseFX : MonoBehaviour
    {
        private Vector3 vel;
        private Vector3 startPos;
        private float elapsed;

        public void Launch(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            vel = dir.normalized * 5.2f;
            startPos = transform.position;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float tumbleT = Mathf.Clamp01(elapsed / 0.34f);

            if (tumbleT < 1f)
            {
                float arcY = Mathf.Sin(tumbleT * Mathf.PI) * 0.65f;
                Vector3 horiz = vel * Time.deltaTime * (1f - tumbleT * 0.6f);
                startPos += horiz;
                transform.position = new Vector3(startPos.x, 0.12f * tumbleT + arcY, startPos.z);
                transform.localRotation = Quaternion.Euler(-78f * tumbleT, transform.localEulerAngles.y, 0f);
            }
            else if (elapsed > 1.0f)
            {
                float shrinkT = Mathf.Clamp01((elapsed - 1.0f) / 0.35f);
                transform.localScale = Vector3.one * (1f - shrinkT);
                if (shrinkT >= 1f) Destroy(gameObject);
            }
        }
    }
}
