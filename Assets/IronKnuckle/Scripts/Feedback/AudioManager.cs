using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace IronKnuckle
{
    /// <summary>
    /// Real OST Music Director & Mix Controller for Iron Knuckle.
    /// Loads chapter-specific Mafia/Noir/Boxing AudioClips from Resources/Audio/Music/
    /// with dual-source smooth crossfading, mobile-balanced gain staging, and procedural
    /// fallback only if a resource clip is missing.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string MusicResourcesFolder = "Audio/Music/";
        public const string MenuTrackName = "MenuTheme";
        public static readonly string[] ChapterTrackNames =
        {
            "Ch1_BackAlley",
            "Ch2_UndergroundGym",
            "Ch3_ParkingGarage",
            "Ch4_NightclubVIP",
            "Ch5_PenthouseBoss"
        };

        public const float DefaultMasterVolume = 1.00f;
        public const float DefaultMusicVolume = 0.55f;
        public const float DefaultSfxVolume = 0.92f;

        private const float MusicGainCeiling = 0.80f;
        private const float CrossfadeSeconds = 0.70f;

        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        private AudioSource musicSourceA;
        private AudioSource musicSourceB;
        private AudioSource activeMusicSource;
        private Coroutine crossfadeRoutine;

        private AudioClip menuMusicClip;
        private readonly AudioClip[] chapterMusicClips = new AudioClip[5];
        private float currentMusicTargetVolume = DefaultMusicVolume * MusicGainCeiling;
        private float activeBlendWeight = 1f;
        private float fadingBlendWeight = 0f;

        public AudioMixerGroup SfxGroup => sfxGroup;
        public AudioClip CurrentTrack => activeMusicSource != null ? activeMusicSource.clip : null;
        public string CurrentTrackName => CurrentTrack != null ? CurrentTrack.name : string.Empty;
        public bool IsPlayingMusic => activeMusicSource != null && activeMusicSource.isPlaying;
        public bool IsUsingRealMusic { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            AudioListener.pause = false;

            if (audioMixer == null) audioMixer = Resources.Load<AudioMixer>("IronKnuckleMixer");
            if (audioMixer != null)
            {
                AudioMixerGroup[] mGroups = audioMixer.FindMatchingGroups("Music");
                if (mGroups != null && mGroups.Length > 0) musicGroup = mGroups[0];
                AudioMixerGroup[] sGroups = audioMixer.FindMatchingGroups("SFX");
                if (sGroups != null && sGroups.Length > 0) sfxGroup = sGroups[0];
            }

            musicSourceA = CreateMusicSource();
            musicSourceB = CreateMusicSource();
            activeMusicSource = musicSourceA;

            menuMusicClip = LoadMusicTrack(MenuTrackName, 98f, 0, out bool loadedRealMenu);
            IsUsingRealMusic = loadedRealMenu;

            ApplySavedVolumes();
            PlayMenuMusic();
        }

        private AudioSource CreateMusicSource()
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.priority = 128;
            if (musicGroup != null) src.outputAudioMixerGroup = musicGroup;
            return src;
        }

        private AudioClip LoadMusicTrack(string trackName, float fallbackBpm, int fallbackStyle, out bool isRealAsset)
        {
            AudioClip loaded = Resources.Load<AudioClip>(MusicResourcesFolder + trackName);
            if (loaded != null)
            {
                isRealAsset = true;
                return loaded;
            }

            isRealAsset = false;
            Debug.LogWarning($"[AudioManager] Real OST clip not found at Resources/{MusicResourcesFolder}{trackName}; using procedural fallback.");
            return SynthesizeFallbackTrack(trackName, fallbackBpm, fallbackStyle);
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
            currentMusicTargetVolume = audioMixer != null ? MusicGainCeiling : normalized * MusicGainCeiling;
            ApplyMusicSourceVolumes();
            if (save) SaveManager.Save();
        }

        public void SetSfxVolume(float normalized, bool save = true)
        {
            normalized = Mathf.Clamp01(normalized);
            SaveManager.Data.sfxVolume = normalized;
            if (audioMixer != null) audioMixer.SetFloat("SFXVol", ToDecibels(normalized));
            SfxPlayer.SetFallbackVolume(audioMixer != null ? 0.95f : normalized);
            if (save) SaveManager.Save();
        }

        private void ApplyMusicSourceVolumes()
        {
            if (activeMusicSource != null)
            {
                activeMusicSource.volume = currentMusicTargetVolume * activeBlendWeight;
            }
            AudioSource other = GetInactiveMusicSource();
            if (other != null)
            {
                other.volume = currentMusicTargetVolume * fadingBlendWeight;
            }
        }

        private AudioSource GetInactiveMusicSource()
        {
            return activeMusicSource == musicSourceA ? musicSourceB : musicSourceA;
        }

        public void PlayMenuMusic()
        {
            if (menuMusicClip == null)
            {
                menuMusicClip = LoadMusicTrack(MenuTrackName, 98f, 0, out bool loadedReal);
                IsUsingRealMusic = loadedReal;
            }
            CrossfadeTo(menuMusicClip);
        }

        public void PlayCombatMusic() => PlayChapterMusic(1);

        public void PlayChapterMusic(int chapterNumber)
        {
            int idx = Mathf.Clamp(chapterNumber - 1, 0, ChapterTrackNames.Length - 1);
            if (chapterMusicClips[idx] == null)
            {
                float[] fallbackBpms = { 122f, 128f, 132f, 130f, 138f };
                chapterMusicClips[idx] = LoadMusicTrack(ChapterTrackNames[idx], fallbackBpms[idx], idx + 1, out bool loadedReal);
                if (loadedReal) IsUsingRealMusic = true;
            }
            CrossfadeTo(chapterMusicClips[idx]);
        }

        private void CrossfadeTo(AudioClip targetClip)
        {
            if (targetClip == null || musicSourceA == null || musicSourceB == null) return;

            if (activeMusicSource != null && activeMusicSource.clip == targetClip && activeMusicSource.isPlaying)
            {
                return;
            }

            if (crossfadeRoutine != null)
            {
                StopCoroutine(crossfadeRoutine);
                crossfadeRoutine = null;
            }

            // First track start: play immediately at full target volume
            if (activeMusicSource == null || !activeMusicSource.isPlaying || activeMusicSource.clip == null)
            {
                activeMusicSource = musicSourceA;
                AudioSource other = musicSourceB;
                other.Stop();
                other.clip = null;
                other.volume = 0f;

                activeMusicSource.clip = targetClip;
                activeMusicSource.time = 0f;
                activeBlendWeight = 1f;
                fadingBlendWeight = 0f;
                ApplyMusicSourceVolumes();
                activeMusicSource.Play();
                return;
            }

            crossfadeRoutine = StartCoroutine(CrossfadeRoutine(targetClip));
        }

        private IEnumerator CrossfadeRoutine(AudioClip nextClip)
        {
            AudioSource fromSource = activeMusicSource;
            AudioSource toSource = GetInactiveMusicSource();

            toSource.Stop();
            toSource.clip = nextClip;
            toSource.time = 0f;
            toSource.volume = 0f;
            toSource.Play();

            activeMusicSource = toSource;
            float elapsed = 0f;

            while (elapsed < CrossfadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / CrossfadeSeconds);
                // Smooth equal-power crossfade
                activeBlendWeight = Mathf.Sin(t * Mathf.PI * 0.5f);
                fadingBlendWeight = Mathf.Cos(t * Mathf.PI * 0.5f);
                ApplyMusicSourceVolumes();
                yield return null;
            }

            activeBlendWeight = 1f;
            fadingBlendWeight = 0f;
            ApplyMusicSourceVolumes();

            fromSource.Stop();
            fromSource.clip = null;
            crossfadeRoutine = null;
        }

        private static float ToDecibels(float linear)
        {
            return linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
        }

        /// <summary>Emergency fallback groove synthesized ONLY if a Resources/Audio/Music clip is missing.</summary>
        private static AudioClip SynthesizeFallbackTrack(string clipName, float bpm, int style)
        {
            bool combat = style > 0;
            const int sr = 22050;
            float beatSec = 60f / bpm;
            int totalBeats = 16;
            float duration = beatSec * totalBeats;
            int samples = Mathf.RoundToInt(duration * sr);
            float[] data = new float[samples];

            float pitchMult = style == 0 ? 1.0f : (style == 1 ? 1.0f : (style == 2 ? 1.122f : (style == 3 ? 0.891f : (style == 4 ? 1.26f : 1.335f))));
            float[] barRoots = { 55.0f * pitchMult, 43.65f * pitchMult, 49.0f * pitchMult, 41.20f * pitchMult };
            float[,] chords =
            {
                { 220.0f * pitchMult, 261.63f * pitchMult, 329.63f * pitchMult },
                { 174.61f * pitchMult, 220.0f * pitchMult, 261.63f * pitchMult },
                { 196.0f * pitchMult, 246.94f * pitchMult, 293.66f * pitchMult },
                { 164.81f * pitchMult, 196.0f * pitchMult, 246.94f * pitchMult }
            };

            System.Random rng = new System.Random(clipName.GetHashCode());
            float lpNoise = 0f;
            float bassPhase = 0f;
            float padP1 = 0f, padP2 = 0f, padP3 = 0f;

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

                float kick = 0f;
                bool kickHit = combat ? (step16 == 0 || step16 == 6 || step16 == 8 || step16 == 14) : (step16 == 0 || step16 == 10);
                if (kickHit)
                {
                    float kEnv = Mathf.Exp(-stepTime * 16f);
                    float kFreq = 42f + 115f * Mathf.Exp(-stepTime * 38f);
                    kick = Mathf.Sin(2f * Mathf.PI * kFreq * stepTime) * kEnv * 0.48f;
                }

                float snare = 0f;
                if (step16 == 4 || step16 == 12)
                {
                    float sEnv = Mathf.Exp(-stepTime * 20f);
                    float body = Mathf.Sin(2f * Mathf.PI * 195f * stepTime) * Mathf.Exp(-stepTime * 34f) * 0.25f;
                    snare = ((lpNoise * 0.34f + white * 0.14f) * sEnv + body) * (combat ? 0.52f : 0.32f);
                }

                float root = barRoots[barIdx];
                bassPhase += (2f * Mathf.PI * root) / sr;
                float bEnv = Mathf.Exp(-inBeat * (combat ? 2.4f : 1.6f));
                float bass = (float)System.Math.Tanh((Mathf.Sin(bassPhase) * 0.75f + Mathf.Sin(bassPhase * 2f) * 0.25f) * 1.4f) * bEnv * 0.28f;

                padP1 += (2f * Mathf.PI * chords[barIdx, 0]) / sr;
                padP2 += (2f * Mathf.PI * chords[barIdx, 1]) / sr;
                padP3 += (2f * Mathf.PI * chords[barIdx, 2]) / sr;
                float barT = (beatPos % 4f) / 4f;
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT * 3.5f) * Mathf.PI * 0.5f) * (1f - barT * 0.55f);
                float pad = (Mathf.Sin(padP1) + Mathf.Sin(padP2) + Mathf.Sin(padP3)) * 0.055f * padEnv;

                float mix = kick + snare + bass + pad;
                data[i] = (float)System.Math.Tanh(mix * 1.15f) * 0.85f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
