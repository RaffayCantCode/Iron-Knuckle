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
        AdReward,
        ImpactBoom,
        TabSwitch,
        ModalWhoosh,
        IapPurchase,
        MenuClick,
        Toggle,
        SliderTick,
        FightStart,
        BoxingBell,
        Coin,
        AugmentSelect
    }

    /// <summary>
    /// 44.1kHz multi-layered arcade-boxing & UI SFX engine.
    /// Loads optional real AudioClips from Resources/Audio/SFX/{SfxType} and synthesizes
    /// studio-tuned, punchy procedural boxing impacts, cast-brass ring bells, cash-register
    /// chimes, and crisp tactile leather/wood UI clicks as zero-latency built-ins.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SfxPlayer : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float SliderTickCooldown = 0.055f;
        private const float CoinStreakWindow = 0.90f;
        private const int CoinPoolSize = 6;
        private static readonly float[] CoinStreakSemitones = { 0f, 2f, 4f, 5f, 7f, 9f, 11f, 12f, 14f };

        private static SfxPlayer instance;
        private static float masterSfxVolume = 0.92f;
        private static float lastSliderTickTime = -10f;
        private static float lastCoinPickupTime = -10f;
        private static int coinStreakIndex = 0;

        private AudioSource combatSource;
        private AudioSource uiSource;
        private AudioSource[] coinSources;
        private int coinPoolCursor;
        private readonly Dictionary<SfxType, AudioClip> clips = new Dictionary<SfxType, AudioClip>();

        public static int CurrentCoinStreak => coinStreakIndex;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            combatSource = GetComponent<AudioSource>();
            if (combatSource == null) combatSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(combatSource);

            uiSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(uiSource);

            coinSources = new AudioSource[CoinPoolSize];
            for (int i = 0; i < CoinPoolSize; i++)
            {
                coinSources[i] = gameObject.AddComponent<AudioSource>();
                ConfigureSource(coinSources[i]);
                coinSources[i].priority = 56;
            }

            SyncMixerGroup();
            BuildAllClips();
        }

        private static void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 1f;
            src.priority = 64;
        }

        private void SyncMixerGroup()
        {
            if (AudioManager.Instance != null && AudioManager.Instance.SfxGroup != null)
            {
                if (combatSource != null) combatSource.outputAudioMixerGroup = AudioManager.Instance.SfxGroup;
                if (uiSource != null) uiSource.outputAudioMixerGroup = AudioManager.Instance.SfxGroup;
                if (coinSources != null)
                {
                    for (int i = 0; i < coinSources.Length; i++)
                    {
                        if (coinSources[i] != null) coinSources[i].outputAudioMixerGroup = AudioManager.Instance.SfxGroup;
                    }
                }
            }
        }

        public static void SetFallbackVolume(float vol)
        {
            masterSfxVolume = Mathf.Clamp01(vol);
        }

        public static float GetVolume() => masterSfxVolume;

        public static void PlaySliderTick()
        {
            Play(SfxType.SliderTick);
        }

        public static void Play(SfxType type)
        {
            Play(type, 1f);
        }

        public static void Play(SfxType type, float volumeScale)
        {
            if (type == SfxType.SliderTick)
            {
                float now = Time.unscaledTime;
                if (now - lastSliderTickTime < SliderTickCooldown) return;
                lastSliderTickTime = now;
            }

            if (instance == null)
            {
                GameObject go = new GameObject("SfxPlayer_Persistent");
                instance = go.AddComponent<SfxPlayer>();
            }
            instance.SyncMixerGroup();

            if (!instance.clips.TryGetValue(type, out AudioClip clip) || clip == null) return;

            float gain = Mathf.Clamp01(masterSfxVolume * GetClipGain(type) * Mathf.Clamp(volumeScale, 0f, 1.5f));
            if (gain <= 0.001f) return;

            // Dedicated round-robin voice pool for rapid-pickup coin pitch escalation
            // so overlapping coins shimmer as an ascending musical cascade without bending earlier notes!
            if (type == SfxType.CashPickup || type == SfxType.Coin)
            {
                float now = Time.unscaledTime;
                if (now - lastCoinPickupTime <= CoinStreakWindow)
                    coinStreakIndex = Mathf.Min(coinStreakIndex + 1, CoinStreakSemitones.Length - 1);
                else
                    coinStreakIndex = 0;
                lastCoinPickupTime = now;

                float pitch = Mathf.Pow(2f, CoinStreakSemitones[coinStreakIndex] / 12f);
                AudioSource coinSrc = instance.GetNextCoinSource();
                coinSrc.pitch = pitch;
                coinSrc.PlayOneShot(clip, gain);
                return;
            }

            bool isUiOrMusical = IsUiOrMusical(type);
            AudioSource target = isUiOrMusical ? instance.uiSource : instance.combatSource;
            if (target == null) target = instance.combatSource;

            target.pitch = GetPitchFor(type);
            target.PlayOneShot(clip, gain);
        }

        private AudioSource GetNextCoinSource()
        {
            if (coinSources != null && coinSources.Length > 0)
            {
                AudioSource src = coinSources[coinPoolCursor % coinSources.Length];
                coinPoolCursor = (coinPoolCursor + 1) % coinSources.Length;
                if (src != null) return src;
            }
            return uiSource != null ? uiSource : combatSource;
        }

        private static bool IsUiOrMusical(SfxType type)
        {
            switch (type)
            {
                case SfxType.ButtonClick:
                case SfxType.MenuClick:
                case SfxType.TabSwitch:
                case SfxType.Toggle:
                case SfxType.SliderTick:
                case SfxType.ModalWhoosh:
                case SfxType.IapPurchase:
                case SfxType.ShopBuy:
                case SfxType.UpgradeReady:
                case SfxType.UpgradeChosen:
                case SfxType.AugmentSelect:
                case SfxType.FightStart:
                case SfxType.BoxingBell:
                case SfxType.Win:
                case SfxType.Lose:
                case SfxType.AdReward:
                case SfxType.Checkpoint:
                case SfxType.RoomUnlock:
                case SfxType.GateOpen:
                    return true;
                default:
                    return false;
            }
        }

        private static float GetPitchFor(SfxType type)
        {
            switch (type)
            {
                // Keep bells, fanfares, and chimes rock-solid in pitch
                case SfxType.FightStart:
                case SfxType.BoxingBell:
                case SfxType.IapPurchase:
                case SfxType.Win:
                case SfxType.Lose:
                case SfxType.AdReward:
                case SfxType.Checkpoint:
                case SfxType.UpgradeChosen:
                case SfxType.AugmentSelect:
                case SfxType.ShopBuy:
                    return 1.0f;

                // Subtle organic tightness for tactile UI clicks
                case SfxType.ButtonClick:
                case SfxType.MenuClick:
                case SfxType.Toggle:
                case SfxType.TabSwitch:
                case SfxType.ModalWhoosh:
                    return Random.Range(0.985f, 1.02f);

                case SfxType.SliderTick:
                    return Random.Range(0.97f, 1.03f);

                // Punchy combat variety so rapid combos never sound robotic
                default:
                    return Random.Range(0.94f, 1.06f);
            }
        }

        private static float GetClipGain(SfxType type)
        {
            switch (type)
            {
                case SfxType.ButtonClick:
                case SfxType.MenuClick:     return 0.94f;
                case SfxType.TabSwitch:     return 0.92f;
                case SfxType.Toggle:        return 0.94f;
                case SfxType.SliderTick:    return 0.84f;
                case SfxType.ModalWhoosh:   return 0.86f;
                case SfxType.FightStart:
                case SfxType.BoxingBell:    return 1.00f;
                case SfxType.IapPurchase:   return 1.00f;
                case SfxType.UpgradeChosen:
                case SfxType.AugmentSelect: return 1.00f;
                case SfxType.ShopBuy:       return 0.96f;
                case SfxType.PunchHeavy:
                case SfxType.ImpactBoom:
                case SfxType.Explosion:
                case SfxType.EnemyKO:       return 1.00f;
                case SfxType.PlayerHit:     return 0.96f;
                case SfxType.Blocked:       return 0.90f;
                case SfxType.PunchLight:    return 0.92f;
                case SfxType.CashPickup:
                case SfxType.Coin:          return 0.98f;
                default:                    return 0.94f;
            }
        }

        private void BuildAllClips()
        {
            // Optional real SFX asset overrides from Resources/Audio/SFX/<SfxType>
            AudioClip clickClip = LoadOverrideOr(SfxType.ButtonClick, () => MakeTactileButtonClick("ButtonClick"));
            clips[SfxType.ButtonClick] = clickClip;
            clips[SfxType.MenuClick]   = LoadOverrideOr(SfxType.MenuClick, () => clickClip);

            clips[SfxType.TabSwitch]   = LoadOverrideOr(SfxType.TabSwitch,   () => MakeGloveTabSwish("TabSwitch"));
            clips[SfxType.Toggle]      = LoadOverrideOr(SfxType.Toggle,      () => MakeMechanicalToggle("Toggle"));
            clips[SfxType.SliderTick]  = LoadOverrideOr(SfxType.SliderTick,  () => MakeSliderTick("SliderTick"));
            clips[SfxType.ModalWhoosh] = LoadOverrideOr(SfxType.ModalWhoosh, () => MakeModalWhoosh("ModalWhoosh"));

            clips[SfxType.FightStart]  = LoadOverrideOr(SfxType.FightStart,  () => MakeBoxingRingBell("FightStart", doubleStrike: true));
            clips[SfxType.BoxingBell]  = LoadOverrideOr(SfxType.BoxingBell,  () => MakeBoxingRingBell("BoxingBell", doubleStrike: false));

            clips[SfxType.IapPurchase]   = LoadOverrideOr(SfxType.IapPurchase,   () => MakeCashRegisterPurchase("IapPurchase"));
            clips[SfxType.ShopBuy]       = LoadOverrideOr(SfxType.ShopBuy,       () => MakePowerUpChime("ShopBuy", new float[] { 587.33f, 880f, 1174.66f }, 0.34f));
            AudioClip augmentClip        = LoadOverrideOr(SfxType.UpgradeChosen, () => MakeAugmentPowerUp("UpgradeChosen"));
            clips[SfxType.UpgradeChosen] = augmentClip;
            clips[SfxType.AugmentSelect] = LoadOverrideOr(SfxType.AugmentSelect, () => augmentClip);
            clips[SfxType.UpgradeReady]  = LoadOverrideOr(SfxType.UpgradeReady,  () => MakePowerUpChime("UpgradeReady",  new float[] { 440f, 554.37f, 659.25f, 880f }, 0.38f));

            // Heavy leather boxing impacts
            clips[SfxType.PunchLight]  = LoadOverrideOr(SfxType.PunchLight,  () => MakeLeatherPunch("PunchLight", 0.14f, 185f, 54f, 0.72f, 0.28f));
            clips[SfxType.PunchHeavy]  = LoadOverrideOr(SfxType.PunchHeavy,  () => MakeLeatherPunch("PunchHeavy", 0.30f, 150f, 32f, 0.95f, 0.58f));
            clips[SfxType.ImpactBoom]  = LoadOverrideOr(SfxType.ImpactBoom,  () => MakeLeatherPunch("ImpactBoom", 0.44f, 128f, 24f, 1.00f, 0.75f));
            clips[SfxType.PlayerHit]   = LoadOverrideOr(SfxType.PlayerHit,   () => MakeLeatherPunch("PlayerHit",  0.24f, 138f, 38f, 0.80f, 0.52f));
            clips[SfxType.EnemyKO]     = LoadOverrideOr(SfxType.EnemyKO,     () => MakeLeatherPunch("EnemyKO",    0.36f, 165f, 28f, 0.88f, 0.65f));
            clips[SfxType.Explosion]   = LoadOverrideOr(SfxType.Explosion,   () => MakeLeatherPunch("Explosion",  0.56f, 108f, 22f, 1.00f, 0.88f));
            clips[SfxType.Blocked]     = LoadOverrideOr(SfxType.Blocked,     () => MakeBlockedThud("Blocked"));

            // Combat state & metallic cues
            clips[SfxType.GuardBreak]  = LoadOverrideOr(SfxType.GuardBreak,  () => MakeGuardBreak("GuardBreak"));
            clips[SfxType.Interrupt]   = LoadOverrideOr(SfxType.Interrupt,   () => MakePowerUpChime("Interrupt", new float[] { 659.25f, 987.77f, 1318.5f }, 0.22f));
            clips[SfxType.StanceSwitch]= LoadOverrideOr(SfxType.StanceSwitch,() => MakeGloveTabSwish("StanceSwitch"));
            clips[SfxType.EnemyWake]   = LoadOverrideOr(SfxType.EnemyWake,   () => MakePowerUpChime("EnemyWake", new float[] { 293.66f, 440f }, 0.16f));
            clips[SfxType.EnemyWindUp] = LoadOverrideOr(SfxType.EnemyWindUp, () => MakeModalWhoosh("EnemyWindUp"));

            // Coins, pickups, progression & victory/defeat
            AudioClip coinClip         = LoadOverrideOr(SfxType.CashPickup,  () => MakeCoinClink("CashPickup"));
            clips[SfxType.CashPickup]  = coinClip;
            clips[SfxType.Coin]        = LoadOverrideOr(SfxType.Coin,        () => coinClip);
            clips[SfxType.HealPickup]  = LoadOverrideOr(SfxType.HealPickup,  () => MakePowerUpChime("HealPickup", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.34f));
            clips[SfxType.Checkpoint]  = LoadOverrideOr(SfxType.Checkpoint,  () => MakePowerUpChime("Checkpoint", new float[] { 440f, 554.37f, 659.25f, 880f }, 0.42f));
            clips[SfxType.RoomUnlock]  = LoadOverrideOr(SfxType.RoomUnlock,  () => MakePowerUpChime("RoomUnlock", new float[] { 392f, 493.88f, 587.33f, 783.99f }, 0.44f));
            clips[SfxType.GateOpen]    = LoadOverrideOr(SfxType.GateOpen,    () => MakePowerUpChime("GateOpen",   new float[] { 329.63f, 440f, 523.25f, 659.25f }, 0.48f));
            clips[SfxType.AdReward]    = LoadOverrideOr(SfxType.AdReward,    () => MakeCashRegisterPurchase("AdReward"));
            clips[SfxType.Win]         = LoadOverrideOr(SfxType.Win,         () => MakeVictoryFanfare("Win"));
            clips[SfxType.Lose]        = LoadOverrideOr(SfxType.Lose,        () => MakeDefeatSting("Lose"));
        }

        private static AudioClip LoadOverrideOr(SfxType type, System.Func<AudioClip> fallback)
        {
            AudioClip loaded = Resources.Load<AudioClip>("Audio/SFX/" + type.ToString());
            return loaded != null ? loaded : fallback();
        }

        // =====================================================================
        // STUDIO-TUNED PROCEDURAL ARCADE-BOXING & TACTILE UI SYNTHESIZERS
        // =====================================================================

        /// <summary>Tight tactile wooden/leather thwack + crisp click transient.</summary>
        private static AudioClip MakeTactileButtonClick(string name)
        {
            const float duration = 0.068f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x1357);

            float bodyPhase = 0f;
            float lp1 = 0f, lp2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;

                // 1. Tactile wooden/leather knock body (340Hz -> 108Hz fast drop)
                float bodyFreq = Mathf.Lerp(340f, 108f, Mathf.Pow(norm, 0.35f));
                bodyPhase += (2f * Mathf.PI * bodyFreq) / SampleRate;
                float bodyEnv = Mathf.Exp(-t * 68f) * Mathf.Clamp01(t * 1400f);
                float body = (Mathf.Sin(bodyPhase) * 0.80f + Mathf.Sin(bodyPhase * 2.0f) * 0.25f) * bodyEnv;

                // 2. Woody resonant mid-knock (~890Hz)
                float wood = Mathf.Sin(2f * Mathf.PI * 890f * t) * Mathf.Exp(-t * 125f) * 0.34f;

                // 3. Crisp 5ms leather/mechanical click transient
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp1 = Mathf.Lerp(lp1, white, 0.55f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.22f);
                float bandCrack = lp1 - lp2;
                float crackEnv = Mathf.Exp(-t * 280f);
                float clickPing = Mathf.Sin(2f * Mathf.PI * 2350f * t) * Mathf.Exp(-t * 360f) * 0.28f;
                float crack = bandCrack * crackEnv * 0.95f + clickPing;

                data[i] = (body * 0.85f + wood + crack) * FadeEdges(i, samples, 12, 96);
            }

            return FinalizeClip(name, data, 1.45f, 0.95f);
        }

        /// <summary>Punchy boxing glove-swish + subtle bass snap.</summary>
        private static AudioClip MakeGloveTabSwish(string name)
        {
            const float duration = 0.105f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x2468);

            float lp = 0f, hpLp = 0f;
            float snapPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;

                // Swept filtered air swish (glove cutting air)
                float white = (float)rng.NextDouble() * 2f - 1f;
                float cutoff = Mathf.Lerp(0.14f, 0.58f, Mathf.Sin(norm * Mathf.PI));
                lp = Mathf.Lerp(lp, white, cutoff);
                hpLp = Mathf.Lerp(hpLp, lp, 0.08f);
                float swishBand = lp - hpLp;
                float swishEnv = Mathf.Pow(Mathf.Sin(norm * Mathf.PI), 0.75f);
                float swish = swishBand * swishEnv * 0.82f;

                // Tight leather bass snap peaking at 18ms
                float snap = 0f;
                float st = t - 0.016f;
                if (st >= 0f)
                {
                    float sFreq = Mathf.Lerp(230f, 76f, Mathf.Clamp01(st / 0.055f));
                    snapPhase += (2f * Mathf.PI * sFreq) / SampleRate;
                    float sEnv = Mathf.Exp(-st * 62f) * Mathf.Clamp01(st * 1200f);
                    snap = Mathf.Sin(snapPhase) * sEnv * 0.88f;
                    snap += Mathf.Sin(2f * Mathf.PI * 1450f * st) * Mathf.Exp(-st * 210f) * 0.22f;
                }

                data[i] = (swish + snap) * FadeEdges(i, samples, 24, 140);
            }

            return FinalizeClip(name, data, 1.55f, 0.94f);
        }

        /// <summary>Clean two-stage mechanical switch snap for toggles & difficulty buttons.</summary>
        private static AudioClip MakeMechanicalToggle(string name)
        {
            const float duration = 0.072f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x3579);

            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.45f);
                float hi = white - lp;

                // Pre-detent micro-click at t=0ms
                float pre = (hi * 0.65f + Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.4f) * Mathf.Exp(-t * 360f);

                // Solid latch snap at t=14ms
                float latch = 0f;
                float lt = t - 0.014f;
                if (lt >= 0f)
                {
                    float f = Mathf.Lerp(460f, 155f, Mathf.Clamp01(lt / 0.04f));
                    phase += (2f * Mathf.PI * f) / SampleRate;
                    float lEnv = Mathf.Exp(-lt * 88f) * Mathf.Clamp01(lt * 1600f);
                    float clack = (hi * 0.75f + Mathf.Sin(2f * Mathf.PI * 2900f * lt) * 0.35f) * Mathf.Exp(-lt * 290f);
                    latch = Mathf.Sin(phase) * lEnv * 0.85f + clack;
                }

                data[i] = (pre * 0.52f + latch) * FadeEdges(i, samples, 10, 96);
            }

            return FinalizeClip(name, data, 1.50f, 0.95f);
        }

        /// <summary>Crisp mechanical ratchet tick for volume sliders.</summary>
        private static AudioClip MakeSliderTick(string name)
        {
            const float duration = 0.036f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x468A);

            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.38f);
                float hi = white - lp;

                float bodyFreq = Mathf.Lerp(420f, 165f, norm);
                phase += (2f * Mathf.PI * bodyFreq) / SampleRate;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 145f) * 0.72f;
                float ping = (Mathf.Sin(2f * Mathf.PI * 1920f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 3550f * t) * 0.25f) * Mathf.Exp(-t * 240f);
                float snap = hi * Mathf.Exp(-t * 320f) * 0.75f;

                data[i] = (body + ping + snap) * FadeEdges(i, samples, 8, 64);
            }

            return FinalizeClip(name, data, 1.50f, 0.92f);
        }

        /// <summary>Smooth cinematic air whoosh + soft leather cushion settle.</summary>
        private static AudioClip MakeModalWhoosh(string name)
        {
            const float duration = 0.175f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x579B);

            float lp1 = 0f, lp2 = 0f;
            float subPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;
                float white = (float)rng.NextDouble() * 2f - 1f;

                float sweep = Mathf.Sin(norm * Mathf.PI);
                float cHi = Mathf.Lerp(0.10f, 0.48f, sweep);
                float cLo = Mathf.Lerp(0.02f, 0.14f, sweep);
                lp1 = Mathf.Lerp(lp1, white, cHi);
                lp2 = Mathf.Lerp(lp2, lp1, cLo);
                float whoosh = (lp1 - lp2) * Mathf.Pow(sweep, 0.65f) * 1.15f;

                float subFreq = Mathf.Lerp(125f, 58f, norm);
                subPhase += (2f * Mathf.PI * subFreq) / SampleRate;
                float sub = Mathf.Sin(subPhase) * Mathf.Sin(norm * Mathf.PI) * 0.40f;

                data[i] = (whoosh + sub) * FadeEdges(i, samples, 32, 220);
            }

            return FinalizeClip(name, data, 1.45f, 0.90f);
        }

        /// <summary>
        /// Authentic cast-brass boxing ring bell using real inharmonic bell partial ratios
        /// with slight metallic beating and hammer strike transient.
        /// </summary>
        private static AudioClip MakeBoxingRingBell(string name, bool doubleStrike)
        {
            float duration = doubleStrike ? 1.25f : 0.95f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x7777);

            // Classic cast-brass boxing bell partials (f0 = 880 Hz A5)
            const float f0 = 880f;
            float[] ratios = { 1.00f, 1.004f, 1.56f, 2.00f, 2.74f, 3.41f, 4.18f, 5.23f };
            float[] amps   = { 0.42f, 0.34f,  0.22f, 0.26f, 0.18f, 0.13f, 0.09f, 0.06f };
            float[] decays = { 2.4f,  2.6f,   4.1f,  4.8f,  6.5f,  8.5f,  11.5f, 15.0f };

            float[] strikes = doubleStrike ? new float[] { 0.0f, 0.21f } : new float[] { 0.0f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                float sum = 0f;

                for (int s = 0; s < strikes.Length; s++)
                {
                    float st = t - strikes[s];
                    if (st < 0f) continue;

                    float strikeGain = s == 0 ? 1.0f : 0.94f;
                    float attack = Mathf.Clamp01(st * 900f);

                    // Cast-brass harmonic ring
                    float bell = 0f;
                    for (int p = 0; p < ratios.Length; p++)
                    {
                        float freq = f0 * ratios[p];
                        float env = Mathf.Exp(-st * decays[p]) * attack;
                        bell += Mathf.Sin(2f * Mathf.PI * freq * st) * amps[p] * env;
                    }

                    // Crisp metallic hammer clack on impact
                    float hammer = (white * 0.55f + Mathf.Sin(2f * Mathf.PI * 4650f * st) * 0.45f) * Mathf.Exp(-st * 190f);
                    sum += (bell + hammer * 0.42f) * strikeGain;
                }

                data[i] = sum * FadeEdges(i, samples, 12, 880);
            }

            return FinalizeClip(name, data, 1.30f, 0.97f);
        }

        /// <summary>Rich vintage cash-register mechanical clack + shimmering gold chord chime.</summary>
        private static AudioClip MakeCashRegisterPurchase(string name)
        {
            const float duration = 0.72f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x8888);

            float[] chord = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f };
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.35f);
                float hi = white - lp;

                // Stage 1: Mechanical cash drawer "cha-" slide & clack (0..95ms)
                float drawer = 0f;
                if (t < 0.11f)
                {
                    float c1 = (hi * 0.75f + Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.4f) * Mathf.Exp(-t * 120f);
                    float t2 = t - 0.042f;
                    float c2 = t2 >= 0f ? (hi * 0.85f + Mathf.Sin(2f * Mathf.PI * 2200f * t2) * 0.45f) * Mathf.Exp(-t2 * 140f) : 0f;
                    float slide = lp * Mathf.Sin(Mathf.Clamp01(t / 0.095f) * Mathf.PI) * 0.32f;
                    drawer = (c1 * 0.65f + c2 * 0.80f + slide) * 0.85f;
                }

                // Stage 2: Bright register bell "-CHING!" at t=0.085s
                float bell = 0f;
                float bt = t - 0.085f;
                if (bt >= 0f)
                {
                    float bAtk = Mathf.Clamp01(bt * 800f);
                    bell += Mathf.Sin(2f * Mathf.PI * 2093.0f * bt) * Mathf.Exp(-bt * 4.5f) * 0.36f * bAtk;
                    bell += Mathf.Sin(2f * Mathf.PI * 2099.0f * bt) * Mathf.Exp(-bt * 4.7f) * 0.24f * bAtk;
                    bell += Mathf.Sin(2f * Mathf.PI * 4186.0f * bt) * Mathf.Exp(-bt * 8.5f) * 0.18f * bAtk;
                    bell += Mathf.Sin(2f * Mathf.PI * 5730.0f * bt) * Mathf.Exp(-bt * 13.0f) * 0.12f * bAtk;
                }

                // Stage 3: Lush warm gold major-9th arpeggio shimmer
                float chime = 0f;
                for (int n = 0; n < chord.Length; n++)
                {
                    float nt = t - (0.075f + n * 0.036f);
                    if (nt < 0f) continue;
                    float f = chord[n];
                    float env = Mathf.Exp(-nt * 5.2f) * Mathf.Clamp01(nt * 400f);
                    float tone = Mathf.Sin(2f * Mathf.PI * f * nt) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.24f * Mathf.Exp(-nt * 4f)
                               + Mathf.Sin(2f * Mathf.PI * f * 3f * nt) * 0.11f * Mathf.Exp(-nt * 8f);
                    chime += tone * env * 0.24f;
                }

                data[i] = (drawer + bell + chime) * FadeEdges(i, samples, 12, 660);
            }

            return FinalizeClip(name, data, 1.35f, 0.96f);
        }

        /// <summary>Heavy leather boxing glove impact: sub-bass thump + mid leather crack + air snap.</summary>
        private static AudioClip MakeLeatherPunch(string name, float duration, float fStart, float fEnd, float slapMix, float subWeight)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x1010);

            float phase = 0f;
            float lp1 = 0f, lp2 = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;

                // 1. Sub-bass chest thump
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Pow(norm, 0.40f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float thumpEnv = Mathf.Exp(-norm * 5.4f) * Mathf.Clamp01(t * 700f);
                float thump = (Mathf.Sin(phase) * (0.85f + subWeight * 0.3f) + Mathf.Sin(phase * 2f) * 0.22f) * thumpEnv;

                // 2. Leather mid-range "THWACK" band-pass burst
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp1 = Mathf.Lerp(lp1, white, 0.42f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.08f);
                float midLeather = (lp1 - lp2) * Mathf.Exp(-t * 32f) * slapMix;

                // 3. Sharp 6ms impact crack transient
                float crack = (white - lp1) * Mathf.Exp(-t * 165f) * slapMix * 0.65f;

                data[i] = (thump * 0.95f + midLeather * 1.15f + crack) * FadeEdges(i, samples, 10, 220);
            }

            return FinalizeClip(name, data, 1.65f, 0.98f);
        }

        /// <summary>Tight dull muffled leather-on-leather guard block thud.</summary>
        private static AudioClip MakeBlockedThud(string name)
        {
            const float duration = 0.115f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x2222);

            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;

                float freq = Mathf.Lerp(235f, 105f, Mathf.Pow(norm, 0.45f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 42f) * Mathf.Clamp01(t * 900f);

                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.18f); // muffled leather
                float muffle = lp * Mathf.Exp(-t * 58f) * 0.72f;

                data[i] = (thud * 0.85f + muffle) * FadeEdges(i, samples, 10, 120);
            }

            return FinalizeClip(name, data, 1.50f, 0.93f);
        }

        /// <summary>Metallic shield shatter + crunchy sub snap for GuardBreak.</summary>
        private static AudioClip MakeGuardBreak(string name)
        {
            const float duration = 0.36f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0x3333);

            float phase = 0f;
            float lp = 0f;
            float[] partials = { 580f, 895f, 1340f, 1980f, 2860f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / samples;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.45f);

                float subFreq = Mathf.Lerp(175f, 44f, Mathf.Pow(norm, 0.45f));
                phase += (2f * Mathf.PI * subFreq) / SampleRate;
                float sub = Mathf.Sin(phase) * Mathf.Exp(-t * 16f) * 0.75f;

                float metal = 0f;
                for (int p = 0; p < partials.Length; p++)
                {
                    metal += Mathf.Sin(2f * Mathf.PI * partials[p] * t) * Mathf.Exp(-t * (9f + p * 3.5f)) * 0.22f;
                }

                float shatter = (white - lp) * Mathf.Exp(-t * 22f) * 0.85f;
                data[i] = (sub + metal + shatter) * FadeEdges(i, samples, 10, 320);
            }

            return FinalizeClip(name, data, 1.55f, 0.96f);
        }

        /// <summary>
        /// Rich, sparkling metallic gold-coin ping + bright high-harmonic shimmer + punchy subtle low pop.
        /// Played through a 6-voice round-robin pool with rapid-pickup semitone escalation!
        /// </summary>
        private static AudioClip MakeCoinClink(string name)
        {
            const float duration = 0.34f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0xC01A);

            float popPhase = 0f;
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.38f);
                float hi = white - lp;

                // 1. Punchy subtle low tactile pop (250Hz -> 88Hz) for physical pickup weight
                float popFreq = Mathf.Lerp(250f, 88f, Mathf.Clamp01(t / 0.032f));
                popPhase += (2f * Mathf.PI * popFreq) / SampleRate;
                float lowPop = Mathf.Sin(popPhase) * Mathf.Exp(-t * 88f) * Mathf.Clamp01(t * 1400f) * 0.42f;
                float edgeClick = (hi * 0.70f + Mathf.Sin(2f * Mathf.PI * 4850f * t) * 0.35f) * Mathf.Exp(-t * 280f) * 0.32f;

                // 2. Strike 1 (t=0.000s): Crisp metallic gold-coin ping (B5 = 987.77 Hz + gold overtones)
                float a1 = Mathf.Clamp01(t * 1200f) * Mathf.Exp(-t * 13.5f);
                float c1 = (Mathf.Sin(2f * Mathf.PI * 987.77f * t) * 0.48f
                          + Mathf.Sin(2f * Mathf.PI * 1975.54f * t) * 0.30f * Mathf.Exp(-t * 5f)
                          + Mathf.Sin(2f * Mathf.PI * 2722.0f * t) * 0.16f * Mathf.Exp(-t * 9f)
                          + Mathf.Sin(2f * Mathf.PI * 3951.08f * t) * 0.10f * Mathf.Exp(-t * 14f)) * a1;

                // 3. Strike 2 (t=0.044s): Bright joyous fourth lift (E6 = 1318.51 Hz + beating golden sheen)
                float c2 = 0f;
                float t2 = t - 0.044f;
                if (t2 >= 0f)
                {
                    float a2 = Mathf.Clamp01(t2 * 1100f) * Mathf.Exp(-t2 * 7.8f);
                    c2 = (Mathf.Sin(2f * Mathf.PI * 1318.51f * t2) * 0.42f
                        + Mathf.Sin(2f * Mathf.PI * 1323.50f * t2) * 0.24f
                        + Mathf.Sin(2f * Mathf.PI * 2637.02f * t2) * 0.26f * Mathf.Exp(-t2 * 3.5f)
                        + Mathf.Sin(2f * Mathf.PI * 2645.00f * t2) * 0.14f * Mathf.Exp(-t2 * 4.5f)
                        + Mathf.Sin(2f * Mathf.PI * 3955.53f * t2) * 0.12f * Mathf.Exp(-t2 * 7.5f)) * a2;
                }

                // 4. High-harmonic crystalline sparkle shimmer tail (t>=0.050s)
                float sparkle = 0f;
                float ts = t - 0.050f;
                if (ts >= 0f)
                {
                    float sEnv = Mathf.Clamp01(ts * 60f) * Mathf.Exp(-ts * 8.5f);
                    float trem = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 18f * ts);
                    sparkle = (Mathf.Sin(2f * Mathf.PI * 4186.0f * ts) * 0.16f
                             + Mathf.Sin(2f * Mathf.PI * 5274.0f * ts) * 0.12f
                             + Mathf.Sin(2f * Mathf.PI * 6645.0f * ts) * 0.08f) * sEnv * trem;
                }

                data[i] = (lowPop + edgeClick + c1 * 0.78f + c2 * 0.96f + sparkle) * FadeEdges(i, samples, 10, 320);
            }

            return FinalizeClip(name, data, 1.42f, 0.97f);
        }

        /// <summary>
        /// Intense, empowering Augment Selection power-up:
        /// snappy rising mid-range whoosh -> heavy sub-bass slam drop -> triumphant rising heroic
        /// brass/bell power chord with crystalline sparkle shimmer tail.
        /// </summary>
        private static AudioClip MakeAugmentPowerUp(string name)
        {
            const float duration = 0.92f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode() ^ 0xA063);

            // Heroic D-major-add9 rising power fanfare cascade
            float[] chord = { 293.66f, 440.00f, 587.33f, 739.99f, 880.00f, 1174.66f, 1318.51f };
            float lp1 = 0f, lp2 = 0f;
            float subPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;

                // Stage 1 (0.00s..0.12s): Snappy rising mid-range energy whoosh leading into slam
                float whoosh = 0f;
                if (t < 0.14f)
                {
                    float wn = Mathf.Clamp01(t / 0.12f);
                    float cHi = Mathf.Lerp(0.12f, 0.68f, wn * wn);
                    float cLo = Mathf.Lerp(0.03f, 0.22f, wn);
                    lp1 = Mathf.Lerp(lp1, white, cHi);
                    lp2 = Mathf.Lerp(lp2, lp1, cLo);
                    float wEnv = Mathf.Pow(Mathf.Sin(wn * Mathf.PI), 0.7f);
                    whoosh = (lp1 - lp2) * wEnv * 1.10f;
                }

                // Stage 2 (t>=0.072s): Chest-thumping sub-bass drop + snappy slam impact
                float slam = 0f;
                float st = t - 0.072f;
                if (st >= 0f)
                {
                    float sn = Mathf.Clamp01(st / 0.38f);
                    float subFreq = Mathf.Lerp(172f, 36f, Mathf.Pow(sn, 0.36f));
                    subPhase += (2f * Mathf.PI * subFreq) / SampleRate;
                    float subEnv = Mathf.Exp(-st * 6.8f) * Mathf.Clamp01(st * 900f);
                    float sub = (Mathf.Sin(subPhase) * 0.88f + Mathf.Sin(subPhase * 2f) * 0.28f) * subEnv;

                    // Crisp mid-range slam transient crack
                    float crack = (white * 0.65f + Mathf.Sin(2f * Mathf.PI * 1420f * st) * 0.40f) * Mathf.Exp(-st * 130f) * 0.52f;
                    slam = sub * 0.92f + crack;
                }

                // Stage 3 (t>=0.074s): Bright rising heroic brass/chime power chord cascade
                float hero = 0f;
                for (int n = 0; n < chord.Length; n++)
                {
                    float nt = t - (0.074f + n * 0.024f);
                    if (nt < 0f) continue;
                    float f = chord[n];
                    float decay = n >= 4 ? 3.2f : 4.4f;
                    float env = Mathf.Exp(-nt * decay) * Mathf.Clamp01(nt * 360f);
                    // Lush brass + bell harmonic body
                    float tone = Mathf.Sin(2f * Mathf.PI * f * nt) * 0.50f
                               + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.26f * Mathf.Exp(-nt * 2.2f)
                               + Mathf.Sin(2f * Mathf.PI * f * 3f * nt) * 0.14f * Mathf.Exp(-nt * 4.5f)
                               + Mathf.Sin(2f * Mathf.PI * f * 4f * nt) * 0.08f * Mathf.Exp(-nt * 7.5f);
                    hero += tone * env * 0.24f;
                }

                // Stage 4 (t>=0.16s): Crystalline heroic high-shimmer sparkle bloom
                float shimmer = 0f;
                float ht = t - 0.16f;
                if (ht >= 0f)
                {
                    float hEnv = Mathf.Clamp01(ht * 24f) * Mathf.Exp(-ht * 3.8f);
                    float pulse = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 8.5f * ht);
                    shimmer = (Mathf.Sin(2f * Mathf.PI * 2349.32f * ht) * 0.20f
                             + Mathf.Sin(2f * Mathf.PI * 2355.00f * ht) * 0.15f
                             + Mathf.Sin(2f * Mathf.PI * 2959.96f * ht) * 0.13f
                             + Mathf.Sin(2f * Mathf.PI * 3520.00f * ht) * 0.09f) * hEnv * pulse;
                }

                data[i] = (whoosh * 0.85f + slam + hero + shimmer) * FadeEdges(i, samples, 16, 1100);
            }

            return FinalizeClip(name, data, 1.48f, 0.98f);
        }

        /// <summary>Punchy power-up thump + rich bell/brass harmonic chord arpeggio.</summary>
        private static AudioClip MakePowerUpChime(string name, float[] notes, float duration)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float stepDur = (duration / Mathf.Max(1, notes.Length)) * 0.42f;
            float thumpPhase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;

                // Subtle low punch at t=0 for physical weight
                float thumpFreq = Mathf.Lerp(160f, 62f, Mathf.Clamp01(t / 0.08f));
                thumpPhase += (2f * Mathf.PI * thumpFreq) / SampleRate;
                float thump = Mathf.Sin(thumpPhase) * Mathf.Exp(-t * 36f) * 0.35f;

                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - n * stepDur;
                    if (nt < 0f) continue;
                    float f = notes[n];
                    float env = Mathf.Exp(-nt * 7.5f) * Mathf.Clamp01(nt * 420f);
                    float harm = Mathf.Sin(2f * Mathf.PI * f * nt) * 0.62f
                               + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.25f * Mathf.Exp(-nt * 4f)
                               + Mathf.Sin(2f * Mathf.PI * f * 3f * nt) * 0.13f * Mathf.Exp(-nt * 9f);
                    sum += harm * env;
                }

                data[i] = (thump + sum / Mathf.Sqrt(notes.Length) * 0.85f) * FadeEdges(i, samples, 12, 320);
            }

            return FinalizeClip(name, data, 1.35f, 0.94f);
        }

        /// <summary>Brassy arcade boxing KO victory fanfare + shimmering high bell.</summary>
        private static AudioClip MakeVictoryFanfare(string name)
        {
            const float duration = 0.78f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float[] starts = { 0.00f, 0.09f, 0.18f, 0.28f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float f = notes[n];
                    float decay = n == 3 ? 3.8f : 7.0f;
                    float env = Mathf.Exp(-nt * decay) * Mathf.Clamp01(nt * 300f);
                    // Warm brass harmonic stack
                    float brass = Mathf.Sin(2f * Mathf.PI * f * nt) * 0.50f
                                + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.28f
                                + Mathf.Sin(2f * Mathf.PI * f * 3f * nt) * 0.15f
                                + Mathf.Sin(2f * Mathf.PI * f * 4f * nt) * 0.07f;
                    sum += brass * env * 0.36f;
                }

                // Ring bell accent on final chord
                float bt = t - 0.28f;
                if (bt >= 0f)
                {
                    sum += (Mathf.Sin(2f * Mathf.PI * 1046.5f * bt) * 0.20f
                          + Mathf.Sin(2f * Mathf.PI * 2867.0f * bt) * 0.10f * Mathf.Exp(-bt * 7f))
                         * Mathf.Exp(-bt * 4.5f);
                }

                data[i] = sum * FadeEdges(i, samples, 16, 700);
            }

            return FinalizeClip(name, data, 1.30f, 0.95f);
        }

        /// <summary>Gritty noir descending brass sting for Defeat.</summary>
        private static AudioClip MakeDefeatSting(string name)
        {
            const float duration = 0.68f;
            int samples = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[samples];
            float[] notes = { 349.23f, 329.63f, 311.13f, 233.08f };
            float[] starts = { 0.00f, 0.13f, 0.26f, 0.39f };

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - starts[n];
                    if (nt < 0f) continue;
                    float f = notes[n] * (n == 3 ? Mathf.Lerp(1f, 0.94f, Mathf.Clamp01(nt / 0.28f)) : 1f);
                    float env = Mathf.Exp(-nt * (n == 3 ? 4.2f : 8.5f)) * Mathf.Clamp01(nt * 220f);
                    float horn = Mathf.Sin(2f * Mathf.PI * f * nt) * 0.55f
                               + Mathf.Sin(2f * Mathf.PI * f * 2f * nt) * 0.30f
                               + Mathf.Sin(2f * Mathf.PI * f * 3f * nt) * 0.15f;
                    sum += horn * env * 0.42f;
                }

                data[i] = sum * FadeEdges(i, samples, 16, 650);
            }

            return FinalizeClip(name, data, 1.30f, 0.93f);
        }

        private static float FadeEdges(int idx, int total, int fadeInSamples, int fadeOutSamples)
        {
            float env = 1f;
            if (fadeInSamples > 0 && idx < fadeInSamples)
                env *= (float)idx / fadeInSamples;
            int remain = total - 1 - idx;
            if (fadeOutSamples > 0 && remain < fadeOutSamples)
                env *= Mathf.Max(0f, (float)remain / fadeOutSamples);
            return env;
        }

        private static AudioClip FinalizeClip(string name, float[] data, float drive, float targetPeak)
        {
            float peak = 0.0001f;
            for (int i = 0; i < data.Length; i++)
            {
                float s = (float)System.Math.Tanh(data[i] * drive);
                data[i] = s;
                float abs = Mathf.Abs(s);
                if (abs > peak) peak = abs;
            }

            float scale = targetPeak / peak;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i] * scale, -0.99f, 0.99f);
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
