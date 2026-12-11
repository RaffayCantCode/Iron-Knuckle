#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Top-down movement (Mechanic Card 1). Input is read in Update, physics is applied in
    /// FixedUpdate through Rigidbody.linearVelocity, so walls stop the boxer correctly.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerHealth health;

        [Header("Dust Trail Feedback")]
        [SerializeField] private float dustInterval = 0.12f;
        [SerializeField] private Color dustColor = new Color(0.6f, 0.6f, 0.6f);

        private Rigidbody rb;
        private Vector3 moveDirection;
        private float speedMultiplier = 1f;
        private float speedBoostTimer;
        private float speedBoostMultiplier = 1f;
        private float dustTimer;

        public float CurrentSpeed => stats.moveSpeed * speedMultiplier * (speedBoostTimer > 0f ? speedBoostMultiplier : 1f);
        public bool IsMoving => moveDirection.sqrMagnitude > 0.01f;
        public bool IsSpeedBoostActive => speedBoostTimer > 0f;
        public float SpeedBoostRemaining => speedBoostTimer;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.sleepThreshold = 0f; // never sleep, so pickups/gate triggers always fire
            int speedLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.MoveSpeed);
            speedMultiplier = 1f + speedLv * 0.08f;
        }

        private void Update()
        {
            Vector2 move = input != null ? input.Move : Vector2.zero;
            if (move.magnitude < stats.joystickDeadzone) move = Vector2.zero;
            moveDirection = new Vector3(move.x, 0f, move.y);
            if (moveDirection.sqrMagnitude > 1f) moveDirection.Normalize();

            if (speedBoostTimer > 0f)
            {
                speedBoostTimer = Mathf.Max(0f, speedBoostTimer - Time.deltaTime);
            }

            // Little dust puffs while running - turbo cyan sparks during Speed Overdrive!
            if (IsMoving && GameManager.IsPlaying)
            {
                dustTimer -= Time.deltaTime;
                if (dustTimer <= 0f)
                {
                    bool boosted = IsSpeedBoostActive;
                    dustTimer = boosted ? dustInterval * 0.55f : dustInterval;
                    Color puffCol = boosted ? new Color(0.22f, 0.92f, 1f) : dustColor;
                    FxSpawner.Burst(transform.position + Vector3.up * 0.12f, puffCol, boosted ? 4 : 2);
                }
            }
        }

        private void FixedUpdate()
        {
            // Never allow collision torque to spin the boxer when releasing the joystick!
            rb.angularVelocity = Vector3.zero;

            bool canMove = GameManager.IsPlaying && (health == null || !health.IsDead);
            Vector3 velocity = canMove ? moveDirection * CurrentSpeed : Vector3.zero;
            rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);

            if (!canMove) return;

            // Face the locked punch target, otherwise face where we run (stay completely still when idle).
            Vector3 face = moveDirection;
            if (combat != null && combat.CurrentTarget != null)
            {
                face = combat.CurrentTarget.transform.position - rb.position;
                face.y = 0f;
            }

            if (face.sqrMagnitude > 0.0025f)
            {
                Quaternion look = Quaternion.LookRotation(face.normalized, Vector3.up);
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, look, stats.turnSpeed * Time.fixedDeltaTime));
            }
        }

        /// <summary>Adrenaline Rush upgrade.</summary>
        public void MultiplySpeed(float multiplier)
        {
            speedMultiplier *= multiplier;
        }

        /// <summary>Timed Speed Overdrive world powerup boost.</summary>
        public void ActivateSpeedBoost(float duration, float multiplier)
        {
            speedBoostTimer = Mathf.Max(speedBoostTimer, duration);
            speedBoostMultiplier = Mathf.Max(speedBoostMultiplier, multiplier);
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.14f, 3.0f, new Color(0.20f, 0.92f, 1f));
        }
    }
}
