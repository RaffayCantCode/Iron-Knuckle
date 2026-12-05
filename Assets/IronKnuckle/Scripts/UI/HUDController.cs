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

        private float bannerTimer;
        private float hintTimer;
        private float hurtAlpha;
        private float cashPunchScale = 1f;

        private void Awake()
        {
            ApplyRuntimeSprites();
            BindButtonListeners();

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (bannerText != null) bannerText.gameObject.SetActive(false);
            if (hintPanel != null && Application.isPlaying && hintTimer <= 0f) hintPanel.SetActive(false);
        }

        public void BindPlayer(PlayerHealth ph, PlayerCombat pc, PlayerInputReader ir)
        {
            playerHealth = ph;
            playerCombat = pc;
            inputReader = ir;
            ApplyRuntimeSprites();
            BindButtonListeners();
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
                if (hpFillImage != null) hpFillImage.fillAmount = playerHealth.HealthNormalized;
                if (hpText != null)
                {
                    string shieldTag = playerHealth.HasShield ? " [SHIELD]" : "";
                    hpText.text = $"HP {Mathf.CeilToInt(playerHealth.CurrentHealth)}/{Mathf.CeilToInt(playerHealth.MaxHealth)}{shieldTag}";
                }
            }

            if (GameManager.Instance != null)
            {
                if (cashText != null) cashText.text = "$" + GameManager.Instance.Cash;
                if (chapterHeaderText != null && GameManager.Instance.CurrentLevelDef != null)
                {
                    LevelDefinitionSO def = GameManager.Instance.CurrentLevelDef;
                    chapterHeaderText.text = $"CH {def.levelNumber}: {def.chapterName.ToUpper()}";
                }
            }

            if (cashRoot != null)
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
            if (upgradeFillImage != null) upgradeFillImage.fillAmount = (float)current / target;
            if (upgradeProgressText != null) upgradeProgressText.text = $"IN-RUN PERK: {current} / {target} KILLS";
        }

        private void UpdateComboHud()
        {
            if (comboRoot == null || GameManager.Instance == null) return;
            int combo = GameManager.Instance.ComboCount;
            bool show = combo >= 2;
            if (comboRoot.activeSelf != show) comboRoot.SetActive(show);
            if (!show) return;

            if (comboTimerBar != null) comboTimerBar.fillAmount = GameManager.Instance.ComboNormalized;
            if (comboText != null)
            {
                string bonusTag = combo >= 15 ? " (+50% $)" : (combo >= 8 ? " (+25% $)" : (combo >= 4 ? " (+15% $)" : ""));
                comboText.text = $"{combo}x COMBO!{bonusTag}";
                comboText.color = combo >= 15 ? new Color(1f, 0.35f, 0.25f) : (combo >= 8 ? new Color(1f, 0.78f, 0.16f) : new Color(0.42f, 0.96f, 1f));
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
                    string guardTag = boss.IsArmored ? " [GUARD - UPPERCUT!]" : "";
                    bossNameText.text = $"{boss.DisplayName.ToUpper()} ({Mathf.CeilToInt(boss.CurrentHealth)} HP){guardTag}";
                }
            }
        }

        private void UpdateStanceButtons()
        {
            if (playerCombat == null) return;

            BoxingStance active = playerCombat.CurrentStance;
            SetStanceButtonStyle(jabBackground, active == BoxingStance.Jab, new Color(0.12f, 0.78f, 0.96f));
            SetStanceButtonStyle(hookBackground, active == BoxingStance.Hook, new Color(0.96f, 0.52f, 0.14f));
            SetStanceButtonStyle(uppercutBackground, active == BoxingStance.Uppercut, new Color(0.96f, 0.78f, 0.14f));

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
                if (playerCombat.CooldownRemaining > 0.05f)
                {
                    cooldownTimerText.text = $"LOCK COOLDOWN: {playerCombat.CooldownRemaining:0.0}s";
                    cooldownTimerText.color = new Color(1f, 0.55f, 0.55f);
                }
                else
                {
                    cooldownTimerText.text = "STANCE READY  (TAP OR 1/2/3)";
                    cooldownTimerText.color = new Color(0.65f, 0.96f, 0.75f);
                }
            }

            if (activeStanceLabel != null)
            {
                string role = active == BoxingStance.Jab
                    ? "JAB LOCK (INTERRUPT)"
                    : (active == BoxingStance.Hook ? "HOOK LOCK (CROWD ARC)" : "UPPERCUT (GUARD BREAK)");
                activeStanceLabel.text = role;
                activeStanceLabel.color = active == BoxingStance.Jab
                    ? new Color(0.45f, 0.92f, 1f)
                    : (active == BoxingStance.Hook ? new Color(1f, 0.72f, 0.35f) : new Color(1f, 0.9f, 0.38f));
            }
        }

        private static void SetStanceButtonStyle(Image bg, bool isSelected, Color activeColor)
        {
            if (bg == null) return;
            bg.color = isSelected
                ? activeColor
                : new Color(activeColor.r * 0.32f, activeColor.g * 0.34f, activeColor.b * 0.38f, 0.92f);
            bg.transform.localScale = isSelected ? Vector3.one * 1.06f : Vector3.one * 0.95f;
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
            hintPanel.SetActive(true);
            hintText.text = message;
            hintTimer = duration;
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
