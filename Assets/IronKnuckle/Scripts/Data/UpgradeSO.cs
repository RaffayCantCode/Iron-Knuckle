#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum UpgradeType { HeavyGloves, AdrenalineRush, IronChin }

    /// <summary>One in-run upgrade card offered every few kills (Mechanic Card 7).</summary>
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
        public float bonusMaxHealth = 30f;

        /// <summary>Applies this upgrade to the player's components.</summary>
        public void Apply(PlayerCombat combat, PlayerMovement movement, PlayerHealth health)
        {
            switch (type)
            {
                case UpgradeType.HeavyGloves:
                    combat.MultiplyDamage(damageMultiplier);
                    break;
                case UpgradeType.AdrenalineRush:
                    combat.MultiplyAttackSpeed(attackSpeedMultiplier);
                    movement.MultiplySpeed(moveSpeedMultiplier);
                    break;
                case UpgradeType.IronChin:
                    health.AddMaxHealth(bonusMaxHealth);
                    break;
            }
        }
    }
}
