#pragma warning disable CS0649
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Mobile Portrait (1080x1920) Gameplay HUD using TextMeshProUGUI:
    /// Player HP bar, Cash counter, Pause button, Kill-Milestone Perk bar, Boss HP bar,
    /// Circular Virtual Joystick, and 3 Stance-Lock buttons with 5-second cooldown.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Gameplay HUD Root")]
        [SerializeField] private GameObject hudRoot;

        [Header("Player & Combat References")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerCombat playerCombat;
        [SerializeField] private PlayerInputReader inputReader;

        [Header("Top HUD - Player HP, Cash & Pause")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private Image hpLagFillImage;
        [SerializeField] private UILabel hpText;
        [SerializeField] private UILabel cashText;
        [SerializeField] private RectTransform cashRoot;
        [SerializeField] private UILabel chapterHeaderText;
        [SerializeField] private Button pauseButton;

        [Header("Top HUD - Upgrade Milestone Bar (Card 7)")]
        [SerializeField] private Image upgradeFillImage;
        [SerializeField] private UILabel upgradeProgressText;

        [Header("Combo Hype Counter")]
        [SerializeField] private GameObject comboRoot;
        [SerializeField] private UILabel comboText;
        [SerializeField] private Image comboTimerBar;

        [Header("Boss HP Bar")]
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Image bossFillImage;
        [SerializeField] private UILabel bossNameText;

        [Header("Stance-Lock Buttons (Card 3)")]
        [SerializeField] private Button jabButton;
        [SerializeField] private Button hookButton;
        [SerializeField] private Button uppercutButton;
        [SerializeField] private Image jabBackground;
        [SerializeField] private Image hookBackground;
        [SerializeField] private Image uppercutBackground;
        [SerializeField] private Image[] cooldownOverlayImages;
        [SerializeField] private UILabel cooldownTimerText;
        [SerializeField] private UILabel activeStanceLabel;

        [Header("Banners & Hurt Flash")]
        [SerializeField] private UILabel bannerText;
        [SerializeField] private UILabel hintText;
        [SerializeField] private GameObject hintPanel;
        [SerializeField] private Image hurtFlashOverlay;

        [Header("Keycard / Backtrack Objective Tracker")]
        [SerializeField] private GameObject keycardObjectiveRoot;
        [SerializeField] private Image keycardObjectiveBg;
        [SerializeField] private UILabel keycardObjectiveText;

        private float bannerTimer;
        private float hintTimer;
        private float hurtAlpha;
        private float cashPunchScale = 1f;

        // Cached HUD values to eliminate per-frame string GC allocations on old Android phones!
        private int lastHpInt = -1;
        private int lastMaxHpInt = -1;
        private bool lastShieldState;
        private int lastCash = -1;
        private int lastChapterNum = -1;
        private int lastKillsSince = -1;
        private int lastKillsTarget = -1;
        private int lastCooldownTenths = -2;
        private int lastBossHpInt = -1;
        private bool lastBossArmored;
        private int lastComboVal = -1;
        private int lastPowerupTenths = -1;
        private int lastComboMode = -1;
        private PlayerMovement cachedPlayerMove;

        private void Awake()
        {
            ApplyRuntimeSprites();
            BindButtonListeners();
            ConfigureDynamicCounters();

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            if (keycardObjectiveRoot != null) keycardObjectiveRoot.SetActive(false);
            if (hintPanel != null && Application.isPlaying && hintTimer <= 0f) hintPanel.SetActive(false);
        }

        private void ConfigureDynamicCounters()
        {
            if (hpText != null) hpText.SetDynamicCounterMode(23f);
            if (cashText != null) cashText.SetDynamicCounterMode(32f);
            if (upgradeProgressText != null) upgradeProgressText.SetDynamicCounterMode(19f);
            if (cooldownTimerText != null) cooldownTimerText.SetDynamicCounterMode(20f);
            if (comboText != null) comboText.SetDynamicCounterMode(26f);
        }

        public void BindPlayer(PlayerHealth ph, PlayerCombat pc, PlayerInputReader ir)
        {
            playerHealth = ph;
            playerCombat = pc;
            inputReader = ir;
            cachedPlayerMove = ph != null ? ph.GetComponent<PlayerMovement>() : null;
            lastHpInt = -1; lastCash = -1; lastChapterNum = -1; lastKillsSince = -1; lastCooldownTenths = -2; lastBossHpInt = -1;
            ApplyRuntimeSprites();
            BindButtonListeners();
            ConfigureDynamicCounters();
        }

        public void SetGameplayHudVisible(bool visible)
        {
            if (hudRoot != null) hudRoot.SetActive(visible);
        }

        private void BindButtonListeners()
        {
            if (jabButton != null)
            {
                jabButton.onClick.RemoveAllListeners();
                jabButton.onClick.AddListener(() => OnStanceButtonClicked(BoxingStance.Jab));
            }
            if (hookButton != null)
            {
                hookButton.onClick.RemoveAllListeners();
                hookButton.onClick.AddListener(() => OnStanceButtonClicked(BoxingStance.Hook));
            }
            if (uppercutButton != null)
            {
                uppercutButton.onClick.RemoveAllListeners();
                uppercutButton.onClick.AddListener(() => OnStanceButtonClicked(BoxingStance.Uppercut));
            }
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveAllListeners();
                pauseButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null) GameManager.Instance.PauseGame();
                });
            }
        }

        private void ApplyRuntimeSprites()
        {
            EnsureFilledSprite(hpFillImage);
            EnsureFilledSprite(hpLagFillImage);
            EnsureFilledSprite(upgradeFillImage);
            EnsureFilledSprite(bossFillImage);
            EnsureFilledSprite(comboTimerBar);

            EnsureRoundedButtonSprite(jabBackground);
            EnsureRoundedButtonSprite(hookBackground);
            EnsureRoundedButtonSprite(uppercutBackground);

            if (cooldownOverlayImages != null)
            {
                for (int i = 0; i < cooldownOverlayImages.Length; i++)
                {
                    if (cooldownOverlayImages[i] != null)
                    {
                        cooldownOverlayImages[i].sprite = ProceduralUISprites.WhiteSprite;
                        cooldownOverlayImages[i].type = Image.Type.Filled;
                        cooldownOverlayImages[i].fillMethod = Image.FillMethod.Vertical;
                        cooldownOverlayImages[i].fillOrigin = (int)Image.OriginVertical.Bottom;
                    }
                }
            }
        }

        private static void EnsureFilledSprite(Image img)
        {
            if (img == null) return;
            img.sprite = ProceduralUISprites.WhiteSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        private static void EnsureRoundedButtonSprite(Image img)
        {
            if (img == null) return;
            img.sprite = ProceduralUISprites.RoundedButton;
            img.type = Image.Type.Sliced;
        }

        private void OnStanceButtonClicked(BoxingStance stance)
        {
            if (inputReader != null) inputReader.RequestStance(stance);
            else if (playerCombat != null) playerCombat.TryChangeStance(stance);
        }

        private void Update()
        {
            if (hudRoot != null && !hudRoot.activeSelf) return;
            UpdateHealthAndCash();
            UpdateUpgradeProgress();
            UpdateComboHud();
            UpdateBossBar();
            UpdateStanceButtons();
            UpdateBannersAndFlash();
        }

        private void UpdateHealthAndCash()
        {
            if (playerHealth != null)
            {
                float norm = playerHealth.HealthNormalized;
                if (hpFillImage != null) hpFillImage.fillAmount = norm;
                if (hpLagFillImage != null)
                {
                    if (hpLagFillImage.fillAmount < norm) hpLagFillImage.fillAmount = norm;
                    else hpLagFillImage.fillAmount = Mathf.MoveTowards(hpLagFillImage.fillAmount, norm, Time.unscaledDeltaTime * 0.42f);
                }
                if (hpText != null)
                {
                    int curHp = Mathf.CeilToInt(playerHealth.CurrentHealth);
                    int maxHp = Mathf.CeilToInt(playerHealth.MaxHealth);
                    bool shield = playerHealth.HasShield;
                    if (curHp != lastHpInt || maxHp != lastMaxHpInt || shield != lastShieldState)
                    {
                        lastHpInt = curHp; lastMaxHpInt = maxHp; lastShieldState = shield;
                        string shieldTag = shield ? " [SHIELD]" : "";
                        hpText.text = $"HP {curHp}/{maxHp}{shieldTag}";
                    }
                }
            }

            if (GameManager.Instance != null)
            {
                if (cashText != null && GameManager.Instance.Cash != lastCash)
                {
                    lastCash = GameManager.Instance.Cash;
                    cashText.text = "$" + lastCash;
                }
                if (chapterHeaderText != null && GameManager.Instance.CurrentLevelDef != null)
                {
                    LevelDefinitionSO def = GameManager.Instance.CurrentLevelDef;
                    if (def.levelNumber != lastChapterNum)
                    {
                        lastChapterNum = def.levelNumber;
                        chapterHeaderText.text = $"CH {def.levelNumber}: {def.chapterName.ToUpper()}";
                    }
                }
            }

            if (cashRoot != null && cashPunchScale > 1.002f)
            {
                cashPunchScale = Mathf.Lerp(cashPunchScale, 1f, Time.unscaledDeltaTime * 10f);
                cashRoot.localScale = Vector3.one * cashPunchScale;
            }
        }

        private void UpdateUpgradeProgress()
        {
            if (GameManager.Instance == null) return;
            int current = GameManager.Instance.KillsSinceUpgrade;
            int target = Mathf.Max(1, GameManager.Instance.KillsPerUpgrade);
            if (current != lastKillsSince || target != lastKillsTarget)
            {
                lastKillsSince = current;
                lastKillsTarget = target;
                if (upgradeFillImage != null) upgradeFillImage.fillAmount = (float)current / target;
                if (upgradeProgressText != null) upgradeProgressText.text = $"IN-RUN PERK: {current} / {target} KILLS";
            }
        }

        private void UpdateComboHud()
        {
            if (comboRoot == null || GameManager.Instance == null) return;

            bool rage = playerCombat != null && playerCombat.IsRageActive;
            bool speed = cachedPlayerMove != null && cachedPlayerMove.IsSpeedBoostActive;
            int combo = GameManager.Instance.ComboCount;

            bool show = rage || speed || combo >= 2;
            if (comboRoot.activeSelf != show) comboRoot.SetActive(show);
            if (!show) return;

            if (rage)
            {
                if (comboTimerBar != null) comboTimerBar.fillAmount = Mathf.Clamp01(playerCombat.RageRemaining / 8.0f);
                int tenths = Mathf.CeilToInt(playerCombat.RageRemaining * 10f);
                if (comboText != null && (lastComboMode != 1 || tenths != lastPowerupTenths))
                {
                    lastComboMode = 1; lastPowerupTenths = tenths;
                    comboText.text = $"RAGE FURY 2x ({tenths * 0.1f:0.0}s)";
                    comboText.color = new Color(1f, 0.36f, 0.22f);
                }
            }
            else if (speed)
            {
                if (comboTimerBar != null) comboTimerBar.fillAmount = Mathf.Clamp01(cachedPlayerMove.SpeedBoostRemaining / 8.0f);
                int tenths = Mathf.CeilToInt(cachedPlayerMove.SpeedBoostRemaining * 10f);
                if (comboText != null && (lastComboMode != 2 || tenths != lastPowerupTenths))
                {
                    lastComboMode = 2; lastPowerupTenths = tenths;
                    comboText.text = $"SPEED OVERDRIVE ({tenths * 0.1f:0.0}s)";
                    comboText.color = new Color(0.28f, 0.94f, 1f);
                }
            }
            else
            {
                if (comboTimerBar != null) comboTimerBar.fillAmount = GameManager.Instance.ComboNormalized;
                if (comboText != null && (lastComboMode != 3 || combo != lastComboVal))
                {
                    lastComboMode = 3; lastComboVal = combo;
                    string bonusTag = combo >= 15 ? " (+50% $)" : (combo >= 8 ? " (+25% $)" : (combo >= 4 ? " (+15% $)" : ""));
                    comboText.text = $"{combo}x COMBO!{bonusTag}";
                    comboText.color = combo >= 15 ? new Color(1f, 0.35f, 0.25f) : (combo >= 8 ? new Color(1f, 0.78f, 0.16f) : new Color(0.42f, 0.96f, 1f));
                }
            }
        }

        private void UpdateBossBar()
        {
            if (GameManager.Instance == null || bossBarRoot == null) return;
            EnemyController boss = GameManager.Instance.ActiveBoss;
            bool show = boss != null && !boss.IsDead;
            if (bossBarRoot.activeSelf != show) bossBarRoot.SetActive(show);

            if (show)
            {
                if (bossFillImage != null) bossFillImage.fillAmount = boss.HealthNormalized;
                if (bossNameText != null)
                {
                    int hpInt = Mathf.CeilToInt(boss.CurrentHealth);
                    bool armored = boss.IsArmored;
                    if (hpInt != lastBossHpInt || armored != lastBossArmored)
                    {
                        lastBossHpInt = hpInt; lastBossArmored = armored;
                        string guardTag = armored ? " [GUARD - UPPERCUT!]" : "";
                        bossNameText.text = $"{boss.DisplayName.ToUpper()} ({hpInt} HP){guardTag}";
                    }
                }
            }
        }

        private void UpdateStanceButtons()
        {
            if (playerCombat == null) return;

            BoxingStance active = playerCombat.CurrentStance;
            bool suggestUppercut = playerCombat.HasArmoredThreatNearby && active != BoxingStance.Uppercut;
            bool suggestJab = !suggestUppercut && playerCombat.HasFastKnifeThreatNearby && active != BoxingStance.Jab;
            bool suggestHook = !suggestUppercut && !suggestJab && playerCombat.NearbyThreatCount >= 3 && active != BoxingStance.Hook;
            bool sluggishUppercut = !suggestUppercut && !suggestJab && !suggestHook
                && active == BoxingStance.Uppercut && !playerCombat.HasArmoredThreatNearby && playerCombat.NearbyThreatCount >= 1;
            float pulse = 1.0f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) * 0.08f;

            SetStanceButtonStyle(jabBackground, active == BoxingStance.Jab, new Color(0.12f, 0.78f, 0.96f), suggestJab || sluggishUppercut, pulse);
            SetStanceButtonStyle(hookBackground, active == BoxingStance.Hook, new Color(0.96f, 0.52f, 0.14f), suggestHook || sluggishUppercut, pulse);
            SetStanceButtonStyle(uppercutBackground, active == BoxingStance.Uppercut, new Color(0.96f, 0.78f, 0.14f), suggestUppercut, pulse);

            float cdNorm = playerCombat.CooldownNormalized;
            if (cooldownOverlayImages != null)
            {
                for (int i = 0; i < cooldownOverlayImages.Length; i++)
                {
                    if (cooldownOverlayImages[i] != null) cooldownOverlayImages[i].fillAmount = cdNorm;
                }
            }

            if (cooldownTimerText != null)
            {
                int cdTenths = playerCombat.CooldownRemaining > 0.05f ? Mathf.CeilToInt(playerCombat.CooldownRemaining * 10f) : 0;
                if (cdTenths != lastCooldownTenths)
                {
                    lastCooldownTenths = cdTenths;
                    if (cdTenths > 0)
                    {
                        cooldownTimerText.text = $"LOCK COOLDOWN: {cdTenths * 0.1f:0.0}s";
                        cooldownTimerText.color = new Color(1f, 0.55f, 0.55f);
                    }
                    else
                    {
                        cooldownTimerText.text = "STANCE READY  (TAP OR 1/2/3)";
                        cooldownTimerText.color = new Color(0.65f, 0.96f, 0.75f);
                    }
                }
            }

            if (activeStanceLabel != null)
            {
                if (playerCombat.HasUnstoppableSlamNearby)
                {
                    activeStanceLabel.text = "HEAVY SLAM! MOVE OUT OF RING!";
                    activeStanceLabel.color = new Color(1f, 0.44f, 0.12f);
                }
                else if (suggestUppercut)
                {
                    activeStanceLabel.text = "SHIELDED FOE -> TAP [3] UPPERCUT!";
                    activeStanceLabel.color = new Color(1f, 0.90f, 0.24f);
                }
                else if (suggestJab)
                {
                    activeStanceLabel.text = "KNIFE THUG EVADES -> TAP [1] JAB!";
                    activeStanceLabel.color = new Color(0.32f, 0.96f, 1f);
                }
                else if (suggestHook)
                {
                    activeStanceLabel.text = "CROWD SWARM -> TAP [2] HOOK!";
                    activeStanceLabel.color = new Color(1f, 0.64f, 0.22f);
                }
                else if (sluggishUppercut)
                {
                    activeStanceLabel.text = "SLOW SWING -> SWITCH [1] JAB / [2] HOOK!";
                    activeStanceLabel.color = new Color(1f, 0.78f, 0.34f);
                }
                else
                {
                    string role = active == BoxingStance.Jab
                        ? "JAB (FAST / ANTI-KNIFE)"
                        : (active == BoxingStance.Hook ? "HOOK (CROWD SWEEP)" : "UPPERCUT (SHIELD BREAKER)");
                    activeStanceLabel.text = role;
                    activeStanceLabel.color = active == BoxingStance.Jab
                        ? new Color(0.45f, 0.92f, 1f)
                        : (active == BoxingStance.Hook ? new Color(1f, 0.72f, 0.35f) : new Color(1f, 0.9f, 0.38f));
                }
            }
        }

        private static void SetStanceButtonStyle(Image bg, bool isSelected, Color activeColor, bool highlightPulse, float pulseScale)
        {
            if (bg == null) return;
            if (isSelected)
            {
                bg.color = activeColor;
                bg.transform.localScale = Vector3.one * 1.06f;
            }
            else if (highlightPulse)
            {
                bg.color = Color.Lerp(activeColor * 0.58f, activeColor, (pulseScale - 1f) / 0.08f);
                bg.transform.localScale = Vector3.one * (0.98f * pulseScale);
            }
            else
            {
                bg.color = new Color(activeColor.r * 0.32f, activeColor.g * 0.34f, activeColor.b * 0.38f, 0.92f);
                bg.transform.localScale = Vector3.one * 0.95f;
            }
        }

        private void UpdateBannersAndFlash()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.unscaledDeltaTime;
                if (bannerTimer <= 0f && bannerText != null) bannerText.gameObject.SetActive(false);
            }

            if (hintTimer > 0f)
            {
                hintTimer -= Time.unscaledDeltaTime;
                if (hintTimer <= 0f && hintPanel != null) hintPanel.SetActive(false);
            }

            if (hurtAlpha > 0f && hurtFlashOverlay != null)
            {
                hurtAlpha = Mathf.MoveTowards(hurtAlpha, 0f, Time.unscaledDeltaTime * 2.2f);
                hurtFlashOverlay.color = new Color(0.95f, 0.1f, 0.1f, hurtAlpha);
            }
        }

        public void ShowBanner(string message, Color color, float duration = 2.2f)
        {
            if (bannerText == null) return;
            bannerText.gameObject.SetActive(true);
            bannerText.text = message;
            bannerText.color = color;
            bannerTimer = duration;
        }

        public void ShowHint(string message, float duration = 4.5f)
        {
            if (hintText == null || hintPanel == null) return;
            if (string.IsNullOrWhiteSpace(message))
            {
                hintPanel.SetActive(false);
                hintTimer = 0f;
                return;
            }
            hintPanel.SetActive(true);
            hintText.text = message;
            hintTimer = duration;
        }

        public void ShowKeycardObjective(string message, bool hasKeycard)
        {
            if (keycardObjectiveRoot == null) return;
            keycardObjectiveRoot.SetActive(true);
            if (keycardObjectiveText != null) keycardObjectiveText.text = message;
            if (keycardObjectiveBg != null)
            {
                keycardObjectiveBg.color = hasKeycard
                    ? new Color(0.16f, 0.72f, 0.34f, 0.96f)
                    : new Color(0.86f, 0.44f, 0.10f, 0.96f);
            }
        }

        public void HideKeycardObjective()
        {
            if (keycardObjectiveRoot != null) keycardObjectiveRoot.SetActive(false);
        }

        public void FlashHurt()
        {
            hurtAlpha = 0.38f;
            if (hurtFlashOverlay != null) hurtFlashOverlay.color = new Color(0.95f, 0.1f, 0.1f, hurtAlpha);
        }

        public void PunchCash()
        {
            cashPunchScale = 1.28f;
        }
    }
}
