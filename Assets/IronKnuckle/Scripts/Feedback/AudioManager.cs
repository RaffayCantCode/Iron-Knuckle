#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.Audio;

namespace IronKnuckle
{
    /// <summary>
    /// High-quality 44.1kHz procedural Music Synthesizer & AudioMixer controller
    /// (Assignment 4 Requirement 5). Generates groovy underground street-brawler beats
    /// (warm 808 kicks, crisp claps, octave synth bass, and minor-key chord stabs)
    /// for both Main Menu and Combat, routed cleanly through Master/Music/SFX volume controls.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        private AudioSource musicSource;
        private AudioClip menuMusicClip;
        private AudioClip combatMusicClip;

        public AudioMixerGroup SfxGroup => sfxGroup;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (audioMixer == null) audioMixer = Resources.Load<AudioMixer>("IronKnuckleMixer");
            if (audioMixer != null)
            {
                AudioMixerGroup[] mGroups = audioMixer.FindMatchingGroups("Music");
                if (mGroups != null && mGroups.Length > 0) musicGroup = mGroups[0];
                AudioMixerGroup[] sGroups = audioMixer.FindMatchingGroups("SFX");
                if (sGroups != null && sGroups.Length > 0) sfxGroup = sGroups[0];
            }

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.42f;
            if (musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;

            // Only synthesize menu track at boot (22.05kHz = 2x faster boot & 50% less RAM); combat track synthesized lazily on first level!
            menuMusicClip = SynthesizeGrooveTrack("MenuTheme", 98f, false);

            ApplySavedVolumes();
            PlayMenuMusic();
        }

        public void ApplySavedVolumes()
        {
            SetMasterVolume(SaveManager.Data.masterVolume, false);
            SetMusicVolume(SaveManager.Data.musicVolume, false);
            SetSfxVolume(SaveManager.Data.sfxVolume, false);
        }

        public void SetMasterVolume(float normalized, bool save = true)
        {
            normalized = Mathf.Clamp01(normalized);
            SaveManager.Data.masterVolume = normalized;
            if (audioMixer != null) audioMixer.SetFloat("MasterVol", ToDecibels(normalized));
            AudioListener.volume = audioMixer != null ? 1f : normalized;
            if (save) SaveManager.Save();
        }

        public void SetMusicVolume(float normalized, bool save = true)
        {
            normalized = Mathf.Clamp01(normalized);
            SaveManager.Data.musicVolume = normalized;
            if (audioMixer != null) audioMixer.SetFloat("MusicVol", ToDecibels(normalized));
            if (musicSource != null) musicSource.volume = audioMixer != null ? 0.50f : normalized * 0.48f;
            if (save) SaveManager.Save();
        }

        public void SetSfxVolume(float normalized, bool save = true)
        {
            normalized = Mathf.Clamp01(normalized);
            SaveManager.Data.sfxVolume = normalized;
            if (audioMixer != null) audioMixer.SetFloat("SFXVol", ToDecibels(normalized));
            SfxPlayer.SetFallbackVolume(audioMixer != null ? 0.85f : normalized * 0.85f);
            if (save) SaveManager.Save();
        }

        public void PlayMenuMusic()
        {
            if (musicSource == null) return;
            if (musicSource.clip == menuMusicClip && musicSource.isPlaying) return;
            musicSource.clip = menuMusicClip;
            musicSource.Play();
        }

        public void PlayCombatMusic()
        {
            if (musicSource == null) return;
            if (combatMusicClip == null) combatMusicClip = SynthesizeGrooveTrack("CombatTheme", 126f, true);
            if (musicSource.clip == combatMusicClip && musicSource.isPlaying) return;
            musicSource.clip = combatMusicClip;
            musicSource.Play();
        }

