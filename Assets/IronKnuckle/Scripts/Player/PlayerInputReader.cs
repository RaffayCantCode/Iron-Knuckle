#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.InputSystem;

namespace IronKnuckle
{
    /// <summary>
    /// Single entry point for player input. Merges the on-screen joystick (mobile),
    /// WASD / arrow keys (PC) and a gamepad stick, plus stance keys 1 / 2 / 3.
    /// Input is read in Update (never FixedUpdate) so no key press is missed.
    /// </summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private PlayerCombat combat;

        /// <summary>Move direction, x = right, y = forward (north). Length 0..1.</summary>
        public Vector2 Move { get; private set; }

        private void Update()
        {
            if (!GameManager.IsPlaying)
            {
                Move = Vector2.zero;
                return;
            }

            Move = ReadMove();
            ReadStanceKeys();
        }

        private Vector2 ReadMove()
        {
            // 1) On-screen joystick wins while the thumb is on it.
            if (joystick != null && joystick.IsHeld) return joystick.Value;

            // 2) Keyboard.
            Vector2 move = Vector2.zero;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
            }

            // 3) Gamepad stick (bonus for PC).
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > move.sqrMagnitude) move = stick;
            }

            return Vector2.ClampMagnitude(move, 1f);
        }

        private void ReadStanceKeys()
        {
            // Ignore the frame the upgrade panel closed, otherwise the same "1/2/3" key
            // that picked the upgrade would also switch stance (see Technical Note bug).
            if (GameManager.Instance != null && GameManager.Instance.LastResumeFrame == Time.frameCount) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) RequestStance(BoxingStance.Jab);
                if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) RequestStance(BoxingStance.Hook);
                if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) RequestStance(BoxingStance.Uppercut);
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.buttonWest.wasPressedThisFrame) RequestStance(BoxingStance.Jab);
                if (pad.buttonNorth.wasPressedThisFrame) RequestStance(BoxingStance.Hook);
                if (pad.buttonEast.wasPressedThisFrame) RequestStance(BoxingStance.Uppercut);
            }
        }

        /// <summary>Called by keys and by the on-screen stance buttons.</summary>
        public void RequestStance(BoxingStance stance)
        {
            if (!GameManager.IsPlaying || combat == null) return;
            combat.TryChangeStance(stance);
        }
    }
}
