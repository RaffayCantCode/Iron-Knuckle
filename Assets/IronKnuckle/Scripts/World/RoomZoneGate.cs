#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Walkers-Attack-style progressive room barrier + fog shroud (Assignment 4).
    /// Levels 2-5 start with only the first section visible and unlocked. Clearing all
    /// enemies in the current room opens the barrier, fades away the fog veil covering
    /// the next room, awards a Room Clear Cash Bonus, and activates the Checkpoint ahead.
    /// </summary>
    public class RoomZoneGate : MonoBehaviour
    {
        [SerializeField] private string unlockLabel = "NEXT ZONE UNLOCKED!";
        [SerializeField] private int roomClearBonusCash = 10;
        [SerializeField] private Transform gateBarsVisual;
        [SerializeField] private Renderer[] gateRenderers;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private GameObject fogShroudRoot;
        [SerializeField] private CheckpointPad linkedCheckpoint;

        private readonly List<EnemyController> requiredEnemies = new List<EnemyController>();
        private bool isUnlocked;
        private int totalInRoom;

        public bool IsUnlocked => isUnlocked;
        public int RemainingCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < requiredEnemies.Count; i++)
                {
                    if (requiredEnemies[i] != null && !requiredEnemies[i].IsDead) alive++;
                }
                return alive;
            }
        }

        public void RegisterEnemy(EnemyController enemy)
        {
            if (enemy != null && !requiredEnemies.Contains(enemy))
            {
                requiredEnemies.Add(enemy);
                totalInRoom = requiredEnemies.Count;
            }
        }

        public void Configure(string label, int bonusCash, Transform bars, Renderer[] rends, Collider blockCol, GameObject fogRoot, CheckpointPad cp)
        {
            unlockLabel = label;
            roomClearBonusCash = bonusCash;
            gateBarsVisual = bars;
            gateRenderers = rends;
            blockingCollider = blockCol;
            fogShroudRoot = fogRoot;
            linkedCheckpoint = cp;
        }

        private readonly List<WaveDoorSpawner> linkedSpawners = new List<WaveDoorSpawner>();

        public void LinkSpawner(WaveDoorSpawner spawner)
        {
            if (spawner != null && !linkedSpawners.Contains(spawner)) linkedSpawners.Add(spawner);
        }

        private void Update()
        {
            if (isUnlocked || !GameManager.IsPlaying) return;
            if (totalInRoom == 0 && linkedSpawners.Count == 0) return;

            for (int i = 0; i < linkedSpawners.Count; i++)
            {
                if (linkedSpawners[i] != null && !linkedSpawners[i].IsCompleted) return;
            }

            if (RemainingCount == 0)
            {
                UnlockRoom();
            }
        }

        private void UnlockRoom()
        {
            isUnlocked = true;
            if (blockingCollider != null) blockingCollider.enabled = false;

            Color unlockedGreen = new Color(0.2f, 0.95f, 0.45f);
            if (gateRenderers != null)
            {
                for (int i = 0; i < gateRenderers.Length; i++)
                {
                    if (gateRenderers[i] != null) gateRenderers[i].material.color = unlockedGreen;
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCash(roomClearBonusCash);
                if (GameManager.Instance.Hud != null)
                {
                    GameManager.Instance.Hud.ShowBanner($"{unlockLabel}\nROOM BONUS +${roomClearBonusCash}", unlockedGreen, 2.4f);
                }
            }

            SfxPlayer.Play(SfxType.RoomUnlock);
            CameraFollow.Shake(0.25f, 0.28f);
            FxSpawner.Burst(transform.position + Vector3.up * 1.2f, unlockedGreen, 26);

            if (linkedCheckpoint != null) linkedCheckpoint.SetReady(true);

            StartCoroutine(SlideGateAndRevealRoutine());
        }

        private IEnumerator SlideGateAndRevealRoutine()
        {
            Vector3 startPos = gateBarsVisual != null ? gateBarsVisual.localPosition : Vector3.zero;
            Vector3 endPos = startPos + Vector3.down * 2.4f;

            Renderer[] fogRends = fogShroudRoot != null ? fogShroudRoot.GetComponentsInChildren<Renderer>() : null;

            float duration = 0.65f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / duration);
                if (gateBarsVisual != null)
                {
                    gateBarsVisual.localPosition = Vector3.Lerp(startPos, endPos, n);
                }
                if (fogRends != null)
                {
                    for (int i = 0; i < fogRends.Length; i++)
                    {
                        if (fogRends[i] != null)
                        {
                            Color c = fogRends[i].material.color;
                            c.a = Mathf.Lerp(0.92f, 0f, n);
                            fogRends[i].material.color = c;
                        }
                    }
                }
                yield return null;
            }

            if (fogShroudRoot != null) fogShroudRoot.SetActive(false);
        }
    }
}
