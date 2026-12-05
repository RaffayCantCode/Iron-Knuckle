#pragma warning disable CS0649
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Mobile Portrait In-Run Kill-Milestone Upgrade popup (Mechanic Card 7) using TextMeshProUGUI.
    /// Pauses gameplay every 4 kills and lets the player pick 1 of 3 vertical stacked boxing perks.
    /// </summary>
    public class UpgradePanel : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardHeaders;
        [SerializeField] private UILabel[] cardTitles;
        [SerializeField] private UILabel[] cardDescriptions;
        [SerializeField] private UILabel[] cardLevelLabels;

        private UpgradeSO[] currentOptions;
        private GameManager manager;
        private float popInTimer;

        private void Awake()
        {
            if (rootPanel == null) rootPanel = gameObject;
            if (Application.isPlaying && (GameManager.Instance == null || GameManager.Instance.State != GameState.ChoosingUpgrade))
            {
                rootPanel.SetActive(false);
            }
        }

        public void Show(UpgradeSO[] options, GameManager gm)
        {
            if (rootPanel == null) rootPanel = gameObject;
            manager = gm;
            currentOptions = options;

            rootPanel.SetActive(true);
            rootPanel.transform.SetAsLastSibling();
            popInTimer = 0f;

            int count = Mathf.Min(cardButtons != null ? cardButtons.Length : 0, options != null ? options.Length : 0);
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                UpgradeSO up = options[i];
                if (up == null) continue;
                int nextLvl = gm.GetUpgradeLevel(up) + 1;

                if (cardHeaders != null && i < cardHeaders.Length && cardHeaders[i] != null)
                    cardHeaders[i].color = up.color;

                if (cardTitles != null && i < cardTitles.Length && cardTitles[i] != null)
                    cardTitles[i].text = $"[{i + 1}] {up.title.ToUpper()}";

                if (cardDescriptions != null && i < cardDescriptions.Length && cardDescriptions[i] != null)
                    cardDescriptions[i].text = up.description;

                if (cardLevelLabels != null && i < cardLevelLabels.Length && cardLevelLabels[i] != null)
                    cardLevelLabels[i].text = $"RANK {nextLvl}  -  TAP OR PRESS [{i + 1}]";

                if (cardButtons[i] != null)
                {
                    cardButtons[i].onClick.RemoveAllListeners();
                    cardButtons[i].onClick.AddListener(() => SelectCard(idx));
                }
            }
        }

        public void Hide()
        {
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        private void Update()
        {
            if (rootPanel == null || !rootPanel.activeSelf || manager == null) return;
            if (manager.State != GameState.ChoosingUpgrade) return;

            if (popInTimer < 0.22f)
            {
                popInTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(popInTimer / 0.22f);
                float s = Mathf.Lerp(0.88f, 1f, 1f - Mathf.Pow(1f - t, 3f));
                if (cardButtons != null)
                {
                    for (int i = 0; i < cardButtons.Length; i++)
                    {
                        if (cardButtons[i] != null) cardButtons[i].transform.localScale = Vector3.one * s;
                    }
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) SelectCard(0);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) SelectCard(1);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) SelectCard(2);
            }
        }

        private void SelectCard(int index)
        {
            if (currentOptions == null || index < 0 || index >= currentOptions.Length) return;
            if (manager != null) manager.ChooseUpgrade(currentOptions[index]);
        }
    }
}