        private static float ToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        }

        /// <summary>Synthesizes a lightweight 22.05kHz 4-bar street-fighter groove (50% faster boot & RAM on mobile).</summary>
        private static AudioClip SynthesizeGrooveTrack(string clipName, float bpm, bool combat)
        {
            const int sr = 22050;
            float beatSec = 60f / bpm;
            int totalBeats = 16; // 4 bars of 4/4 (Am -> F -> G -> Em)
            float duration = beatSec * totalBeats;
            int samples = Mathf.RoundToInt(duration * sr);
            float[] data = new float[samples];

            // Bar roots in Hz: A1 (55), F1 (43.65), G1 (49), E1 (41.2)
            float[] barRoots = new float[] { 55.0f, 43.65f, 49.0f, 41.20f };
            // Bar chord triads (Hz)
            float[,] chords = new float[,]
            {
                { 220.0f, 261.63f, 329.63f }, // Am
                { 174.61f, 220.0f, 261.63f }, // F
                { 196.0f, 246.94f, 293.66f }, // G
                { 164.81f, 196.0f, 246.94f }  // Em
            };

            System.Random rng = new System.Random(clipName.GetHashCode());
            float lpNoise = 0f;
            float bassPhase = 0f;
            float padP1 = 0f, padP2 = 0f, padP3 = 0f;
            float arpPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float beatPos = t / beatSec;
                int beatIdx = Mathf.FloorToInt(beatPos) % totalBeats;
                int barIdx = beatIdx / 4;
                int step16 = Mathf.FloorToInt(beatPos * 4f) % 16;
                float inBeat = beatPos - Mathf.Floor(beatPos);
                float inStep = (beatPos * 4f) - Mathf.Floor(beatPos * 4f);
                float stepTime = inStep * (beatSec * 0.25f);

                float white = (float)rng.NextDouble() * 2f - 1f;
                lpNoise = Mathf.Lerp(lpNoise, white, 0.24f);

                // 1. Fat 808 Kick on syncopated street groove (steps 0, 6, 8, 10, 14)
                float kick = 0f;
                bool kickHit = combat
                    ? (step16 == 0 || step16 == 6 || step16 == 8 || step16 == 14)
                    : (step16 == 0 || step16 == 10);
                if (kickHit)
                {
                    float kEnv = Mathf.Exp(-stepTime * 16f);
                    float kFreq = 42f + 115f * Mathf.Exp(-stepTime * 38f);
                    kick = Mathf.Sin(2f * Mathf.PI * kFreq * stepTime) * kEnv * 0.48f;
                }

                // 2. Crisp Layered Snare/Clap on beats 1 and 3 (steps 4 and 12)
                float snare = 0f;
                if (step16 == 4 || step16 == 12)
                {
                    float sEnv = Mathf.Exp(-stepTime * 20f);
                    float body = Mathf.Sin(2f * Mathf.PI * 195f * stepTime) * Mathf.Exp(-stepTime * 34f) * 0.25f;
                    snare = (lpNoise * 0.34f + white * 0.14f) * sEnv + body;
                    snare *= combat ? 0.52f : 0.32f;
                }

                // 3. Tight Closed Hi-Hat on 8th / 16th groove
                float hat = 0f;
                if (step16 % 2 == 0 || (combat && step16 % 4 == 3))
                {
                    float hEnv = Mathf.Exp(-stepTime * 68f);
                    float hp = white - lpNoise;
                    hat = hp * hEnv * (combat ? 0.14f : 0.08f);
                }

                // 4. Warm Octave Synth Bass
                float root = barRoots[barIdx];
                float bFreq = (step16 % 4 == 2 && combat) ? root * 2f : root;
                bassPhase += (2f * Mathf.PI * bFreq) / sr;
                float bEnv = Mathf.Exp(-inBeat * (combat ? 2.4f : 1.6f));
                float rawBass = Mathf.Sin(bassPhase) * 0.75f + Mathf.Sin(bassPhase * 2f) * 0.25f;
                float bass = (float)System.Math.Tanh(rawBass * 1.4f) * bEnv * 0.28f;

                // 5. Lush Warm Electric-Piano Chord Pad
                padP1 += (2f * Mathf.PI * chords[barIdx, 0]) / sr;
                padP2 += (2f * Mathf.PI * chords[barIdx, 1]) / sr;
                padP3 += (2f * Mathf.PI * chords[barIdx, 2]) / sr;
                float barT = (beatPos % 4f) / 4f;
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT * 3.5f) * Mathf.PI * 0.5f) * (1f - barT * 0.55f);
                float pad = (Mathf.Sin(padP1) + Mathf.Sin(padP2) + Mathf.Sin(padP3)) * 0.055f * padEnv;

                // 6. Combat Energy Synth Pluck Arpeggio
                float arp = 0f;
                if (combat && (step16 % 2 == 0))
                {
                    float aFreq = chords[barIdx, (step16 / 2) % 3] * 2f;
                    arpPhase += (2f * Mathf.PI * aFreq) / sr;
                    float aEnv = Mathf.Exp(-stepTime * 18f);
                    arp = Mathf.Sin(arpPhase) * aEnv * 0.09f;
                }

                float mix = kick + snare + hat + bass + pad + arp;
                data[i] = (float)System.Math.Tanh(mix * 1.15f) * 0.88f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
