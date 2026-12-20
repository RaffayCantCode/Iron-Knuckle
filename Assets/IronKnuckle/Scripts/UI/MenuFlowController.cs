#pragma warning disable CS0649
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Commercial Mobile Portrait UI Flow Controller:
    /// - Animated Opening Splash Screen (cold boot -> smooth fade into Main Menu)
    /// - Spring-Elevated Bottom Mobile Nav Dock (+16px active tab pop, FlatCasualUI tabs)
    /// - Shared Top Resource Bar (Hero Power / Stars / Bank Cash)
    /// - Main Menu (3D Boxer Showcase + Chapter Pill + 2x2 Rarity Gear Slots + Glossy CTA)
    /// - Full-Bleed 9:16 Campaign Map (4-State Medallions + Clean Visual Badge Drawer)
    /// - 2x3 6-Card Fight Shop Grid (Unlocked + Aspirational Chapter-Locked Preview Cards)
    /// - Settings (Non-Distorting Sliders + 2-Step Confirm Reset + Credits & Licenses Modal)
    /// - Pause, Animated Loading, and 3-Second Mock Rewarded Ad.
    /// </summary>
    public class MenuFlowController : MonoBehaviour
    {
        [Header("Opening Splash Screen")]
        [SerializeField] private GameObject splashPanel;
        [SerializeField] private CanvasGroup splashCanvasGroup;
        [SerializeField] private RectTransform splashHeroRoot;
        [SerializeField] private RectTransform splashEmblemRoot;
        [SerializeField] private RectTransform splashSunburstRoot;

        [Header("Shared Mobile Chrome (Top Resource Bar & Bottom Nav Bar)")]
        [SerializeField] private GameObject topResourceBar;
        [SerializeField] private UILabel topPowerText;
        [SerializeField] private UILabel topStarsText;
        [SerializeField] private UILabel topCashText;
        [SerializeField] private GameObject bottomNavBar;
        [SerializeField] private Image[] navTabBackgrounds; // 0=Home, 1=Chapters, 2=Shop, 3=Settings
        [SerializeField] private UINavTabSpring[] navTabSprings;
        [SerializeField] private GameObject shopNotifDot;

        [Header("Root Screen Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject storePanel;
        [SerializeField] private GameObject confirmIapPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private GameObject loadingPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject mockAdPanel;

        [Header("Contextual Overlay Close Buttons")]
        [SerializeField] private GameObject shopOverlayCloseObj;
        [SerializeField] private GameObject settingsPauseBackObj;

        [Header("Home Screen Widgets")]
        [SerializeField] private UILabel menuChapterPillText;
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
        [SerializeField] private Image[] chapterPathSegments; // 4 connectors
        [SerializeField] private UILabel mapSelectedTitle;
        [SerializeField] private UILabel mapBossBadgeText;
        [SerializeField] private UILabel mapStarsBadgeText;
        [SerializeField] private UILabel mapBountyBadgeText;
        [SerializeField] private UILabel mapPowerBadgeText;
        [SerializeField] private UILabel mapLockedNoticeText;
        [SerializeField] private GameObject mapBadgesRowObj;
        [SerializeField] private Button mapFightButton;
        [SerializeField] private UILabel mapFightButtonText;

        [Header("RPG Fight Shop Widgets (2x3 6-Card Grid)")]
        [SerializeField] private UILabel shopStatHpText;
        [SerializeField] private UILabel shopStatDmgText;
        [SerializeField] private UILabel shopStatSpdText;
        [SerializeField] private UILabel shopStatCashText;
        [SerializeField] private UILabel shopEvolutionBanner;
        [SerializeField] private GameObject[] shopCardRoots;
        [SerializeField] private GameObject[] shopLockOverlays;
        [SerializeField] private UILabel[] shopLockLabels;
        [SerializeField] private Button[] shopBuyButtons;
        [SerializeField] private Image[] shopSlotFrames;
        [SerializeField] private UILabel[] shopSlotLevelBadges;
        [SerializeField] private UILabel[] shopItemTitleTexts;
        [SerializeField] private UILabel[] shopItemDescTexts;
        [SerializeField] private UILabel[] shopItemCostTexts;
        [SerializeField] private Image[] shopLevelFillBars;
        [SerializeField] private GameObject[] shopBarRoots;
        [SerializeField] private GameObject[] shopBuyCoinIcons;

        [Header("Settings Sliders & Safe Reset")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private UILabel masterValText;
        [SerializeField] private UILabel musicValText;
        [SerializeField] private UILabel sfxValText;
        [SerializeField] private Button[] difficultyButtons;
        [SerializeField] private Image[] difficultyButtonImages;
        [SerializeField] private UILabel resetSaveBtnText;

        [Header("IAP Store Widgets")]
        [SerializeField] private Button[] storeFeatButtons;
        [SerializeField] private UILabel[] storeFeatButtonTexts;
        [SerializeField] private UILabel iapConfirmTitleText;
        [SerializeField] private UILabel iapConfirmRewardText;
        [SerializeField] private UILabel iapConfirmPriceText;
        [SerializeField] private GameObject starterPromoButtonObj;
        [SerializeField] private GameObject storeHotBadgeObj;
        [SerializeField] private GameObject storeToastRoot;
        [SerializeField] private UILabel storeToastText;

        private string pendingIapId;
        private float storeToastTimer;
        private bool slidersBound;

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
        private bool resetArmed;
        private float resetArmTimer;
        private Coroutine splashRoutine;
        private float splashElapsed;
        private int currentNavTabIndex;
        private int lastNonSettingsTabIndex;

        public void Initialize(LevelDefinitionSO[] levelDefs, MetaUpgradeSO[] upgrades)
        {
            levels = levelDefs;
            metaUpgrades = upgrades;
            selectedChapterIndex = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel - 1, 0, 4);
            BindSettingsListeners();
            RefreshAllDisplays();
        }

        private void Update()
        {
            if (resetArmed)
            {
                resetArmTimer -= Time.unscaledDeltaTime;
                if (resetArmTimer <= 0f)
                {
                    resetArmed = false;
                    if (resetSaveBtnText != null) resetSaveBtnText.text = "RESET SAVE";
                }
            }

            if (storeToastTimer > 0f)
            {
                storeToastTimer -= Time.unscaledDeltaTime;
                if (storeToastTimer <= 0f && storeToastRoot != null)
                {
                    storeToastRoot.SetActive(false);
                }
            }
        }

        private void PlayThrottledSliderTick()
        {
            if (!slidersBound) return;
            SfxPlayer.PlaySliderTick();
        }

        private void BindSettingsListeners()
        {
            slidersBound = false;
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.RemoveAllListeners();
                masterSlider.value = SaveManager.Data.masterVolume;
                masterSlider.onValueChanged.AddListener(v =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                    if (masterValText != null) masterValText.text = $"{Mathf.RoundToInt(v * 100f)}%";
                    PlayThrottledSliderTick();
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
                    PlayThrottledSliderTick();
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
                    PlayThrottledSliderTick();
                });
                if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(sfxSlider.value * 100f)}%";
            }
            slidersBound = true;
        }

        public void HideAllMenus()
        {
            SetActive(splashPanel, false);
            SetActive(topResourceBar, false);
            SetActive(bottomNavBar, false);
            SetActive(mainMenuPanel, false);
            SetActive(levelSelectPanel, false);
            SetActive(shopPanel, false);
            SetActive(storePanel, false);
            SetActive(confirmIapPanel, false);
            SetActive(settingsPanel, false);
            SetActive(creditsPanel, false);
            SetActive(loadingPanel, false);
            SetActive(pausePanel, false);
            SetActive(mockAdPanel, false);
        }

        // ====================================================================
        // OPENING SPLASH SCREEN (COLD LAUNCH -> SMOOTH FADE INTO MAIN MENU)
        // ====================================================================
        public void ShowSplashThenMainMenu()
        {
            if (splashPanel == null)
            {
                ShowMainMenu();
                return;
            }
            if (splashRoutine != null) StopCoroutine(splashRoutine);
            splashRoutine = StartCoroutine(SplashSequenceRoutine());
        }

        public void SkipSplash()
        {
            // Ignore accidental taps during the initial 0.70s cinematic reveal
            if (splashRoutine != null && splashElapsed < 0.70f) return;
            if (splashRoutine != null)
            {
                StopCoroutine(splashRoutine);
                splashRoutine = null;
            }
            SetActive(splashPanel, false);
            ShowMainMenu();
        }

        private IEnumerator SplashSequenceRoutine()
        {
            HideAllMenus();
            currentNavTabIndex = 0;
            splashElapsed = 0f;
            SetActive(mainMenuPanel, true);
            ShowMenuChrome(0);
            RefreshMainMenu();

            Image heroImg = splashHeroRoot != null ? splashHeroRoot.GetComponent<Image>() : null;
            if (splashPanel == null || heroImg == null || heroImg.sprite == null)
            {
                // Safety fallback: never hang on a black splash screen if splash sprite is missing
                SetActive(splashPanel, false);
                splashRoutine = null;
                yield break;
            }

            SetActive(splashPanel, true);
            splashPanel.transform.SetAsLastSibling();
            if (splashCanvasGroup != null) splashCanvasGroup.alpha = 1f;
            heroImg.color = new Color(1f, 1f, 1f, 0.04f);
            splashHeroRoot.localScale = Vector3.one;

            // Phase 1: Smooth fade-in (0.50s, alpha 0.04 -> 1)
            const float fadeInDur = 0.50f;
            float elapsed = 0f;
            while (elapsed < fadeInDur)
            {
                if (splashPanel == null || heroImg == null) break;
                float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
                elapsed += dt;
                splashElapsed += dt;
                float t = Mathf.Clamp01(elapsed / fadeInDur);
                float ease = Mathf.Lerp(0.04f, 1f, t * t * (3f - 2f * t));

                heroImg.color = new Color(1f, 1f, 1f, ease);
                yield return null;
            }

            if (heroImg != null) heroImg.color = Color.white;

            // Phase 2: Crisp display hold (1.50s) with classy subtle slow zoom (1.00 -> 1.035)
            const float holdDur = 1.50f;
            float h = 0f;
            while (h < holdDur)
            {
                if (splashPanel == null || splashHeroRoot == null) break;
                float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
                h += dt;
                splashElapsed += dt;
                float ht = Mathf.Clamp01(h / holdDur);
                splashHeroRoot.localScale = Vector3.one * Mathf.Lerp(1.00f, 1.035f, ht);
                yield return null;
            }

            // Phase 3: Smooth cross-fade out into Main Menu (0.45s, total ~2.45s)
            const float fadeOutDur = 0.45f;
            float f = 0f;
            while (f < fadeOutDur)
            {
                if (splashPanel == null || splashHeroRoot == null) break;
                float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.001f, 0.05f);
                f += dt;
                splashElapsed += dt;
                float ft = Mathf.Clamp01(f / fadeOutDur);
                float easeOut = ft * ft * (3f - 2f * ft);
                if (splashCanvasGroup != null) splashCanvasGroup.alpha = 1f - easeOut;
                splashHeroRoot.localScale = Vector3.one * Mathf.Lerp(1.035f, 1.05f, easeOut);
                yield return null;
            }

            SetActive(splashPanel, false);
            if (splashCanvasGroup != null) splashCanvasGroup.alpha = 1f;
            splashRoutine = null;
        }

        private void PrepareDirectionalSlide(GameObject targetPanel, int targetTabIndex)
        {
            if (targetPanel == null) return;
            int dir = targetTabIndex == currentNavTabIndex ? 0 : (targetTabIndex > currentNavTabIndex ? 1 : -1);
            UIScreenTransition tr = targetPanel.GetComponent<UIScreenTransition>();
            if (tr != null)
            {
                tr.duration = 0.18f;
                tr.SetSlideDirection(dir);
            }
            currentNavTabIndex = targetTabIndex;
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
                    navTabBackgrounds[i].sprite = isActive
                        ? ProceduralUISprites.TabActiveBlue
                        : ProceduralUISprites.TabInactiveDark;
                    navTabBackgrounds[i].color = Color.white;
                    if (navTabSprings != null && i < navTabSprings.Length && navTabSprings[i] != null)
                    {
                        navTabSprings[i].SetActiveState(isActive);
                    }
                }
            }
            RefreshTopBar();
        }

        public void ToggleTopSettings()
        {
            if (settingsPanel != null && settingsPanel.activeSelf && !returnToPauseFromSettings)
            {
                // Second tap on top-right Settings gear closes Settings cleanly back to previous tab / Main Menu!
                switch (lastNonSettingsTabIndex)
                {
                    case 1: ShowLevelSelect(); break;
                    case 2: ShowShop(false); break;
                    case 3: ShowStore(); break;
                    default: ShowMainMenu(); break;
                }
                return;
            }
            ShowSettings(false);
        }

        public void ShowMainMenu()
        {
            if (mainMenuPanel != null && mainMenuPanel.activeSelf && (creditsPanel == null || !creditsPanel.activeSelf) && (confirmIapPanel == null || !confirmIapPanel.activeSelf))
            {
                RefreshMainMenu();
                return;
            }
            bool switchingTabs = currentNavTabIndex != 0;
            if (switchingTabs) SfxPlayer.Play(SfxType.TabSwitch);
            lastNonSettingsTabIndex = 0;
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            HideAllMenus();
            PrepareDirectionalSlide(mainMenuPanel, 0);
            SetActive(mainMenuPanel, true);
            ShowMenuChrome(0);
            RefreshMainMenu();
        }

        public void ShowLevelSelect()
        {
            if (levelSelectPanel != null && levelSelectPanel.activeSelf)
            {
                RefreshLevelSelect();
                return;
            }
            SfxPlayer.Play(SfxType.TabSwitch);
            lastNonSettingsTabIndex = 1;
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            selectedChapterIndex = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel - 1, 0, 4);
            HideAllMenus();
            PrepareDirectionalSlide(levelSelectPanel, 1);
            SetActive(levelSelectPanel, true);
            ShowMenuChrome(1);
            RefreshLevelSelect();
        }

        public void ShowShop(bool fromEndScreen = false)
        {
            if (!fromEndScreen && shopPanel != null && shopPanel.activeSelf)
            {
                RefreshShop();
                return;
            }
            SfxPlayer.Play(fromEndScreen ? SfxType.ModalWhoosh : SfxType.TabSwitch);
            returnToEndFromShop = fromEndScreen;
            if (!fromEndScreen)
            {
                lastNonSettingsTabIndex = 2;
                HideAllMenus();
                PrepareDirectionalSlide(shopPanel, 2);
            }
            else if (shopPanel != null)
            {
                UIScreenTransition tr = shopPanel.GetComponent<UIScreenTransition>();
                if (tr != null) tr.SetSlideDirection(0);
            }
            SetActive(shopPanel, true);
            if (shopPanel != null) shopPanel.transform.SetAsLastSibling();
            SetActive(shopOverlayCloseObj, fromEndScreen);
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
            if (!fromPause && settingsPanel != null && settingsPanel.activeSelf && (creditsPanel == null || !creditsPanel.activeSelf))
            {
                RefreshDifficultyButtons();
                return;
            }
            SfxPlayer.Play(fromPause ? SfxType.ModalWhoosh : SfxType.TabSwitch);
            returnToPauseFromSettings = fromPause;
            resetArmed = false;
            if (resetSaveBtnText != null) resetSaveBtnText.text = "RESET SAVE";

            if (!fromPause)
            {
                HideAllMenus();
                PrepareDirectionalSlide(settingsPanel, 4);
            }
            else if (settingsPanel != null)
            {
                UIScreenTransition tr = settingsPanel.GetComponent<UIScreenTransition>();
                if (tr != null) tr.SetSlideDirection(0);
            }
            SetActive(settingsPanel, true);
            if (settingsPanel != null) settingsPanel.transform.SetAsLastSibling();
            SetActive(settingsPauseBackObj, fromPause);
            if (!fromPause) ShowMenuChrome(4);
            BindSettingsListeners();
            RefreshDifficultyButtons();
        }

        public void SetDifficulty(int diff)
        {
            SfxPlayer.Play(SfxType.Toggle);
            SaveManager.SetDifficulty(diff);
            RefreshDifficultyButtons();
        }

        private void RefreshDifficultyButtons()
        {
            if (difficultyButtonImages == null) return;
            int cur = Mathf.Clamp(SaveManager.Data.difficulty, 0, 2);
            for (int i = 0; i < difficultyButtonImages.Length; i++)
            {
                if (difficultyButtonImages[i] == null) continue;
                bool active = (i == cur);
                difficultyButtonImages[i].sprite = ProceduralUISprites.GetRectButton(active ? UIButtonStyle.Green : UIButtonStyle.Slate);
                difficultyButtonImages[i].color = active ? Color.white : new Color(0.28f, 0.33f, 0.41f, 1f);
                UIButtonJuice juice = difficultyButtonImages[i].GetComponent<UIButtonJuice>();
                if (juice != null) juice.scaleMultiplier = active ? 1.06f : 0.96f;
                else difficultyButtonImages[i].transform.localScale = Vector3.one * (active ? 1.06f : 0.96f);
            }
        }

        public void ShowStore()
        {
            if (storePanel != null && storePanel.activeSelf && (confirmIapPanel == null || !confirmIapPanel.activeSelf))
            {
                RefreshStore();
                return;
            }
            SfxPlayer.Play(SfxType.TabSwitch);
            lastNonSettingsTabIndex = 3;
            returnToPauseFromSettings = false;
            returnToEndFromShop = false;
            HideAllMenus();
            PrepareDirectionalSlide(storePanel, 3);
            SetActive(storePanel, true);
            ShowMenuChrome(3);
            RefreshStore();
        }

        public void RefreshStore()
        {
            bool starterOwned = SaveManager.Data.starterPackPurchased;
            bool vipOwned = SaveManager.Data.vipAdsRemoved;

            if (storeFeatButtons != null && storeFeatButtons.Length >= 2)
            {
                if (storeFeatButtons[0] != null)
                {
                    storeFeatButtons[0].interactable = !starterOwned;
                    Image img0 = storeFeatButtons[0].GetComponent<Image>();
                    if (img0 != null) img0.color = starterOwned ? new Color(0.32f, 0.42f, 0.48f, 0.90f) : new Color(0.92f, 0.64f, 0.12f, 1f);
                }
                if (storeFeatButtonTexts != null && storeFeatButtonTexts.Length >= 2 && storeFeatButtonTexts[0] != null)
                    storeFeatButtonTexts[0].text = starterOwned ? "OWNED" : "$1.99";

                if (storeFeatButtons[1] != null)
                {
                    storeFeatButtons[1].interactable = !vipOwned;
                    Image img1 = storeFeatButtons[1].GetComponent<Image>();
                    if (img1 != null) img1.color = vipOwned ? new Color(0.32f, 0.42f, 0.48f, 0.90f) : new Color(0.92f, 0.64f, 0.12f, 1f);
                }
                if (storeFeatButtonTexts != null && storeFeatButtonTexts.Length >= 2 && storeFeatButtonTexts[1] != null)
                    storeFeatButtonTexts[1].text = vipOwned ? "OWNED" : "$4.99";
            }

            if (starterPromoButtonObj != null)
            {
                starterPromoButtonObj.SetActive(!starterOwned);
            }
            if (storeHotBadgeObj != null)
            {
                storeHotBadgeObj.SetActive(!starterOwned || !vipOwned);
            }
        }

        public void ShowStoreToast(string message)
        {
            if (storeToastRoot == null || storeToastText == null) return;
            storeToastText.text = message;
            storeToastRoot.SetActive(false);
            storeToastRoot.SetActive(true);
            storeToastRoot.transform.SetAsLastSibling();
            storeToastTimer = 2.4f;
        }

        public void OpenIapConfirm(string iapId)
        {
            if (iapId == "starter_pack" && SaveManager.Data.starterPackPurchased)
            {
                SfxPlayer.Play(SfxType.Blocked);
                return;
            }
            if (iapId == "vip_remove_ads" && SaveManager.Data.vipAdsRemoved)
            {
                SfxPlayer.Play(SfxType.Blocked);
                return;
            }

            SfxPlayer.Play(SfxType.ModalWhoosh);
            pendingIapId = iapId;
            GetIapInfo(iapId, out string title, out string reward, out string price);

            if (iapConfirmTitleText != null) iapConfirmTitleText.text = title;
            if (iapConfirmRewardText != null) iapConfirmRewardText.text = reward;
            if (iapConfirmPriceText != null) iapConfirmPriceText.text = price;

            SetActive(confirmIapPanel, true);
            if (confirmIapPanel != null) confirmIapPanel.transform.SetAsLastSibling();
        }

        public void CancelIapPurchase()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            pendingIapId = null;
            SetActive(confirmIapPanel, false);
        }

        public void ConfirmIapPurchase()
        {
            if (string.IsNullOrEmpty(pendingIapId)) return;
            string id = pendingIapId;
            pendingIapId = null;
            SetActive(confirmIapPanel, false);

            string toastMsg = "PURCHASE COMPLETE!";
            switch (id)
            {
                case "starter_pack":
                    if (!SaveManager.Data.starterPackPurchased)
                    {
                        SaveManager.Data.starterPackPurchased = true;
                        SaveManager.AddBankCash(1000);
                        int curGlove = SaveManager.GetUpgradeLevel(MetaUpgradeType.PunchPower);
                        SaveManager.Data.upgradeLevels[(int)MetaUpgradeType.PunchPower] = Mathf.Min(5, curGlove + 2);
                        SaveManager.Save();
                        toastMsg = "STARTER PACK! +$1,000 & +2 GLOVE LV!";
                    }
                    break;
                case "vip_remove_ads":
                    SaveManager.Data.vipAdsRemoved = true;
                    SaveManager.Save();
                    toastMsg = "VIP UNLOCKED! NO ADS + 2x VICTORY CASH!";
                    break;
                case "cash_handful":
                    SaveManager.AddBankCash(250);
                    toastMsg = "PURCHASED! +$250 CASH!";
                    break;
                case "cash_lootbag":
                    SaveManager.AddBankCash(750);
                    toastMsg = "PURCHASED! +$750 CASH!";
                    break;
                case "cash_vault":
                    SaveManager.AddBankCash(2000);
                    toastMsg = "PURCHASED! +$2,000 CASH!";
                    break;
                case "cash_kingpin":
                    SaveManager.AddBankCash(5500);
                    toastMsg = "KINGPIN STASH! +$5,500 CASH!";
                    break;
            }

            SfxPlayer.Play(SfxType.IapPurchase);
            RefreshStore();
            RefreshTopBar();
            RefreshMainMenu();
            RefreshShop();
            ShowStoreToast(toastMsg);

            if (topCashText != null && topCashText.transform.parent != null)
            {
                UIModalPopIn pop = topCashText.transform.parent.GetComponent<UIModalPopIn>();
                if (pop == null) pop = topCashText.transform.parent.gameObject.AddComponent<UIModalPopIn>();
                pop.enabled = false;
                pop.enabled = true;
            }
            Level1Bootstrap boot = FindFirstObjectByType<Level1Bootstrap>();
            if (boot != null) boot.RefreshShowcaseEvolution();
        }

        private static void GetIapInfo(string id, out string title, out string reward, out string price)
        {
            switch (id)
            {
                case "starter_pack": title = "STARTER PACK"; reward = "+$1,000 Cash + 2 Glove Lv"; price = "$1.99"; break;
                case "vip_remove_ads": title = "REMOVE ADS VIP"; reward = "No Ads + 2x Victory Cash"; price = "$4.99"; break;
                case "cash_handful": title = "HANDFUL OF CASH"; reward = "+$250 Cash"; price = "$0.99"; break;
                case "cash_lootbag": title = "LOOT BAG"; reward = "+$750 Cash (+20% Bonus)"; price = "$2.99"; break;
                case "cash_vault": title = "VAULT STASH"; reward = "+$2,000 Cash (BEST VALUE!)"; price = "$4.99"; break;
                case "cash_kingpin": title = "KINGPIN STASH"; reward = "+$5,500 Cash (+80% MEGA!)"; price = "$9.99"; break;
                default: title = "BUNDLE"; reward = "+$250 Cash"; price = "$0.99"; break;
            }
        }

        public void CloseSettings()
        {
            SfxPlayer.Play(SfxType.ButtonClick);
            SetActive(creditsPanel, false);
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

        public void ShowCredits(bool show)
        {
            SfxPlayer.Play(show ? SfxType.ModalWhoosh : SfxType.ButtonClick);
            SetActive(creditsPanel, show);
            if (show && creditsPanel != null) creditsPanel.transform.SetAsLastSibling();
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
            if (show) SfxPlayer.Play(SfxType.ModalWhoosh);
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
            if (level >= 5) return new Color(0.98f, 0.80f, 0.14f); // Legendary Gold
            if (level >= 3) return new Color(0.66f, 0.34f, 0.97f); // Epic Purple
            if (level >= 1) return new Color(0.22f, 0.74f, 0.98f); // Rare Sky Cyan
            return new Color(0.68f, 0.76f, 0.88f);                 // Clean Neutral Steel
        }

        public void RefreshMainMenu()
        {
            RefreshTopBar();
            if (starterPromoButtonObj != null)
            {
                starterPromoButtonObj.SetActive(!SaveManager.Data.starterPackPurchased);
            }
            if (storeHotBadgeObj != null)
            {
                storeHotBadgeObj.SetActive(!SaveManager.Data.starterPackPurchased || !SaveManager.Data.vipAdsRemoved);
            }
            int highest = Mathf.Clamp(SaveManager.Data.highestUnlockedLevel, 1, 5);
            if (menuEvolutionText != null) menuEvolutionText.text = SaveManager.GetBoxerEvolutionTitle();
            if (playButtonLabel != null) playButtonLabel.text = $"FIGHT  CH {highest}";
            if (menuChapterPillText != null && levels != null && highest - 1 < levels.Length && levels[highest - 1] != null)
            {
                menuChapterPillText.text = $"CH {highest}  ·  {levels[highest - 1].chapterName.ToUpper()}";
            }

            MetaUpgradeType[] slotTypes = new MetaUpgradeType[]
            {
                MetaUpgradeType.PunchPower, MetaUpgradeType.MaxHealth,
                MetaUpgradeType.MoveSpeed, MetaUpgradeType.CashMagnet
            };

            for (int i = 0; i < 4; i++)
            {
                bool slotUnlocked = (i < 3) || (highest >= 2);
                int lv = SaveManager.GetUpgradeLevel(slotTypes[i]);
                if (homeGearSlotFrames != null && i < homeGearSlotFrames.Length && homeGearSlotFrames[i] != null)
                {
                    homeGearSlotFrames[i].color = slotUnlocked ? GetRarityColor(lv) : new Color(0.36f, 0.42f, 0.54f);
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

            if (chapterPathSegments != null)
            {
                for (int s = 0; s < chapterPathSegments.Length; s++)
                {
                    if (chapterPathSegments[s] == null) continue;
                    bool pathUnlocked = (s + 2) <= unlockedUpTo;
                    chapterPathSegments[s].color = pathUnlocked
                        ? new Color(1f, 0.84f, 0.22f, 0.96f)
                        : new Color(0.40f, 0.46f, 0.58f, 0.72f);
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
                    if (!unlocked)
                    {
                        // Clean neutral slate round medallion so our centered metallic LockBadge shines cleanly (zero double-lock!)
                        chapterNodeMedallions[i].sprite = ProceduralUISprites.GetRoundButton(UIButtonStyle.Slate);
                        chapterNodeMedallions[i].color = new Color(0.36f, 0.42f, 0.54f, 1f);
                    }
                    else if (lvlNum < unlockedUpTo)
                    {
                        chapterNodeMedallions[i].sprite = ProceduralUISprites.GetRoundButton(UIButtonStyle.Gold);
                        chapterNodeMedallions[i].color = Color.white;
                    }
                    else
                    {
                        chapterNodeMedallions[i].sprite = ProceduralUISprites.GetRoundButton(UIButtonStyle.Green);
                        chapterNodeMedallions[i].color = Color.white;
                    }
                }

                if (chapterNodeSelectionRings != null && i < chapterNodeSelectionRings.Length && chapterNodeSelectionRings[i] != null)
                {
                    chapterNodeSelectionRings[i].gameObject.SetActive(isSelected);
                    chapterNodeSelectionRings[i].color = unlocked
                        ? new Color(1f, 0.86f, 0.18f, 1f)
                        : new Color(0.95f, 0.34f, 0.38f, 0.92f);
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
                            chapterNodeStars[sIdx].sprite = earned
                                ? ProceduralUISprites.StarFullGlossy
                                : ProceduralUISprites.StarEmptyGlossy;
                            chapterNodeStars[sIdx].color = unlocked ? Color.white : new Color(0.75f, 0.80f, 0.90f, 0.72f);
                        }
                    }
                }

                if (chapterButtons[i] != null)
                {
                    chapterButtons[i].interactable = true;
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

            // Update bottom Selected Chapter Drawer with clean Visual Pill Badges (ZERO dev-speak!)
            int selIdx = Mathf.Clamp(selectedChapterIndex, 0, levels.Length - 1);
            LevelDefinitionSO selDef = levels[selIdx];
            bool selUnlocked = selDef.levelNumber <= unlockedUpTo;
            int selStars = SaveManager.GetBestStars(selDef.levelNumber);

            if (mapSelectedTitle != null)
            {
                mapSelectedTitle.text = $"CH {selDef.levelNumber} · {selDef.chapterName.ToUpper()}";
            }
            SetActive(mapBadgesRowObj, selUnlocked);
            if (mapLockedNoticeText != null)
            {
                mapLockedNoticeText.gameObject.SetActive(!selUnlocked);
                if (!selUnlocked)
                    mapLockedNoticeText.text = $"Clear Chapter {selDef.levelNumber - 1} to unlock {selDef.chapterName}!";
            }
            if (selUnlocked)
            {
                if (mapBossBadgeText != null) mapBossBadgeText.text = selDef.bossName.ToUpper();
                if (mapStarsBadgeText != null) mapStarsBadgeText.text = $"{selStars} / 3";
                if (mapBountyBadgeText != null) mapBountyBadgeText.text = $"+${selDef.clearBonusCash}";
                if (mapPowerBadgeText != null) mapPowerBadgeText.text = $"PWR {100 + selDef.recommendedPowerLevel * 45}";
            }

            if (mapFightButton != null)
            {
                mapFightButton.interactable = selUnlocked;
                Image btnImg = mapFightButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.sprite = ProceduralUISprites.GetRectButton(selUnlocked ? UIButtonStyle.Green : UIButtonStyle.Slate);
                    btnImg.color = Color.white;
                }
                mapFightButton.onClick.RemoveAllListeners();
                int targetLv = selDef.levelNumber;
                mapFightButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.FightStart);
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
                string nextEvo = pLv < 2 ? "  ·  NEXT EVO AT LV 2" : (pLv < 4 ? "  ·  GOLD EVO AT LV 4" : "  ·  MAX CHAMPION!");
                shopEvolutionBanner.text = SaveManager.GetBoxerEvolutionTitle() + nextEvo;
            }

            if (metaUpgrades == null || shopBuyButtons == null) return;
            int highestUnlocked = SaveManager.Data.highestUnlockedLevel;

            // Show ALL 6 cards in the 2x3 grid — unlocked interactive on top, locked chapter previews below!
            for (int i = 0; i < shopBuyButtons.Length && i < metaUpgrades.Length; i++)
            {
                MetaUpgradeSO up = metaUpgrades[i];
                bool isUnlocked = highestUnlocked >= up.requiredUnlockedLevel;
                int lv = SaveManager.GetUpgradeLevel(up.type);
                bool isMax = lv >= up.maxLevel;
                int cost = up.CostAt(lv);
                bool canAfford = isUnlocked && !isMax && SaveManager.Data.totalCash >= cost;

                if (shopCardRoots != null && i < shopCardRoots.Length && shopCardRoots[i] != null)
                {
                    shopCardRoots[i].SetActive(true);
                }

                if (shopLockOverlays != null && i < shopLockOverlays.Length && shopLockOverlays[i] != null)
                {
                    shopLockOverlays[i].SetActive(!isUnlocked);
                }
                if (shopLockLabels != null && i < shopLockLabels.Length && shopLockLabels[i] != null)
                {
                    shopLockLabels[i].text = $"UNLOCKS CH {up.requiredUnlockedLevel}";
                }

                if (shopSlotFrames != null && i < shopSlotFrames.Length && shopSlotFrames[i] != null)
                {
                    shopSlotFrames[i].color = isUnlocked ? GetRarityColor(lv) : new Color(0.36f, 0.40f, 0.50f);
                }
                if (shopSlotLevelBadges != null && i < shopSlotLevelBadges.Length && shopSlotLevelBadges[i] != null)
                {
                    shopSlotLevelBadges[i].text = isUnlocked ? $"LV {lv}/{up.maxLevel}" : "LOCKED";
                }
                if (shopItemTitleTexts != null && i < shopItemTitleTexts.Length && shopItemTitleTexts[i] != null)
                {
                    shopItemTitleTexts[i].text = up.upgradeName.ToUpper();
                }
                if (shopItemDescTexts != null && i < shopItemDescTexts.Length && shopItemDescTexts[i] != null)
                {
                    string curBonus = up.FormatBonus(lv);
                    string nextBonus = isMax ? "MAXED" : up.FormatBonus(lv + 1);
                    shopItemDescTexts[i].text = isUnlocked ? $"{curBonus}  →  {nextBonus}" : up.description;
                    shopItemDescTexts[i].color = isUnlocked ? new Color(0.38f, 0.96f, 0.58f) : new Color(0.76f, 0.82f, 0.94f);
                }
                if (shopBarRoots != null && i < shopBarRoots.Length && shopBarRoots[i] != null)
                {
                    shopBarRoots[i].SetActive(isUnlocked);
                }
                if (shopBuyCoinIcons != null && i < shopBuyCoinIcons.Length && shopBuyCoinIcons[i] != null)
                {
                    shopBuyCoinIcons[i].SetActive(isUnlocked && !isMax);
                }
                if (shopLevelFillBars != null && i < shopLevelFillBars.Length && shopLevelFillBars[i] != null)
                {
                    shopLevelFillBars[i].fillAmount = isUnlocked ? ((float)lv / Mathf.Max(1, up.maxLevel)) : 0f;
                    shopLevelFillBars[i].color = canAfford ? new Color(0.26f, 0.94f, 0.48f) : GetRarityColor(lv);
                }
                if (shopItemCostTexts != null && i < shopItemCostTexts.Length && shopItemCostTexts[i] != null)
                {
                    if (!isUnlocked)
                    {
                        shopItemCostTexts[i].text = $"CH {up.requiredUnlockedLevel}";
                        shopItemCostTexts[i].color = new Color(0.84f, 0.88f, 0.96f);
                    }
                    else if (isMax)
                    {
                        shopItemCostTexts[i].text = "MAX";
                        shopItemCostTexts[i].color = Color.white;
                    }
                    else
                    {
                        shopItemCostTexts[i].text = $"${cost}";
                        shopItemCostTexts[i].color = canAfford ? Color.white : new Color(1f, 0.56f, 0.58f);
                    }
                }
                if (shopBuyButtons[i] != null)
                {
                    shopBuyButtons[i].interactable = canAfford;
                    Image btnImg = shopBuyButtons[i].GetComponent<Image>();
                    if (btnImg != null)
                    {
                        UIButtonStyle st = !isUnlocked ? UIButtonStyle.Slate
                            : (isMax ? UIButtonStyle.Gold : (canAfford ? UIButtonStyle.Green : UIButtonStyle.Slate));
                        btnImg.sprite = ProceduralUISprites.GetRectButton(st);
                        btnImg.color = Color.white;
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
            if (!resetArmed)
            {
                resetArmed = true;
                resetArmTimer = 4.0f;
                SfxPlayer.Play(SfxType.ButtonClick);
                if (resetSaveBtnText != null) resetSaveBtnText.text = "TAP TO CONFIRM!";
                return;
            }

            resetArmed = false;
            if (resetSaveBtnText != null) resetSaveBtnText.text = "RESET SAVE";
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
