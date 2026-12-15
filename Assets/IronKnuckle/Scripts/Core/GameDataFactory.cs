#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Centralized runtime factory for Iron Knuckle's core ScriptableObject data:
    /// Player stats, 3 Enemy archetypes + Boss, 7 In-Run Boxing Perks,
    /// 6 Permanent Fight Shop upgrades (gradually unlocked Ch 1 -> Ch 4), and 5 Chapter definitions.
    /// </summary>
    public static class GameDataFactory
    {
        public static void EnsureAllData(
            ref PlayerStatsSO playerStats,
            ref EnemyDataSO basicThugData,
            ref EnemyDataSO fastKnifeThugData,
            ref EnemyDataSO armoredBouncerData,
            ref BossDataSO bossKnucklesData,
            ref UpgradeSO heavyGlovesUpgrade,
            ref UpgradeSO adrenalineRushUpgrade,
            ref UpgradeSO ironChinUpgrade,
            ref UpgradeSO vampireKnucklesUpgrade,
            ref UpgradeSO thunderFistsUpgrade,
            ref UpgradeSO critKnucklesUpgrade,
            ref UpgradeSO cashSurgeUpgrade,
            ref MetaUpgradeSO[] metaUpgrades,
            ref LevelDefinitionSO[] levelDefinitions)
        {
            if (playerStats == null) playerStats = ScriptableObject.CreateInstance<PlayerStatsSO>();

            if (basicThugData == null)
            {
                basicThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                basicThugData.displayName = "Street Thug";
                basicThugData.maxHealth = 60f;
                basicThugData.wakeRadius = 7.4f;
                basicThugData.moveSpeed = 3.9f;
                basicThugData.windUpTime = 0.62f;
                basicThugData.attackDamage = 15f;
                basicThugData.cashDropCount = 1;
                basicThugData.cashValue = 4;
                basicThugData.bodyColor = new Color(0.92f, 0.44f, 0.16f);
            }

            if (fastKnifeThugData == null)
            {
                fastKnifeThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                fastKnifeThugData.displayName = "Knife Thug";
                fastKnifeThugData.maxHealth = 48f;
                fastKnifeThugData.wakeRadius = 7.6f;
                fastKnifeThugData.moveSpeed = 5.0f;
                fastKnifeThugData.windUpTime = 0.44f;
                fastKnifeThugData.attackDamage = 18f;
                fastKnifeThugData.cashDropCount = 1;
                fastKnifeThugData.cashValue = 6;
                fastKnifeThugData.bodyColor = new Color(0.84f, 0.22f, 0.62f);
            }

            if (armoredBouncerData == null)
            {
                armoredBouncerData = ScriptableObject.CreateInstance<EnemyDataSO>();
                armoredBouncerData.displayName = "Armored Bouncer";
                armoredBouncerData.maxHealth = 105f;
                armoredBouncerData.startsArmored = true;
                armoredBouncerData.armoredDamageMultiplier = 0.05f;
                armoredBouncerData.wakeRadius = 7.6f;
                armoredBouncerData.moveSpeed = 2.9f;
                armoredBouncerData.attackDamage = 22f;
                armoredBouncerData.cashDropCount = 2;
                armoredBouncerData.cashValue = 5;
                armoredBouncerData.bodyColor = new Color(0.24f, 0.36f, 0.62f);
            }

            if (bossKnucklesData == null)
            {
                bossKnucklesData = ScriptableObject.CreateInstance<BossDataSO>();
                bossKnucklesData.displayName = "Knuckles";
                bossKnucklesData.maxHealth = 300f;
                bossKnucklesData.armoredDamageMultiplier = 0.05f;
                bossKnucklesData.wakeRadius = 8.4f;
                bossKnucklesData.moveSpeed = 3.4f;
                bossKnucklesData.attackDamage = 24f;
                bossKnucklesData.cashDropCount = 3;
                bossKnucklesData.cashValue = 7;
                bossKnucklesData.bodyColor = new Color(0.86f, 0.18f, 0.22f);
            }

            if (heavyGlovesUpgrade == null)
                heavyGlovesUpgrade = MakeInRunUpgrade("Heavy Gloves", "+25% Punch Power across Jab, Hook, and Uppercut.", UpgradeType.HeavyGloves, new Color(0.92f, 0.26f, 0.22f));
            if (adrenalineRushUpgrade == null)
                adrenalineRushUpgrade = MakeInRunUpgrade("Adrenaline Rush", "+25% Auto-Punch Speed & +15% Footwork Speed.", UpgradeType.AdrenalineRush, new Color(0.95f, 0.62f, 0.12f));
            if (ironChinUpgrade == null)
                ironChinUpgrade = MakeInRunUpgrade("Iron Chin", "+35 Max Health and immediately restore +35 HP.", UpgradeType.IronChin, new Color(0.2f, 0.78f, 0.38f));
            if (vampireKnucklesUpgrade == null)
                vampireKnucklesUpgrade = MakeInRunUpgrade("Vampire Knuckles", "Life-Steal: Heal +12 HP on every single enemy KO!", UpgradeType.VampireKnuckles, new Color(0.88f, 0.16f, 0.42f));
            if (thunderFistsUpgrade == null)
                thunderFistsUpgrade = MakeInRunUpgrade("Thunder Fists", "Every 4th punch blasts an Electric AoE Shockwave!", UpgradeType.ThunderFists, new Color(0.16f, 0.76f, 0.98f));
            if (critKnucklesUpgrade == null)
                critKnucklesUpgrade = MakeInRunUpgrade("Crit Knuckles", "+22% Critical Hit Chance for devastating 2x Gold KOs!", UpgradeType.CritKnuckles, new Color(0.98f, 0.74f, 0.12f));
            if (cashSurgeUpgrade == null)
                cashSurgeUpgrade = MakeInRunUpgrade("Cash Surge", "+30% Bonus Cash from all drops & room clears this run!", UpgradeType.CashSurge, new Color(0.22f, 0.86f, 0.52f));

            if (metaUpgrades == null || metaUpgrades.Length < 6)
            {
                metaUpgrades = new MetaUpgradeSO[6];
                metaUpgrades[0] = MakeMetaUpgrade("punch_power", "Punch Power (Gloves)", "Permanent +20% damage & evolves Gloves at Lv 2 & Lv 4!", MetaUpgradeType.PunchPower, 50, 1.5f, 0.20f, "%", true, new Color(0.95f, 0.3f, 0.22f), 1);
                metaUpgrades[1] = MakeMetaUpgrade("max_health", "Iron Chin (Max HP)", "Permanent +25 Max Health to survive tough turf bosses.", MetaUpgradeType.MaxHealth, 50, 1.5f, 25f, " HP", false, new Color(0.2f, 0.82f, 0.42f), 1);
                metaUpgrades[2] = MakeMetaUpgrade("move_speed", "Footwork (Move Speed)", "Permanent +8% movement speed to dodge boss slams.", MetaUpgradeType.MoveSpeed, 60, 1.5f, 0.08f, "%", true, new Color(0.2f, 0.75f, 0.96f), 1);
                metaUpgrades[3] = MakeMetaUpgrade("cash_magnet", "Debt Magnet (Cash +)", "Permanent +20% Cash earned & wider loot magnet pull.", MetaUpgradeType.CashMagnet, 75, 1.5f, 0.20f, "%", true, new Color(0.96f, 0.78f, 0.15f), 2);
                metaUpgrades[4] = MakeMetaUpgrade("crit_mastery", "Knockout Crit (2x)", "Permanent +6% Critical Hit chance for explosive 2x Gold KOs!", MetaUpgradeType.CritMastery, 70, 1.5f, 0.06f, "%", true, new Color(1f, 0.74f, 0.14f), 3);
                metaUpgrades[5] = MakeMetaUpgrade("life_steal", "Vampire Knuckles", "Permanent +5 HP Life-Steal healed on every single enemy KO!", MetaUpgradeType.LifeSteal, 80, 1.5f, 5f, " HP/KO", false, new Color(0.92f, 0.20f, 0.48f), 4);
            }

            if (levelDefinitions == null || levelDefinitions.Length < 5)
            {
                levelDefinitions = new LevelDefinitionSO[5];
                levelDefinitions[0] = MakeLevelDef(1, "Back Alley", "Knuckles", "", LevelTheme.BackAlley,
                    1.00f, 1.00f, 25, 0, 90f, 0.70f, 3,
                    new Color(0.92f, 0.76f, 0.68f), new Color(0.84f, 0.86f, 0.89f), new Color(0.95f, 0.85f, 0.56f), new Color(0.18f, 0.72f, 0.28f), new Color(0.2f, 0.85f, 1f));
                levelDefinitions[1] = MakeLevelDef(2, "Underground Gym", "Twin Blades", "", LevelTheme.UndergroundGym,
                    1.55f, 1.35f, 45, 1, 180f, 0.60f, 5,
                    new Color(0.88f, 0.78f, 0.66f), new Color(0.76f, 0.86f, 0.94f), new Color(0.88f, 0.56f, 0.42f), new Color(0.86f, 0.22f, 0.22f), new Color(1f, 0.52f, 0.14f));
                levelDefinitions[2] = MakeLevelDef(3, "Parking Garage", "Bulldozer", "", LevelTheme.ParkingGarage,
                    2.15f, 1.65f, 75, 2, 210f, 0.55f, 6,
                    new Color(0.82f, 0.84f, 0.86f), new Color(0.72f, 0.74f, 0.78f), new Color(0.94f, 0.80f, 0.36f), new Color(0.20f, 0.48f, 0.96f), new Color(1f, 0.82f, 0.15f));
                levelDefinitions[3] = MakeLevelDef(4, "Nightclub VIP Hall", "The Twin Enforcers", "", LevelTheme.NightclubVIP,
                    2.90f, 2.05f, 110, 3, 250f, 0.50f, 7,
                    new Color(0.68f, 0.62f, 0.82f), new Color(0.58f, 0.52f, 0.74f), new Color(0.74f, 0.42f, 0.78f), new Color(0.82f, 0.22f, 0.52f), new Color(0.92f, 0.24f, 0.88f));
                levelDefinitions[4] = MakeLevelDef(5, "Loan Shark Penthouse", "Chairman Kang", "", LevelTheme.LoanSharkPenthouse,
                    3.80f, 2.50f, 160, 4, 300f, 0.45f, 8,
                    new Color(0.94f, 0.91f, 0.84f), new Color(0.85f, 0.81f, 0.72f), new Color(0.88f, 0.76f, 0.48f), new Color(0.78f, 0.18f, 0.22f), new Color(1f, 0.85f, 0.25f));
            }
        }

        private static UpgradeSO MakeInRunUpgrade(string title, string desc, UpgradeType type, Color col)
        {
            UpgradeSO u = ScriptableObject.CreateInstance<UpgradeSO>();
            u.title = title;
            u.description = desc;
            u.type = type;
            u.color = col;
            return u;
        }

        private static MetaUpgradeSO MakeMetaUpgrade(string id, string name, string desc, MetaUpgradeType type, int baseCost, float growth, float val, string suffix, bool pct, Color col, int reqLevel = 1)
        {
            MetaUpgradeSO u = ScriptableObject.CreateInstance<MetaUpgradeSO>();
            u.upgradeId = id; u.upgradeName = name; u.description = desc; u.type = type;
            u.baseCost = baseCost; u.costGrowth = growth; u.valuePerLevel = val;
            u.valueSuffix = suffix; u.displayAsPercent = pct; u.accentColor = col;
            u.requiredUnlockedLevel = reqLevel;
            return u;
        }

        private static LevelDefinitionSO MakeLevelDef(int num, string name, string boss, string sub, LevelTheme theme,
            float hpMult, float dmgMult, int bonusCash, int recPower, float tTime, float tHp, int tInt,
            Color floor, Color arena, Color wall, Color prop, Color neon)
        {
            LevelDefinitionSO d = ScriptableObject.CreateInstance<LevelDefinitionSO>();
            d.levelNumber = num; d.chapterName = name; d.bossName = boss; d.subtitle = sub; d.theme = theme;
            d.enemyHpMultiplier = hpMult; d.enemyDamageMultiplier = dmgMult; d.clearBonusCash = bonusCash;
            d.recommendedPowerLevel = recPower; d.targetTimeSeconds = tTime; d.targetHealthPercent = tHp; d.targetInterrupts = tInt;
            d.floorColor = floor; d.arenaFloorColor = arena; d.wallColor = wall; d.propColor = prop; d.accentNeonColor = neon;
            return d;
        }
    }
}
