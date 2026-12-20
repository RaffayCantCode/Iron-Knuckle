#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum AugmentRarity
    {
        Common,
        Rare,
        Epic
    }

    public enum UpgradeType
    {
        HeavyGloves,
        AdrenalineRush,
        IronChin,
        VampireKnuckles,
        ThunderFists,
        CritKnuckles,
        CashSurge,
        GlassCannon,
        ShieldBreaker,
        ShockwaveStep,
        SecondWind
    }

    /// <summary>One temporary run-only Augment card randomly drafted during a run.</summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Upgrade", fileName = "Upgrade")]
    public class UpgradeSO : ScriptableObject
    {
        public string title = "Heavy Gloves";
        [TextArea] public string description = "+25% punch damage";
        public UpgradeType type = UpgradeType.HeavyGloves;
        public AugmentRarity rarity = AugmentRarity.Common;
        public Color color = new Color(0.9f, 0.25f, 0.2f);

        [Header("Values")]
        public float damageMultiplier = 1.25f;
        public float attackSpeedMultiplier = 1.25f;
        public float moveSpeedMultiplier = 1.15f;
        public float bonusMaxHealth = 35f;

        public void Apply(PlayerCombat combat, PlayerMovement movement, PlayerHealth health)
        {
            switch (type)
            {
                case UpgradeType.HeavyGloves:
                    if (combat != null) combat.MultiplyDamage(damageMultiplier);
                    break;
                case UpgradeType.AdrenalineRush:
                    if (combat != null) combat.MultiplyAttackSpeed(attackSpeedMultiplier);
                    if (movement != null) movement.MultiplySpeed(moveSpeedMultiplier);
                    break;
                case UpgradeType.IronChin:
                    if (health != null) health.AddMaxHealth(bonusMaxHealth);
                    break;
                case UpgradeType.VampireKnuckles:
                    if (combat != null) combat.AddVampireHeal(12f);
                    break;
                case UpgradeType.ThunderFists:
                    if (combat != null) combat.AddThunderLevel();
                    break;
                case UpgradeType.CritKnuckles:
                    if (combat != null) combat.AddCritChance(0.22f);
                    break;
                case UpgradeType.CashSurge:
                    if (GameManager.Instance != null) GameManager.Instance.AddRunCashBonus(0.35f);
                    break;
                case UpgradeType.GlassCannon:
                    if (combat != null) combat.MultiplyDamage(1.45f);
                    if (health != null) health.MultiplyMaxHealth(0.85f);
                    break;
                case UpgradeType.ShieldBreaker:
                    if (combat != null) combat.AddArmorBonus(0.40f);
                    break;
                case UpgradeType.ShockwaveStep:
                    if (combat != null) combat.EnableShockwaveStep();
                    break;
                case UpgradeType.SecondWind:
                    if (health != null)
                    {
                        health.Heal(health.MaxHealth * 0.50f);
                        health.GrantShield();
                    }
                    break;
            }
        }

        public static UpgradeSO[] BuildRunAugmentPool()
        {
            return new UpgradeSO[]
            {
                Make("Heavy Gloves",     "+25% Punch Power across all stances.",         UpgradeType.HeavyGloves,     AugmentRarity.Common, new Color(0.92f, 0.28f, 0.22f)),
                Make("Adrenaline Rush",  "+25% Punch Speed & +15% Footwork Speed.",      UpgradeType.AdrenalineRush,  AugmentRarity.Common, new Color(0.95f, 0.62f, 0.14f)),
                Make("Iron Guard",       "+35 Max HP and heal +35 HP immediately.",      UpgradeType.IronChin,        AugmentRarity.Common, new Color(0.22f, 0.80f, 0.42f)),
                Make("Golden Gloves",    "+35% Bonus Cash from drops & clears!",         UpgradeType.CashSurge,       AugmentRarity.Common, new Color(0.96f, 0.78f, 0.18f)),
                Make("Vampire Fists",    "Heal +12 HP on every single enemy KO!",        UpgradeType.VampireKnuckles, AugmentRarity.Rare,   new Color(0.88f, 0.18f, 0.46f)),
                Make("Crit Frenzy",      "+22% Crit Chance for 2x Gold KOs!",            UpgradeType.CritKnuckles,    AugmentRarity.Rare,   new Color(1.00f, 0.70f, 0.12f)),
                Make("Shield Breaker",   "+40% Bonus Damage vs Shields & Bosses!",       UpgradeType.ShieldBreaker,   AugmentRarity.Rare,   new Color(0.20f, 0.78f, 0.96f)),
                Make("Second Wind",      "Heal +50% HP & gain an Aegis Shield!",         UpgradeType.SecondWind,      AugmentRarity.Rare,   new Color(0.26f, 0.92f, 0.64f)),
                Make("Thunder Knuckles", "Every 4th punch blasts an Electric AoE!",      UpgradeType.ThunderFists,    AugmentRarity.Epic,   new Color(0.18f, 0.72f, 1.00f)),
                Make("Glass Cannon",     "+45% Punch Damage, -15% Max HP (High Risk!).", UpgradeType.GlassCannon,     AugmentRarity.Epic,   new Color(0.86f, 0.24f, 0.92f)),
                Make("Shockwave Step",   "Switching stances blasts nearby enemies!",     UpgradeType.ShockwaveStep,   AugmentRarity.Epic,   new Color(0.98f, 0.48f, 0.16f))
            };
        }

        private static UpgradeSO Make(string t, string d, UpgradeType tp, AugmentRarity rar, Color c)
        {
            UpgradeSO u = CreateInstance<UpgradeSO>();
            u.title = t; u.description = d; u.type = tp; u.rarity = rar; u.color = c;
            return u;
        }
    }
}
