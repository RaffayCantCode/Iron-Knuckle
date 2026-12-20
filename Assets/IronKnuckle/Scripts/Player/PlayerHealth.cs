#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Tracks player HP, guard shield (from Cornerman's Sponge), damage flashes,
    /// floating HP bar, and triggers Fail state when HP reaches 0 (Card 8).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject shieldVisual;
        [SerializeField] private CharacterAnimatorRig animatorRig;

        [Header("Hit Flash Feedback")]
        [SerializeField] private Color hurtFlashColor = new Color(1f, 0.2f, 0.2f);
        [SerializeField] private float hurtFlashDuration = 0.12f;

        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float HealthNormalized => MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f;
        public bool HasShield { get; private set; }
        public bool IsDead { get; private set; }

        private Color defaultBodyColor;
        private float invulnTimer;
        private float flashTimer;

        private void Awake()
        {
            float baseHp = stats != null ? stats.maxHealth : 100f;
            int hpUpgradeLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.MaxHealth);
            MaxHealth = baseHp + hpUpgradeLv * 25f;
            CurrentHealth = MaxHealth;
            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                defaultBodyColor = bodyRenderer.material.color;
            }
            if (shieldVisual != null) shieldVisual.SetActive(false);
        }

        public void RespawnAtCheckpoint(Vector3 pos)
        {
            IsDead = false;
            CurrentHealth = MaxHealth;
            invulnTimer = 1.2f;
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.position = pos;
            }
            transform.position = pos;
            if (bodyRenderer != null) bodyRenderer.material.color = defaultBodyColor;
            FloatingText.Spawn(pos + Vector3.up * 2.2f, "BACK IN THE FIGHT!", new Color(0.25f, 1f, 0.55f), 1.3f);
            FxSpawner.Burst(pos + Vector3.up * 1.0f, new Color(0.25f, 1f, 0.55f), 28);
        }

        private void Update()
        {
            if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    if (animatorRig != null) animatorRig.RestoreBaseColors();
                    else if (bodyRenderer != null) bodyRenderer.material.color = defaultBodyColor;
                }
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || !GameManager.IsPlaying) return;
            if (invulnTimer > 0f) return;

            invulnTimer = stats != null ? stats.hurtInvulnerability : 0.15f;

            if (HasShield)
            {
                HasShield = false;
                if (shieldVisual != null) shieldVisual.SetActive(false);
                FloatingText.Spawn(transform.position + Vector3.up * 2.1f, "SHIELD BLOCKED!", new Color(0.3f, 0.9f, 1f), 1.15f);
                FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.22f, 3.0f, new Color(0.24f, 0.94f, 1f));
                FxSpawner.Burst(transform.position + Vector3.up * 1.1f, new Color(0.28f, 0.94f, 1f), 22);
                SfxPlayer.Play(SfxType.GuardBreak);
                CameraFollow.Shake(0.14f, 0.16f);
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetCombo();
                GameManager.Instance.HitStop(0.03f);
            }
            FloatingText.Spawn(transform.position + Vector3.up * 2.0f, "-" + Mathf.RoundToInt(amount), new Color(1f, 0.22f, 0.22f), 1.05f);
            FxSpawner.Burst(transform.position + Vector3.up * 1.0f, hurtFlashColor, 8);
            SfxPlayer.Play(SfxType.PlayerHit);
            CameraFollow.Shake(0.24f, 0.14f);

            if (animatorRig != null)
            {
                animatorRig.TriggerHurtRecoil();
                animatorRig.FlashTint(hurtFlashColor);
                flashTimer = hurtFlashDuration;
            }
            else if (bodyRenderer != null)
            {
                bodyRenderer.material.color = hurtFlashColor;
                flashTimer = hurtFlashDuration;
            }

            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.FlashHurt();
            }

            if (CurrentHealth <= 0f)
            {
                IsDead = true;
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "KNOCKED OUT!", Color.red, 1.4f);
                if (GameManager.Instance != null) GameManager.Instance.PlayerDied();
            }
        }

        public void HealPercent(float percent, bool grantOneHitShield)
        {
            if (IsDead) return;
            float healAmount = Mathf.Round(MaxHealth * percent);
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + healAmount);

            if (grantOneHitShield)
            {
                HasShield = true;
                if (shieldVisual != null) shieldVisual.SetActive(true);
            }

            string msg = grantOneHitShield ? $"+{Mathf.RoundToInt(healAmount)} HP & SHIELD!" : $"+{Mathf.RoundToInt(healAmount)} HP";
            FloatingText.Spawn(transform.position + Vector3.up * 2.1f, msg, new Color(0.25f, 1f, 0.45f), 1.15f);
            FxSpawner.Burst(transform.position + Vector3.up * 1f, new Color(0.25f, 1f, 0.45f), 22);
        }

        public void Heal(float flatAmount)
        {
            if (IsDead || flatAmount <= 0f) return;
            float before = CurrentHealth;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + flatAmount);
            float actual = CurrentHealth - before;
            if (actual >= 1f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.15f, $"+{Mathf.RoundToInt(actual)} HP", new Color(0.28f, 1f, 0.52f), 1.05f);
            }
        }

        public void GrantShield()
        {
            if (IsDead) return;
            HasShield = true;
            if (shieldVisual != null) shieldVisual.SetActive(true);
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.2f, 2.8f, new Color(0.25f, 0.94f, 1f));
        }

        public void MultiplyMaxHealth(float mult)
        {
            MaxHealth = Mathf.Max(50f, MaxHealth * mult);
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth);
        }

        public void AddMaxHealth(float bonus)
        {
            MaxHealth += bonus;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + bonus);
            FloatingText.Spawn(transform.position + Vector3.up * 2.1f, $"+{Mathf.RoundToInt(bonus)} MAX HP!", new Color(0.3f, 1f, 0.5f), 1.2f);
        }
    }
}
