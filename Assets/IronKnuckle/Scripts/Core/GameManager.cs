#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IronKnuckle
{
    public enum GameState { MainMenu, Loading, Playing, Paused, ChoosingUpgrade, Won, Failed }

    /// <summary>Everything the end screen needs to show.</summary>
    public struct RunResult
    {
        public bool won;
        public int levelNumber;
        public string chapterName;
        public float time;
        public int kills;
        public int runCash;
        public int clearBonus;
        public int totalEarned;
        public int score;
        public float healthPercent;
        public int interrupts;
        public int maxCombo;
        public float streakMultiplier;
        public bool hasCheckpoint;
        public int checkpointRespawnsRemaining;
        public bool starTime, starHealth, starInterrupts;
        public int StarCount => (starTime ? 1 : 0) + (starHealth ? 1 : 0) + (starInterrupts ? 1 : 0);
    }

    /// <summary>
    /// Central orchestrator for the complete Iron Knuckle game loop (Assignment 4):
    /// Main Menu -> Loading -> 5 Progressive Levels -> Pause / Upgrades -> Win/Lose ->
    /// Mock 2x Rewarded Ad -> Shop Meta Progression -> SaveManager.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        [Header("Scene & UI References")]
        [SerializeField] private Level1Bootstrap levelBuilder;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private HUDController hud;
        [SerializeField] private UpgradePanel upgradePanel;
        [SerializeField] private EndPanel endPanel;
        [SerializeField] private ExitGate exitGate;
        [SerializeField] private MenuFlowController menuFlow;

        [Header("In-Run Upgrades (Card 7)")]
        [SerializeField] private int killsPerUpgrade = 4;
        [SerializeField] private float upgradePopupDelay = 0.35f;
        [SerializeField] private UpgradeSO[] upgradePool;

        [Header("Game Feel")]
        [SerializeField] private float hitStopTimeScale = 0.05f;
        [SerializeField] private float endPanelDelay = 1.0f;

        public GameState State { get; private set; } = GameState.MainMenu;
        public int CurrentLevelNumber { get; private set; } = 1;
        public LevelDefinitionSO CurrentLevelDef { get; private set; }
        public float ElapsedTime { get; private set; }
        public int Cash { get; private set; } // Cash looted in current run
        public int Kills { get; private set; }
        public int KillsSinceUpgrade { get; private set; }
        public int KillsPerUpgrade => killsPerUpgrade;
        public int JabInterrupts { get; private set; }
        public int ComboCount { get; private set; }
        public int MaxCombo { get; private set; }
        public float ComboTimer { get; private set; }
        public float ComboDuration => 3.5f;
        public float ComboNormalized => Mathf.Clamp01(ComboTimer / ComboDuration);
        public float ComboCashMultiplier => ComboCount >= 15 ? 1.5f : (ComboCount >= 8 ? 1.25f : (ComboCount >= 4 ? 1.15f : 1.0f));
        public float RunCashBonusMultiplier { get; private set; } = 1f;
        public EnemyController ActiveBoss { get; private set; }
        public bool BossDefeated { get; private set; }
        public int LastResumeFrame { get; private set; } = -1;

        public const int MaxCheckpointRespawns = 3;
        public bool HasCheckpoint { get; private set; }
        public Vector3 CheckpointPosition { get; private set; }
        public int CheckpointRespawnsUsed { get; private set; }
        public int CheckpointRespawnsRemaining => Mathf.Max(0, MaxCheckpointRespawns - CheckpointRespawnsUsed);
        public bool CanRespawnAtCheckpoint => HasCheckpoint && CheckpointRespawnsRemaining > 0;
        public RunResult LastRunResult { get; private set; }
        public bool AdRewardClaimedForRun { get; private set; }

        public PlayerHealth Player => playerHealth;
        public HUDController Hud => hud;
        public PlayerHealth PlayerHealth => playerHealth;
        public MenuFlowController MenuFlow => menuFlow;

        private readonly Dictionary<UpgradeSO, int> upgradeLevels = new Dictionary<UpgradeSO, int>();
        private int pendingUpgrades;
        private bool upgradeRoutineRunning;
        private float hitStopEndRealtime;
        private static bool splashShownOnce;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            SaveManager.Load();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BindRuntimeReferences(
            Level1Bootstrap builder,
            MenuFlowController flow,
            HUDController hudCtrl,
            UpgradePanel upPanel,
            EndPanel ePanel,
            UpgradeSO[] inRunUpgrades)
        {
            levelBuilder = builder;
            menuFlow = flow;
            hud = hudCtrl;
            upgradePanel = upPanel;
            endPanel = ePanel;
            upgradePool = inRunUpgrades;
        }

        public void BindLevelEntities(
            LevelDefinitionSO levelDef,
            PlayerHealth pHealth,
            PlayerCombat pCombat,
            PlayerMovement pMove,
            ExitGate gate)
        {
            CurrentLevelDef = levelDef;
            CurrentLevelNumber = levelDef != null ? levelDef.levelNumber : 1;
            killsPerUpgrade = CurrentLevelNumber == 1 ? 4 : (CurrentLevelNumber <= 3 ? 5 : 6);
            playerHealth = pHealth;
            playerCombat = pCombat;
            playerMovement = pMove;
            exitGate = gate;
        }

        public static string GetSceneNameForLevel(int levelNumber)
        {
            switch (levelNumber)
            {
                case 1: return "Level1_BackAlley";
                case 2: return "Level2_UndergroundGym";
                case 3: return "Level3_ParkingGarage";
                case 4: return "Level4_NightclubVIP";
                case 5: return "Level5_Penthouse";
                default: return "MainMenu";
            }
        }

        public void ReturnToMainMenu() => EnterMainMenu();

        public void EnterMainMenu()
        {
            Time.timeScale = 1f;
            StopAllCoroutines();
            StartCoroutine(LoadMainMenuSceneRoutine(false));
        }

        /// <summary>Cleanly closes EndModal/gameplay, returns to Menu state, and opens Fight Shop (Upgrades) directly on top.</summary>
        public void OpenUpgradesFromEnd()
        {
            Time.timeScale = 1f;
            StopAllCoroutines();
            StartCoroutine(LoadMainMenuSceneRoutine(true));
        }

        private IEnumerator LoadMainMenuSceneRoutine(bool openShopImmediately = false)
        {
            State = GameState.Loading;
            ActiveBoss = null;
            BossDefeated = false;
            HasCheckpoint = false;
            pendingUpgrades = 0;
            upgradeRoutineRunning = false;

            if (upgradePanel != null) upgradePanel.Hide();
            if (endPanel != null) endPanel.Hide();
            if (hud != null)
            {
                hud.HideKeycardObjective();
                hud.SetGameplayHudVisible(false);
            }

            if (SceneManager.GetActiveScene().name != "MainMenu" && Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                if (menuFlow != null) menuFlow.ShowLoadingScreen("RETURNING TO MAIN MENU", "Spend your Cash in the Fight Shop to evolve your Gloves!");
                AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu");
                while (op != null && !op.isDone)
                {
                    if (menuFlow != null) menuFlow.SetLoadingProgress(op.progress);
                    yield return null;
                }
            }

            if (levelBuilder != null)
            {
                levelBuilder.ClearActiveLevelWorld();
                levelBuilder.ShowMainMenuShowcase(true);
            }

            // Reclaim unused level meshes/assets asynchronously when back in Main Menu
            Resources.UnloadUnusedAssets();

            State = GameState.MainMenu;
            if (menuFlow != null)
            {
                if (openShopImmediately)
                {
                    splashShownOnce = true;
                    menuFlow.ShowShop(false);
                }
                else if (!splashShownOnce)
                {
                    splashShownOnce = true;
                    menuFlow.ShowSplashThenMainMenu();
                }
                else
                {
                    menuFlow.ShowMainMenu();
                }
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        public void StartLevel(int levelNumber)
        {
            int clamped = Mathf.Clamp(levelNumber, 1, 5);
            // Enforce proper sequential progression: cannot launch locked chapters!
            if (clamped > SaveManager.Data.highestUnlockedLevel)
            {
                SfxPlayer.Play(SfxType.Blocked);
                return;
            }
            StopAllCoroutines();
            StartCoroutine(LoadLevelRoutine(clamped));
        }

        /// <summary>Used when pressing Play directly inside a specific Level scene in the Unity Editor.</summary>
        public void InitializeAlreadyLoadedLevel(int levelNumber)
        {
            StopAllCoroutines();
            StartCoroutine(InitCurrentSceneLevelRoutine(Mathf.Clamp(levelNumber, 1, 5)));
        }

        private IEnumerator LoadLevelRoutine(int levelNumber)
        {
            Time.timeScale = 1f;
            State = GameState.Loading;

            LevelDefinitionSO def = levelBuilder != null ? levelBuilder.GetLevelDefinition(levelNumber) : null;
            string title = def != null ? $"CHAPTER {def.levelNumber}: {def.chapterName.ToUpper()}" : $"LEVEL {levelNumber}";
            string tip = def != null ? def.subtitle : "Tap JAB to interrupt red wind-ups and UPPERCUT to shatter shields!";

            // Signature "Boxing-Punch" Level Transition on EVERY level entry (MainMenu, Chapters Map, Next Chapter, Retry)!
            BoxingPunchTransition punchFx = BoxingPunchTransition.GetOrCreate();
            yield return punchFx.PlayLevelTransition(title, () => LoadAndBuildLevelWhileCovered(levelNumber, def, title, tip));
        }

        private IEnumerator LoadAndBuildLevelWhileCovered(int levelNumber, LevelDefinitionSO def, string title, string tip)
        {
            ResetRunCounters();

            if (upgradePanel != null) upgradePanel.Hide();
            if (endPanel != null) endPanel.Hide();
            if (hud != null)
            {
                hud.HideKeycardObjective();
                hud.SetGameplayHudVisible(false);
            }
            if (menuFlow != null) menuFlow.HideAllMenus();

            string targetScene = GetSceneNameForLevel(levelNumber);
            if (Application.CanStreamedLevelBeLoaded(targetScene))
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(targetScene);
                while (op != null && !op.isDone)
                {
                    yield return null;
                }
            }

            if (levelBuilder != null) levelBuilder.BuildLevelWorld(levelNumber);
            yield return null;

            ActivateGameplayHUD(def, title, tip);
        }

        private IEnumerator InitCurrentSceneLevelRoutine(int levelNumber)
        {
            Time.timeScale = 1f;
            State = GameState.Loading;
            ResetRunCounters();
            yield return null;

            LevelDefinitionSO def = levelBuilder != null ? levelBuilder.GetLevelDefinition(levelNumber) : null;
            string title = def != null ? $"CHAPTER {def.levelNumber}: {def.chapterName.ToUpper()}" : $"LEVEL {levelNumber}";
            string tip = def != null ? def.subtitle : "";

            if (levelBuilder != null) levelBuilder.BuildLevelWorld(levelNumber);
            ActivateGameplayHUD(def, title, tip);
        }

        private void ResetRunCounters()
        {
            pendingUpgrades = 0;
            upgradeRoutineRunning = false;
            upgradeLevels.Clear();
            ElapsedTime = 0f;
            Cash = 0;
            Kills = 0;
            KillsSinceUpgrade = 0;
            JabInterrupts = 0;
            ComboCount = 0;
            MaxCombo = 0;
            ComboTimer = 0f;
            RunCashBonusMultiplier = 1f;
            ActiveBoss = null;
            BossDefeated = false;
            HasCheckpoint = false;
            CheckpointRespawnsUsed = 0;
            AdRewardClaimedForRun = false;
            if (levelBuilder != null) levelBuilder.ShowMainMenuShowcase(false);
        }

        private void ActivateGameplayHUD(LevelDefinitionSO def, string title, string tip)
        {
            if (menuFlow != null) menuFlow.HideAllMenus();
            if (hud != null)
            {
                hud.BindPlayer(playerHealth, playerCombat, playerHealth != null ? playerHealth.GetComponent<PlayerInputReader>() : null);
                hud.SetGameplayHudVisible(true);
                hud.ShowBanner(title, def != null ? def.accentNeonColor : Color.cyan, 1.55f);
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayChapterMusic(CurrentLevelNumber);
            State = GameState.Playing;
            ApplyTimeScale();
        }

        private void Update()
        {
            if (State == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
                if (ComboTimer > 0f)
                {
                    ComboTimer -= Time.deltaTime;
                    if (ComboTimer <= 0f) ComboCount = 0;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
                {
                    if (State == GameState.Playing) PauseGame();
                    else if (State == GameState.Paused) ResumeGame();
                }

                if ((State == GameState.Won || State == GameState.Failed) && kb.rKey.wasPressedThisFrame)
                {
                    Restart();
                }
            }

            ApplyTimeScale();
        }

        private void ApplyTimeScale()
        {
            float target = 1f;
            if (State == GameState.ChoosingUpgrade || State == GameState.Paused) target = 0f;
            else if (State == GameState.Playing && Time.unscaledTime < hitStopEndRealtime) target = hitStopTimeScale;

            if (!Mathf.Approximately(Time.timeScale, target)) Time.timeScale = target;
        }

        // ---------------------------------------------------------------- Pause / Resume

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            ApplyTimeScale();
            SfxPlayer.Play(SfxType.ButtonClick);
            if (menuFlow != null) menuFlow.ShowPausePanel();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            if (menuFlow != null) menuFlow.HidePausePanel();
            State = GameState.Playing;
            LastResumeFrame = Time.frameCount;
            ApplyTimeScale();
            SfxPlayer.Play(SfxType.ButtonClick);
        }

        // ---------------------------------------------------------------- Feedback & Checkpoints

        public void HitStop(float duration)
        {
            if (State != GameState.Playing || duration <= 0f) return;
            hitStopEndRealtime = Mathf.Max(hitStopEndRealtime, Time.unscaledTime + duration);
            ApplyTimeScale();
        }

        public void SetCheckpoint(Vector3 worldPos)
        {
            HasCheckpoint = true;
            CheckpointPosition = worldPos;
        }

        public void RespawnAtCheckpoint()
        {
            if (!CanRespawnAtCheckpoint || playerHealth == null)
            {
                SfxPlayer.Play(SfxType.Blocked);
                return;
            }
            CheckpointRespawnsUsed++;
            if (endPanel != null) endPanel.Hide();
            State = GameState.Playing;
            ApplyTimeScale();
            playerHealth.RespawnAtCheckpoint(CheckpointPosition);

            // Reset all still-living enemies & bosses in the remaining section(s) to 100% HP & spawn origin!
            // Prior already-cleared sections remain cleared.
            EnemyController.ResetAllLivingEnemiesForCheckpointRespawn();
            ActiveBoss = null;

            SfxPlayer.Play(SfxType.Checkpoint);
            if (hud != null)
            {
                string leftTxt = CheckpointRespawnsRemaining > 0
                    ? $"CHECKPOINT! ({CheckpointRespawnsRemaining} LEFT)"
                    : "FINAL CHECKPOINT RESPAWN!";
                hud.ShowBanner(leftTxt, new Color(0.28f, 0.88f, 1f), 1.6f);
            }
        }

        // ---------------------------------------------------------------- Economy & Stats

        public void AddRunCashBonus(float delta)
        {
            RunCashBonusMultiplier += Mathf.Max(0f, delta);
        }

        public void AddCash(int amount)
        {
            if (amount <= 0) return;
            int boosted = Mathf.RoundToInt(amount * ComboCashMultiplier * RunCashBonusMultiplier);
            Cash += boosted;
            if (hud != null) hud.PunchCash();
        }

        public void RegisterComboHit(int hitCount = 1)
        {
            ComboCount += Mathf.Max(1, hitCount);
            if (ComboCount > MaxCombo) MaxCombo = ComboCount;
            ComboTimer = ComboDuration;

            if (ComboCount == 10 && hud != null)
                hud.ShowBanner("10x COMBO! (+25% CASH)", new Color(1f, 0.72f, 0.15f), 1.4f);
            else if (ComboCount == 20 && hud != null)
                hud.ShowBanner("20x UNSTOPPABLE! (+50% CASH)", new Color(1f, 0.35f, 0.2f), 1.6f);
        }

        public void ResetCombo()
        {
            ComboCount = 0;
            ComboTimer = 0f;
        }

        public void RegisterInterrupt()
        {
            JabInterrupts++;
            RegisterComboHit(2); // Interrupting an enemy wind-up gives bonus +2 Combo!
        }

        public void SetActiveBoss(EnemyController boss)
        {
            if (ActiveBoss == boss) return;
            ActiveBoss = boss;
            if (hud != null) hud.ShowBanner("BOSS: " + boss.DisplayName.ToUpper(), new Color(1f, 0.3f, 0.25f));
        }

        public void RegisterKill(EnemyController enemy)
        {
            Kills++;

            // Vampire Knuckles Perk: siphon HP back on every KO!
            if (playerCombat != null && playerCombat.VampireHealPerKill > 0f && playerHealth != null && !playerHealth.IsDead)
            {
                playerHealth.Heal(playerCombat.VampireHealPerKill);
                FxSpawner.Burst(playerHealth.transform.position + Vector3.up * 1.1f, new Color(0.95f, 0.22f, 0.45f), 10);
            }

            if (enemy.IsBoss)
            {
                OnBossDefeated();
                return;
            }

            if (State == GameState.Won || State == GameState.Failed) return;

            KillsSinceUpgrade++;
            if (KillsSinceUpgrade >= killsPerUpgrade)
            {
                KillsSinceUpgrade -= killsPerUpgrade;
                pendingUpgrades++;
                if (!upgradeRoutineRunning) StartCoroutine(OpenUpgradeWhenReady());
            }
        }

        // ---------------------------------------------------------------- In-Run Upgrades (Card 7)

        private IEnumerator OpenUpgradeWhenReady()
        {
            upgradeRoutineRunning = true;
            yield return new WaitForSecondsRealtime(upgradePopupDelay);

            while (State == GameState.ChoosingUpgrade || State == GameState.Paused) yield return null;

            if (State == GameState.Playing && pendingUpgrades > 0)
            {
                if (upgradePanel != null && upgradePool != null && upgradePool.Length > 0)
                {
                    State = GameState.ChoosingUpgrade;
                    ApplyTimeScale();
                    upgradePanel.Show(upgradePool, this);
                    SfxPlayer.Play(SfxType.UpgradeReady);
                }
                else
                {
                    pendingUpgrades = 0;
                }
            }
            upgradeRoutineRunning = false;
        }

        public int GetUpgradeLevel(UpgradeSO upgrade)
        {
            return upgradeLevels.TryGetValue(upgrade, out int level) ? level : 0;
        }

        public void ChooseUpgrade(UpgradeSO upgrade)
        {
            if (State != GameState.ChoosingUpgrade) return;

            upgrade.Apply(playerCombat, playerMovement, playerHealth);
            upgradeLevels[upgrade] = GetUpgradeLevel(upgrade) + 1;
            pendingUpgrades = Mathf.Max(0, pendingUpgrades - 1);

            upgradePanel.Hide();
            State = GameState.Playing;
            LastResumeFrame = Time.frameCount;
            ApplyTimeScale();

            if (hud != null) hud.ShowBanner(upgrade.title.ToUpper() + "!", upgrade.color);
            SfxPlayer.Play(SfxType.UpgradeChosen);
            FxSpawner.Burst(playerHealth.transform.position + Vector3.up, upgrade.color, 34);
            CameraFollow.Shake(0.15f, 0.2f);

            if (pendingUpgrades > 0 && !upgradeRoutineRunning) StartCoroutine(OpenUpgradeWhenReady());
        }

        // ---------------------------------------------------------------- Win / Fail / 2x Ad / Restart

        private void OnBossDefeated()
        {
            BossDefeated = true;
            if (exitGate != null) exitGate.Open();
            if (hud != null)
            {
                string bossLabel = CurrentLevelDef != null ? CurrentLevelDef.bossName.ToUpper() : "THE BOSS";
                hud.ShowBanner($"{bossLabel} DEFEATED!\nEXIT GATE OPEN!", new Color(0.25f, 1f, 0.45f), 2.8f);
                hud.ShowHint("Head to the GREEN Exit Gate at the top!", 5f);
            }
            SfxPlayer.Play(SfxType.GateOpen);
            CameraFollow.Shake(0.45f, 0.55f);
        }

        public void PlayerReachedExit()
        {
            if (State == GameState.Playing && BossDefeated) EndRun(true);
        }

        public void PlayerDied()
        {
            if (State == GameState.Playing || State == GameState.ChoosingUpgrade) EndRun(false);
        }

        private void EndRun(bool won)
        {
            State = won ? GameState.Won : GameState.Failed;
            ApplyTimeScale();
            if (upgradePanel != null) upgradePanel.Hide();

            float targetTime = CurrentLevelDef != null ? CurrentLevelDef.targetTimeSeconds : 90f;
            float targetHp = CurrentLevelDef != null ? CurrentLevelDef.targetHealthPercent : 0.70f;
            int targetInt = CurrentLevelDef != null ? CurrentLevelDef.targetInterrupts : 3;
            int clearBonus = won && CurrentLevelDef != null ? CurrentLevelDef.clearBonusCash : 0;

            float hpPct = playerHealth != null ? playerHealth.HealthNormalized : 0f;
            float streakMult = 1.0f;
            if (won)
            {
                if (MaxCombo >= 15) streakMult = 1.50f;
                else if (MaxCombo >= 8) streakMult = 1.25f;
                else if (MaxCombo >= 4) streakMult = 1.15f;
                if (hpPct >= 0.90f) streakMult += 0.15f;
            }

            int totalEarned = Mathf.RoundToInt((Cash + clearBonus) * streakMult);
            if (won && SaveManager.Data.vipAdsRemoved)
            {
                totalEarned *= 2;
            }
            int score = totalEarned * 10 + Kills * 50 + JabInterrupts * 75 + (won ? 500 : 0);

            RunResult result = new RunResult
            {
                won = won,
                levelNumber = CurrentLevelNumber,
                chapterName = CurrentLevelDef != null ? CurrentLevelDef.chapterName : "Back Alley",
                time = ElapsedTime,
                kills = Kills,
                runCash = Cash,
                clearBonus = clearBonus,
                totalEarned = totalEarned,
                score = score,
                healthPercent = hpPct,
                interrupts = JabInterrupts,
                maxCombo = MaxCombo,
                streakMultiplier = streakMult,
                hasCheckpoint = HasCheckpoint,
                checkpointRespawnsRemaining = CheckpointRespawnsRemaining
            };
            result.starTime = won && result.time <= targetTime;
            result.starHealth = won && result.healthPercent >= targetHp;
            result.starInterrupts = won && result.interrupts >= targetInt;
            LastRunResult = result;

            // Bank cash immediately to persistent SaveManager (even on defeat, so players can visit Shop!)
            SaveManager.AddBankCash(totalEarned);
            if (won)
            {
                SaveManager.RecordLevelWin(CurrentLevelNumber, result.StarCount, score);
            }

            SfxPlayer.Play(won ? SfxType.Win : SfxType.Lose);
            StartCoroutine(ShowEndPanelRoutine(result, targetTime, targetHp, targetInt));
        }

        private IEnumerator ShowEndPanelRoutine(RunResult result, float targetTime, float targetHp, int targetInt)
        {
            yield return new WaitForSecondsRealtime(endPanelDelay);
            if (endPanel != null) endPanel.Show(result, targetTime, targetHp, targetInt);
        }

        /// <summary>Called ONLY after the optional 3-second Mock Rewarded Ad finishes (Assignment 4 Req 6).</summary>
        public int ClaimDoubleCashAdReward()
        {
            if (AdRewardClaimedForRun) return 0;
            AdRewardClaimedForRun = true;
            int bonus = LastRunResult.totalEarned > 0 ? LastRunResult.totalEarned : 0;
            if (bonus > 0) SaveManager.AddBankCash(bonus);
            SfxPlayer.Play(SfxType.AdReward);
            return bonus;
        }

        public void Restart()
        {
            // Full level restart (resets checkpoint respawns counter to 3).
            // Checkpoint respawns are triggered exclusively via RespawnAtCheckpoint() so the 3x cap is strictly enforced!
            StartLevel(CurrentLevelNumber);
        }

        public void NextLevel()
        {
            int next = Mathf.Clamp(CurrentLevelNumber + 1, 1, 5);
            StartLevel(next);
        }
    }
}
