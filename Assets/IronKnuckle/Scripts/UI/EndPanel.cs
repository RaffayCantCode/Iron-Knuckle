#pragma warning disable CS0649
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Mobile Portrait End-of-Run Victory / Defeat overlay using TextMeshProUGUI (Assignment 4):
    /// Shows Cash earned + Clear Bonus + Bank Total, 3-Star Goals, Optional 3-second Mock
    /// Rewarded Ad for 2x Cash, Checkpoint Respawn (if defeated after a checkpoint),
    /// Next Chapter, Fight Shop, Retry, and Main Menu buttons.
    /// </summary>
    public class EndPanel : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private GameObject victorySunburstObj;
        [SerializeField] private Image headerBanner;
        [SerializeField] private UILabel titleText;
        [SerializeField] private UILabel subtitleText;
        [SerializeField] private UILabel statsText;
        [SerializeField] private UILabel starsText;
        [SerializeField] private Image[] bigStarImages;
        [SerializeField] private Image[] goalCheckIcons;
        [SerializeField] private UILabel[] goalLabels;

        [SerializeField] private Button watchAdButton;
        [SerializeField] private UILabel watchAdButtonText;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private UILabel checkpointButtonText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private UILabel retryButtonText;
        [SerializeField] private Button menuButton;

        private RunResult lastResult;

        private void Awake()
        {
            if (rootPanel == null) rootPanel = gameObject;
            BindButtons();
            if (Application.isPlaying && (GameManager.Instance == null || (GameManager.Instance.State != GameState.Won && GameManager.Instance.State != GameState.Failed)))
            {
                rootPanel.SetActive(false);
            }
        }

        public void BindButtons()
        {
            if (watchAdButton != null)
            {
                watchAdButton.onClick.RemoveAllListeners();
                watchAdButton.onClick.AddListener(OnWatchAdClicked);
            }
            if (checkpointButton != null)
            {
                checkpointButton.onClick.RemoveAllListeners();
                checkpointButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null) GameManager.Instance.RespawnAtCheckpoint();
                });
            }
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.FightStart);
                    if (GameManager.Instance != null) GameManager.Instance.NextLevel();
                });
            }
            if (shopButton != null)
            {
                shopButton.onClick.RemoveAllListeners();
                shopButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.ButtonClick);
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.OpenUpgradesFromEnd();
                    }
                });
            }
            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.ButtonClick);
                    if (GameManager.Instance != null) GameManager.Instance.Restart();
                });
            }
            if (menuButton != null)
            {
                menuButton.onClick.RemoveAllListeners();
                menuButton.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.ButtonClick);
                    if (GameManager.Instance != null) GameManager.Instance.EnterMainMenu();
                });
            }
        }

        public void Show(RunResult result, float targetTime, float targetHpPct, int targetInterrupts)
        {
            lastResult = result;
            BindButtons();
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
                rootPanel.transform.SetAsLastSibling();
            }

            if (victorySunburstObj != null)
            {
                victorySunburstObj.SetActive(result.won);
            }

            if (headerBanner != null)
            {
                headerBanner.sprite = ProceduralUISprites.RibbonBlue;
                headerBanner.color = result.won ? new Color(1f, 0.78f, 0.22f, 1f) : new Color(0.95f, 0.45f, 0.48f);
            }

            if (titleText != null)
            {
                titleText.text = result.won ? $"CHAPTER {result.levelNumber} CLEARED!" : "KNOCKED DOWN!";
            }

            if (subtitleText != null)
            {
                if (result.won)
                {
                    string unlockCallout = result.levelNumber == 1 ? " NEW SHOP UPGRADE: DEBT MAGNET!"
                        : (result.levelNumber == 2 ? " NEW SHOP UPGRADE: KNOCKOUT CRIT (2x)!"
                            : (result.levelNumber == 3 ? " NEW SHOP UPGRADE: VAMPIRE KNUCKLES!" : ""));
                    subtitleText.text = $"{result.chapterName} conquered!{unlockCallout}";
                }
                else
                {
                    subtitleText.text = "Your Cash was banked! Upgrade in the Fight Shop and strike back!";
                }
            }

            RefreshStatsText(result, false, 0);

            // Illustrated 3-Star Medallions + Clean Icon Goal Rows (zero ASCII placeholders!)
            bool[] goalMet = new bool[] { result.starTime, result.starHealth, result.starInterrupts };
            string[] goalTexts = new string[]
            {
                $"Clear under {targetTime:0}s",
                $"Finish above {Mathf.RoundToInt(targetHpPct * 100f)}% HP",
                $"Land {targetInterrupts}+ Jab Interrupts"
            };

            if (goalCheckIcons != null && goalLabels != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (i < goalCheckIcons.Length && goalCheckIcons[i] != null)
                    {
                        goalCheckIcons[i].sprite = ProceduralUISprites.GetIcon(goalMet[i] ? MobileIconType.StarFilled : MobileIconType.StarEmpty);
                        goalCheckIcons[i].color = Color.white;
                    }
                    if (i < goalLabels.Length && goalLabels[i] != null)
                    {
                        goalLabels[i].text = goalTexts[i];
                        goalLabels[i].color = goalMet[i] ? new Color(1f, 0.92f, 0.34f) : new Color(0.74f, 0.82f, 0.94f);
                    }
                }
            }
            if (starsText != null)
            {
                starsText.text = $"3-STAR GOALS  ({result.StarCount} / 3)";
            }

            StopAllCoroutines();
            if (bigStarImages != null && bigStarImages.Length >= 3)
            {
                StartCoroutine(AnimateStarsRoutine(result.StarCount));
            }

            if (watchAdButton != null)
            {
                bool canAd = GameManager.Instance != null && !GameManager.Instance.AdRewardClaimedForRun;
                watchAdButton.gameObject.SetActive(true);
                watchAdButton.interactable = canAd;
                if (watchAdButtonText != null)
                {
                    int bonusPreview = Mathf.Max(25, result.totalEarned);
                    watchAdButtonText.text = canAd ? $"WATCH AD (3s)  FOR 2x CASH (+${bonusPreview})" : "2x CASH REWARD CLAIMED!";
                }
            }

            if (checkpointButton != null)
            {
                bool showCp = !result.won && result.hasCheckpoint;
                bool canCp = showCp && result.checkpointRespawnsRemaining > 0;
                checkpointButton.gameObject.SetActive(showCp);
                checkpointButton.interactable = canCp;
                Image cpImg = checkpointButton.GetComponent<Image>();
                if (cpImg != null)
                {
                    cpImg.color = canCp ? Color.white : new Color(0.36f, 0.40f, 0.48f, 0.85f);
                }
                if (checkpointButtonText != null)
                {
                    checkpointButtonText.text = canCp
                        ? $"CHECKPOINT ({result.checkpointRespawnsRemaining} LEFT)"
                        : "NO CHECKPOINTS LEFT";
                }
            }

            if (retryButtonText != null)
            {
                retryButtonText.text = result.won ? "REPLAY" : "RESTART LEVEL";
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(result.won && result.levelNumber < 5);
            }
        }

        private void RefreshStatsText(RunResult result, bool adClaimed, int bonusCash)
        {
            if (statsText == null) return;
            string bonusLine = result.clearBonus > 0 ? $"CLEAR BOUNTY: +${result.clearBonus}\n" : "";
            string streakLine = result.streakMultiplier > 1.01f ? $"STREAK BOUNTY: x{result.streakMultiplier:0.00}!\n" : "";
            string vipLine = result.won && SaveManager.Data.vipAdsRemoved ? "VIP 2x VICTORY CASH APPLIED!\n" : "";
            string adLine = adClaimed ? $"2x AD BONUS: +${bonusCash}\n" : "";
            statsText.text =
                $"TIME: {result.time:0.0}s   |   KOs: {result.kills}   |   MAX COMBO: {result.maxCombo}x\n" +
                $"LOOT CASH: +${result.runCash}   |   INTERRUPTS: {result.interrupts}\n" +
                bonusLine + streakLine + vipLine + adLine +
                $"TOTAL BANKED: +${result.totalEarned + bonusCash}";
        }

        private void OnWatchAdClicked()
        {
            if (GameManager.Instance == null || GameManager.Instance.MenuFlow == null) return;
            if (GameManager.Instance.AdRewardClaimedForRun) return;

            SfxPlayer.Play(SfxType.ButtonClick);
            GameManager.Instance.MenuFlow.ShowMockRewardedAd(() =>
            {
                int bonus = GameManager.Instance.ClaimDoubleCashAdReward();
                RefreshStatsText(lastResult, true, bonus);
                if (watchAdButton != null) watchAdButton.interactable = false;
                if (watchAdButtonText != null) watchAdButtonText.text = $"2x REWARD CLAIMED! (+${bonus})";
            });
        }

        private IEnumerator AnimateStarsRoutine(int earnedCount)
        {
            for (int i = 0; i < bigStarImages.Length; i++)
            {
                if (bigStarImages[i] == null) continue;
                bigStarImages[i].sprite = ProceduralUISprites.GetIcon(MobileIconType.StarEmpty);
                bigStarImages[i].transform.localScale = Vector3.one;
            }

            yield return new WaitForSecondsRealtime(0.22f);

            for (int i = 0; i < Mathf.Min(earnedCount, bigStarImages.Length); i++)
            {
                Image star = bigStarImages[i];
                if (star == null) continue;
                star.sprite = ProceduralUISprites.GetIcon(MobileIconType.StarFilled);
                SfxPlayer.Play(SfxType.UpgradeChosen);

                float t = 0f;
                while (t < 0.24f)
                {
                    t += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(t / 0.24f);
                    float s = u < 0.6f ? Mathf.Lerp(0.4f, 1.28f, u / 0.6f) : Mathf.Lerp(1.28f, 1.0f, (u - 0.6f) / 0.4f);
                    star.transform.localScale = Vector3.one * s;
                    yield return null;
                }
                star.transform.localScale = Vector3.one;
                yield return new WaitForSecondsRealtime(0.10f);
            }
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }
    }
}
