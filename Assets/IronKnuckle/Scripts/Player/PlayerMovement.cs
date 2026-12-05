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
        private float dustTimer;

        public float CurrentSpeed => stats.moveSpeed * speedMultiplier;
        public bool IsMoving => moveDirection.sqrMagnitude > 0.01f;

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

            // Little dust puffs while running - cheap "juice".
            if (IsMoving && GameManager.IsPlaying)
            {
                dustTimer -= Time.deltaTime;
                if (dustTimer <= 0f)
                {
                    dustTimer = dustInterval;
                    FxSpawner.Burst(transform.position + Vector3.up * 0.1f, dustColor, 2);
                }
            }
        }

        private void FixedUpdate()
        {
            bool canMove = GameManager.IsPlaying && (health == null || !health.IsDead);
            Vector3 velocity = canMove ? moveDirection * CurrentSpeed : Vector3.zero;
            rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);

            if (!canMove) return;

            // Face the locked punch target, otherwise face where we run.
            Vector3 face = moveDirection;
            if (combat != null && combat.CurrentTarget != null)
            {
                face = combat.CurrentTarget.transform.position - rb.position;
                face.y = 0f;
            }

            if (face.sqrMagnitude > 0.001f)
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
    }
}
