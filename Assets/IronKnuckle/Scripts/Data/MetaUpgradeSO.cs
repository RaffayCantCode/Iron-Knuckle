#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum MetaUpgradeType
    {
        PunchPower = 0,
        MaxHealth = 1,
        MoveSpeed = 2,
        CashMagnet = 3,
        CritMastery = 4,
        LifeSteal = 5
    }

    /// <summary>
    /// Permanent Shop Upgrade stored as a ScriptableObject (Assignment 4 Requirement 1).
    /// Cost grows exponentially: CostAt(level) = Round(baseCost * costGrowth^level).
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Meta Shop Upgrade", fileName = "MetaUpgrade")]
    public class MetaUpgradeSO : ScriptableObject
    {
        public string upgradeId = "punch_power";
        public string upgradeName = "Punch Power";
        [TextArea] public string description = "+20% Base Damage & Glove Evolution";
        public MetaUpgradeType type = MetaUpgradeType.PunchPower;
        public Color accentColor = new Color(0.95f, 0.3f, 0.22f);
        [Tooltip("Highest unlocked chapter required for this upgrade to appear in the Fight Shop (1 = available at start).")]
        public int requiredUnlockedLevel = 1;

        [Header("Economy Cost Curve")]
        public int baseCost = 50;
        [Tooltip("1.5 = +50% cost per level so costs outpace linear income.")]
        public float costGrowth = 1.5f;
        public int maxLevel = 10;

        [Header("Stat Scaling")]
        [Tooltip("Multiplier or flat bonus added per level (e.g. 0.20 = +20% damage, 25 = +25 HP).")]
        public float valuePerLevel = 0.20f;
        public string valueSuffix = "%";
        public bool displayAsPercent = true;

        /// <summary>Exponential cost curve: baseCost * costGrowth^level.</summary>
        public int CostAt(int currentLevel)
        {
            return Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, currentLevel));
        }

        public float TotalBonusAt(int currentLevel)
        {
            return valuePerLevel * currentLevel;
        }

        public string FormatBonus(int level)
        {
            float val = TotalBonusAt(level);
            if (displayAsPercent) return $"+{Mathf.RoundToInt(val * 100f)}{valueSuffix}";
            return $"+{val:0.#}{valueSuffix}";
        }
    }
}
