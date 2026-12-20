#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    public enum EnemyState { Sleeping, Chasing, WindingUp, Recovering, Staggered, Knockback }

    /// <summary>
    /// Controls sleeping wake-up, corridor chasing (Card 4), telegraphed red-flash
    /// melee wind-up with zero touch damage (Card 5), armored bouncer guard shields,
    /// Mini-Boss 'Knuckles' phases, wall-slam bonus damage, and cash loot drops (Card 6).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyController : MonoBehaviour
    {
        private static readonly List<EnemyController> activeEnemies = new List<EnemyController>();
        private static readonly float[] FeelerAngles = { 35f, -35f, 70f, -70f };
        private static MaterialPropertyBlock telegraphPropBlock;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        public static IReadOnlyList<EnemyController> ActiveEnemies => activeEnemies;

        [Header("Data Asset")]
        [SerializeField] private EnemyDataSO data;
        [SerializeField] private bool isBoss;
        [SerializeField] private bool isFastDasher;

        private float difficultyHpMult = 1f;
        private float difficultyDmgMult = 1f;

        [Header("Visual References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private CharacterAnimatorRig animatorRig;
        [SerializeField] private GameObject armorShieldVisual;
        [SerializeField] private Transform telegraphRing;
        [SerializeField] private Renderer telegraphRingRenderer;
        [SerializeField] private GameObject sleepIndicator;
        [SerializeField] private Transform hpBarFill;
        [SerializeField] private GameObject hpBarRoot;
        [SerializeField] private GameObject shieldBarRoot;

        [Header("Loot Prefab")]
        [SerializeField] private LootPickup cashPickupPrefab;

        [Header("Boss Backup Thugs (Optional)")]
        [SerializeField] private EnemyController[] bossBackupEnemies;

        public EnemyDataSO Data => data;
        public bool IsBoss => isBoss || (data is BossDataSO);
        public bool IsFastDasher => isFastDasher;
        public string DisplayName => data != null ? data.displayName : gameObject.name;
        public EnemyState State { get; private set; } = EnemyState.Sleeping;
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float HealthNormalized => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
        public bool IsArmored { get; private set; }
        public bool IsUnstoppableSlam { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasHitPlayer { get; private set; }
        public float BodyRadius { get; private set; } = 0.55f;

        private Rigidbody rb;
        private Color baseBodyColor;
        private float stateTimer;
        private float windUpDuration;
        private float attackCooldownTimer;
        private float whiteFlashTimer;
        private float zzzFloatTimer;
        private float interruptPoiseTimer;
        private int attacksCompleted;
        private float flankSlotAngle;
        private static int flankSlotCounter;

        // Knockback & wall slam state
        private Vector3 knockbackVelocity;
        private Vector3 lastHitDirection = Vector3.back;
        private bool lastHitWasHeavyOrCrit;
        private bool canWallSlam;
        private float wallSlamBonusDmg;
        private float wallSlamMinSpd;

        // Smart obstacle avoidance & stuck recovery
        private float avoidSideTimer;
        private float avoidSideSign = 1f;
        private Vector3 stuckCheckPos;
        private float stuckCheckTimer;

        // Boss phase tracking
        private int bossCombosDone;
        private int bossHitsInCurrentCombo;
        private bool bossInGuardPhase;
        private float bossGuardPhaseTimer;
        private float bossCircleTimer;
        private float bossCircleSign = 1f;
        private bool bossSummonedBackup;

        // Checkpoint respawn origin (captured once world placement finishes)
        private Vector3 spawnPosition;
        private Quaternion spawnRotation = Quaternion.identity;
        private bool spawnOriginCaptured;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.sleepThreshold = 0f;

            CapsuleCollider cap = GetComponent<CapsuleCollider>();
            if (cap != null) BodyRadius = cap.radius * Mathf.Max(transform.localScale.x, transform.localScale.z);

            MaxHealth = (data != null ? data.maxHealth : 40f) * difficultyHpMult * SaveManager.GetDifficultyHpMult();
            CurrentHealth = MaxHealth;
            IsArmored = data != null && data.startsArmored;
            float[] flankSlots = new float[] { 0f, -52f, 52f, -108f, 108f, 155f };
            flankSlotAngle = flankSlots[Mathf.Abs(flankSlotCounter++) % flankSlots.Length];

            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                baseBodyColor = data != null ? data.bodyColor : bodyRenderer.material.color;
                bodyRenderer.material.color = baseBodyColor;
            }

            UpdateArmorVisual();
            SetTelegraphVisible(false, 0f);
            UpdateHpBar();
        }

        private void Start()
        {
            if (!spawnOriginCaptured)
            {
                spawnPosition = transform.position;
                spawnRotation = transform.rotation;
                spawnOriginCaptured = true;
            }
        }

        public void SetSpawnOrigin(Vector3 worldPos, Quaternion worldRot)
        {
            spawnPosition = worldPos;
            spawnRotation = worldRot;
            spawnOriginCaptured = true;
        }

        /// <summary>
        /// Resets a still-living enemy/boss back to 100% HP, initial guard/shield state,
        /// and its spawn position when the player respawns at a Section Checkpoint.
        /// Already-killed enemies from prior cleared sections stay dead.
        /// </summary>
        public void ResetForCheckpointRespawn()
        {
            if (IsDead || !gameObject.activeInHierarchy) return;

            if (!spawnOriginCaptured)
            {
                spawnPosition = transform.position;
                spawnRotation = transform.rotation;
                spawnOriginCaptured = true;
            }

            CurrentHealth = MaxHealth;
            IsArmored = data != null && data.startsArmored;
            IsUnstoppableSlam = false;
            HasHitPlayer = false;
            State = EnemyState.Sleeping;

            stateTimer = 0f;
            attackCooldownTimer = 0.45f;
            whiteFlashTimer = 0f;
            interruptPoiseTimer = 0f;
            attacksCompleted = 0;
            knockbackVelocity = Vector3.zero;
            canWallSlam = false;
            avoidSideTimer = 0f;
            stuckCheckTimer = 0f;

            bossCombosDone = 0;
            bossHitsInCurrentCombo = 0;
            bossInGuardPhase = false;
            bossGuardPhaseTimer = 0f;
            bossCircleTimer = 0f;
            bossSummonedBackup = false;

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.position = spawnPosition;
                rb.rotation = spawnRotation;
            }
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);

            if (visualRoot != null && animatorRig == null) visualRoot.localScale = Vector3.one;
            if (animatorRig != null)
            {
                animatorRig.RestoreBaseColors();
                animatorRig.SetEngagedGuard(false, false);
            }
            else if (bodyRenderer != null && bodyRenderer.material != null)
            {
                bodyRenderer.material.color = baseBodyColor;
            }

            if (sleepIndicator != null) sleepIndicator.SetActive(true);
            SetTelegraphVisible(false, 0f);
            UpdateArmorVisual();
            UpdateHpBar();
        }

        public static int ResetAllLivingEnemiesForCheckpointRespawn()
        {
            int resetCount = 0;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyController e = activeEnemies[i];
                if (e != null && !e.IsDead && e.gameObject.activeInHierarchy)
                {
                    e.ResetForCheckpointRespawn();
                    resetCount++;
                }
            }
            return resetCount;
        }

        public void ApplyDifficultyScaling(float hpMult, float dmgMult, bool fastDash = false)
        {
            difficultyHpMult = Mathf.Max(0.5f, hpMult);
            difficultyDmgMult = Mathf.Max(0.5f, dmgMult) * SaveManager.GetDifficultyDmgMult();
            isFastDasher = fastDash;
            MaxHealth = (data != null ? data.maxHealth : 40f) * difficultyHpMult * SaveManager.GetDifficultyHpMult();
            CurrentHealth = MaxHealth;
            UpdateHpBar();
        }

        private void OnEnable()
        {
            if (!activeEnemies.Contains(this)) activeEnemies.Add(this);
        }

        private void OnDisable()
        {
            activeEnemies.Remove(this);
        }

        private void Update()
        {
            if (IsDead || !GameManager.IsPlaying) return;

            if (attackCooldownTimer > 0f) attackCooldownTimer -= Time.deltaTime;
            if (interruptPoiseTimer > 0f) interruptPoiseTimer -= Time.deltaTime;

            // Hit flash restore
            if (whiteFlashTimer > 0f)
            {
                whiteFlashTimer -= Time.deltaTime;
                if (whiteFlashTimer <= 0f && State != EnemyState.WindingUp)
                {
                    if (animatorRig != null) animatorRig.RestoreBaseColors();
                    else if (bodyRenderer != null) bodyRenderer.material.color = baseBodyColor;
                }
            }

            // Boss guard phase timeout
            BossDataSO bossData = data as BossDataSO;
            if (IsBoss && bossInGuardPhase && bossData != null)
            {
                bossGuardPhaseTimer -= Time.deltaTime;
                if (bossGuardPhaseTimer <= 0f)
                {
                    ExitBossGuardPhase(false);
                }
            }
            else if (IsBoss && bossCircleTimer > 0f)
            {
                bossCircleTimer -= Time.deltaTime;
            }

            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || player.IsDead)
            {
                if (animatorRig != null) animatorRig.SetEngagedGuard(false, false);
                return;
            }

            float distToPlayer = FlatDistance(transform.position, player.transform.position);
            if (animatorRig != null)
            {
                bool engaged = State != EnemyState.Sleeping && !IsDead;
                float closeGuardDist = data != null ? Mathf.Max(data.attackRange * 2.3f, 4.6f) : 4.6f;
                bool inCloseRange = distToPlayer <= closeGuardDist
                    || State == EnemyState.WindingUp
                    || State == EnemyState.Recovering
                    || State == EnemyState.Staggered
                    || (IsBoss && (bossInGuardPhase || bossCircleTimer > 0f));
                animatorRig.SetEngagedGuard(engaged, inCloseRange);
            }

            switch (State)
            {
                case EnemyState.Sleeping:
                    AnimateSleeping();
                    if (distToPlayer <= data.wakeRadius)
                    {
                        WakeUp(true);
                    }
                    break;

                case EnemyState.Chasing:
                    if (distToPlayer <= data.attackRange && attackCooldownTimer <= 0f)
                    {
                        BeginWindUp();
                    }
                    break;

                case EnemyState.WindingUp:
                    stateTimer += Time.deltaTime;
                    float progress = Mathf.Clamp01(stateTimer / Mathf.Max(0.05f, windUpDuration));
                    UpdateWindUpVisual(progress);
                    if (stateTimer >= windUpDuration)
                    {
                        CompleteWindUpAttack(player);
                    }
                    break;

                case EnemyState.Recovering:
                case EnemyState.Staggered:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        State = EnemyState.Chasing;
                        if (visualRoot != null && animatorRig == null) visualRoot.localScale = Vector3.one;
                    }
                    break;

                case EnemyState.Knockback:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        canWallSlam = false;
                        State = EnemyState.Chasing;
                    }
                    break;
            }
        }

        private void FixedUpdate()
        {
            // Never let physics collisions spin enemies uncontrollably!
            rb.angularVelocity = Vector3.zero;

            if (IsDead || !GameManager.IsPlaying)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || player.IsDead)
            {
                rb.linearVelocity = Vector3.zero;
                return;
            }

            if (State == EnemyState.Knockback)
            {
                rb.linearVelocity = new Vector3(knockbackVelocity.x, rb.linearVelocity.y, knockbackVelocity.z);
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 18f * Time.fixedDeltaTime);
                return;
            }

            if (State == EnemyState.Chasing)
            {
                Vector3 toPlayer = player.transform.position - rb.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (dist > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, targetRot, data.turnSpeed * Time.fixedDeltaTime));
                }

                // Smart Boss Lateral Weave Phase: circles the player between combos (Hook catches lateral movement!)
                float velBlend = Mathf.Clamp01(14f * Time.fixedDeltaTime);
                if (IsBoss && !bossInGuardPhase && bossCircleTimer > 0f && dist > 0.25f)
                {
                    Vector3 radialDir = toPlayer.normalized;
                    Vector3 lateralDir = Vector3.Cross(Vector3.up, radialDir) * bossCircleSign;
                    float targetDist = data.attackRange * 1.05f;
                    float radialBias = Mathf.Clamp((dist - targetDist) * 0.8f, -0.5f, 0.7f);
                    Vector3 weaveDir = (lateralDir + radialDir * radialBias).normalized;
                    weaveDir = SteerAroundObstacles(weaveDir);
                    Vector3 weaveVel = weaveDir * (data.moveSpeed * 1.15f);
                    Vector3 curVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                    Vector3 smoothed = Vector3.Lerp(curVel, weaveVel, velBlend);
                    rb.linearVelocity = new Vector3(smoothed.x, rb.linearVelocity.y, smoothed.z);
                }
                // Stop advancing smoothly once within attackRange so we never push or jank into the player
                else if (dist > data.attackRange * 0.92f)
                {
                    float speed = data.moveSpeed;
                    if (IsBoss && bossInGuardPhase && data is BossDataSO bData)
                    {
                        speed *= bData.guardMoveSpeedMultiplier;
                    }

                    // Smooth approach deceleration as enemy closes into strike distance
                    float approachFactor = Mathf.Clamp01((dist - data.attackRange * 0.85f) / 0.85f);
                    speed *= Mathf.Lerp(0.35f, 1.0f, approachFactor);

                    // Tactical Flanking: when approaching from medium range, fan out around the player
                    // so enemy packs surround the player (forcing footwork & HOOK [2] crowd sweeps)!
                    Vector3 moveDir = toPlayer.normalized;
                    if (!IsBoss && dist > data.attackRange * 1.15f && dist < 5.6f && Mathf.Abs(flankSlotAngle) > 5f)
                    {
                        Vector3 desiredSlot = player.transform.position - Quaternion.Euler(0f, flankSlotAngle, 0f) * (toPlayer.normalized * (data.attackRange * 0.88f));
                        Vector3 toSlot = desiredSlot - rb.position;
                        toSlot.y = 0f;
                        if (toSlot.sqrMagnitude > 0.04f) moveDir = Vector3.Lerp(moveDir, toSlot.normalized, 0.65f).normalized;
                    }

                    moveDir = SteerAroundObstacles(moveDir);
                    Vector3 targetVel = moveDir * speed;
                    Vector3 curVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                    Vector3 smoothed = Vector3.Lerp(curVel, targetVel, velBlend);
                    rb.linearVelocity = new Vector3(smoothed.x, rb.linearVelocity.y, smoothed.z);
                }
                else
                {
                    Vector3 curVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                    Vector3 decel = Vector3.Lerp(curVel, Vector3.zero, Mathf.Clamp01(16f * Time.fixedDeltaTime));
                    rb.linearVelocity = new Vector3(decel.x, rb.linearVelocity.y, decel.z);
                }
            }
            else
            {
                // Still face player during wind-up, but zero horizontal velocity (no touch damage!)
                if (State == EnemyState.WindingUp)
                {
                    Vector3 toPlayer = player.transform.position - rb.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, targetRot, data.turnSpeed * 0.5f * Time.fixedDeltaTime));
                    }
                }
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
        }

        private void AnimateSleeping()
        {
            zzzFloatTimer += Time.deltaTime * 2.5f;
            if (sleepIndicator != null)
            {
                sleepIndicator.transform.localPosition = new Vector3(0f, 2.3f + Mathf.Sin(zzzFloatTimer) * 0.12f, 0f);
            }
        }

        public void WakeUp(bool alertNearby)
        {
            if (State != EnemyState.Sleeping || IsDead) return;

            State = EnemyState.Chasing;
            if (sleepIndicator != null) sleepIndicator.SetActive(false);

            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, "!", new Color(1f, 0.9f, 0.2f), 1.3f);
            SfxPlayer.Play(SfxType.EnemyWake);

            if (IsBoss && GameManager.Instance != null)
            {
                GameManager.Instance.SetActiveBoss(this);
            }

            if (alertNearby && data != null)
            {
                for (int i = 0; i < activeEnemies.Count; i++)
                {
                    EnemyController other = activeEnemies[i];
                    if (other != null && other != this && other.State == EnemyState.Sleeping)
                    {
                        if (FlatDistance(transform.position, other.transform.position) <= data.alertRadius)
                        {
                            other.WakeUp(false);
                        }
                    }
                }
            }
        }

        private void BeginWindUp()
        {
            State = EnemyState.WindingUp;
            stateTimer = 0f;
            attacksCompleted++;

            // Unstoppable Heavy AoE Slam: forces the player to MOVE & DODGE out of the danger ring!
            // Triggers on Boss Guard Slams, every 2nd Armored Bouncer swing, and every 3rd elite swing!
            int lvl = GameManager.Instance != null ? GameManager.Instance.CurrentLevelNumber : 1;
            IsUnstoppableSlam = (IsBoss && (bossInGuardPhase || attacksCompleted % 2 == 0))
                || (data != null && data.startsArmored && attacksCompleted % 2 == 0)
                || (lvl >= 2 && isFastDasher && attacksCompleted % 3 == 0);

            BossDataSO bossData = data as BossDataSO;
            if (IsBoss && bossData != null)
            {
                windUpDuration = (bossInGuardPhase || IsUnstoppableSlam) ? bossData.guardSlamWindUpTime : bossData.rushWindUpTime;
            }
            else
            {
                windUpDuration = IsUnstoppableSlam ? Mathf.Max(0.82f, data.windUpTime * 1.28f) : data.windUpTime;
            }

            if (IsUnstoppableSlam)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.55f, "DODGE SLAM!", new Color(1f, 0.62f, 0.08f), 1.30f);
            }
            else
            {
                // Crisp amber overhead '!' charge spark so wind-up unmistakably reads as an incoming attack!
                FloatingText.Spawn(transform.position + Vector3.up * 2.45f, "!", new Color(1f, 0.72f, 0.04f), 1.35f);
            }
            FxSpawner.Burst(transform.position + Vector3.up * 2.15f, new Color(1f, 0.72f, 0.04f), 6);

            SetTelegraphVisible(true, 0.1f);
            SfxPlayer.Play(SfxType.EnemyWindUp);
        }

        private void UpdateWindUpVisual(float progress)
        {
            // Normal wind-up flashes bright red (Interrupt with JAB [1]!);
            // Unstoppable Heavy Slam flashes blazing orange-gold (MOVE & DODGE out of ring!).
            bool pulse = Mathf.Sin(progress * Mathf.PI * 7f) >= -0.2f;
            Color windColor = IsUnstoppableSlam
                ? (pulse ? new Color(1f, 0.62f, 0.08f) : new Color(1f, 0.22f, 0.08f))
                : (pulse ? new Color(1f, 0.16f, 0.16f) : Color.Lerp(baseBodyColor, Color.red, 0.65f));
            if (animatorRig != null)
            {
                bool useLeftWindUp = !IsArmored && !IsUnstoppableSlam && (attacksCompleted % 2 == 1);
                animatorRig.FlashTint(windColor);
                animatorRig.SetWindUpState(true, progress, useLeftWindUp);
            }
            else if (bodyRenderer != null)
            {
                bodyRenderer.material.color = windColor;
            }

            if (visualRoot != null && animatorRig == null)
            {
                float swell = 1f + 0.14f * progress;
                visualRoot.localScale = new Vector3(swell, 1f - 0.08f * progress, swell);
            }

            SetTelegraphVisible(true, progress);
        }

        private void CompleteWindUpAttack(PlayerHealth player)
        {
            bool wasHeavySlam = IsUnstoppableSlam;
            IsUnstoppableSlam = false;
            SetTelegraphVisible(false, 0f);
            if (animatorRig != null)
            {
                animatorRig.SetWindUpState(false, 0f);
                animatorRig.RestoreBaseColors();
                bool useLeft = !IsArmored && !wasHeavySlam && (attacksCompleted % 2 == 1);
                BoxingStance attackStance = (IsArmored || wasHeavySlam)
                    ? BoxingStance.Uppercut
                    : (useLeft ? BoxingStance.Jab : BoxingStance.Hook);
                animatorRig.TriggerPunch(attackStance, useLeft);
            }
            if (IsArmored)
            {
                FxSpawner.Burst(transform.position + transform.forward * 0.9f + Vector3.up * 1.0f, new Color(0.24f, 0.88f, 1f), 8);
                SfxPlayer.Play(SfxType.GuardBreak);
            }
            else
            {
                if (bodyRenderer != null) bodyRenderer.material.color = baseBodyColor;
                if (visualRoot != null && animatorRig == null) visualRoot.localScale = new Vector3(1.18f, 0.9f, 1.25f);
            }

            BossDataSO bossData = data as BossDataSO;
            float hitRadius = wasHeavySlam ? Mathf.Max(data.hitRadius * 1.42f, 3.15f) : data.hitRadius;
            float dmg = data.attackDamage * difficultyDmgMult * (wasHeavySlam ? 1.55f : 1f);

            if (IsBoss && bossData != null)
            {
                hitRadius = (bossInGuardPhase || wasHeavySlam) ? Mathf.Max(bossData.guardSlamRadius, 3.6f) : data.hitRadius;
                dmg = ((bossInGuardPhase || wasHeavySlam) ? bossData.guardSlamDamage : bossData.rushDamage) * difficultyDmgMult;
            }

            if (isFastDasher)
            {
                // Smooth velocity-based lunge instead of instant MovePosition teleport!
                knockbackVelocity = transform.forward * 7.0f;
                State = EnemyState.Knockback;
                stateTimer = 0.14f;
                canWallSlam = false;
            }

            if (wasHeavySlam)
            {
                FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.18f, hitRadius, new Color(1f, 0.42f, 0.10f));
                FxSpawner.Burst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.56f, 0.12f), 26);
                CameraFollow.Shake(0.32f, 0.24f);
            }
            else
            {
                FxSpawner.Burst(transform.position + transform.forward * 1.1f + Vector3.up * 1.0f, new Color(1f, 0.25f, 0.2f), 14);
            }

            float distToPlayer = FlatDistance(transform.position, player.transform.position);
            if (distToPlayer <= hitRadius && HasMeleeLineOfSight(transform.position, player.transform.position))
            {
                HasHitPlayer = true;
                player.TakeDamage(dmg);
                // Heavy Slam knocks the player back slightly if they stood inside the ring!
                if (wasHeavySlam)
                {
                    Rigidbody pRb = player.GetComponent<Rigidbody>();
                    if (pRb != null)
                    {
                        Vector3 push = player.transform.position - transform.position;
                        push.y = 0f;
                        if (push.sqrMagnitude > 0.01f) pRb.MovePosition(pRb.position + push.normalized * 0.85f);
                    }
                }
            }
            else if (wasHeavySlam)
            {
                // Reward cleanly moving out of the Heavy Slam danger zone!
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.3f, "DODGED!", new Color(0.28f, 1f, 0.56f), 1.22f);
            }

            // Boss combo & guard phase cycle
            if (IsBoss && bossData != null)
            {
                if (bossInGuardPhase)
                {
                    CameraFollow.Shake(0.32f, 0.25f);
                    attackCooldownTimer = data.attackCooldown * SaveManager.GetDifficultyCooldownMult();
                }
                else
                {
                    bossHitsInCurrentCombo++;
                    if (bossHitsInCurrentCombo < bossData.rushComboHits)
                    {
                        attackCooldownTimer = bossData.comboGap;
                    }
                    else
                    {
                        bossHitsInCurrentCombo = 0;
                        bossCombosDone++;
                        attackCooldownTimer = data.attackCooldown * SaveManager.GetDifficultyCooldownMult();
                        if (bossCombosDone >= bossData.combosBeforeGuard)
                        {
                            bossCircleTimer = 0f;
                            EnterBossGuardPhase(bossData);
                        }
                        else
                        {
                            bossCircleTimer = 1.35f;
                            bossCircleSign = Random.value < 0.5f ? 1f : -1f;
                            FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "WEAVE! USE HOOK!", new Color(1f, 0.72f, 0.22f), 1.0f);
                        }
                    }
                }
            }
            else
            {
                attackCooldownTimer = data.attackCooldown * SaveManager.GetDifficultyCooldownMult();
            }

            State = EnemyState.Recovering;
            stateTimer = data.recoverTime;
        }

        private void EnterBossGuardPhase(BossDataSO bossData)
        {
            bossInGuardPhase = true;
            bossCombosDone = 0;
            bossGuardPhaseTimer = bossData.guardPhaseDuration;
            IsArmored = true;
            UpdateArmorVisual();
            FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "GUARD UP! USE UPPERCUT!", new Color(0.3f, 0.85f, 1f), 1.05f);
        }

        private void ExitBossGuardPhase(bool brokenByUppercut)
        {
            bossInGuardPhase = false;
            IsArmored = false;
            UpdateArmorVisual();

            if (brokenByUppercut && data is BossDataSO bossData)
            {
                State = EnemyState.Staggered;
                stateTimer = bossData.vulnerableTime;
                FloatingText.Spawn(transform.position + Vector3.up * 2.7f, "BOSS STUNNED!", new Color(1f, 0.9f, 0.2f), 1.4f);
            }
        }

        /// <summary>Processes a player punch hitting this enemy (Cards 2, 3, 5).</summary>
        public HitResult ReceiveHit(HitInfo hit)
        {
            if (IsDead) return HitResult.None;
            lastHitDirection = hit.direction;

            if (State == EnemyState.Sleeping) WakeUp(true);

            HitResult result = HitResult.Landed;
            float finalDamage = hit.damage;
            bool wasArmoredAtImpact = IsArmored;

            // 0) Rock-Paper-Scissors Matchup: Fast Knife Thugs SIDESTEP & EVADE slow Uppercuts (85%) and slow Hooks (45%)!
            // Forces players to switch to fast JAB [1] to catch & interrupt agile Knife Thugs!
            if (isFastDasher && !IsArmored && State != EnemyState.Staggered)
            {
                float evadeChance = hit.stance == BoxingStance.Uppercut ? 0.85f : (hit.stance == BoxingStance.Hook ? 0.45f : 0f);
                if (evadeChance > 0f && Random.value < evadeChance)
                {
                    // Smooth velocity-based sidestep instead of instant MovePosition teleport!
                    Vector3 sideDir = Vector3.Cross(Vector3.up, hit.direction).normalized * (Random.value < 0.5f ? 1f : -1f);
                    if (IsObstacleBlocked(rb.position, sideDir, 1.0f)) sideDir = -sideDir;
                    knockbackVelocity = sideDir * 6.0f;
                    State = EnemyState.Knockback;
                    stateTimer = 0.16f;
                    canWallSlam = false;
                    FxSpawner.Burst(transform.position + Vector3.up * 1.0f, new Color(1f, 0.25f, 0.72f), 8);
                    FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "EVADED!", new Color(0.32f, 0.94f, 1f), 1.0f);
                    SfxPlayer.Play(SfxType.Blocked);
                    return HitResult.Blocked;
                }
            }

            // 1) Check Armored Guard vs Uppercut (Card 3)
            if (IsArmored)
            {
                if (hit.breaksArmor)
                {
                    IsArmored = false;
                    UpdateArmorVisual();
                    result |= HitResult.GuardBroken;

                    SetTelegraphVisible(false, 0f);
                    if (IsBoss && bossInGuardPhase)
                    {
                        ExitBossGuardPhase(true);
                    }
                    else
                    {
                        State = EnemyState.Staggered;
                        stateTimer = data.guardBreakStaggerTime;
                    }

                    FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "SHIELD BROKEN!", new Color(1f, 0.85f, 0.2f), 1.15f);
                    FxSpawner.Burst(transform.position + Vector3.up * 1.2f, new Color(0.24f, 0.92f, 1f), 10);
                    FxSpawner.Burst(transform.position + Vector3.up * 1.1f, new Color(0.75f, 0.82f, 0.90f), 8);
                    FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.18f, 1.8f, new Color(0.3f, 0.92f, 1f));
                    if (GameManager.Instance != null) GameManager.Instance.HitStop(0.05f);
                    CameraFollow.Shake(0.22f, 0.14f);
                    SfxPlayer.Play(SfxType.GuardBreak);
                }
                else
                {
                    // True Riot Shield Armor: Jab & Hook bounce off for 5% chip damage — MUST switch to UPPERCUT [3]!
                    finalDamage = Mathf.Max(1f, finalDamage * Mathf.Min(data.armoredDamageMultiplier, 0.05f));
                    result |= HitResult.Blocked;
                    FxSpawner.Burst(transform.position + Vector3.up * 1.15f - hit.direction * 0.4f, new Color(0.32f, 0.90f, 1f), 10);
                    FloatingText.Spawn(transform.position + Vector3.up * 2.25f, "SHIELD! USE UPPERCUT!", new Color(0.42f, 0.92f, 1f), 1.0f);
                    SfxPlayer.Play(SfxType.Blocked);
                }
            }

            // 2) Check Jab Interrupt during Red-Flash Wind-Up (Cards 3 & 5)
            // Unstoppable Heavy Slams & Poise-protected swings CANNOT be Jab-interrupted — MOVE or HOOK!
            if (State == EnemyState.WindingUp && hit.interruptsWindUp && !IsArmored)
            {
                if (IsUnstoppableSlam)
                {
                    FloatingText.Spawn(transform.position + Vector3.up * 2.6f, "UNSTOPPABLE! DODGE!", new Color(1f, 0.54f, 0.12f), 1.15f);
                }
                else if (interruptPoiseTimer > 0f)
                {
                    FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "POISE! MOVE!", new Color(1f, 0.76f, 0.22f), 1.02f);
                }
                else
                {
                    SetTelegraphVisible(false, 0f);
                    if (animatorRig != null)
                    {
                        animatorRig.SetWindUpState(false, 0f);
                        animatorRig.RestoreBaseColors();
                    }
                    State = EnemyState.Staggered;
                    stateTimer = data.staggerTime;
                    interruptPoiseTimer = data.staggerTime + 2.6f; // prevents infinite standing-still Jab stunlock!
                    attackCooldownTimer = data.attackCooldown * 0.7f;
                    result |= HitResult.Interrupted;

                    if (GameManager.Instance != null) GameManager.Instance.RegisterInterrupt();
                    FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "INTERRUPTED!", new Color(0.2f, 1f, 1f), 1.3f);
                    FxSpawner.Burst(transform.position + Vector3.up * 1.3f, new Color(0.2f, 1f, 1f), 22);
                    SfxPlayer.Play(SfxType.Interrupt);
                }
            }

            // 2.5) Rock-Paper-Scissors Stance Matchup Scaling (no single stance dominates every enemy!)
            if ((result & HitResult.Blocked) == 0)
            {
                if (hit.stance == BoxingStance.Jab && isFastDasher)
                {
                    finalDamage *= 1.45f; // JAB excels at catching agile Knife Thugs!
                }
                else if (hit.stance == BoxingStance.Hook && IsBoss && bossCircleTimer > 0f)
                {
                    finalDamage *= 1.35f; // HOOK catches Boss lateral weave!
                }
                else if (hit.stance == BoxingStance.Hook && !isFastDasher && !IsBoss && (data == null || !data.startsArmored))
                {
                    finalDamage *= 1.25f; // HOOK cleaves through Street Thug packs!
                }
                else if (hit.stance == BoxingStance.Uppercut)
                {
                    bool heavyMatchup = wasArmoredAtImpact || IsBoss || (data != null && data.startsArmored) || State == EnemyState.Staggered;
                    finalDamage *= heavyMatchup ? 1.45f : 0.85f; // Strong vs Bouncers/Armor/Staggered, sluggish vs light thugs!
                }
            }

            // 3) Apply Damage + Stylized Directional Blood Spray & Floor Splatter!
            if ((result & HitResult.Blocked) == 0)
            {
                lastHitWasHeavyOrCrit = hit.breaksArmor || hit.stance == BoxingStance.Hook || hit.stance == BoxingStance.Uppercut;
                int dropCount = hit.stance == BoxingStance.Uppercut ? 16 : (hit.stance == BoxingStance.Hook ? 12 : 9);
                FxSpawner.BloodSpray(transform.position + Vector3.up * 1.15f, hit.direction, dropCount);
                if (hit.stance != BoxingStance.Jab || Random.value < 0.55f)
                {
                    float splatScale = hit.stance == BoxingStance.Uppercut ? 0.92f : 0.62f;
                    FxSpawner.BloodSplat(transform.position + hit.direction * Random.Range(0.35f, 0.85f), splatScale);
                }
            }
            ApplyDamage(finalDamage, hit.stance);

            if (IsDead)
            {
                result |= HitResult.Killed;
                return result;
            }

            // 4) Apply Knockback & Wall-Slam potential (Card 3)
            float kbMult = (IsArmored || IsUnstoppableSlam) ? 0.10f : data.knockbackMultiplier;
            float kbSpeed = hit.knockbackSpeed * kbMult;
            if (kbSpeed > 0.5f && State != EnemyState.WindingUp)
            {
                knockbackVelocity = hit.direction * kbSpeed;
                canWallSlam = hit.causesWallSlam;
                wallSlamBonusDmg = hit.wallSlamBonusDamage;
                wallSlamMinSpd = hit.wallSlamMinSpeed;

                if (State != EnemyState.Staggered || hit.causesWallSlam)
                {
                    State = EnemyState.Knockback;
                    stateTimer = hit.knockbackDuration;
                }
            }

            return result;
        }

        private void ApplyDamage(float amount, BoxingStance stance)
        {
            if (IsDead) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            UpdateHpBar();

            // White hit flash across whole character
            if (animatorRig != null)
            {
                animatorRig.FlashTint(Color.white);
                whiteFlashTimer = 0.09f;
            }
            else if (bodyRenderer != null)
            {
                bodyRenderer.material.color = Color.white;
                whiteFlashTimer = 0.09f;
            }

            Color numColor = stance == BoxingStance.Uppercut
                ? new Color(1f, 0.85f, 0.2f)
                : (stance == BoxingStance.Hook ? new Color(1f, 0.6f, 0.2f) : Color.white);

            FloatingText.Spawn(transform.position + Vector3.up * 1.9f, "-" + Mathf.Max(1, Mathf.RoundToInt(amount)), numColor, 1.05f);
            SfxPlayer.Play(stance == BoxingStance.Uppercut ? SfxType.PunchHeavy : SfxType.PunchLight);

            // Boss 50% HP backup thug wake-up
            if (IsBoss && !bossSummonedBackup && data is BossDataSO bossData)
            {
                if (HealthNormalized <= bossData.summonAtHealthPercent)
                {
                    bossSummonedBackup = true;
                    FloatingText.Spawn(transform.position + Vector3.up * 2.8f, "BACKUP CALLED!", new Color(1f, 0.4f, 0.2f), 1.35f);
                    if (bossBackupEnemies != null)
                    {
                        for (int i = 0; i < bossBackupEnemies.Length; i++)
                        {
                            if (bossBackupEnemies[i] != null) bossBackupEnemies[i].WakeUp(false);
                        }
                    }
                }
            }

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (IsDead || !canWallSlam || State != EnemyState.Knockback) return;

            // Ignore floor and other characters; slam into walls/dumpsters/crates
            if (collision.contacts.Length > 0 && Mathf.Abs(collision.contacts[0].normal.y) < 0.4f)
            {
                if (collision.gameObject.GetComponent<PlayerHealth>() != null) return;
                if (collision.gameObject.GetComponent<EnemyController>() != null) return;

                if (knockbackVelocity.magnitude >= wallSlamMinSpd)
                {
                    canWallSlam = false;
                    FloatingText.Spawn(transform.position + Vector3.up * 2.4f, $"WALL SLAM! -{Mathf.RoundToInt(wallSlamBonusDmg)}", new Color(1f, 0.5f, 0.1f), 1.35f);
                    FxSpawner.Burst(collision.contacts[0].point + Vector3.up * 0.8f, new Color(1f, 0.6f, 0.15f), 26);
                    CameraFollow.Shake(0.28f, 0.2f);
                    ApplyDamage(wallSlamBonusDmg, BoxingStance.Uppercut);
                }
            }
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            SetTelegraphVisible(false, 0f);
            if (hpBarRoot != null) hpBarRoot.SetActive(false);

            // Tumble-back KO body just like Walkers Attack!
            if (animatorRig != null)
            {
                animatorRig.SpawnKnockoutTumble(lastHitDirection);
            }

            // Compact Stylized KO Blood Spray + Single Small Floor Splat
            FxSpawner.BloodSpray(transform.position + Vector3.up * 1.1f, lastHitDirection, IsBoss ? 12 : 6);
            FxSpawner.BloodSplat(transform.position + lastHitDirection * 0.45f, IsBoss ? 0.90f : 0.65f);
            FxSpawner.Burst(transform.position + Vector3.up * 1.0f, baseBodyColor, 8);
            if (IsBoss) FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.2f, 3.0f, new Color(1f, 0.22f, 0.18f));
            SfxPlayer.Play(SfxType.EnemyKO);

            // Very Rare Flawless-KO Easy Impact Frame (only if this enemy never hit the player!)
            if (!HasHitPlayer)
            {
                bool isRareHeavy = (data != null && data.startsArmored) || lastHitWasHeavyOrCrit;
                if (IsBoss || (isRareHeavy && Random.value < 0.12f))
                {
                    ImpactFrameController.TryTriggerFlawlessKO(transform.position);
                }
            }

            // Chance for tough enemies (Bouncers & Knife Thugs) to drop a bonus 3D World Powerup!
            if (!IsBoss)
            {
                float powerupChance = (data != null && data.startsArmored) ? 0.24f : (isFastDasher ? 0.14f : 0.08f);
                if (Random.value < powerupChance)
                {
                    PowerupType dropType = (PowerupType)Random.Range(0, 4);
                    Transform spawnParent = transform.parent;
                    PowerupPickup.SpawnInWorld(spawnParent, new Vector3(transform.position.x, 0f, transform.position.z), dropType);
                    FloatingText.Spawn(transform.position + Vector3.up * 2.5f, "POWERUP DROP!", new Color(1f, 0.88f, 0.22f), 1.25f);
                }
            }

            // Spawn Cash Drops (Card 6)
            int count = data != null ? data.cashDropCount : 1;
            int val = data != null ? data.cashValue : 4;
            for (int i = 0; i < count; i++)
            {
                Vector2 offset2D = Random.insideUnitCircle * 0.85f;
                Vector3 dropPos = transform.position + new Vector3(offset2D.x, 0.45f, offset2D.y);
                if (cashPickupPrefab != null)
                {
                    LootPickup drop = Instantiate(cashPickupPrefab, dropPos, Quaternion.identity);
                    drop.ConfigureCash(val);
                }
                else
                {
                    LootPickup.SpawnRuntimeCash(dropPos, val);
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterKill(this);
            }

            Destroy(gameObject);
        }

        private void UpdateArmorVisual()
        {
            if (armorShieldVisual != null) armorShieldVisual.SetActive(IsArmored);
            if (shieldBarRoot != null) shieldBarRoot.SetActive(IsArmored);
        }

        private void SetTelegraphVisible(bool visible, float fillProgress)
        {
            if (telegraphRing == null) return;
            telegraphRing.gameObject.SetActive(visible);
            if (visible)
            {
                float radius;
                if (IsBoss && (bossInGuardPhase || IsUnstoppableSlam) && data is BossDataSO b)
                    radius = Mathf.Max(b.guardSlamRadius, 3.6f);
                else if (IsUnstoppableSlam)
                    radius = Mathf.Max((data != null ? data.hitRadius : 2.2f) * 1.42f, 3.15f);
                else
                    radius = data != null ? data.hitRadius : 2.2f;

                float scale = Mathf.Min(3.4f, Mathf.Lerp(0.85f, radius * 1.15f, Mathf.Clamp01(fillProgress)));
                telegraphRing.localScale = new Vector3(scale, 1f, scale);
                if (telegraphRingRenderer != null)
                {
                    if (telegraphPropBlock == null) telegraphPropBlock = new MaterialPropertyBlock();
                    // Crisp bright amber/yellow-orange hollow warning ring (#FFB300) — NEVER blood-red!
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 22f);
                    Color ringCol = IsUnstoppableSlam
                        ? new Color(1f, 0.52f, 0.04f, Mathf.Lerp(0.75f, 1f, fillProgress)) * pulse
                        : new Color(1f, 0.70f, 0.0f, Mathf.Lerp(0.72f, 0.98f, fillProgress)) * pulse;
                    telegraphPropBlock.SetColor(BaseColorPropId, ringCol);
                    telegraphPropBlock.SetColor(ColorPropId, ringCol);
                    telegraphRingRenderer.SetPropertyBlock(telegraphPropBlock);
                }
            }
        }

        private void UpdateHpBar()
        {
            if (hpBarFill != null)
            {
                float pct = HealthNormalized;
                hpBarFill.localScale = new Vector3(pct, 1f, 1f);
                hpBarFill.localPosition = new Vector3((pct - 1f) * 0.5f, 0f, 0f);
            }
        }

        private Vector3 SteerAroundObstacles(Vector3 desiredDir)
        {
            if (desiredDir.sqrMagnitude < 0.001f) return desiredDir;
            float dt = Time.fixedDeltaTime;

            // Stuck recovery: if chasing and moved < 0.15m over 0.45s, commit to a tangential detour
            stuckCheckTimer += dt;
            if (stuckCheckTimer >= 0.45f)
            {
                float moved = FlatDistance(rb.position, stuckCheckPos);
                stuckCheckPos = rb.position;
                stuckCheckTimer = 0f;
                if (moved < 0.15f)
                {
                    avoidSideSign = IsObstacleBlocked(rb.position, Quaternion.Euler(0f, 65f, 0f) * desiredDir, 1.8f) ? -1f : 1f;
                    avoidSideTimer = 0.65f;
                }
            }

            if (avoidSideTimer > 0f)
            {
                avoidSideTimer -= dt;
                return (Quaternion.Euler(0f, avoidSideSign * 68f, 0f) * desiredDir).normalized;
            }

            // Multi-feeler SphereCast: forward + +-35 deg + +-70 deg
            if (!IsObstacleBlocked(rb.position, desiredDir, 1.65f))
            {
                return desiredDir;
            }

            for (int i = 0; i < FeelerAngles.Length; i++)
            {
                Vector3 candidate = (Quaternion.Euler(0f, FeelerAngles[i], 0f) * desiredDir).normalized;
                if (!IsObstacleBlocked(rb.position, candidate, 1.65f))
                {
                    avoidSideSign = Mathf.Sign(FeelerAngles[i]);
                    avoidSideTimer = 0.45f;
                    return candidate;
                }
            }

            return (Quaternion.Euler(0f, avoidSideSign * 85f, 0f) * desiredDir).normalized;
        }

        private bool IsObstacleBlocked(Vector3 pos, Vector3 dir, float distance)
        {
            Vector3 origin = pos + Vector3.up * 0.75f;
            if (Physics.SphereCast(origin, BodyRadius * 0.75f, dir, out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.GetComponentInParent<PlayerHealth>() == null && hit.collider.GetComponentInParent<EnemyController>() == null)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasMeleeLineOfSight(Vector3 fromPos, Vector3 toPos)
        {
            Vector3 a = fromPos + Vector3.up * 0.9f;
            Vector3 b = toPos + Vector3.up * 0.9f;
            if (Physics.Linecast(a, b, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && hit.collider.GetComponentInParent<PlayerHealth>() == null && hit.collider.GetComponentInParent<EnemyController>() == null)
                {
                    return false;
                }
            }
            return true;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
