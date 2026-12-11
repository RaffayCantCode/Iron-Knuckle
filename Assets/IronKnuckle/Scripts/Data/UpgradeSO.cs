#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum UpgradeType
    {
        HeavyGloves,
        AdrenalineRush,
        IronChin,
        VampireKnuckles,
        ThunderFists,
        CritKnuckles,
        CashSurge
    }

    /// <summary>One in-run boxing perk card randomly drafted every few kills.</summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Upgrade", fileName = "Upgrade")]
    public class UpgradeSO : ScriptableObject
    {
        public string title = "Heavy Gloves";
        [TextArea] public string description = "+25% punch damage";
        public UpgradeType type = UpgradeType.HeavyGloves;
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
                    if (GameManager.Instance != null) GameManager.Instance.AddRunCashBonus(0.30f);
                    break;
            }
        }
    }
}
