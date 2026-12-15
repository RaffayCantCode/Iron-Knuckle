#pragma warning disable CS0649
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Drives the commercial-style Mobile Portrait UI Flow:
    /// Shared Top Resource Bar (Hero Power / Stars / Cash) + Bottom Mobile Nav Bar (Home / Chapters / Shop / Settings)
    /// + Home Screen (Logo + 3D Boxer Showcase + Flanking Rarity Gear Slots)
    /// + Interactive 5-Node City Campaign Map + RPG Fight Shop + Settings + Loading + Pause + 3s Mock Ad.
    /// </summary>
    public class MenuFlowController : MonoBehaviour
    {
        [Header("Shared Mobile Chrome (Top Resource Bar & Bottom Nav Bar)")]
        [SerializeField] private GameObject topResourceBar;
        [SerializeField] private UILabel topPowerText;
        [SerializeField] private UILabel topStarsText;
        [SerializeField] private UILabel topCashText;
        [SerializeField] private GameObject bottomNavBar;
        [SerializeField] private Image[] navTabBackgrounds; // 0=Home, 1=Chapters, 2=Shop, 3=Settings
        [SerializeField] private GameObject shopNotifDot;

        [Header("Root Screen Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject mockAdPanel;

        [Header("Home Screen Widgets")]
        [SerializeField] private UILabel menuEvolutionText;
        [SerializeField] private UILabel playButtonLabel;
        [SerializeField] private Image[] homeGearSlotFrames;
        [SerializeField] private UILabel[] homeGearLevelTexts;

        [Header("Campaign Map Widgets (5 Interactive City Nodes)")]
        [SerializeField] private Button[] chapterButtons;
        [SerializeField] private Image[] chapterNodeMedallions;
        [SerializeField] private Image[] chapterNodeSelectionRings;
        [SerializeField] private UILabel[] chapterNodeNumbers;
        [SerializeField] private Image[] chapterNodeLockIcons;
        [SerializeField] private Image[] chapterNodeStars; // 15 stars (3 per chapter)
        [SerializeField] private Image[] chapterPathSegments; // 4 connectors (1->2, 2->3, 3->4, 4->5)
        [SerializeField] private UILabel mapSelectedTitle;
        [SerializeField] private UILabel mapSelectedMeta;
        [SerializeField] private Button mapFightButton;
        [SerializeField] private UILabel mapFightButtonText;

        [Header("RPG Fight Shop Widgets")]
        [SerializeField] private UILabel shopStatHpText;
        [SerializeField] private UILabel shopStatDmgText;
        [SerializeField] private UILabel shopStatSpdText;
        [SerializeField] private UILabel shopStatCashText;
        [SerializeField] private UILabel shopEvolutionBanner;
        [SerializeField] private GameObject[] shopCardRoots;
        [SerializeField] private GameObject shopUnlockHintRoot;
        [SerializeField] private UILabel shopUnlockHintText;
        [SerializeField] private Button[] shopBuyButtons;
        [SerializeField] private Image[] shopSlotFrames;
        [SerializeField] private UILabel[] shopSlotLevelBadges;
        [SerializeField] private UILabel[] shopItemTitleTexts;
        [SerializeField] private UILabel[] shopItemDescTexts;
        [SerializeField] private UILabel[] shopItemCostTexts;
        [SerializeField] private Image[] shopLevelFillBars;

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
        private int selectedChapterIndex; // 0..4
        private Action onAdFinishedCallback;

        private static readonly Color[] DistrictNodeColors = new Color[]
        {
            new Color(0.18f, 0.78f, 0.42f), // Ch 1 Back Alley - Emerald
            new Color(0.95f, 0.46f, 0.16f), // Ch 2 Underground Gym - Boxing Orange
            new Color(0.20f, 0.62f, 0.98f), // Ch 3 Parking Garage - Electric Blue
            new Color(0.76f, 0.24f, 0.92f), // Ch 4 Nightclub VIP - Neon Purple
            new Color(0.98f, 0.78f, 0.16f)  // Ch 5 Penthouse - Champion Gold
        };

        public void Initialize(LevelDefinitionSO[] levelDefs, MetaUpgradeSO[] upgrades)
        {
            levels = levelDefs;
            metaUpgrades = upgrades;
            selectedChapterIndex = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel - 1, 0, 4);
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
            SetActive(topResourceBar, false);
            SetActive(bottomNavBar, false);
            SetActive(mainMenuPanel, false);
            SetActive(levelSelectPanel, false);
            SetActive(shopPanel, false);
            SetActive(settingsPanel, false);
            SetActive(loadingPanel, false);
            SetActive(pausePanel, false);
            SetActive(mockAdPanel, false);
        }

        private void ShowMenuChrome(int activeTabIndex)
        {
            SetActive(topResourceBar, true);
            SetActive(bottomNavBar, true);
            if (topResourceBar != null) topResourceBar.transform.SetAsLastSibling();
            if (bottomNavBar != null) bottomNavBar.transform.SetAsLastSibling();

            if (navTabBackgrounds != null)
            {
                for (int i = 0; i < navTabBackgrounds.Length; i++)
                {
                    if (navTabBackgrounds[i] == null) continue;
                    bool isActive = (i == activeTabIndex);
                    navTabBackgrounds[i].color = isActive
                        ? new Color(0.98f, 0.72f, 0.14f, 1f)   // Bright Champion Gold active tab
                        : new Color(0.14f, 0.19f, 0.28f, 0.95f); // Deep clean slate inactive tab
                }
            }
            RefreshTopBar();
        }

        public void ShowMainMenu()
        {
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            HideAllMenus();
            SetActive(mainMenuPanel, true);
            ShowMenuChrome(0);
            RefreshMainMenu();
        }

        public void ShowLevelSelect()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            selectedChapterIndex = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel - 1, 0, 4);
            HideAllMenus();
            SetActive(levelSelectPanel, true);
            ShowMenuChrome(1);
            RefreshLevelSelect();
        }

        public void ShowShop(bool fromEndScreen = false)
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            returnToEndFromShop = fromEndScreen;
            if (!fromEndScreen) HideAllMenus();
            SetActive(shopPanel, true);
            if (shopPanel != null) shopPanel.transform.SetAsLastSibling();
            if (!fromEndScreen) ShowMenuChrome(2);
            else
            {
                SetActive(topResourceBar, true);
                if (topResourceBar != null) topResourceBar.transform.SetAsLastSibling();
            }
            RefreshShop();
        }

        public void CloseShop()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            SetActive(shopPanel, false);
            if (returnToEndFromShop)
            {
                SetActive(topResourceBar, false);
            }
            else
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
            if (!fromPause) ShowMenuChrome(3);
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

        public void ShowLoadingScreen(string chapterTitle, string tip)
        {
            HideAllMenus();
            SetActive(loadingPanel, true);
            if (loadingPanel != null) loadingPanel.transform.SetAsLastSibling();
            if (loadingTitleText != null) loadingTitleText.text = chapterTitle;
            if (loadingTipText != null) loadingTipText.text = tip;
            if (loadingFillBar != null) loadingFillBar.fillAmount = 0f;
        }

        public void SetLoadingProgress(float normalized)
        {
            if (loadingFillBar != null) loadingFillBar.fillAmount = Mathf.Clamp01(normalized);
        }

        public void ShowPausePanel() => ShowPauseMenu(true);
        public void HidePausePanel() => ShowPauseMenu(false);

        public void ShowPauseMenu(bool show)
        {
            SetActive(pausePanel, show);
            if (show && pausePanel != null) pausePanel.transform.SetAsLastSibling();
        }

        public void ShowMockRewardedAd(Action onCompleted)
        {
            onAdFinishedCallback = onCompleted;
            SetActive(mockAdPanel, true);
            if (mockAdPanel != null) mockAdPanel.transform.SetAsLastSibling();
            StopCoroutine(nameof(MockAdCountdownRoutine));
            StartCoroutine(nameof(MockAdCountdownRoutine));
        }

        private IEnumerator MockAdCountdownRoutine()
        {
            if (adClaimCloseButton != null) adClaimCloseButton.interactable = false;
            if (adClaimButtonText != null) adClaimButtonText.text = "WATCHING SPONSOR...";

            float duration = 3.0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float pct = Mathf.Clamp01(elapsed / duration);
                int secLeft = Mathf.CeilToInt(duration - elapsed);
                if (adCountdownText != null) adCountdownText.text = $"REWARD IN {Mathf.Max(1, secLeft)}s...";
                if (adProgressBar != null) adProgressBar.fillAmount = pct;
                yield return null;
            }

            if (adCountdownText != null) adCountdownText.text = "2x CASH REWARD READY!";
            if (adProgressBar != null) adProgressBar.fillAmount = 1f;
            if (adClaimButtonText != null) adClaimButtonText.text = "CLAIM 2x CASH!";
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

        // ====================================================================
        // DISPLAY REFRESHERS
        // ====================================================================
        public void RefreshAllDisplays()
        {
            RefreshTopBar();
            RefreshMainMenu();
            RefreshLevelSelect();
            RefreshShop();
        }

        private void RefreshTopBar()
        {
            if (topPowerText != null) topPowerText.text = $"{SaveManager.GetHeroPower()}";
            if (topStarsText != null) topStarsText.text = $"{SaveManager.GetTotalStars()} / 15";
            if (topCashText != null) topCashText.text = $"${SaveManager.Data.totalCash}";
            if (shopNotifDot != null) shopNotifDot.SetActive(SaveManager.CanAffordAnyUpgrade(metaUpgrades));
        }

        public static Color GetRarityColor(int level)
        {
            if (level >= 5) return new Color(1.00f, 0.78f, 0.14f); // Legendary Gold
            if (level >= 3) return new Color(0.74f, 0.32f, 0.98f); // Epic Purple
            if (level >= 1) return new Color(0.20f, 0.74f, 1.00f); // Rare Cyan-Blue
            return new Color(0.54f, 0.60f, 0.70f);                 // Common Steel
        }

        public void RefreshMainMenu()
        {
            RefreshTopBar();
            if (menuEvolutionText != null) menuEvolutionText.text = SaveManager.GetBoxerEvolutionTitle();
            if (playButtonLabel != null)
            {
                int highest = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel, 1, 5);
                playButtonLabel.text = $"PLAY  CH {highest}";
            }

            MetaUpgradeType[] slotTypes = new MetaUpgradeType[]
            {
                MetaUpgradeType.PunchPower, MetaUpgradeType.MaxHealth,
                MetaUpgradeType.MoveSpeed, MetaUpgradeType.CashMagnet
            };

            int highestUnlocked = SaveManager.Data.highestUnlockedLevel;
            for (int i = 0; i < 4; i++)
            {
                bool slotUnlocked = (i < 3) || (highestUnlocked >= 2);
                int lv = SaveManager.GetUpgradeLevel(slotTypes[i]);
                if (homeGearSlotFrames != null && i < homeGearSlotFrames.Length && homeGearSlotFrames[i] != null)
                {
                    homeGearSlotFrames[i].color = slotUnlocked ? GetRarityColor(lv) : new Color(0.28f, 0.32f, 0.40f);
                }
                if (homeGearLevelTexts != null && i < homeGearLevelTexts.Length && homeGearLevelTexts[i] != null)
                {
                    homeGearLevelTexts[i].text = slotUnlocked ? $"LV {lv}" : "CH 2";
                }
            }
        }

        public void RefreshLevelSelect()
        {
            if (levels == null || chapterButtons == null) return;
            int unlockedUpTo = SaveManager.Data.highestUnlockedLevel;

            // Color connecting trail segments on the city map
            if (chapterPathSegments != null)
            {
                for (int s = 0; s < chapterPathSegments.Length; s++)
                {
                    if (chapterPathSegments[s] == null) continue;
                    bool pathUnlocked = (s + 2) <= unlockedUpTo;
                    chapterPathSegments[s].color = pathUnlocked
                        ? new Color(1f, 0.84f, 0.22f, 0.95f)
                        : new Color(0.32f, 0.36f, 0.44f, 0.65f);
                }
            }

            for (int i = 0; i < chapterButtons.Length && i < levels.Length; i++)
            {
                LevelDefinitionSO def = levels[i];
                int lvlNum = def.levelNumber;
                bool unlocked = lvlNum <= unlockedUpTo;
                bool isSelected = (i == selectedChapterIndex);
                int stars = SaveManager.GetBestStars(lvlNum);

                if (chapterNodeMedallions != null && i < chapterNodeMedallions.Length && chapterNodeMedallions[i] != null)
                {
                    chapterNodeMedallions[i].color = unlocked
                        ? DistrictNodeColors[Mathf.Clamp(i, 0, DistrictNodeColors.Length - 1)]
                        : new Color(0.24f, 0.28f, 0.36f, 0.96f);
                }

                if (chapterNodeSelectionRings != null && i < chapterNodeSelectionRings.Length && chapterNodeSelectionRings[i] != null)
                {
                    chapterNodeSelectionRings[i].gameObject.SetActive(isSelected);
                    chapterNodeSelectionRings[i].color = unlocked
                        ? new Color(1f, 0.92f, 0.24f, 1f)
                        : new Color(0.95f, 0.32f, 0.32f, 0.90f);
                }

                if (chapterNodeNumbers != null && i < chapterNodeNumbers.Length && chapterNodeNumbers[i] != null)
                {
                    chapterNodeNumbers[i].gameObject.SetActive(unlocked);
                    chapterNodeNumbers[i].text = lvlNum.ToString();
                }

                if (chapterNodeLockIcons != null && i < chapterNodeLockIcons.Length && chapterNodeLockIcons[i] != null)
                {
                    chapterNodeLockIcons[i].gameObject.SetActive(!unlocked);
                }

                if (chapterNodeStars != null)
                {
                    for (int st = 0; st < 3; st++)
                    {
                        int sIdx = i * 3 + st;
                        if (sIdx < chapterNodeStars.Length && chapterNodeStars[sIdx] != null)
                        {
                            bool earned = unlocked && st < stars;
                            chapterNodeStars[sIdx].sprite = ProceduralUISprites.GetIcon(earned ? MobileIconType.StarFilled : MobileIconType.StarEmpty);
                            chapterNodeStars[sIdx].color = earned
                                ? Color.white
                                : new Color(0.26f, 0.30f, 0.38f, 0.65f);
                        }
                    }
                }

                if (chapterButtons[i] != null)
                {
                    chapterButtons[i].interactable = true; // Tappable to inspect even when locked!
                    chapterButtons[i].onClick.RemoveAllListeners();
                    int capturedIdx = i;
                    chapterButtons[i].onClick.AddListener(() =>
                    {
                        SfxPlayer.Play(SfxType.ButtonClick);
                        selectedChapterIndex = capturedIdx;
                        RefreshLevelSelect();
                    });
                }
            }

            // Update bottom Selected Chapter Drawer
            int selIdx = Mathf.Clamp(selectedChapterIndex, 0, levels.Length - 1);
            LevelDefinitionSO selDef = levels[selIdx];
            bool selUnlocked = selDef.levelNumber <= unlockedUpTo;
            int selStars = SaveManager.GetBestStars(selDef.levelNumber);

            if (mapSelectedTitle != null)
            {
                mapSelectedTitle.text = $"CHAPTER {selDef.levelNumber}: {selDef.chapterName.ToUpper()}";
            }
            if (mapSelectedMeta != null)
            {
                mapSelectedMeta.text = selUnlocked
                    ? $"BOSS: {selDef.bossName}  |  STARS: {selStars}/3  |  REC. POWER LV {selDef.recommendedPowerLevel}\nBOUNTY: +${selDef.clearBonusCash}  |  ENEMY SCALE: {selDef.enemyHpMultiplier:F2}x HP"
                    : $"LOCKED — Clear Chapter {selDef.levelNumber - 1} first to unlock {selDef.chapterName}!";
            }
            if (mapFightButton != null)
            {
                mapFightButton.interactable = selUnlocked;
                Image btnImg = mapFightButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.color = selUnlocked ? new Color(0.16f, 0.84f, 0.36f) : new Color(0.32f, 0.34f, 0.40f);
                }
                mapFightButton.onClick.RemoveAllListeners();
                int targetLv = selDef.levelNumber;
                mapFightButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.ButtonClick);
                    if (GameManager.Instance != null) GameManager.Instance.StartLevel(targetLv);
                });
            }
            if (mapFightButtonText != null)
            {
                mapFightButtonText.text = selUnlocked ? "FIGHT!" : "LOCKED";
            }
        }

        public void RefreshShop()
        {
            RefreshTopBar();

            int pLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.PunchPower);
            int hLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.MaxHealth);
            int sLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.MoveSpeed);
            int mLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.CashMagnet);

            if (shopStatHpText != null) shopStatHpText.text = $"{100 + hLv * 25}";
            if (shopStatDmgText != null) shopStatDmgText.text = $"{100 + pLv * 20}%";
            if (shopStatSpdText != null) shopStatSpdText.text = $"{100 + sLv * 8}%";
            if (shopStatCashText != null) shopStatCashText.text = $"+{mLv * 20}%";

            if (shopEvolutionBanner != null)
            {
                string nextEvo = pLv < 2 ? "  •  NEXT EVO AT GLOVES LV 2!" : (pLv < 4 ? "  •  GOLD EVO AT GLOVES LV 4!" : "  •  MAX CHAMPION TIER!");
                shopEvolutionBanner.text = SaveManager.GetBoxerEvolutionTitle() + nextEvo;
            }

            if (metaUpgrades == null || shopBuyButtons == null) return;
            int highestUnlocked = SaveManager.Data.highestUnlockedLevel;
            MetaUpgradeSO nextLockedUpgrade = null;
            int visibleIdx = 0;

            for (int i = 0; i < shopBuyButtons.Length && i < metaUpgrades.Length; i++)
            {
                MetaUpgradeSO up = metaUpgrades[i];
                bool isUnlocked = highestUnlocked >= up.requiredUnlockedLevel;

                if (shopCardRoots != null && i < shopCardRoots.Length && shopCardRoots[i] != null)
                {
                    shopCardRoots[i].SetActive(isUnlocked);
                    if (isUnlocked)
                    {
                        RectTransform rt = shopCardRoots[i].GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchoredPosition = new Vector2(0f, -320f - visibleIdx * 206f);
                        }
                        visibleIdx++;
                    }
                }

                if (!isUnlocked)
                {
                    if (nextLockedUpgrade == null || up.requiredUnlockedLevel < nextLockedUpgrade.requiredUnlockedLevel)
                        nextLockedUpgrade = up;
                    continue;
                }

                int lv = SaveManager.GetUpgradeLevel(up.type);
                bool isMax = lv >= up.maxLevel;
                int cost = up.CostAt(lv);
                bool canAfford = !isMax && SaveManager.Data.totalCash >= cost;

                if (shopSlotFrames != null && i < shopSlotFrames.Length && shopSlotFrames[i] != null)
                {
                    shopSlotFrames[i].color = GetRarityColor(lv);
                }
                if (shopSlotLevelBadges != null && i < shopSlotLevelBadges.Length && shopSlotLevelBadges[i] != null)
                {
                    shopSlotLevelBadges[i].text = $"LV {lv}";
                }
                if (shopItemTitleTexts != null && i < shopItemTitleTexts.Length && shopItemTitleTexts[i] != null)
                {
                    shopItemTitleTexts[i].text = up.upgradeName.ToUpper();
                }
                if (shopItemDescTexts != null && i < shopItemDescTexts.Length && shopItemDescTexts[i] != null)
                {
                    string curBonus = up.FormatBonus(lv);
                    string nextBonus = isMax ? "MAXED" : up.FormatBonus(lv + 1);
                    shopItemDescTexts[i].text = $"{up.description}\nNOW: {curBonus}   >>   NEXT: {nextBonus}";
                }
                if (shopLevelFillBars != null && i < shopLevelFillBars.Length && shopLevelFillBars[i] != null)
                {
                    shopLevelFillBars[i].fillAmount = (float)lv / Mathf.Max(1, up.maxLevel);
                    shopLevelFillBars[i].color = GetRarityColor(lv);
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
                            ? new Color(0.92f, 0.72f, 0.14f)
                            : (canAfford ? new Color(0.16f, 0.84f, 0.36f) : new Color(0.36f, 0.24f, 0.28f));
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

            if (shopUnlockHintRoot != null)
            {
                bool hasMore = nextLockedUpgrade != null;
                shopUnlockHintRoot.SetActive(hasMore);
                if (hasMore && shopUnlockHintText != null)
                {
                    int clearCh = Mathf.Max(1, nextLockedUpgrade.requiredUnlockedLevel - 1);
                    shopUnlockHintText.text = $"CLEAR CHAPTER {clearCh} TO UNLOCK: {nextLockedUpgrade.upgradeName.ToUpper()}!";
                }
            }
        }

        public void OnResetSaveClicked()
        {
            SaveManager.ResetAllProgress();
            selectedChapterIndex = 0;
            SfxPlayer.Play(SfxType.ButtonClick);
            RefreshAllDisplays();
            Level1Bootstrap boot = UnityEngine.Object.FindFirstObjectByType<Level1Bootstrap>();
            if (boot != null) boot.RefreshShowcaseEvolution();
        }

        private static void SetActive(GameObject go, bool state)
        {
            if (go != null) go.SetActive(state);
        }
    }
}
