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
        Lose,
        ButtonClick,
        ShopBuy,
        Checkpoint,
        RoomUnlock,
        Explosion,
        AdReward
    }

    /// <summary>
    /// 44.1kHz multi-layered arcade combat SFX synthesizer (Assignment 4 Requirement 5):
    /// crisp leather punch slaps + sub-bass thumps, metallic guard shatters, rising coin
    /// chimes, explosive booms, and bright major-chord fanfares routed through AudioMixer.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SfxPlayer : MonoBehaviour
    {
        private static SfxPlayer instance;
        private static float fallbackVolume = 0.85f;

        private AudioSource source;
        private readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            SyncMixerGroup();
            BuildAllClips();
        }

        private void SyncMixerGroup()
        {
            if (source != null && AudioManager.Instance != null && AudioManager.Instance.SfxGroup != null)
            {
                source.outputAudioMixerGroup = AudioManager.Instance.SfxGroup;
            }
        }

        public static void SetFallbackVolume(float vol)
        {
            fallbackVolume = Mathf.Clamp01(vol);
        }

        public static void Play(SfxType type)
        {
            if (instance == null)
            {
                GameObject go = new GameObject("SfxPlayer_Persistent");
                instance = go.AddComponent<SfxPlayer>();
            }
            instance.SyncMixerGroup();
            if (instance.clips.TryGetValue(type, out AudioClip clip) && clip != null)
            {
                instance.source.pitch = Random.Range(0.95f, 1.06f);
                instance.source.PlayOneShot(clip, fallbackVolume);
            }
        }

        private void BuildAllClips()
        {
            // Punchy layered boxing impacts
            clips[SfxType.PunchLight] = MakePunchClip("PunchLight", 0.13f, 165f, 52f, 0.55f);
            clips[SfxType.PunchHeavy] = MakePunchClip("PunchHeavy", 0.26f, 130f, 34f, 0.78f);
            clips[SfxType.PlayerHit] = MakePunchClip("PlayerHit", 0.22f, 125f, 40f, 0.72f);
            clips[SfxType.EnemyKO] = MakePunchClip("EnemyKO", 0.30f, 155f, 32f, 0.65f);
            clips[SfxType.Explosion] = MakePunchClip("Explosion", 0.50f, 95f, 22f, 0.92f);

            // Crisp metallic & counter combat cues
            clips[SfxType.GuardBreak] = MakeChordClip("GuardBreak", 0.32f, new float[] { 620f, 940f, 1420f }, 0.45f, false);
            clips[SfxType.Interrupt] = MakeChordClip("Interrupt", 0.22f, new float[] { 659.25f, 987.77f }, 0.05f, true);
            clips[SfxType.Blocked] = MakePunchClip("Blocked", 0.10f, 280f, 190f, 0.25f);
            clips[SfxType.StanceSwitch] = MakeChordClip("StanceSwitch", 0.14f, new float[] { 440f, 660f }, 0.02f, true);
            clips[SfxType.EnemyWake] = MakeChordClip("EnemyWake", 0.14f, new float[] { 340f, 510f }, 0.02f, true);
            clips[SfxType.EnemyWindUp] = MakePunchClip("EnemyWindUp", 0.18f, 240f, 380f, 0.12f);

            // Satisfying arcade reward chimes & UI clicks
            clips[SfxType.ButtonClick] = MakeChordClip("ButtonClick", 0.07f, new float[] { 620f, 880f }, 0.01f, false);
            clips[SfxType.CashPickup] = MakeChordClip("CashPickup", 0.18f, new float[] { 1046.5f, 1567.98f }, 0.0f, true);
            clips[SfxType.HealPickup] = MakeChordClip("HealPickup", 0.32f, new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.0f, true);
            clips[SfxType.ShopBuy] = MakeChordClip("ShopBuy", 0.30f, new float[] { 587.33f, 880f, 1174.66f }, 0.0f, true);
            clips[SfxType.Checkpoint] = MakeChordClip("Checkpoint", 0.36f, new float[] { 440f, 554.37f, 659.25f, 880f }, 0.0f, true);
            clips[SfxType.RoomUnlock] = MakeChordClip("RoomUnlock", 0.40f, new float[] { 392f, 493.88f, 587.33f, 783.99f }, 0.04f, true);
            clips[SfxType.UpgradeReady] = MakeChordClip("UpgradeReady", 0.35f, new float[] { 523.25f, 659.25f, 783.99f }, 0.0f, true);
            clips[SfxType.UpgradeChosen] = MakeChordClip("UpgradeChosen", 0.34f, new float[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.0f, true);
            clips[SfxType.GateOpen] = MakeChordClip("GateOpen", 0.45f, new float[] { 329.63f, 440f, 523.25f, 659.25f }, 0.05f, true);
            clips[SfxType.AdReward] = MakeChordClip("AdReward", 0.48f, new float[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.0f, true);
            clips[SfxType.Win] = MakeChordClip("Win", 0.58f, new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.0f, true);
            clips[SfxType.Lose] = MakeChordClip("Lose", 0.52f, new float[] { 392f, 349.23f, 311.13f, 261.63f }, 0.04f, true);
        }

        private static AudioClip MakePunchClip(string name, float duration, float fStart, float fEnd, float slapMix)
        {
            int sr = 44100;
            int samples = Mathf.Max(128, Mathf.RoundToInt(duration * sr));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Pow(norm, 0.45f));
                phase += (2f * Mathf.PI * freq) / sr;

                float thumpEnv = Mathf.Exp(-norm * 6.5f);
                float thump = Mathf.Sin(phase) * thumpEnv;

                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, 0.35f);
                float slapEnv = Mathf.Exp(-t * 36f);
                float slap = lp * slapEnv * slapMix;

                data[i] = (float)System.Math.Tanh((thump * 0.85f + slap * 1.15f) * 1.3f) * 0.8f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChordClip(string name, float duration, float[] notes, float noiseHit, bool arpeggiate)
        {
            int sr = 44100;
            int samples = Mathf.Max(128, Mathf.RoundToInt(duration * sr));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            float stepDur = arpeggiate ? (duration / Mathf.Max(1, notes.Length)) * 0.65f : 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float noteStart = n * stepDur;
                    if (t < noteStart) continue;
                    float nt = t - noteStart;
                    float env = Mathf.Exp(-nt * 9.5f) * Mathf.Clamp01(nt * 120f);
                    float f = notes[n];
                    sum += (Mathf.Sin(2f * Mathf.PI * f * nt) * 0.72f + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.22f) * env;
                }

                float burst = noiseHit > 0f ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f) * noiseHit : 0f;
                data[i] = (float)System.Math.Tanh((sum / Mathf.Sqrt(notes.Length) + burst) * 1.1f) * 0.78f;
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
