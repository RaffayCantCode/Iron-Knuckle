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
        public float CooldownDuration => stats != null ? stats.stanceSwitchCooldown : 5f;
        public float CooldownNormalized => CooldownDuration > 0f ? Mathf.Clamp01(CooldownRemaining / CooldownDuration) : 0f;
        public EnemyController CurrentTarget { get; private set; }

        public float DamageMultiplier { get; private set; } = 1f;
        public float AttackSpeedMultiplier { get; private set; } = 1f;

        private float punchTimer;
        private bool nextLeftHand;
        private Vector3 leftGloveHome;
        private Vector3 rightGloveHome;
        private Coroutine punchAnimRoutine;

        private void Awake()
        {
            if (leftGlove != null) leftGloveHome = leftGlove.localPosition;
            if (rightGlove != null) rightGloveHome = rightGlove.localPosition;

            // Apply permanent Shop Punch Power upgrade & visible Boxer Evolution tier!
            int powerLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.PunchPower);
            DamageMultiplier = 1f + powerLv * 0.20f;
            ApplyEvolutionVisuals();
            ApplyStanceColors();
        }

        public void ApplyEvolutionVisuals()
        {
            int tier = SaveManager.GetBoxerEvolutionTier();
            float gloveScale = tier == 2 ? 1.38f : (tier == 1 ? 1.18f : 1.0f);
            if (leftGlove != null) leftGlove.localScale = new Vector3(0.38f, 0.38f, 0.45f) * gloveScale;
            if (rightGlove != null) rightGlove.localScale = new Vector3(0.38f, 0.38f, 0.45f) * gloveScale;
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

            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
            }

            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
            }

            StanceSettings stance = stats.GetStance(CurrentStance);
            float reach = stats.punchRange + (CurrentStance == BoxingStance.Hook ? stats.hookExtraReach : 0f);

            CurrentTarget = FindNearestEnemy(reach);

            if (CurrentTarget != null && punchTimer <= 0f)
            {
                ExecutePunch(stance, reach);
                float rate = Mathf.Max(0.2f, stance.attackRate * AttackSpeedMultiplier);
                punchTimer = 1f / rate;
            }
        }

        public bool TryChangeStance(BoxingStance newStance)
        {
            if (!GameManager.IsPlaying) return false;
            if (newStance == CurrentStance) return false;

            if (CooldownRemaining > 0f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, $"LOCKED ({CooldownRemaining:0.0}s)", new Color(1f, 0.5f, 0.5f), 0.9f);
                SfxPlayer.Play(SfxType.Blocked);
                return false;
            }

            CurrentStance = newStance;
            CooldownRemaining = stats.stanceSwitchCooldown;
            punchTimer = Mathf.Min(punchTimer, 0.1f); // snappy response right after switching

            StanceSettings s = stats.GetStance(CurrentStance);
            ApplyStanceColors();
            FloatingText.Spawn(transform.position + Vector3.up * 2.3f, s.displayName + " LOCK!", s.color, 1.25f);
            FxSpawner.Burst(transform.position + Vector3.up * 1.1f, s.color, 18);
            SfxPlayer.Play(SfxType.StanceSwitch);
            return true;
        }

        private void ApplyStanceColors()
        {
            if (stats == null) return;
            Color c = stats.GetStance(CurrentStance).color;
            if (headbandRenderer != null) headbandRenderer.material.color = c;
            if (leftGloveRenderer != null) leftGloveRenderer.material.color = c;
            if (rightGloveRenderer != null) rightGloveRenderer.material.color = c;
            if (punchTrail != null)
            {
                punchTrail.startColor = c;
                punchTrail.endColor = new Color(c.r, c.g, c.b, 0f);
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
                if (surfaceDist <= maxReach && surfaceDist < bestDist)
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
                if (CurrentTarget != null) targets.Add(CurrentTarget);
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
                    if (angle <= stance.hitAngle * 0.5f)
                    {
                        targets.Add(e);
                        if (targets.Count >= stance.maxTargets) break;
                    }
                }
                if (targets.Count == 0 && CurrentTarget != null) targets.Add(CurrentTarget);
            }

            if (punchAnimRoutine != null) StopCoroutine(punchAnimRoutine);
            punchAnimRoutine = StartCoroutine(AnimatePunchRoutine(CurrentStance, stance.color));

            HitResult combinedResult = HitResult.None;
            for (int i = 0; i < targets.Count; i++)
            {
                EnemyController enemy = targets[i];
                Vector3 dir = enemy.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = forward;
                dir.Normalize();

                HitInfo hit = new HitInfo
                {
                    damage = stance.damage * DamageMultiplier,
                    direction = dir,
                    knockbackSpeed = stance.knockbackSpeed,
                    knockbackDuration = stance.knockbackDuration,
                    interruptsWindUp = stance.interruptsWindUp,
                    breaksArmor = stance.breaksArmor,
                    causesWallSlam = stance.causesWallSlam,
                    wallSlamBonusDamage = stats.wallSlamBonusDamage * DamageMultiplier,
                    wallSlamMinSpeed = stats.wallSlamMinSpeed,
                    stance = CurrentStance
                };

                HitResult res = enemy.ReceiveHit(hit);
                combinedResult |= res;
            }

            if (combinedResult != HitResult.None)
            {
                if (GameManager.Instance != null) GameManager.Instance.RegisterComboHit(targets.Count);
                if (stance.cameraShake > 0f) CameraFollow.Shake(stance.cameraShake, 0.14f);
                if (stance.hitStop > 0f && GameManager.Instance != null) GameManager.Instance.HitStop(stance.hitStop);
            }
        }

        private IEnumerator AnimatePunchRoutine(BoxingStance stance, Color color)
        {
            nextLeftHand = !nextLeftHand;
            if (animatorRig != null) animatorRig.TriggerPunch(stance, nextLeftHand);
            Transform glove = (stance == BoxingStance.Uppercut) ? rightGlove : (nextLeftHand ? leftGlove : rightGlove);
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
    }
}
