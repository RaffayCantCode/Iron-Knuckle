#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>The three punch types the player can lock their auto-punch into.</summary>
    public enum BoxingStance { Jab = 0, Hook = 1, Uppercut = 2 }

    /// <summary>All tunable numbers for one stance (Mechanic Card 3).</summary>
    [System.Serializable]
    public class StanceSettings
    {
        public string displayName = "JAB";
        [Tooltip("Base damage of one punch.")]
        public float damage = 10f;
        [Tooltip("Punches per second.")]
        public float attackRate = 2.5f;
        [Tooltip("Velocity (m/s) pushed into the enemy on hit.")]
        public float knockbackSpeed = 2f;
        [Tooltip("How long the enemy loses control after being knocked back.")]
        public float knockbackDuration = 0.12f;
        [Tooltip("Cone angle in degrees. 0 = single target only.")]
        public float hitAngle = 0f;
        [Tooltip("Max enemies hit by one punch.")]
        public int maxTargets = 1;
        [Tooltip("Can this punch cancel an enemy's red-flash wind-up?")]
        public bool interruptsWindUp = false;
        [Tooltip("Can this punch break an armored guard?")]
        public bool breaksArmor = false;
        [Tooltip("Can a knocked-back enemy take wall-slam damage?")]
        public bool causesWallSlam = false;
        [Tooltip("Hit-stop (freeze frame) length when this punch connects.")]
        public float hitStop = 0f;
        [Tooltip("Camera shake strength when this punch connects.")]
        public float cameraShake = 0f;
        public Color color = Color.cyan;
    }

    /// <summary>
    /// Every tunable number for the boxer lives here so it can be tweaked in the Inspector
    /// without touching code (Mechanic Cards 1, 2, 3).
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Player Stats", fileName = "PlayerStats")]
    public class PlayerStatsSO : ScriptableObject
    {
        [Header("Movement (Card 1)")]
        public float moveSpeed = 6f;
        [Tooltip("Degrees per second the boxer turns.")]
        public float turnSpeed = 720f;
        public float joystickDeadzone = 0.1f;

        [Header("Health")]
        public float maxHealth = 100f;
        [Tooltip("Short invulnerability after getting hit so two thugs can't delete you in one frame.")]
        public float hurtInvulnerability = 0.15f;

        [Header("Auto-Punch (Card 2)")]
        [Tooltip("Reach from the boxer's centre to the enemy's collider surface.")]
        public float punchRange = 1.8f;
        [Tooltip("Extra reach for the Hook so it can sweep a crowd.")]
        public float hookExtraReach = 0.5f;

        [Header("Stance-Lock (Card 3)")]
        public float stanceSwitchCooldown = 2.0f;
        public StanceSettings jab = new StanceSettings
        {
            displayName = "JAB", damage = 11f, attackRate = 2.35f, knockbackSpeed = 2.0f, knockbackDuration = 0.10f,
            hitAngle = 0f, maxTargets = 1, interruptsWindUp = true, breaksArmor = false, causesWallSlam = false,
            hitStop = 0.02f, cameraShake = 0.05f, color = new Color(0.2f, 0.9f, 1f)
        };
        public StanceSettings hook = new StanceSettings
        {
            displayName = "HOOK", damage = 13f, attackRate = 1.35f, knockbackSpeed = 5.5f, knockbackDuration = 0.20f,
            hitAngle = 165f, maxTargets = 5, interruptsWindUp = false, breaksArmor = false, causesWallSlam = true,
            hitStop = 0.04f, cameraShake = 0.13f, color = new Color(1f, 0.55f, 0.1f)
        };
        public StanceSettings uppercut = new StanceSettings
        {
            displayName = "UPPERCUT", damage = 16f, attackRate = 0.68f, knockbackSpeed = 9.5f, knockbackDuration = 0.36f,
            hitAngle = 0f, maxTargets = 1, interruptsWindUp = false, breaksArmor = true, causesWallSlam = true,
            hitStop = 0.07f, cameraShake = 0.24f, color = new Color(1f, 0.85f, 0.15f)
        };

        [Header("Wall Slam")]
        public float wallSlamBonusDamage = 10f;
        [Tooltip("Enemy must hit the wall at least this fast (m/s) to count as a slam.")]
        public float wallSlamMinSpeed = 4f;

        public StanceSettings GetStance(BoxingStance stance)
        {
            switch (stance)
            {
                case BoxingStance.Hook: return hook;
                case BoxingStance.Uppercut: return uppercut;
                default: return jab;
            }
        }
    }
}
