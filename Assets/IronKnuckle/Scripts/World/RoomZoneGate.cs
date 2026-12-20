#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Progressive room barrier + Fog-of-War shroud with optional Keycard-Locked backtracking!
    /// - Standard Gate: unlocks when all enemies & wave doors in the room are cleared.
    /// - Keycard Gate: stays locked until the player detours into the branching Side Wing,
    ///   grabs the Golden Keycard, and traverses back to swipe open the main security gate!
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
        private readonly List<WaveDoorSpawner> linkedSpawners = new List<WaveDoorSpawner>();

        private bool isUnlocked;
        private int totalInRoom;
        private bool requiresKeycard;
        private bool hasKeycard;
        private bool requireAllPriorEnemiesCleared;
        private string keycardSideHint = "SIDE";
        private Renderer statusLedRenderer;
        private float lastPromptTime = -10f;

        public bool IsUnlocked => isUnlocked;
        public bool RequiresKeycard => requiresKeycard;
        public bool HasKeycard => hasKeycard;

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

        public void RequireAllPriorEnemiesCleared()
        {
            requireAllPriorEnemiesCleared = true;
        }

        public void ConfigureKeycardRequirement(Renderer ledRenderer = null, string sideHint = "SIDE")
        {
            requiresKeycard = true;
            hasKeycard = false;
            keycardSideHint = string.IsNullOrEmpty(sideHint) ? "SIDE" : sideHint;
            statusLedRenderer = ledRenderer;
            if (statusLedRenderer != null)
            {
                statusLedRenderer.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.18f, 0.22f), 0.5f, 0f, true);
            }
        }

        public void GrantKeycard()
        {
            hasKeycard = true;
            if (statusLedRenderer != null)
            {
                statusLedRenderer.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.22f, 1f, 0.45f), 0.5f, 0f, true);
            }
            if (gateRenderers != null)
            {
                Material readyMat = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.16f), 0.4f, 0.25f, true);
                for (int i = 0; i < gateRenderers.Length; i++)
                {
                    if (gateRenderers[i] != null) gateRenderers[i].sharedMaterial = readyMat;
                }
            }
        }

        public void LinkSpawner(WaveDoorSpawner spawner)
        {
            if (spawner != null && !linkedSpawners.Contains(spawner)) linkedSpawners.Add(spawner);
        }

        private void Update()
        {
            if (isUnlocked || !GameManager.IsPlaying) return;

            if (requiresKeycard)
            {
                PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.PlayerHealth : null;
                if (player != null)
                {
                    float distSq = (player.transform.position - transform.position).sqrMagnitude;
                    if (!hasKeycard && distSq < 4.6f * 4.6f && Time.time - lastPromptTime > 2.8f)
                    {
                        lastPromptTime = Time.time;
                        if (GameManager.Instance.Hud != null)
                        {
                            GameManager.Instance.Hud.ShowBanner($"LOCKED — KEYCARD IN {keycardSideHint} WING!", new Color(1f, 0.68f, 0.22f), 2.1f);
                        }
                        SfxPlayer.Play(SfxType.Blocked);
                    }
                    else if (hasKeycard && distSq < 4.5f * 4.5f)
                    {
                        if (requireAllPriorEnemiesCleared && !AreAllNonBossEnemiesCleared())
                        {
                            if (Time.time - lastPromptTime > 2.5f)
                            {
                                lastPromptTime = Time.time;
                                if (GameManager.Instance.Hud != null)
                                    GameManager.Instance.Hud.ShowBanner("CLEAR REMAINING ENEMIES FIRST!", new Color(1f, 0.55f, 0.20f), 1.8f);
                                SfxPlayer.Play(SfxType.Blocked);
                            }
                            return;
                        }
                        UnlockRoom();
                        return;
                    }
                }
                return;
            }

            if (totalInRoom == 0 && linkedSpawners.Count == 0) return;

            for (int i = 0; i < linkedSpawners.Count; i++)
            {
                if (linkedSpawners[i] != null && !linkedSpawners[i].IsCompleted) return;
            }

            if (RemainingCount == 0)
            {
                if (requireAllPriorEnemiesCleared && !AreAllNonBossEnemiesCleared()) return;
                UnlockRoom();
            }
        }

        private static bool AreAllNonBossEnemiesCleared()
        {
            var all = EnemyController.ActiveEnemies;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && !all[i].IsDead && !all[i].IsBoss) return false;
            }
            return true;
        }

        private void UnlockRoom()
        {
            isUnlocked = true;
            if (blockingCollider != null) blockingCollider.enabled = false;
            if (statusLedRenderer != null)
            {
                statusLedRenderer.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.2f, 0.95f, 0.45f), 0.5f, 0f, true);
            }

            Color unlockedGreen = new Color(0.2f, 0.95f, 0.45f);
            Material unlockedMat = StylizedArtFactory.MakeSolidMaterial(unlockedGreen, 0.35f, 0.1f, true);
            if (gateRenderers != null)
            {
                for (int i = 0; i < gateRenderers.Length; i++)
                {
                    if (gateRenderers[i] != null) gateRenderers[i].sharedMaterial = unlockedMat;
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCash(roomClearBonusCash);
                if (GameManager.Instance.Hud != null)
                {
                    if (requiresKeycard) GameManager.Instance.Hud.HideKeycardObjective();
                    string sub = requiresKeycard
                        ? $"KEYCARD GATE OPEN! +${roomClearBonusCash}"
                        : $"ROOM BONUS +${roomClearBonusCash}";
                    GameManager.Instance.Hud.ShowBanner($"{unlockLabel}\n{sub}", unlockedGreen, 2.4f);
                }
            }

            SfxPlayer.Play(SfxType.RoomUnlock);
            CameraFollow.Shake(0.28f, 0.30f);
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.22f, 5.4f, unlockedGreen);
            FxSpawner.ShockwaveRing(transform.position + Vector3.up * 0.26f, 3.2f, new Color(1f, 0.88f, 0.20f));
            FxSpawner.Burst(transform.position + Vector3.up * 1.2f, unlockedGreen, 24);
            FxSpawner.Burst(transform.position + new Vector3(-2.0f, 1.1f, 0f), new Color(1f, 0.88f, 0.24f), 12);
            FxSpawner.Burst(transform.position + new Vector3( 2.0f, 1.1f, 0f), new Color(1f, 0.88f, 0.24f), 12);

            if (linkedCheckpoint != null) linkedCheckpoint.SetReady(true);

            StartCoroutine(SlideGateAndRevealRoutine());
        }

        private IEnumerator SlideGateAndRevealRoutine()
        {
            Vector3 barStartPos = gateBarsVisual != null ? gateBarsVisual.localPosition : Vector3.zero;
            Vector3 barLiftPos  = barStartPos + Vector3.up * 0.16f;
            Vector3 barEndPos   = barStartPos + Vector3.down * 2.5f;

            // Gather sequential Fog-of-War curtain slats (South -> North) & sign for smooth cascading reveal!
            List<Transform> slats = new List<Transform>();
            List<Vector3> slatStartPos = new List<Vector3>();
            List<Vector3> slatStartScale = new List<Vector3>();
            List<bool> slatSparked = new List<bool>();
            Transform fogSign = null;
            Vector3 signStartScale = Vector3.one;
            Vector3 signStartPos = Vector3.zero;
            Transform leadEdge = null;
            Vector3 edgeStartScale = Vector3.one;

            if (fogShroudRoot != null)
            {
                Transform fogTf = fogShroudRoot.transform;
                for (int i = 0; i < fogTf.childCount; i++)
                {
                    Transform ch = fogTf.GetChild(i);
                    if (ch.name == "FogUnlockSign")
                    {
                        fogSign = ch;
                        signStartScale = ch.localScale;
                        signStartPos = ch.localPosition;
                    }
                    else if (ch.name == "FogLeadEdge")
                    {
                        leadEdge = ch;
                        edgeStartScale = ch.localScale;
                    }
                    else
                    {
                        slats.Add(ch);
                        slatStartPos.Add(ch.localPosition);
                        slatStartScale.Add(ch.localScale);
                        slatSparked.Add(false);
                    }
                }
            }

            Color flashGold = new Color(1f, 0.90f, 0.24f);
            Color unlockedGreen = new Color(0.20f, 0.96f, 0.46f);
            bool checkpointCelebrated = false;

            float totalDuration = 1.20f;
            float elapsed = 0f;
            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;

                // 1) Gate bars: brief gold flash + upward anticipation pop (0.00-0.14s), then smooth retract down (0.14-0.66s)
                if (gateBarsVisual != null)
                {
                    if (elapsed < 0.14f)
                    {
                        float p = elapsed / 0.14f;
                        gateBarsVisual.localPosition = Vector3.Lerp(barStartPos, barLiftPos, Mathf.Sin(p * Mathf.PI * 0.5f));
                        if (gateRenderers != null)
                        {
                            Color c = Color.Lerp(flashGold, unlockedGreen, p);
                            for (int i = 0; i < gateRenderers.Length; i++)
                                if (gateRenderers[i] != null) gateRenderers[i].material.color = c;
                        }
                    }
                    else
                    {
                        float dropT = Mathf.Clamp01((elapsed - 0.14f) / 0.52f);
                        float ease = dropT * dropT * (3f - 2f * dropT);
                        gateBarsVisual.localPosition = Vector3.Lerp(barLiftPos, barEndPos, ease);
                    }
                }

                // 2) Fog signboard pops up and shrinks away cleanly (0.00-0.30s)
                if (fogSign != null)
                {
                    float sT = Mathf.Clamp01(elapsed / 0.30f);
                    fogSign.localPosition = signStartPos + Vector3.up * (0.95f * sT);
                    fogSign.localScale = signStartScale * Mathf.Max(0f, 1f - sT * sT);
                }

                // 3) Glowing South trim strip dissolves immediately as the wave starts (0.00-0.28s)
                if (leadEdge != null)
                {
                    float eT = Mathf.Clamp01(elapsed / 0.28f);
                    leadEdge.localScale = new Vector3(edgeStartScale.x * (1f - eT), edgeStartScale.y, edgeStartScale.z * (1f - eT));
                }

                // 4) Cascading South-to-North Curtain Wave across all Fog slats (0.08s .. 1.18s)!
                for (int i = 0; i < slats.Count; i++)
                {
                    Transform slat = slats[i];
                    if (slat == null) continue;

                    float slatDelay = 0.08f + i * 0.12f;
                    float slatDur = 0.48f;
                    if (elapsed < slatDelay) continue;

                    if (!slatSparked[i])
                    {
                        slatSparked[i] = true;
                        Vector3 worldCenter = slat.position;
                        FxSpawner.Burst(worldCenter + Vector3.down * 1.4f, i % 2 == 0 ? unlockedGreen : flashGold, 10);
                    }

                    float u = Mathf.Clamp01((elapsed - slatDelay) / slatDur);
                    float easeOut = 1f - Mathf.Pow(1f - u, 2.5f);
                    float shrink = Mathf.Pow(1f - u, 1.65f);

                    slat.localPosition = slatStartPos[i] + new Vector3(0f, 1.85f * easeOut, 1.35f * easeOut);
                    slat.localRotation = Quaternion.Euler(-42f * easeOut, 0f, 0f);
                    slat.localScale = new Vector3(
                        slatStartScale[i].x * Mathf.Lerp(1f, 0.72f, u),
                        slatStartScale[i].y * shrink,
                        slatStartScale[i].z * shrink);
                }

                // 5) Celebratory shockwave on newly revealed Checkpoint pad halfway through reveal!
                if (!checkpointCelebrated && elapsed >= 0.45f && linkedCheckpoint != null)
                {
                    checkpointCelebrated = true;
                    Vector3 cpPos = linkedCheckpoint.transform.position;
                    FxSpawner.ShockwaveRing(cpPos + Vector3.up * 0.15f, 3.4f, new Color(0.28f, 0.94f, 1f));
                    FxSpawner.Burst(cpPos + Vector3.up * 0.6f, new Color(0.28f, 0.94f, 1f), 16);
                }

                yield return null;
            }

            if (fogShroudRoot != null) fogShroudRoot.SetActive(false);
        }
    }
}
