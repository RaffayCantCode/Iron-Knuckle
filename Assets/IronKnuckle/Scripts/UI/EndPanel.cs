#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// End-of-run Victory / Defeat overlay with 3-Star breakdown (from A2 Level 1 table)
    /// and an immediate in-Play-mode RESTART button (Mechanic Card 8).
    /// Self-binds UI references at runtime so it is immune to scene reloads.
    /// </summary>
    public class EndPanel : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Image headerBanner;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text starsText;
        [SerializeField] private Button restartButton;

        private void Awake()
        {
            EnsureBindings();
            if (rootPanel != null && Application.isPlaying && (GameManager.Instance == null || (GameManager.Instance.State != GameState.Won && GameManager.Instance.State != GameState.Failed)))
            {
                rootPanel.SetActive(false);
            }
        }

        private void EnsureBindings()
        {
            if (rootPanel == null) rootPanel = gameObject;

            Transform box = rootPanel.transform.Find("DialogBox");
            if (box != null)
            {
                Image boxImg = box.GetComponent<Image>();
                if (boxImg != null)
                {
                    boxImg.sprite = ProceduralUISprites.RoundedCard;
                    boxImg.type = Image.Type.Sliced;
                }

                if (headerBanner == null)
                {
                    Transform hb = box.Find("HeaderBanner");
                    if (hb != null)
                    {
                        headerBanner = hb.GetComponent<Image>();
                        Transform tt = hb.Find("TitleText");
                        if (tt != null) titleText = tt.GetComponent<Text>();
                    }
                }
                if (subtitleText == null)
                {
                    Transform st = box.Find("SubtitleText");
                    if (st != null) subtitleText = st.GetComponent<Text>();
                }
                if (statsText == null)
                {
                    Transform st = box.Find("StatsText");
                    if (st != null) statsText = st.GetComponent<Text>();
                }
                if (starsText == null)
                {
                    Transform st = box.Find("StarsText");
                    if (st != null) starsText = st.GetComponent<Text>();
                }
                if (restartButton == null)
                {
                    Transform rb = box.Find("Btn_Restart");
                    if (rb != null)
                    {
                        restartButton = rb.GetComponent<Button>();
                        Image rbImg = rb.GetComponent<Image>();
                        if (rbImg != null)
                        {
                            rbImg.sprite = ProceduralUISprites.RoundedButton;
                            rbImg.type = Image.Type.Sliced;
                        }
                    }
                }
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance != null) GameManager.Instance.Restart();
                });
            }
        }

        public void Show(RunResult result, float targetTime, float targetHpPct, int targetInterrupts)
        {
            EnsureBindings();
            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
                rootPanel.transform.SetAsLastSibling();
            }

            if (headerBanner != null)
            {
                headerBanner.color = result.won ? new Color(0.16f, 0.72f, 0.32f) : new Color(0.78f, 0.18f, 0.18f);
            }

            if (titleText != null)
            {
                titleText.text = result.won ? "DEBT COLLECTED - VICTORY!" : "KNOCKED OUT - DEFEAT";
            }

            if (subtitleText != null)
            {
                subtitleText.text = result.won
                    ? "Level 1: Back Alley Cleared & Mini-Boss 'Knuckles' Defeated!"
                    : "Tip: Use JAB [1] during red flashes to interrupt, and UPPERCUT [3] to break blue guards!";
            }

            if (statsText != null)
            {
                statsText.text =
                    $"TIME: {result.time:0.0}s\n" +
                    $"THUGS DEFEATED: {result.kills}\n" +
                    $"CASH LOOTED: ${result.cash}\n" +
                    $"REMAINING HP: {Mathf.RoundToInt(result.healthPercent * 100f)}%\n" +
                    $"JAB INTERRUPTS: {result.interrupts}";
            }

            if (starsText != null)
            {
                string s1 = result.starTime ? "[STAR]" : "[   ]";
                string s2 = result.starHealth ? "[STAR]" : "[   ]";
                string s3 = result.starInterrupts ? "[STAR]" : "[   ]";
                starsText.text =
                    $"3-STAR GOALS ({result.StarCount} / 3):\n" +
                    $"{s1} Finish under {targetTime:0}s\n" +
                    $"{s2} Keep above {Mathf.RoundToInt(targetHpPct * 100f)}% HP\n" +
                    $"{s3} Interrupt {targetInterrupts}+ enemy swings with Jab Lock";
            }
        }
    }
}
