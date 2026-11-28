#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace IronKnuckle
{
    public enum GameState { Playing, ChoosingUpgrade, Won, Failed }

    /// <summary>Everything the end screen needs to show.</summary>
    public struct RunResult
    {
        public bool won;
        public float time;
        public int kills;
        public int cash;
        public float healthPercent;
        public int interrupts;
        public bool starTime, starHealth, starInterrupts;
        public int StarCount => (starTime ? 1 : 0) + (starHealth ? 1 : 0) + (starInterrupts ? 1 : 0);
    }

    /// <summary>
    /// Owns the run: game state, cash, kills, in-run upgrade milestones (Card 7),
    /// boss -> gate -> win, player death -> fail, and in-Play-mode restart (Card 8).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        [Header("References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private HUDController hud;
        [SerializeField] private UpgradePanel upgradePanel;
        [SerializeField] private EndPanel endPanel;
        [SerializeField] private ExitGate exitGate;

        [Header("In-Run Upgrades (Card 7)")]
        [SerializeField] private int killsPerUpgrade = 4;
        [Tooltip("Small delay so the kill feedback plays before the game pauses.")]
        [SerializeField] private float upgradePopupDelay = 0.35f;
        [SerializeField] private UpgradeSO[] upgradePool;

        [Header("Game Feel")]
        [Tooltip("Time scale used during hit-stop freeze frames.")]
        [SerializeField] private float hitStopTimeScale = 0.05f;

        [Header("Win / Fail (Card 8)")]
        [SerializeField] private float endPanelDelay = 1.2f;

        [Header("3-Star Rules (Level 1 row of the A2 table)")]
        [SerializeField] private float starTargetTime = 90f;
        [SerializeField, Range(0f, 1f)] private float starHealthPercent = 0.75f;
        [SerializeField] private int starInterrupts = 5;

        [Header("Intro")]
        [SerializeField, TextArea] private string introHint =
            "DRAG (left side) or WASD to move.\nGet close and you PUNCH AUTOMATICALLY.";
        [SerializeField] private float introHintDelay = 0.5f;

        public GameState State { get; private set; } = GameState.Playing;
        public float ElapsedTime { get; private set; }
        public int Cash { get; private set; }
        public int Kills { get; private set; }
        public int KillsSinceUpgrade { get; private set; }
        public int KillsPerUpgrade => killsPerUpgrade;
        public int JabInterrupts { get; private set; }
        public EnemyController ActiveBoss { get; private set; }
        public bool BossDefeated { get; private set; }
        public int LastResumeFrame { get; private set; } = -1;
        public PlayerHealth Player => playerHealth;
        public HUDController Hud => hud;

        private readonly Dictionary<UpgradeSO, int> upgradeLevels = new Dictionary<UpgradeSO, int>();
        private int pendingUpgrades;
        private bool upgradeRoutineRunning;
        private float hitStopEndRealtime;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f; // safety: a previous run may have ended while paused
            EnsureReferences();
        }

        private void EnsureReferences()
        {
            if (playerHealth == null) playerHealth = Object.FindFirstObjectByType<PlayerHealth>();
            if (playerCombat == null) playerCombat = Object.FindFirstObjectByType<PlayerCombat>();
            if (playerMovement == null) playerMovement = Object.FindFirstObjectByType<PlayerMovement>();
            if (hud == null) hud = Object.FindFirstObjectByType<HUDController>();
            if (upgradePanel == null) upgradePanel = Object.FindFirstObjectByType<UpgradePanel>(FindObjectsInactive.Include);
            if (endPanel == null) endPanel = Object.FindFirstObjectByType<EndPanel>(FindObjectsInactive.Include);
            if (exitGate == null) exitGate = Object.FindFirstObjectByType<ExitGate>();

            if (upgradePool == null || upgradePool.Length == 0 || upgradePool[0] == null)
            {
                Level1Bootstrap boot = Object.FindFirstObjectByType<Level1Bootstrap>();
                if (boot != null)
                {
                    boot.EnsureDefaultDataAssets();
                    upgradePool = new UpgradeSO[] { boot.heavyGlovesUpgrade, boot.adrenalineRushUpgrade, boot.ironChinUpgrade };
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (hud != null) StartCoroutine(ShowIntroHint());
        }

        private IEnumerator ShowIntroHint()
        {
            yield return new WaitForSecondsRealtime(introHintDelay);
            hud.ShowHint(introHint, 5f);
        }

        private void Update()
        {
            if (State == GameState.Playing) ElapsedTime += Time.deltaTime;

            // Restart from the end screen with the keyboard too (R).
            if ((State == GameState.Won || State == GameState.Failed) && Keyboard.current != null &&
                Keyboard.current.rKey.wasPressedThisFrame)
            {
                Restart();
            }

            ApplyTimeScale();
        }

        /// <summary>One place decides the time scale so pause and hit-stop never fight.</summary>
        private void ApplyTimeScale()
        {
            float target = 1f;
            if (State == GameState.ChoosingUpgrade) target = 0f;
            else if (State == GameState.Playing && Time.unscaledTime < hitStopEndRealtime) target = hitStopTimeScale;
            if (!Mathf.Approximately(Time.timeScale, target)) Time.timeScale = target;
        }

        // ---------------------------------------------------------------- feedback helpers

        /// <summary>Freeze-frame for a few milliseconds to make big hits feel heavy.</summary>
        public void HitStop(float duration)
        {
            if (State != GameState.Playing || duration <= 0f) return;
            hitStopEndRealtime = Mathf.Max(hitStopEndRealtime, Time.unscaledTime + duration);
            ApplyTimeScale();
        }

        // ---------------------------------------------------------------- economy & stats

        public void AddCash(int amount)
        {
            Cash += amount;
            if (hud != null) hud.PunchCash();
        }

        public void RegisterInterrupt()
        {
            JabInterrupts++;
        }

        public void SetActiveBoss(EnemyController boss)
        {
            if (ActiveBoss == boss) return;
            ActiveBoss = boss;
            if (hud != null) hud.ShowBanner("BOSS: " + boss.DisplayName.ToUpper(), new Color(1f, 0.3f, 0.25f));
        }

        /// <summary>Called by every enemy when it dies.</summary>
        public void RegisterKill(EnemyController enemy)
        {
            Kills++;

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

        // ---------------------------------------------------------------- upgrades (Card 7)

        private IEnumerator OpenUpgradeWhenReady()
        {
            upgradeRoutineRunning = true;
            yield return new WaitForSecondsRealtime(upgradePopupDelay);

            // Wait until we are back in normal play (never stack two panels).
            while (State == GameState.ChoosingUpgrade) yield return null;

            EnsureReferences();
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
                    State = GameState.Playing;
                    ApplyTimeScale();
                }
            }
            upgradeRoutineRunning = false;
        }

        public int GetUpgradeLevel(UpgradeSO upgrade)
        {
            return upgradeLevels.TryGetValue(upgrade, out int level) ? level : 0;
        }

        /// <summary>Called by the upgrade panel when the player picks a card.</summary>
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
            FxSpawner.Burst(playerHealth.transform.position + Vector3.up, upgrade.color, 40);
            CameraFollow.Shake(0.15f, 0.2f);

            if (pendingUpgrades > 0 && !upgradeRoutineRunning) StartCoroutine(OpenUpgradeWhenReady());
        }

        // ---------------------------------------------------------------- win / fail (Card 8)

        private void OnBossDefeated()
        {
            BossDefeated = true;
            if (exitGate != null) exitGate.Open();
            if (hud != null)
            {
                hud.ShowBanner("DEBT COLLECTED!\nEXIT OPEN!", new Color(0.3f, 1f, 0.4f));
                hud.ShowHint("Knuckles is down! Walk through the green EXIT gate.", 6f);
            }
            SfxPlayer.Play(SfxType.GateOpen);
            CameraFollow.Shake(0.5f, 0.6f);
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

            RunResult result = new RunResult
            {
                won = won,
                time = ElapsedTime,
                kills = Kills,
                cash = Cash,
                healthPercent = playerHealth != null ? playerHealth.HealthNormalized : 0f,
                interrupts = JabInterrupts
            };
            result.starTime = won && result.time <= starTargetTime;
            result.starHealth = won && result.healthPercent >= starHealthPercent;
            result.starInterrupts = won && result.interrupts >= starInterrupts;

            SfxPlayer.Play(won ? SfxType.Win : SfxType.Lose);
            StartCoroutine(ShowEndPanel(result));
        }

        private IEnumerator ShowEndPanel(RunResult result)
        {
            yield return new WaitForSecondsRealtime(endPanelDelay);
            if (endPanel != null) endPanel.Show(result, starTargetTime, starHealthPercent, starInterrupts);
        }

        /// <summary>Reloads the level without leaving Play mode.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
