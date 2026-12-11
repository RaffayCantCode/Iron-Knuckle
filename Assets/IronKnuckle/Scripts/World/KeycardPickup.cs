#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Spinning 3D Golden Keycard placed inside a branching Side-Wing room.
    /// Players detour off the main hall, fight the side-room guards, grab the Keycard,
    /// and traverse back to the main path to unlock the Security Gate ahead!
    /// </summary>
    public class KeycardPickup : MonoBehaviour
    {
        private RoomZoneGate linkedGate;
        private string wingLabel = "SIDE WING";
        private Transform visual;
        private bool collected;
        private float startY;

        public void Configure(RoomZoneGate gate, string sideWingName, Transform cardVisual)
        {
            linkedGate = gate;
            wingLabel = sideWingName;
            visual = cardVisual;
            startY = visual != null ? visual.localPosition.y : 0.85f;
        }

        private void Update()
        {
            if (collected || !GameManager.IsPlaying) return;

            if (visual != null)
            {
                visual.Rotate(0f, 135f * Time.deltaTime, 0f, Space.World);
                Vector3 p = visual.localPosition;
                p.y = startY + Mathf.Sin(Time.time * 4.2f) * 0.16f;
                visual.localPosition = p;
            }

            // Proximity pickup check (works cleanly with CharacterController & Rigidbody!)
            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.PlayerHealth : null;
            if (player != null)
            {
                Vector3 diff = player.transform.position - transform.position;
                diff.y = 0f;
                if (diff.sqrMagnitude <= 2.4f * 2.4f)
                {
                    Collect();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (other.GetComponentInParent<PlayerHealth>() != null)
            {
                Collect();
            }
        }

        private void Collect()
        {
            collected = true;
            if (linkedGate != null) linkedGate.GrantKeycard();

            SfxPlayer.Play(SfxType.UpgradeChosen);
            CameraFollow.Shake(0.18f, 0.22f);
            FxSpawner.Burst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.85f, 0.16f), 32);
            FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "GOLDEN KEYCARD!", new Color(1f, 0.88f, 0.22f), 1.45f);

            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.ShowBanner("KEYCARD ACQUIRED!\nRETURN TO MAIN GATE!", new Color(1f, 0.88f, 0.20f), 2.6f);
                GameManager.Instance.Hud.ShowKeycardObjective("KEYCARD READY! RETURN TO UNLOCK MAIN GATE!", true);
            }

            gameObject.SetActive(false);
        }
    }
}
