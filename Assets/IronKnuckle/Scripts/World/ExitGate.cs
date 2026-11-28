#pragma warning disable CS0649
using System.Collections;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// The North Loading Dock exit gate. Starts locked (red/orange bars); when Mini-Boss
    /// 'Knuckles' is defeated, the bars slide down, the gate turns bright green, and
    /// walking through wins the level (Mechanic Card 8).
    /// </summary>
    public class ExitGate : MonoBehaviour
    {
        [SerializeField] private Transform gateBarVisual;
        [SerializeField] private Renderer[] gateRenderers;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private Color lockedColor = new Color(0.85f, 0.2f, 0.2f);
        [SerializeField] private Color unlockedColor = new Color(0.2f, 0.95f, 0.35f);

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            ApplyColor(lockedColor);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (blockingCollider != null) blockingCollider.enabled = false;
            ApplyColor(unlockedColor);
            StartCoroutine(SlideOpenRoutine());
        }

        private IEnumerator SlideOpenRoutine()
        {
            if (gateBarVisual == null) yield break;
            Vector3 start = gateBarVisual.localPosition;
            Vector3 end = start + Vector3.down * 2.2f;
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                gateBarVisual.localPosition = Vector3.Lerp(start, end, t / 0.6f);
                yield return null;
            }
        }

        private void ApplyColor(Color c)
        {
            if (gateRenderers == null) return;
            for (int i = 0; i < gateRenderers.Length; i++)
            {
                if (gateRenderers[i] != null) gateRenderers[i].material.color = c;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOpen || !GameManager.IsPlaying) return;
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player != null && !player.IsDead && GameManager.Instance != null)
            {
                GameManager.Instance.PlayerReachedExit();
            }
        }
    }
}
