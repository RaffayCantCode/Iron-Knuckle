#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Tunable numbers for one enemy type (Mechanic Cards 4 and 5).
    /// Basic Thug and Armored Bouncer are two assets of this type.
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Knuckle/Enemy Data", fileName = "EnemyData")]
    public class EnemyDataSO : ScriptableObject
    {
        public string displayName = "Street Thug";

        [Header("Health & Armor")]
        public float maxHealth = 40f;
        [Tooltip("Starts with a guard that only an Uppercut can break.")]
        public bool startsArmored = false;
        [Tooltip("Damage multiplier for Jabs/Hooks while the guard is up.")]
        public float armoredDamageMultiplier = 0.2f;
        [Tooltip("1 = normal knockback, 0.3 = heavy body that barely moves.")]
        public float knockbackMultiplier = 1f;

        [Header("Wake & Chase (Card 4)")]
        [Tooltip("Player closer than this wakes the sleeping enemy.")]
        public float wakeRadius = 7.5f;
        [Tooltip("When this enemy wakes it also wakes allies within this radius.")]
        public float alertRadius = 5f;
        public float moveSpeed = 3.5f;
        public float turnSpeed = 540f;
        [Tooltip("Seconds between NavMesh path refreshes.")]
        public float repathInterval = 0.2f;

        [Header("Telegraphed Attack (Card 5)")]
        [Tooltip("Centre-to-centre distance at which the enemy stops and starts winding up.")]
        public float attackRange = 1.8f;
        [Tooltip("If the player is still inside this radius when the wind-up ends, they get hit.")]
        public float hitRadius = 2.4f;
        [Tooltip("Length of the red flash before the punch lands.")]
        public float windUpTime = 0.6f;
        public float attackDamage = 12f;
        [Tooltip("Time between the end of one attack and the start of the next wind-up.")]
        public float attackCooldown = 1.2f;
        [Tooltip("Standing still after a punch.")]
        public float recoverTime = 0.45f;
        [Tooltip("Stun time when a Jab interrupts the wind-up.")]
        public float staggerTime = 0.8f;
        [Tooltip("Stun time when an Uppercut breaks the guard.")]
        public float guardBreakStaggerTime = 1.1f;

        [Header("Loot (Card 6)")]
        public int cashDropCount = 2;
        public int cashValue = 15;

        [Header("Look")]
        public Color bodyColor = new Color(0.45f, 0.5f, 0.4f);
    }
}
