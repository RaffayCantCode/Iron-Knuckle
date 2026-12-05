#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum LevelTheme
    {
        BackAlley = 0,
        UndergroundGym = 1,
        ParkingGarage = 2,
        NightclubVIP = 3,
        LoanSharkPenthouse = 4
    }

    /// <summary>
    /// Data-driven chapter definition for all 5 levels from Assignment 2 (Assignment 4 Requirement 2).
    /// Controls theme colors, difficulty scaling, room count, boss identity, and 3-star goals.
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Level Definition", fileName = "LevelDef")]
    public class LevelDefinitionSO : ScriptableObject
    {
        [Header("Chapter Identity")]
        public int levelNumber = 1;
        public string chapterName = "Back Alley";
        public string bossName = "Knuckles";
        [TextArea] public string subtitle = "TEACH: Movement, Auto-Punch & Jab Interrupts";
        public LevelTheme theme = LevelTheme.BackAlley;

        [Header("Difficulty & Economy Scaling")]
        [Tooltip("Scales enemy HP so later chapters push players to upgrade in the Shop.")]
        public float enemyHpMultiplier = 1.0f;
        [Tooltip("Scales enemy attack damage.")]
        public float enemyDamageMultiplier = 1.0f;
        [Tooltip("Cash bounty awarded when clearing the chapter.")]
        public int clearBonusCash = 60;
        [Tooltip("Recommended Shop Punch Power level shown in Chapter Select.")]
        public int recommendedPowerLevel = 0;

        [Header("3-Star Rules (From A2 Five-Level Design Table)")]
        public float targetTimeSeconds = 90f;
        [Range(0f, 1f)] public float targetHealthPercent = 0.70f;
        public int targetInterrupts = 3;

        [Header("Visual Palette")]
        public Color floorColor = new Color(0.18f, 0.19f, 0.22f);
        public Color arenaFloorColor = new Color(0.24f, 0.24f, 0.28f);
        public Color wallColor = new Color(0.32f, 0.25f, 0.23f);
        public Color trimColor = new Color(0.48f, 0.5f, 0.56f);
        public Color propColor = new Color(0.16f, 0.38f, 0.26f);
        public Color accentNeonColor = new Color(0.2f, 0.85f, 1f);
        public Color cameraBgColor = new Color(0.06f, 0.07f, 0.10f);
    }
}
