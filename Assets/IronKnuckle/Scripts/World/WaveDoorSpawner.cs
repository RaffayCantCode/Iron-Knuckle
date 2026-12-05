#pragma warning disable CS0649
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// A building door that spits out waves of thugs once the player walks into its zone.
    /// Wave N+1 only starts after every enemy of wave N is down. The linked RoomZoneGate
    /// stays locked until all waves are finished, so the player must clear the building.
    /// </summary>
    public class WaveDoorSpawner : MonoBehaviour
    {
        [Header("Door Visual")]
        [SerializeField] private Transform doorSlab;
        [SerializeField] private Renderer doorLightRenderer;
        [SerializeField] private float doorOpenHeight = 2.6f;

        [Header("Spawning")]
        [Tooltip("World position just outside the doorway where thugs appear.")]
        [SerializeField] private Vector3 spawnPoint;
        [Tooltip("Direction thugs step out of the door (unit vector).")]
        [SerializeField] private Vector3 exitDirection = Vector3.left;
        [SerializeField] private float timeBetweenSpawns = 0.55f;
        [SerializeField] private float timeBetweenWaves = 1.4f;

        /// <summary>Each wave is a list of enemy type codes (0 = thug, 1 = knife thug, 2 = bouncer).</summary>
        private List<int[]> waves = new List<int[]>();
        private Func<int, Vector3, EnemyController> spawnFunc;
        private RoomZoneGate linkedGate;
        private readonly List<EnemyController> currentWave = new List<EnemyController>();

        private bool activated;
        private Vector3 doorClosedPos;

        public bool IsCompleted { get; private set; }
        public int TotalWaves => waves.Count;

        public void Configure(Transform slab, Renderer lightRend, Vector3 spawnPos, Vector3 exitDir,
            List<int[]> waveList, Func<int, Vector3, EnemyController> factory, RoomZoneGate gate)
        {
            doorSlab = slab;
            doorLightRenderer = lightRend;
            spawnPoint = spawnPos;
            exitDirection = exitDir.normalized;
            waves = waveList ?? new List<int[]>();
            spawnFunc = factory;
            linkedGate = gate;
            if (doorSlab != null) doorClosedPos = doorSlab.localPosition;
            SetDoorLight(new Color(1f, 0.25f, 0.2f));
            if (linkedGate != null) linkedGate.LinkSpawner(this);
            if (waves.Count == 0) IsCompleted = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (activated || !GameManager.IsPlaying) return;
            if (other.GetComponentInParent<PlayerHealth>() == null) return;
            activated = true;
            StartCoroutine(RunWaves());
        }

        private IEnumerator RunWaves()
        {
            for (int w = 0; w < waves.Count; w++)
            {
                if (GameManager.Instance != null && GameManager.Instance.Hud != null)
                {
                    string msg = w == 0 ? "THEY'RE COMING OUT THE DOOR!" : $"WAVE {w + 1} / {waves.Count}";
                    GameManager.Instance.Hud.ShowBanner(msg, new Color(1f, 0.45f, 0.25f), 1.8f);
                }
                SfxPlayer.Play(SfxType.EnemyWake);
                yield return StartCoroutine(MoveDoor(true));

                currentWave.Clear();
                int[] wave = waves[w];
                for (int i = 0; i < wave.Length; i++)
                {
                    while (!GameManager.IsPlaying) yield return null;
                    // Small sideways spread so thugs don't stack inside each other.
                    Vector3 side = Vector3.Cross(Vector3.up, exitDirection).normalized;
                    Vector3 pos = spawnPoint + side * ((i % 3) - 1) * 0.9f;
                    EnemyController e = spawnFunc != null ? spawnFunc(wave[i], pos) : null;
                    if (e != null)
                    {
                        e.transform.rotation = Quaternion.LookRotation(exitDirection, Vector3.up);
                        e.WakeUp(false);
                        currentWave.Add(e);
                        if (linkedGate != null) linkedGate.RegisterEnemy(e);
                        FxSpawner.Burst(pos + Vector3.up, new Color(1f, 0.4f, 0.2f), 8);
                    }
                    yield return new WaitForSeconds(timeBetweenSpawns);
                }

                yield return StartCoroutine(MoveDoor(false));

                // Wait until this wave is fully cleared.
                while (AnyAlive()) yield return null;

                if (w < waves.Count - 1) yield return new WaitForSeconds(timeBetweenWaves);
            }

            IsCompleted = true;
            SetDoorLight(new Color(0.2f, 0.95f, 0.45f));
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.ShowBanner("BUILDING CLEARED!", new Color(0.3f, 1f, 0.5f), 1.8f);
            }
        }

        private bool AnyAlive()
        {
            for (int i = 0; i < currentWave.Count; i++)
            {
                if (currentWave[i] != null && !currentWave[i].IsDead) return true;
            }
            return false;
        }

        private IEnumerator MoveDoor(bool open)
        {
            if (open) SetDoorLight(new Color(1f, 0.75f, 0.15f));
            if (doorSlab == null) yield break;
            Vector3 from = doorSlab.localPosition;
            Vector3 to = open ? doorClosedPos + Vector3.up * doorOpenHeight : doorClosedPos;
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                doorSlab.localPosition = Vector3.Lerp(from, to, t / 0.35f);
                yield return null;
            }
            doorSlab.localPosition = to;
            if (!open && !IsCompleted) SetDoorLight(new Color(1f, 0.25f, 0.2f));
        }

        private void SetDoorLight(Color c)
        {
            if (doorLightRenderer != null) doorLightRenderer.material.color = c;
        }
    }
}
