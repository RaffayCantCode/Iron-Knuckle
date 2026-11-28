#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Trigger zone placed in the L-shaped Back Alley to show contextual Teach/Test
    /// prompts as the player enters the Chokepoint or the Boss Loading Dock.
    /// </summary>
    public class ZoneHintTrigger : MonoBehaviour
    {
        [SerializeField, TextArea] private string hintMessage = "Switch to HOOK [2] for crowds or UPPERCUT [3] to break blue Guard Shields!";
        [SerializeField] private string bannerMessage = "";
        [SerializeField] private Color bannerColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private float hintDuration = 5.5f;

        private bool triggered;

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || !GameManager.IsPlaying) return;
            if (other.GetComponentInParent<PlayerHealth>() == null) return;

            triggered = true;
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                if (!string.IsNullOrEmpty(hintMessage))
                {
                    GameManager.Instance.Hud.ShowHint(hintMessage, hintDuration);
                }
                if (!string.IsNullOrEmpty(bannerMessage))
                {
                    GameManager.Instance.Hud.ShowBanner(bannerMessage, bannerColor);
                }
            }
        }
    }
}
