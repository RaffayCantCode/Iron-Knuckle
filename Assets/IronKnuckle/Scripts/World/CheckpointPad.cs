#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Mid-level Checkpoint Pad for large Levels 2-5.
    /// Stepping onto it saves the player's respawn point in the current run and heals +35% HP.
    /// </summary>
    public class CheckpointPad : MonoBehaviour
    {
        [SerializeField] private Renderer padRenderer;
        [SerializeField] private GameObject labelRoot;
        [SerializeField] private float healPercent = 0.35f;

        private bool isReady = true;
        private bool activated;

        public void Configure(Renderer rend, bool startReady, GameObject labelObj = null)
        {
            padRenderer = rend;
            labelRoot = labelObj;
            isReady = startReady;
            UpdateColor();
        }

        public void SetReady(bool ready)
        {
            isReady = ready;
            UpdateColor();
        }

        private void UpdateColor()
        {
            if (labelRoot != null) labelRoot.SetActive(isReady);
            if (padRenderer == null) return;
            if (activated) padRenderer.material.color = new Color(0.18f, 0.96f, 0.44f);
            else if (isReady) padRenderer.material.color = new Color(0.22f, 0.94f, 0.52f);
            else padRenderer.material.color = new Color(0.25f, 0.25f, 0.3f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated || !isReady || !GameManager.IsPlaying) return;
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player == null || player.IsDead) return;

            activated = true;
            UpdateColor();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetCheckpoint(transform.position);
                if (GameManager.Instance.Hud != null)
                {
                    GameManager.Instance.Hud.ShowBanner("CHECKPOINT REACHED! (+35% HP)", new Color(0.22f, 0.96f, 0.52f), 2.1f);
                }
            }

            player.HealPercent(healPercent, false);
            FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "CHECKPOINT!", new Color(0.25f, 1f, 0.65f), 1.3f);
            FxSpawner.Burst(transform.position + Vector3.up * 0.6f, new Color(0.25f, 1f, 0.65f), 28);
            SfxPlayer.Play(SfxType.Checkpoint);
        }
    }
}
