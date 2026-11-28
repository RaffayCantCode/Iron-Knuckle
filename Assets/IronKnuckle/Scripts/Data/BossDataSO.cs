#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Extra tunables for Mini-Boss 'Knuckles'. He alternates between a RUSH phase
    /// (fast combos you Jab to interrupt) and a GUARD phase (armored heavy slam you
    /// Uppercut to break).
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Boss Data", fileName = "BossData")]
    public class BossDataSO : EnemyDataSO
    {
        [Header("Rush Phase")]
        public int rushComboHits = 3;
        public float rushWindUpTime = 0.45f;
        public float rushDamage = 14f;
        [Tooltip("Pause between punches inside one combo.")]
        public float comboGap = 0.3f;
        [Tooltip("How many full combos before he raises his guard.")]
        public int combosBeforeGuard = 2;

        [Header("Guard Phase")]
        public float guardSlamWindUpTime = 0.95f;
        public float guardSlamDamage = 26f;
        public float guardSlamRadius = 3.4f;
        public float guardMoveSpeedMultiplier = 0.6f;
        [Tooltip("If the player never breaks the guard he drops it after this long.")]
        public float guardPhaseDuration = 9f;
        [Tooltip("Stun after the guard is broken - free damage window.")]
        public float vulnerableTime = 1.8f;

        [Header("Backup Summon")]
        [Range(0f, 1f)] public float summonAtHealthPercent = 0.5f;
    }
}
