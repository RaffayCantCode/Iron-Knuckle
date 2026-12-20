#pragma warning disable CS0649
using System;
using System.IO;
using UnityEngine;

namespace IronKnuckle
{
    [Serializable]
    public class PlayerSaveData
    {
        public int totalCash = 100; // $100 starter cash so players can invest in starter upgrades before Chapter 1!
        public bool starterCashGranted = true;
        public bool starterPackPurchased;
        public bool vipAdsRemoved;
        public int highestUnlockedLevel = 1; // 1..5
        public int[] upgradeLevels = new int[6]; // PunchPower, MaxHealth, MoveSpeed, CashMagnet, CritMastery, LifeSteal
        public int[] bestStarsPerLevel = new int[5]; // 0..3 for Levels 1..5
        public int[] bestScorePerLevel = new int[5];
        public float masterVolume = 1.0f;
        public float musicVolume = 0.55f;
        public float sfxVolume = 0.92f;
        public int difficulty = 1; // 0 = Easy, 1 = Normal (default), 2 = Hard
    }

    /// <summary>
    /// Persistent Save & Load system (Assignment 4 Requirement 4).
    /// Writes JSON to Application.persistentDataPath AND mirrors to PlayerPrefs immediately
    /// on every purchase, cash earn, level clear, or settings change (never only OnApplicationQuit).
    /// </summary>
    public static class SaveManager
    {
        private const string PrefsKey = "IronKnuckle_SaveData_v1";
        private static string FilePath => Path.Combine(Application.persistentDataPath, "iron_knuckle_save.json");

        private static PlayerSaveData cachedData;

        public static PlayerSaveData Data
        {
            get
            {
                if (cachedData == null) Load();
                return cachedData;
            }
        }

        public static void Load()
        {
            string json = null;

            try
            {
                if (File.Exists(FilePath))
                {
                    json = File.ReadAllText(FilePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] File load failed, falling back to PlayerPrefs: " + e.Message);
            }

            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(PrefsKey))
            {
                json = PlayerPrefs.GetString(PrefsKey, "");
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    cachedData = JsonUtility.FromJson<PlayerSaveData>(json);
                }
                catch
                {
                    cachedData = new PlayerSaveData();
                }
            }

            if (cachedData == null) cachedData = new PlayerSaveData();
            EnsureArraySizes(cachedData);

            // Migrate pre-update fresh saves ($0, Ch 1, 0 upgrades) to $100 starter cash once
            if (!cachedData.starterCashGranted)
            {
                bool anyUpgrade = false;
                for (int i = 0; i < cachedData.upgradeLevels.Length; i++)
                {
                    if (cachedData.upgradeLevels[i] > 0) { anyUpgrade = true; break; }
                }
                if (cachedData.totalCash == 0 && cachedData.highestUnlockedLevel <= 1 && !anyUpgrade)
                {
                    cachedData.totalCash = 100;
                }
                cachedData.starterCashGranted = true;
                Save();
            }
        }

        public static void Save()
        {
            if (cachedData == null) cachedData = new PlayerSaveData();
            EnsureArraySizes(cachedData);

            string json = JsonUtility.ToJson(cachedData, true);
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.Save();

            try
            {
                File.WriteAllText(FilePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] File write failed (PlayerPrefs still saved): " + e.Message);
            }
        }

        public static void ResetAllProgress()
        {
            float m = Data.masterVolume;
            float mu = Data.musicVolume;
            float s = Data.sfxVolume;
            cachedData = new PlayerSaveData
            {
                masterVolume = m,
                musicVolume = mu,
                sfxVolume = s
            };
            Save();
        }

        public static int GetUpgradeLevel(MetaUpgradeType type)
        {
            int idx = (int)type;
            EnsureArraySizes(Data);
            return (idx >= 0 && idx < Data.upgradeLevels.Length) ? Data.upgradeLevels[idx] : 0;
        }

        public static bool TryPurchaseUpgrade(MetaUpgradeSO upgrade)
        {
            if (upgrade == null) return false;
            int idx = (int)upgrade.type;
            EnsureArraySizes(Data);
            int curLv = Data.upgradeLevels[idx];
            if (curLv >= upgrade.maxLevel) return false;

            int cost = upgrade.CostAt(curLv);
            if (Data.totalCash < cost) return false;

            Data.totalCash -= cost;
            Data.upgradeLevels[idx] = curLv + 1;
            Save();
            return true;
        }

        public static void AddBankCash(int amount)
        {
            if (amount <= 0) return;
            Data.totalCash += amount;
            Save();
        }

        public static void RecordLevelWin(int levelNumber, int stars, int score)
        {
            EnsureArraySizes(Data);
            int idx = Mathf.Clamp(levelNumber - 1, 0, 4);
            if (stars > Data.bestStarsPerLevel[idx]) Data.bestStarsPerLevel[idx] = stars;
            if (score > Data.bestScorePerLevel[idx]) Data.bestScorePerLevel[idx] = score;

            // Strictly unlock ONLY the next single chapter (1 -> 2 -> 3 -> 4 -> 5) after beating the previous one!
            if (levelNumber == Data.highestUnlockedLevel && Data.highestUnlockedLevel < 5)
            {
                Data.highestUnlockedLevel = levelNumber + 1;
            }

            Save();
        }

