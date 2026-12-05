#pragma warning disable CS0649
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
        [SerializeField] private Image headerBanner;
        [SerializeField] private UILabel titleText;
        [SerializeField] private UILabel subtitleText;
        [SerializeField] private UILabel statsText;
        [SerializeField] private UILabel starsText;

        [SerializeField] private Button watchAdButton;
        [SerializeField] private UILabel watchAdButtonText;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button retryButton;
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
                    SfxPlayer.Play(SfxType.ButtonClick);
                    if (GameManager.Instance != null) GameManager.Instance.NextLevel();
                });
            }
            if (shopButton != null)
            {
                shopButton.onClick.RemoveAllListeners();
                shopButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null && GameManager.Instance.MenuFlow != null)
                    {
                        GameManager.Instance.MenuFlow.ShowShop(true);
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

            if (headerBanner != null)
            {
                headerBanner.color = result.won ? new Color(0.14f, 0.74f, 0.34f) : new Color(0.80f, 0.18f, 0.18f);
            }

            if (titleText != null)
            {
                titleText.text = result.won ? $"CHAPTER {result.levelNumber} CLEARED!" : "KNOCKED OUT!";
            }

            if (subtitleText != null)
            {
                subtitleText.text = result.won
                    ? $"{result.chapterName} conquered! Spend your Cash in the Fight Shop before the next turf!"
                    : "Your looted Cash was banked! Upgrade your Gloves or HP in the Fight Shop and come back stronger!";
            }

            RefreshStatsText(result, false, 0);

            if (starsText != null)
            {
                string s1 = result.starTime ? "[*]" : "[ ]";
                string s2 = result.starHealth ? "[*]" : "[ ]";
                string s3 = result.starInterrupts ? "[*]" : "[ ]";
                starsText.text =
                    $"3-STAR GOALS ({result.StarCount} / 3)\n" +
                    $"{s1} Clear under {targetTime:0}s\n" +
                    $"{s2} Keep above {Mathf.RoundToInt(targetHpPct * 100f)}% HP\n" +
                    $"{s3} Land {targetInterrupts}+ Jab Interrupts";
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
                checkpointButton.gameObject.SetActive(!result.won && result.hasCheckpoint);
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
            string adLine = adClaimed ? $"2x AD BONUS: +${bonusCash}\n" : "";
            statsText.text =
                $"TIME: {result.time:0.0}s   |   KILLS: {result.kills}\n" +
                $"RUN LOOT: +${result.runCash}\n" +
                bonusLine + adLine +
                $"BANK TOTAL: ${SaveManager.Data.totalCash}   |   SCORE: {result.score}";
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

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }
    }
}
