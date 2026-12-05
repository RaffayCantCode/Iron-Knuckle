#pragma warning disable CS0649
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Manages the complete Assignment 4 UI Screen Flow in Mobile Portrait (1080x1920):
    /// Main Menu -> Chapters (1-5) -> Fight Shop -> Settings (AudioMixer) ->
    /// Loading Screen -> Pause Menu -> Mock 3-Second Rewarded Ad Modal.
    /// </summary>
    public class MenuFlowController : MonoBehaviour
    {
        [Header("Root Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject mockAdPanel;

        [Header("Main Menu Widgets")]
        [SerializeField] private UILabel menuCashText;
        [SerializeField] private UILabel menuEvolutionText;
        [SerializeField] private UILabel menuStarsText;
        [SerializeField] private UILabel playButtonLabel;

        [Header("Level Select Widgets (5 Chapters)")]
        [SerializeField] private Button[] chapterButtons;
        [SerializeField] private UILabel[] chapterTitleTexts;
        [SerializeField] private UILabel[] chapterMetaTexts;
        [SerializeField] private Image[] chapterCardBgs;

        [Header("Shop Widgets (4 ScriptableObject Upgrades)")]
        [SerializeField] private UILabel shopCashText;
        [SerializeField] private UILabel shopEvolutionBanner;
        [SerializeField] private Button[] shopBuyButtons;
        [SerializeField] private UILabel[] shopItemTitleTexts;
        [SerializeField] private UILabel[] shopItemDescTexts;
        [SerializeField] private UILabel[] shopItemCostTexts;

        [Header("Settings Sliders")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private UILabel masterValText;
        [SerializeField] private UILabel musicValText;
        [SerializeField] private UILabel sfxValText;

        [Header("Loading Screen")]
        [SerializeField] private UILabel loadingTitleText;
        [SerializeField] private UILabel loadingTipText;
        [SerializeField] private Image loadingFillBar;

        [Header("Mock 3-Second Rewarded Ad")]
        [SerializeField] private UILabel adCountdownText;
        [SerializeField] private Image adProgressBar;
        [SerializeField] private Button adClaimCloseButton;
        [SerializeField] private UILabel adClaimButtonText;

        private LevelDefinitionSO[] levels;
        private MetaUpgradeSO[] metaUpgrades;
        private bool returnToPauseFromSettings;
        private bool returnToEndFromShop;
        private Action onAdFinishedCallback;

        public void Initialize(LevelDefinitionSO[] levelDefs, MetaUpgradeSO[] upgrades)
        {
            levels = levelDefs;
            metaUpgrades = upgrades;
            BindSettingsListeners();
            RefreshAllDisplays();
        }

        private void BindSettingsListeners()
        {
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.RemoveAllListeners();
                masterSlider.value = SaveManager.Data.masterVolume;
                masterSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                    if (masterValText != null) masterValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
                if (masterValText != null) masterValText.text = $"{Mathf.RoundToInt(masterSlider.value * 100f)}%";
            }
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.RemoveAllListeners();
                musicSlider.value = SaveManager.Data.musicVolume;
                musicSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
                    if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
                if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(musicSlider.value * 100f)}%";
            }
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveAllListeners();
                sfxSlider.value = SaveManager.Data.sfxVolume;
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                    if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                });
                if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
            }
        }

        public void HideAllMenus()
        {
            SetActive(mainMenuPanel, false);
            SetActive(levelSelectPanel, false);
            SetActive(shopPanel, false);
            SetActive(settingsPanel, false);
            SetActive(loadingPanel, false);
            SetActive(pausePanel, false);
            SetActive(mockAdPanel, false);
        }

        public void ShowMainMenu()
        {
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            HideAllMenus();
            SetActive(mainMenuPanel, true);
            RefreshMainMenu();
        }

        public void ShowLevelSelect()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            HideAllMenus();
            SetActive(levelSelectPanel, true);
            RefreshLevelSelect();
        }

        public void ShowShop(bool fromEndScreen = false)
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            returnToEndFromShop = fromEndScreen;
            if (!fromEndScreen) HideAllMenus();
            SetActive(shopPanel, true);
            if (shopPanel != null) shopPanel.transform.SetAsLastSibling();
            RefreshShop();
        }

        public void CloseShop()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            SetActive(shopPanel, false);
            if (!returnToEndFromShop)
            {
                ShowMainMenu();
            }
        }

        public void ShowSettings(bool fromPause = false)
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            returnToPauseFromSettings = fromPause;
            if (!fromPause) HideAllMenus();
            SetActive(settingsPanel, true);
            if (settingsPanel != null) settingsPanel.transform.SetAsLastSibling();
            BindSettingsListeners();
        }

        public void CloseSettings()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            SetActive(settingsPanel, false);
            if (returnToPauseFromSettings)
            {
                SetActive(pausePanel, true);
            }
            else
            {
                ShowMainMenu();
            }
        }

        public void ShowPausePanel()
        {
            SetActive(pausePanel, true);
            if (pausePanel != null) pausePanel.transform.SetAsLastSibling();
        }

        public void HidePausePanel()
        {
            SetActive(pausePanel, false);
            SetActive(settingsPanel, false);
        }

        public void ShowLoadingScreen(string title, string tip)
        {
            HideAllMenus();
            SetActive(loadingPanel, true);
            if (loadingPanel != null) loadingPanel.transform.SetAsLastSibling();
            if (loadingTitleText != null) loadingTitleText.text = title;
            if (loadingTipText != null) loadingTipText.text = tip;
            if (loadingFillBar != null) loadingFillBar.fillAmount = 0f;
        }

        public void SetLoadingProgress(float normalized)
        {
            if (loadingFillBar != null) loadingFillBar.fillAmount = Mathf.Clamp01(normalized);
        }

        // ---------------------------------------------------------------- Mock 3-Second Rewarded Ad (A4 Req 6)

        public void ShowMockRewardedAd(Action onCompleted)
        {
            onAdFinishedCallback = onCompleted;
            SetActive(mockAdPanel, true);
            if (mockAdPanel != null) mockAdPanel.transform.SetAsLastSibling();
            StartCoroutine(MockAdCountdownRoutine());
        }

        private IEnumerator MockAdCountdownRoutine()
        {
            if (adClaimCloseButton != null) adClaimCloseButton.interactable = false;
            if (adClaimButtonText != null) adClaimButtonText.text = "WATCHING AD...";

            float duration = 3.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float rem = Mathf.Max(0f, duration - elapsed);
                if (adCountdownText != null) adCountdownText.text = $"REWARD IN {Mathf.CeilToInt(rem)}s...";
                if (adProgressBar != null) adProgressBar.fillAmount = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            if (adCountdownText != null) adCountdownText.text = "2x CASH REWARD READY!";
            if (adProgressBar != null) adProgressBar.fillAmount = 1f;
            if (adClaimButtonText != null) adClaimButtonText.text = "CLAIM 2x CASH & CLOSE";
            if (adClaimCloseButton != null)
            {
                adClaimCloseButton.interactable = true;
                adClaimCloseButton.onClick.RemoveAllListeners();
                adClaimCloseButton.onClick.AddListener(() =>
                {
                    SetActive(mockAdPanel, false);
                    onAdFinishedCallback?.Invoke();
                });
            }
        }

        // ---------------------------------------------------------------- Refreshers

        public void RefreshAllDisplays()
        {
            RefreshMainMenu();
            RefreshLevelSelect();
            RefreshShop();
        }

        public void RefreshMainMenu()
        {
            if (menuCashText != null) menuCashText.text = $"BANK: ${SaveManager.Data.totalCash}";
            if (menuEvolutionText != null) menuEvolutionText.text = SaveManager.GetBoxerEvolutionTitle();
            if (menuStarsText != null) menuStarsText.text = $"STARS: {SaveManager.GetTotalStars()} / 15";
            if (playButtonLabel != null)
            {
                int highest = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel, 1, 5);
                playButtonLabel.text = $"FIGHT  (CHAPTER {highest})";
            }
        }

        public void RefreshLevelSelect()
        {
            if (levels == null || chapterButtons == null) return;
            int unlockedUpTo = SaveManager.Data.highestUnlockedLevel;

            for (int i = 0; i < chapterButtons.Length && i < levels.Length; i++)
            {
                LevelDefinitionSO def = levels[i];
                int lvlNum = def.levelNumber;
                bool unlocked = lvlNum <= unlockedUpTo;
                int stars = SaveManager.GetBestStars(lvlNum);

                if (chapterTitleTexts != null && i < chapterTitleTexts.Length && chapterTitleTexts[i] != null)
                {
                    string lockTag = unlocked ? "" : "  [LOCKED]";
                    chapterTitleTexts[i].text = $"CH {lvlNum}: {def.chapterName.ToUpper()}{lockTag}";
                }

                if (chapterMetaTexts != null && i < chapterMetaTexts.Length && chapterMetaTexts[i] != null)
                {
                    string starStr = new string('*', stars) + new string('-', 3 - stars);
                    chapterMetaTexts[i].text = unlocked
                        ? $"BOSS: {def.bossName}  |  STARS: [{starStr}]  |  REC. POWER LV {def.recommendedPowerLevel}"
                        : $"Clear Chapter {lvlNum - 1} to unlock {def.chapterName}!";
                }

                if (chapterCardBgs != null && i < chapterCardBgs.Length && chapterCardBgs[i] != null)
                {
                    chapterCardBgs[i].color = unlocked
                        ? new Color(0.14f, 0.19f, 0.28f, 0.98f)
                        : new Color(0.10f, 0.10f, 0.13f, 0.85f);
                }

                if (chapterButtons[i] != null)
                {
                    chapterButtons[i].interactable = unlocked;
                    chapterButtons[i].onClick.RemoveAllListeners();
                    int capturedLevel = lvlNum;
                    chapterButtons[i].onClick.AddListener(() =>
                    {
                        SfxPlayer.Play(SfxType.ButtonClick);
                        if (GameManager.Instance != null) GameManager.Instance.StartLevel(capturedLevel);
                    });
                }
            }
        }

        public void RefreshShop()
        {
            if (shopCashText != null) shopCashText.text = $"BANK: ${SaveManager.Data.totalCash}";
            if (shopEvolutionBanner != null) shopEvolutionBanner.text = SaveManager.GetBoxerEvolutionTitle();

            if (metaUpgrades == null || shopBuyButtons == null) return;
            for (int i = 0; i < shopBuyButtons.Length && i < metaUpgrades.Length; i++)
            {
                MetaUpgradeSO up = metaUpgrades[i];
                int lv = SaveManager.GetUpgradeLevel(up.type);
                bool isMax = lv >= up.maxLevel;
                int cost = up.CostAt(lv);
                bool canAfford = !isMax && SaveManager.Data.totalCash >= cost;

                if (shopItemTitleTexts != null && i < shopItemTitleTexts.Length && shopItemTitleTexts[i] != null)
                {
                    shopItemTitleTexts[i].text = $"{up.upgradeName.ToUpper()}   (LV {lv}/{up.maxLevel})";
                }
                if (shopItemDescTexts != null && i < shopItemDescTexts.Length && shopItemDescTexts[i] != null)
                {
                    string curBonus = up.FormatBonus(lv);
                    string nextBonus = isMax ? "MAXED" : up.FormatBonus(lv + 1);
                    shopItemDescTexts[i].text = $"{up.description}\nCurrent: {curBonus}  ->  Next: {nextBonus}";
                }
                if (shopItemCostTexts != null && i < shopItemCostTexts.Length && shopItemCostTexts[i] != null)
                {
                    shopItemCostTexts[i].text = isMax ? "MAX" : $"BUY\n${cost}";
                }
                if (shopBuyButtons[i] != null)
                {
                    shopBuyButtons[i].interactable = canAfford;
                    Image btnImg = shopBuyButtons[i].GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.color = isMax
                            ? new Color(0.28f, 0.30f, 0.36f)
                            : (canAfford ? new Color(0.18f, 0.78f, 0.36f) : new Color(0.45f, 0.22f, 0.22f));
                    }

                    shopBuyButtons[i].onClick.RemoveAllListeners();
                    MetaUpgradeSO captured = up;
                    shopBuyButtons[i].onClick.AddListener(() =>
                    {
                        if (SaveManager.TryPurchaseUpgrade(captured))
                        {
                            SfxPlayer.Play(SfxType.ShopBuy);
                            RefreshAllDisplays();
                            Level1Bootstrap boot = UnityEngine.Object.FindFirstObjectByType<Level1Bootstrap>();
                            if (boot != null) boot.RefreshShowcaseEvolution();
                        }
                        else
                        {
                            SfxPlayer.Play(SfxType.Blocked);
                        }
                    });
                }
            }
        }

        public void OnResetSaveClicked()
        {
            SaveManager.ResetAllProgress();
            SfxPlayer.Play(SfxType.ButtonClick);
            RefreshAllDisplays();
        }

        private static void SetActive(GameObject go, bool state)
        {
            if (go != null) go.SetActive(state);
        }
    }
}
