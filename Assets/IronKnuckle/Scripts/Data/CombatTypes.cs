#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>Everything one punch carries to the enemy it hits.</summary>
    public struct HitInfo
    {
        public float damage;
        public Vector3 direction;           // flat direction from player to enemy
        public float knockbackSpeed;
        public float knockbackDuration;
        public bool interruptsWindUp;       // Jab
        public bool breaksArmor;            // Uppercut
        public bool causesWallSlam;         // Uppercut
        public float wallSlamBonusDamage;
        public float wallSlamMinSpeed;
        public BoxingStance stance;
    }

    /// <summary>What happened when a punch landed - used to pick the right feedback.</summary>
    [System.Flags]
    public enum HitResult
    {
        None = 0,
        Landed = 1,
        Blocked = 2,
        GuardBroken = 4,
        Interrupted = 8,
        Killed = 16
    }

    public static class HitResultExtensions
    {
        public static bool Has(this HitResult result, HitResult flag) => (result & flag) != 0;
    }
}
