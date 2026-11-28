#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    public enum SfxType
    {
        PunchLight,
        PunchHeavy,
        GuardBreak,
        Interrupt,
        Blocked,
        StanceSwitch,
        PlayerHit,
        EnemyWake,
        EnemyWindUp,
        EnemyKO,
        CashPickup,
        HealPickup,
        UpgradeReady,
        UpgradeChosen,
        GateOpen,
        Win,
        Lose
    }

    /// <summary>
    /// Synthesizes arcade boxing sound effects at runtime into AudioClips so every punch,
    /// interrupt, guard break, cash pickup, and upgrade has crisp audio feedback out-of-the-box.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SfxPlayer : MonoBehaviour
    {
        private static SfxPlayer instance;
        private AudioSource source;
        private readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();

        private void Awake()
        {
            instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            BuildClips();
        }

        public static void Play(SfxType type)
        {
            if (instance == null)
            {
                GameObject go = new GameObject("SfxPlayer_Auto");
                instance = go.AddComponent<SfxPlayer>();
            }
            if (instance.clips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                instance.source.pitch = Random.Range(0.95f, 1.06f);
                instance.source.PlayOneShot(clip, 0.7f);
            }
        }

        private void BuildClips()
        {
            clips[SfxType.PunchLight] = MakeClip("PunchLight", 0.11f, 210f, 70f, 0.45f, false);
            clips[SfxType.PunchHeavy] = MakeClip("PunchHeavy", 0.22f, 150f, 42f, 0.65f, false);
            clips[SfxType.GuardBreak] = MakeClip("GuardBreak", 0.26f, 520f, 140f, 0.55f, true);
            clips[SfxType.Interrupt] = MakeClip("Interrupt", 0.16f, 440f, 760f, 0.2f, true);
            clips[SfxType.Blocked] = MakeClip("Blocked", 0.09f, 140f, 110f, 0.15f, false);
            clips[SfxType.StanceSwitch] = MakeClip("StanceSwitch", 0.12f, 360f, 580f, 0.05f, false);
            clips[SfxType.PlayerHit] = MakeClip("PlayerHit", 0.18f, 160f, 55f, 0.6f, false);
            clips[SfxType.EnemyWake] = MakeClip("EnemyWake", 0.12f, 300f, 460f, 0.05f, false);
            clips[SfxType.EnemyWindUp] = MakeClip("EnemyWindUp", 0.18f, 220f, 340f, 0.1f, false);
            clips[SfxType.EnemyKO] = MakeClip("EnemyKO", 0.24f, 190f, 48f, 0.5f, false);
            clips[SfxType.CashPickup] = MakeClip("CashPickup", 0.14f, 680f, 1080f, 0.02f, true);
            clips[SfxType.HealPickup] = MakeClip("HealPickup", 0.25f, 420f, 840f, 0.04f, true);
            clips[SfxType.UpgradeReady] = MakeClip("UpgradeReady", 0.32f, 440f, 880f, 0.03f, true);
            clips[SfxType.UpgradeChosen] = MakeClip("UpgradeChosen", 0.28f, 520f, 1040f, 0.04f, true);
            clips[SfxType.GateOpen] = MakeClip("GateOpen", 0.4f, 260f, 620f, 0.12f, true);
            clips[SfxType.Win] = MakeClip("Win", 0.5f, 440f, 960f, 0.02f, true);
            clips[SfxType.Lose] = MakeClip("Lose", 0.45f, 280f, 95f, 0.2f, false);
        }

        private static AudioClip MakeClip(string name, float duration, float startFreq, float endFreq, float noiseMix, bool twoTone)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            System.Random rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = (1f - t) * (1f - t);
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                if (twoTone && t > 0.5f) freq *= 1.25f;

                phase += (2f * Mathf.PI * freq) / sampleRate;
                float tone = Mathf.Sin(phase);
                float noise = ((float)rng.NextDouble() * 2f - 1f);
                data[i] = Mathf.Clamp((tone * (1f - noiseMix) + noise * noiseMix) * env * 0.65f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
