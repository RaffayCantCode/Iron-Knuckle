#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Implements Proximity Auto-Punch (Card 2) and Real-Time Stance-Lock with 5-second
    /// switch cooldown (Card 3). Visually animates the boxer's gloves, headband, and
    /// punch swing arc for immediate game feel.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftGlove;
        [SerializeField] private Transform rightGlove;
        [SerializeField] private Renderer headbandRenderer;
        [SerializeField] private Renderer leftGloveRenderer;
        [SerializeField] private Renderer rightGloveRenderer;
        [SerializeField] private TrailRenderer punchTrail;
        [SerializeField] private GameObject evolutionTier2Visual;
        [SerializeField] private GameObject evolutionTier3Aura;
        [SerializeField] private CharacterAnimatorRig animatorRig;

        public BoxingStance CurrentStance { get; private set; } = BoxingStance.Jab;
        public float CooldownRemaining { get; private set; }
        public float CooldownDuration => stats != null ? Mathf.Min(stats.stanceSwitchCooldown, 2.2f) : 2.0f;
        public float CooldownNormalized => CooldownDuration > 0f ? Mathf.Clamp01(CooldownRemaining / CooldownDuration) : 0f;
        public EnemyController CurrentTarget { get; private set; }
        public bool HasArmoredThreatNearby { get; private set; }
        public bool HasFastKnifeThreatNearby { get; private set; }
        public bool HasUnstoppableSlamNearby { get; private set; }
        public int NearbyThreatCount { get; private set; }

        public float DamageMultiplier { get; private set; } = 1f;
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float VampireHealPerKill { get; private set; }
        public float CritChance { get; private set; }
        public float ArmorBonus { get; private set; }
        public bool HasShockwaveStep { get; private set; }
        public int ThunderLevel { get; private set; }
        public bool IsRageActive => rageTimer > 0f;
        public float RageRemaining => rageTimer;

        private float punchTimer;
        private bool nextLeftHand;
        private Vector3 leftGloveHome;
        private Vector3 rightGloveHome;
        private Vector3 leftGloveBaseScale = Vector3.one;
        private Vector3 rightGloveBaseScale = Vector3.one;
        private bool baseGloveScalesCaptured;
        private static MaterialPropertyBlock stancePropBlock;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private Coroutine punchAnimRoutine;
        private float rageTimer;
        private float rageSparkTimer;
        private int punchCounter;

        private void Awake()
        {
            if (leftGlove != null)
            {
                leftGloveHome = leftGlove.localPosition;
                if (!baseGloveScalesCaptured) leftGloveBaseScale = leftGlove.localScale;
            }
            if (rightGlove != null)
            {
                rightGloveHome = rightGlove.localPosition;
                if (!baseGloveScalesCaptured) rightGloveBaseScale = rightGlove.localScale;
            }
            if (leftGlove != null || rightGlove != null) baseGloveScalesCaptured = true;

            // Apply permanent Shop upgrades (Punch Power, Crit Mastery, Vampire Life-Steal) & Boxer Evolution tier!
            int powerLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.PunchPower);
            int critLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.CritMastery);
            int vampLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.LifeSteal);
            DamageMultiplier = 1f + powerLv * 0.20f;
            CritChance = Mathf.Clamp(critLv * 0.06f, 0f, 0.75f);
            VampireHealPerKill = vampLv * 5f;
            ApplyEvolutionVisuals();
            ApplyStanceColors();
        }

        public void ApplyEvolutionVisuals()
        {
            int tier = SaveManager.GetBoxerEvolutionTier();
            float gloveScale = tier == 2 ? 1.32f : (tier == 1 ? 1.16f : 1.0f);
            if (leftGlove != null) leftGlove.localScale = leftGloveBaseScale * gloveScale;
            if (rightGlove != null) rightGlove.localScale = rightGloveBaseScale * gloveScale;
            if (evolutionTier2Visual != null) evolutionTier2Visual.SetActive(tier >= 1);
            if (evolutionTier3Aura != null) evolutionTier3Aura.SetActive(tier >= 2);
        }

        private void Update()
        {
            if (!GameManager.IsPlaying || (health != null && health.IsDead))
            {
                CurrentTarget = null;
                return;
            }

            if (animatorRig != null) animatorRig.SetEngagedGuard(true, true);

            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
            }

            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
            }

            if (rageTimer > 0f)
            {
                rageTimer -= Time.deltaTime;
                rageSparkTimer -= Time.deltaTime;
                if (rageSparkTimer <= 0f)
                {
                    rageSparkTimer = 0.09f;
                    FxSpawner.Burst(transform.position + Vector3.up * 1.15f, new Color(1f, 0.28f, 0.12f), 4);
                }
                if (rageTimer <= 0f)
                {
                    rageTimer = 0f;
                    ApplyStanceColors();
                }
            }

            StanceSettings stance = stats.GetStance(CurrentStance);
            float reach = stats.punchRange + (CurrentStance == BoxingStance.Hook ? stats.hookExtraReach : 0f);

            UpdateNearbyThreatAwareness();
            CurrentTarget = FindNearestEnemy(reach);

            if (CurrentTarget != null && punchTimer <= 0f)
            {
                ExecutePunch(stance, reach);
                float rageRate = IsRageActive ? 1.45f : 1f;
                float rate = Mathf.Max(0.2f, stance.attackRate * AttackSpeedMultiplier * rageRate);
                punchTimer = 1f / rate;
            }
        }

        public bool TryChangeStance(BoxingStance newStance)
        {
            if (!GameManager.IsPlaying) return false;
            if (newStance == CurrentStance) return false;

            if (animatorRig != null) animatorRig.SetEngagedGuard(true, true);

            if (CooldownRemaining > 0f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, $"LOCKED ({CooldownRemaining:0.0}s)", new Color(1f, 0.5f, 0.5f), 0.9f);
                SfxPlayer.Play(SfxType.Blocked);
                return false;
            }

            CurrentStance = newStance;
            CooldownRemaining = CooldownDuration;
            punchTimer = Mathf.Min(punchTimer, 0.08f); // snappy response right after switching

            StanceSettings s = stats.GetStance(CurrentStance);
            ApplyStanceColors();
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, s.displayName + " LOCK!", s.color, 1.25f);
            FxSpawner.Burst(transform.position + Vector3.up * 1.1f, s.color, 12);
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.14f, HasShockwaveStep ? 3.2f : 2.0f, s.color);
            if (HasShockwaveStep)
            {
                TriggerShockwaveNova(3.2f, 18f * DamageMultiplier);
            }
            SfxPlayer.Play(SfxType.StanceSwitch);
            return true;
        }

        private void ApplyStanceColors()
        {
            if (stats == null) return;
            Color c = IsRageActive ? new Color(1f, 0.22f, 0.14f) : stats.GetStance(CurrentStance).color;
            if (stancePropBlock == null) stancePropBlock = new MaterialPropertyBlock();
            stancePropBlock.SetColor(BaseColorPropId, c);
            stancePropBlock.SetColor(ColorPropId, c);
            if (headbandRenderer != null) headbandRenderer.SetPropertyBlock(stancePropBlock);
            if (leftGloveRenderer != null) leftGloveRenderer.SetPropertyBlock(stancePropBlock);
            if (rightGloveRenderer != null) rightGloveRenderer.SetPropertyBlock(stancePropBlock);
            if (punchTrail != null)
            {
                punchTrail.startColor = c;
                punchTrail.endColor = new Color(c.r, c.g, c.b, 0f);
            }
        }

        private void UpdateNearbyThreatAwareness()
        {
            HasArmoredThreatNearby = false;
            HasFastKnifeThreatNearby = false;
            HasUnstoppableSlamNearby = false;
            NearbyThreatCount = 0;

            Vector3 myPos = transform.position;
            myPos.y = 0f;
            IReadOnlyList<EnemyController> all = EnemyController.ActiveEnemies;
            for (int i = 0; i < all.Count; i++)
            {
                EnemyController e = all[i];
                if (e == null || e.IsDead || e.State == EnemyState.Sleeping) continue;
                Vector3 ePos = e.transform.position;
                ePos.y = 0f;
                float dist = Vector3.Distance(myPos, ePos);
                if (dist <= 5.2f)
                {
                    NearbyThreatCount++;
                    if (e.IsArmored) HasArmoredThreatNearby = true;
                    if (e.IsFastDasher) HasFastKnifeThreatNearby = true;
                    if (e.State == EnemyState.WindingUp && e.IsUnstoppableSlam) HasUnstoppableSlamNearby = true;
                }
            }
        }

        private EnemyController FindNearestEnemy(float maxReach)
        {
            EnemyController best = null;
            float bestDist = float.MaxValue;
            Vector3 myPos = transform.position;
            myPos.y = 0f;

            IReadOnlyList<EnemyController> all = EnemyController.ActiveEnemies;
            for (int i = 0; i < all.Count; i++)
            {
                EnemyController e = all[i];
                if (e == null || e.IsDead) continue;
                Vector3 ePos = e.transform.position;
                ePos.y = 0f;
                float surfaceDist = Vector3.Distance(myPos, ePos) - e.BodyRadius;
                if (surfaceDist <= maxReach && surfaceDist < bestDist && EnemyController.HasMeleeLineOfSight(transform.position, e.transform.position))
                {
                    bestDist = surfaceDist;
                    best = e;
                }
            }
            return best;
        }

        private void ExecutePunch(StanceSettings stance, float reach)
        {
            Vector3 myPos = transform.position;
            myPos.y = 0f;

            Vector3 forward = transform.forward;
            if (CurrentTarget != null)
            {
                Vector3 toTarget = CurrentTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.001f) forward = toTarget.normalized;
            }

            List<EnemyController> targets = new List<EnemyController>();
            if (stance.hitAngle <= 0f || stance.maxTargets <= 1)
            {
                if (CurrentTarget != null && EnemyController.HasMeleeLineOfSight(transform.position, CurrentTarget.transform.position))
                {
                    targets.Add(CurrentTarget);
                }
            }
            else
            {
                // Hook: wide frontal arc hitting multiple thugs in front of the player (Card 3)
                IReadOnlyList<EnemyController> all = EnemyController.ActiveEnemies;
                for (int i = 0; i < all.Count; i++)
                {
                    EnemyController e = all[i];
                    if (e == null || e.IsDead) continue;
                    Vector3 toEnemy = e.transform.position - transform.position;
                    toEnemy.y = 0f;
                    float surfaceDist = toEnemy.magnitude - e.BodyRadius;
                    if (surfaceDist > reach) continue;

                    float angle = Vector3.Angle(forward, toEnemy.normalized);
                    if (angle <= stance.hitAngle * 0.5f && EnemyController.HasMeleeLineOfSight(transform.position, e.transform.position))
                    {
                        targets.Add(e);
                        if (targets.Count >= stance.maxTargets) break;
                    }
                }
                if (targets.Count == 0 && CurrentTarget != null && EnemyController.HasMeleeLineOfSight(transform.position, CurrentTarget.transform.position))
                {
                    targets.Add(CurrentTarget);
                }
            }

            if (punchAnimRoutine != null) StopCoroutine(punchAnimRoutine);
            Color fxCol = IsRageActive ? new Color(1f, 0.26f, 0.14f) : stance.color;
            punchAnimRoutine = StartCoroutine(AnimatePunchRoutine(CurrentStance, fxCol));

            punchCounter++;
            float rageDmg = IsRageActive ? 2.0f : 1f;
            bool isCrit = CritChance > 0f && Random.value < CritChance;
            float critMult = isCrit ? 2.0f : 1.0f;

            HitResult combinedResult = HitResult.None;
            Vector3 thunderCenter = transform.position + forward * 1.4f;
            for (int i = 0; i < targets.Count; i++)
            {
                EnemyController enemy = targets[i];
                if (i == 0 && enemy != null) thunderCenter = enemy.transform.position;
                Vector3 dir = enemy.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = forward;
                dir.Normalize();

                float armorMult = (enemy != null && (enemy.IsArmored || enemy.IsBoss)) ? (1f + ArmorBonus) : 1f;
                HitInfo hit = new HitInfo
                {
                    damage = stance.damage * DamageMultiplier * rageDmg * critMult * armorMult,
                    direction = dir,
                    knockbackSpeed = stance.knockbackSpeed * (isCrit ? 1.25f : 1f),
                    knockbackDuration = stance.knockbackDuration,
                    interruptsWindUp = stance.interruptsWindUp,
                    breaksArmor = stance.breaksArmor || (isCrit && CurrentStance == BoxingStance.Uppercut),
                    causesWallSlam = stance.causesWallSlam,
                    wallSlamBonusDamage = stats.wallSlamBonusDamage * DamageMultiplier * rageDmg,
                    wallSlamMinSpeed = stats.wallSlamMinSpeed,
                    stance = CurrentStance
                };

                HitResult res = enemy.ReceiveHit(hit);
                combinedResult |= res;

                if (isCrit && res != HitResult.None && enemy != null)
                {
                    FloatingText.Spawn(enemy.transform.position + Vector3.up * 2.45f, "CRIT!", new Color(1f, 0.90f, 0.16f), 1.32f);
                    FxSpawner.Burst(enemy.transform.position + Vector3.up * 1.2f, new Color(1f, 0.90f, 0.18f), 16);
                }
            }

            // Thunder Fists Perk: every 4th punch unleashes an electric AoE shockwave!
            if (ThunderLevel > 0 && combinedResult != HitResult.None && (punchCounter % 4 == 0))
            {
                TriggerThunderBurst(thunderCenter, 3.6f + ThunderLevel * 0.45f, 18f * ThunderLevel * DamageMultiplier * rageDmg);
            }

            if (combinedResult != HitResult.None)
            {
                if (GameManager.Instance != null) GameManager.Instance.RegisterComboHit(targets.Count);
                float shake = stance.cameraShake + (isCrit ? 0.10f : 0f);
                if (shake > 0f) CameraFollow.Shake(shake, 0.14f);
                if (stance.hitStop > 0f && GameManager.Instance != null) GameManager.Instance.HitStop(stance.hitStop);
            }
        }

        private IEnumerator AnimatePunchRoutine(BoxingStance stance, Color color)
        {
            nextLeftHand = !nextLeftHand;
            bool useLeft = (stance == BoxingStance.Uppercut) ? false : nextLeftHand;
            if (animatorRig != null)
            {
                animatorRig.SetEngagedGuard(true, true);
                animatorRig.TriggerPunch(stance, useLeft);
            }
            Transform glove = (stance == BoxingStance.Uppercut) ? rightGlove : (useLeft ? leftGlove : rightGlove);
            Vector3 home = (glove == leftGlove) ? leftGloveHome : rightGloveHome;

            if (punchTrail != null && glove != null)
            {
                punchTrail.transform.SetParent(glove, false);
                punchTrail.transform.localPosition = Vector3.zero;
                punchTrail.Clear();
                punchTrail.emitting = true;
            }

            // Spawn a crisp punch shock/arc burst in front of the player
            Vector3 hitPos = transform.position + Vector3.up * 1.1f + transform.forward * 1.15f;
            FxSpawner.Burst(hitPos, color, stance == BoxingStance.Hook ? 16 : 10);

            float duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float curve = Mathf.Sin(t * Mathf.PI);

                if (glove != null && animatorRig == null)
                {
                    if (stance == BoxingStance.Hook)
                    {
                        float side = (glove == leftGlove) ? -1f : 1f;
                        float sweep = Mathf.Lerp(side * 0.65f, -side * 0.45f, t);
                        glove.localPosition = home + new Vector3(sweep, 0.1f * curve, 0.95f * curve);
                    }
                    else if (stance == BoxingStance.Uppercut)
                    {
                        glove.localPosition = home + new Vector3(0f, 0.75f * curve, 0.85f * curve);
                    }
                    else
                    {
                        glove.localPosition = home + new Vector3(0f, 0f, 1.05f * curve);
                    }
                }

                if (visualRoot != null && animatorRig == null)
                {
                    visualRoot.localScale = new Vector3(1f - 0.06f * curve, 1f + 0.08f * curve, 1f + 0.1f * curve);
                }

                yield return null;
            }

            if (animatorRig == null)
            {
                if (leftGlove != null) leftGlove.localPosition = leftGloveHome;
                if (rightGlove != null) rightGlove.localPosition = rightGloveHome;
                if (visualRoot != null) visualRoot.localScale = Vector3.one;
            }
            if (punchTrail != null) punchTrail.emitting = false;
        }

        public void MultiplyDamage(float multiplier)
        {
            DamageMultiplier *= multiplier;
        }

        public void MultiplyAttackSpeed(float multiplier)
        {
            AttackSpeedMultiplier *= multiplier;
        }

        public void AddVampireHeal(float amount)
        {
            VampireHealPerKill += Mathf.Max(0f, amount);
        }

        public void AddThunderLevel()
        {
            ThunderLevel++;
        }

        public void AddArmorBonus(float add) => ArmorBonus = Mathf.Clamp(ArmorBonus + add, 0f, 1.5f);
        public void EnableShockwaveStep() => HasShockwaveStep = true;

        public void AddCritChance(float delta)
        {
            CritChance = Mathf.Clamp(CritChance + delta, 0f, 0.75f);
        }

        public void ActivateRageFury(float duration)
        {
            rageTimer = Mathf.Max(rageTimer, duration);
            ApplyStanceColors();
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.15f, 3.6f, new Color(1f, 0.28f, 0.16f));
        }

        public void TriggerShockwaveNova(float radius, float dmg)
        {
            Vector3 center = transform.position;
            FxSpawner.ShockwaveRing(center + Vector3.up * 0.14f, radius * 0.65f, new Color(1f, 0.86f, 0.18f));
            FxSpawner.Burst(center + Vector3.up * 1.1f, new Color(1f, 0.86f, 0.18f), 12);
            CameraFollow.Shake(0.38f, 0.30f);

            List<EnemyController> snapshot = new List<EnemyController>(EnemyController.ActiveEnemies);
            int hits = 0;
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyController e = snapshot[i];
                if (e == null || e.IsDead) continue;
                Vector3 toE = e.transform.position - center;
                toE.y = 0f;
                if (toE.magnitude > radius + e.BodyRadius) continue;

                Vector3 dir = toE.sqrMagnitude > 0.001f ? toE.normalized : transform.forward;
                HitInfo shockHit = new HitInfo
                {
                    damage = dmg,
                    direction = dir,
                    knockbackSpeed = 12.5f,
                    knockbackDuration = 0.34f,
                    interruptsWindUp = true,
                    breaksArmor = true,
                    causesWallSlam = true,
                    wallSlamBonusDamage = (stats != null ? stats.wallSlamBonusDamage : 20f) * DamageMultiplier,
                    wallSlamMinSpeed = stats != null ? stats.wallSlamMinSpeed : 5f,
                    stance = BoxingStance.Uppercut
                };
                e.ReceiveHit(shockHit);
                hits++;
            }

            if (hits > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.RegisterComboHit(hits);
            }
        }

        private void TriggerThunderBurst(Vector3 center, float radius, float dmg)
        {
            FxSpawner.ShockwaveRing(center + Vector3.up * 0.16f, radius, new Color(0.24f, 0.90f, 1f));
            FxSpawner.Burst(center + Vector3.up * 1.0f, new Color(0.35f, 0.94f, 1f), 18);
            FloatingText.Spawn(center + Vector3.up * 2.5f, "THUNDER!", new Color(0.32f, 0.94f, 1f), 1.25f);
            SfxPlayer.Play(SfxType.GuardBreak);

            List<EnemyController> snapshot = new List<EnemyController>(EnemyController.ActiveEnemies);
            for (int i = 0; i < snapshot.Count; i++)
            {
                EnemyController e = snapshot[i];
                if (e == null || e.IsDead) continue;
                Vector3 toE = e.transform.position - center;
                toE.y = 0f;
                if (toE.magnitude > radius + e.BodyRadius) continue;

                Vector3 dir = toE.sqrMagnitude > 0.001f ? toE.normalized : transform.forward;
                HitInfo boltHit = new HitInfo
                {
                    damage = dmg,
                    direction = dir,
                    knockbackSpeed = 6.5f,
                    knockbackDuration = 0.20f,
                    interruptsWindUp = true,
                    breaksArmor = false,
                    causesWallSlam = false,
                    wallSlamBonusDamage = 0f,
                    wallSlamMinSpeed = 99f,
                    stance = BoxingStance.Hook
                };
                e.ReceiveHit(boltHit);
            }
        }
    }
}