        public static int GetBestStars(int levelNumber)
        {
            EnsureArraySizes(Data);
            int idx = Mathf.Clamp(levelNumber - 1, 0, 4);
            return Data.bestStarsPerLevel[idx];
        }

        public static int GetTotalStars()
        {
            EnsureArraySizes(Data);
            int sum = 0;
            for (int i = 0; i < Data.bestStarsPerLevel.Length; i++) sum += Data.bestStarsPerLevel[i];
            return sum;
        }

        /// <summary>Visible Boxer Evolution Tier (0 = Street Wraps, 1 = Iron Brass, 2 = Champion Gold).</summary>
        public static int GetBoxerEvolutionTier()
        {
            int powerLv = GetUpgradeLevel(MetaUpgradeType.PunchPower);
            if (powerLv >= 4) return 2;
            if (powerLv >= 2) return 1;
            return 0;
        }

        public static string GetBoxerEvolutionTitle()
        {
            int tier = GetBoxerEvolutionTier();
            if (tier == 2) return "TIER 3: CHAMPION GOLD KNUCKLES";
            if (tier == 1) return "TIER 2: IRON BRASS KNUCKLES";
            return "TIER 1: STREET TAPE WRAPS";
        }

        /// <summary>RPG Hero Power rating shown on the Home & Shop headers (grows with every upgrade).</summary>
        public static int GetHeroPower()
        {
            int p = GetUpgradeLevel(MetaUpgradeType.PunchPower);
            int h = GetUpgradeLevel(MetaUpgradeType.MaxHealth);
            int s = GetUpgradeLevel(MetaUpgradeType.MoveSpeed);
            int m = GetUpgradeLevel(MetaUpgradeType.CashMagnet);
            int c = GetUpgradeLevel(MetaUpgradeType.CritMastery);
            int v = GetUpgradeLevel(MetaUpgradeType.LifeSteal);
            return 100 + p * 55 + h * 45 + s * 35 + m * 30 + c * 40 + v * 40;
        }

        public static bool CanAffordAnyUpgrade(MetaUpgradeSO[] upgrades)
        {
            if (upgrades == null) return false;
            int bank = Data.totalCash;
            int unlockedLv = Data.highestUnlockedLevel;
            for (int i = 0; i < upgrades.Length; i++)
            {
                MetaUpgradeSO u = upgrades[i];
                if (u == null) continue;
                if (unlockedLv < u.requiredUnlockedLevel) continue;
                int lv = GetUpgradeLevel(u.type);
                if (lv < u.maxLevel && bank >= u.CostAt(lv)) return true;
            }
            return false;
        }

        private static void EnsureArraySizes(PlayerSaveData d)
        {
            if (d.upgradeLevels == null || d.upgradeLevels.Length < 6)
            {
                int[] arr = new int[6];
                if (d.upgradeLevels != null) Array.Copy(d.upgradeLevels, arr, Math.Min(d.upgradeLevels.Length, 6));
                d.upgradeLevels = arr;
            }
            if (d.bestStarsPerLevel == null || d.bestStarsPerLevel.Length < 5)
            {
                int[] arr = new int[5];
                if (d.bestStarsPerLevel != null) Array.Copy(d.bestStarsPerLevel, arr, Math.Min(d.bestStarsPerLevel.Length, 5));
                d.bestStarsPerLevel = arr;
            }
            if (d.bestScorePerLevel == null || d.bestScorePerLevel.Length < 5)
            {
                int[] arr = new int[5];
                if (d.bestScorePerLevel != null) Array.Copy(d.bestScorePerLevel, arr, Math.Min(d.bestScorePerLevel.Length, 5));
                d.bestScorePerLevel = arr;
            }
            d.highestUnlockedLevel = Mathf.Clamp(d.highestUnlockedLevel, 1, 5);
        }

        public static void SetDifficulty(int diff)
        {
            Data.difficulty = Mathf.Clamp(diff, 0, 2);
            Save();
        }

        public static float GetDifficultyHpMult()
        {
            switch (Data.difficulty)
            {
                case 0: return 0.70f;
                case 2: return 1.30f;
                default: return 0.85f;
            }
        }

        public static float GetDifficultyDmgMult()
        {
            switch (Data.difficulty)
            {
                case 0: return 0.65f;
                case 2: return 1.30f;
                default: return 0.82f;
            }
        }

        public static float GetDifficultyCooldownMult()
        {
            switch (Data.difficulty)
            {
                case 0: return 1.35f;
                case 2: return 0.85f;
                default: return 1.15f;
            }
        }
    }
}
