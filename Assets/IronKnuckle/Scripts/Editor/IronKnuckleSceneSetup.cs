#pragma warning disable CS0649
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronKnuckle.Editor
{
    /// <summary>
    /// Automatically creates the 7 tunable ScriptableObject assets in
    /// Assets/IronKnuckle/Data/ and places the Level1_BackAlley_Bootstrap object in
    /// SampleScene so the user can edit every value in the Inspector and press Play immediately.
    /// </summary>
    [InitializeOnLoad]
    public static class IronKnuckleSceneSetup
    {
        private const string DataFolder = "Assets/IronKnuckle/Data";

        static IronKnuckleSceneSetup()
        {
            EditorApplication.delayCall += AutoSetupIfNeeded;
        }

        private static void AutoSetupIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EnsureAssetsAndScene(false);
        }

        [MenuItem("Iron Knuckle/Setup Level 1 Back Alley Prototype")]
        public static void MenuSetupLevel1()
        {
            EnsureAssetsAndScene(true);
        }

        private static void EnsureAssetsAndScene(bool forceRebuild)
        {
            if (!Directory.Exists(DataFolder))
            {
                Directory.CreateDirectory(DataFolder);
                AssetDatabase.Refresh();
            }

            PlayerStatsSO playerStats = LoadOrCreate<PlayerStatsSO>(DataFolder + "/PlayerStats.asset", so =>
            {
                so.moveSpeed = 6f;
                so.turnSpeed = 720f;
                so.maxHealth = 100f;
                so.punchRange = 1.85f;
                so.stanceSwitchCooldown = 5f;
            });

            EnemyDataSO basicThug = LoadOrCreate<EnemyDataSO>(DataFolder + "/Enemy_BasicStreetThug.asset", so =>
            {
                so.displayName = "Street Thug";
                so.maxHealth = 40f;
                so.startsArmored = false;
                so.wakeRadius = 7.5f;
                so.alertRadius = 4.2f;
                so.moveSpeed = 3.5f;
                so.attackRange = 1.75f;
                so.hitRadius = 2.2f;
                so.windUpTime = 0.6f;
                so.attackDamage = 12f;
                so.attackCooldown = 1.25f;
                so.cashDropCount = 2;
                so.cashValue = 15;
                so.bodyColor = new Color(0.55f, 0.36f, 0.28f);
            });

            EnemyDataSO armoredBouncer = LoadOrCreate<EnemyDataSO>(DataFolder + "/Enemy_ArmoredBouncer.asset", so =>
            {
                so.displayName = "Armored Bouncer";
                so.maxHealth = 70f;
                so.startsArmored = true;
                so.armoredDamageMultiplier = 0.2f;
                so.knockbackMultiplier = 0.7f;
                so.wakeRadius = 7.5f;
                so.alertRadius = 4.5f;
                so.moveSpeed = 2.6f;
                so.attackRange = 1.85f;
                so.hitRadius = 2.35f;
                so.windUpTime = 0.65f;
                so.attackDamage = 18f;
                so.attackCooldown = 1.4f;
                so.cashDropCount = 3;
                so.cashValue = 20;
                so.bodyColor = new Color(0.28f, 0.36f, 0.55f);
            });

            BossDataSO bossKnuckles = LoadOrCreate<BossDataSO>(DataFolder + "/Boss_Knuckles.asset", so =>
            {
                so.displayName = "Mini-Boss 'Knuckles'";
                so.maxHealth = 220f;
                so.startsArmored = false;
                so.armoredDamageMultiplier = 0.15f;
                so.knockbackMultiplier = 0.35f;
                so.wakeRadius = 9.0f;
                so.alertRadius = 7.0f;
                so.moveSpeed = 3.1f;
                so.attackRange = 2.1f;
                so.hitRadius = 2.6f;
                so.windUpTime = 0.5f;
                so.attackDamage = 20f;
                so.attackCooldown = 1.2f;
                so.cashDropCount = 6;
                so.cashValue = 25;
                so.bodyColor = new Color(0.75f, 0.18f, 0.18f);
            });

            UpgradeSO upHeavy = LoadOrCreate<UpgradeSO>(DataFolder + "/Upgrade_HeavyGloves.asset", so =>
            {
                so.title = "Heavy Gloves";
                so.description = "+25% Punch Power across Jab, Hook, and Uppercut.";
                so.type = UpgradeType.HeavyGloves;
                so.color = new Color(0.92f, 0.26f, 0.22f);
                so.damageMultiplier = 1.25f;
            });

            UpgradeSO upAdrenaline = LoadOrCreate<UpgradeSO>(DataFolder + "/Upgrade_AdrenalineRush.asset", so =>
            {
                so.title = "Adrenaline Rush";
                so.description = "+25% Auto-Punch Speed & +15% Footwork Move Speed.";
                so.type = UpgradeType.AdrenalineRush;
                so.color = new Color(0.95f, 0.62f, 0.12f);
                so.attackSpeedMultiplier = 1.25f;
                so.moveSpeedMultiplier = 1.15f;
            });

            UpgradeSO upIronChin = LoadOrCreate<UpgradeSO>(DataFolder + "/Upgrade_IronChin.asset", so =>
            {
                so.title = "Iron Chin";
                so.description = "+30 Max Health and immediately restore +30 HP.";
                so.type = UpgradeType.IronChin;
                so.color = new Color(0.2f, 0.78f, 0.38f);
                so.bonusMaxHealth = 30f;
            });

            AssetDatabase.SaveAssets();

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded) return;

            Level1Bootstrap existing = Object.FindFirstObjectByType<Level1Bootstrap>();
            if (existing != null && !forceRebuild) return;

            if (forceRebuild)
            {
                GameObject oldRoot = GameObject.Find("Level1_BackAlley_Greybox");
                if (oldRoot != null) Object.DestroyImmediate(oldRoot);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }

            GameObject bootObj = new GameObject("Level1_BackAlley_Bootstrap");
            Level1Bootstrap boot = bootObj.AddComponent<Level1Bootstrap>();
            boot.playerStats = playerStats;
            boot.basicThugData = basicThug;
            boot.armoredBouncerData = armoredBouncer;
            boot.bossKnucklesData = bossKnuckles;
            boot.heavyGlovesUpgrade = upHeavy;
            boot.adrenalineRushUpgrade = upAdrenaline;
            boot.ironChinUpgrade = upIronChin;

            if (Object.FindFirstObjectByType<GameManager>() == null)
            {
                boot.BuildCompleteLevel();
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[Iron Knuckle] Level 1 â€” Back Alley Greybox Prototype & ScriptableObject Data Assets ready!");
        }

        private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                init?.Invoke(asset);
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }
    }
}
#endif
