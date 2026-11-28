#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// In-run Kill-Milestone Upgrade popup (Mechanic Card 7). Pauses gameplay and offers
    /// 3 boxing perks (Heavy Gloves, Adrenaline Rush, Iron Chin) every N kills.
    /// Self-heals/binds UI references at runtime so it always displays even if the scene
    /// was saved before Play mode.
    /// </summary>
    public class UpgradePanel : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardHeaders;
        [SerializeField] private Text[] cardTitles;
        [SerializeField] private Text[] cardDescriptions;
        [SerializeField] private Text[] cardLevelLabels;

        private UpgradeSO[] currentOptions;
        private GameManager manager;
        private CanvasGroup canvasGroup;
        private float popInTimer;

        private void Awake()
        {
            EnsureBindings();
            if (rootPanel != null && Application.isPlaying && (GameManager.Instance == null || GameManager.Instance.State != GameState.ChoosingUpgrade))
            {
                rootPanel.SetActive(false);
            }
        }

        private void EnsureBindings()
        {
            if (rootPanel == null) rootPanel = gameObject;

            canvasGroup = rootPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = rootPanel.AddComponent<CanvasGroup>();

            Image rootBg = rootPanel.GetComponent<Image>();
            if (rootBg != null && rootBg.sprite == null)
            {
                rootBg.sprite = ProceduralUISprites.WhiteSprite;
            }

            if (cardButtons == null || cardButtons.Length < 3 || cardButtons[0] == null)
            {
                cardButtons = new Button[3];
                cardHeaders = new Image[3];
                cardTitles = new Text[3];
                cardDescriptions = new Text[3];
                cardLevelLabels = new Text[3];

                for (int i = 0; i < 3; i++)
                {
                    Transform card = rootPanel.transform.Find("PerkCard_" + i);
                    if (card == null) continue;

                    cardButtons[i] = card.GetComponent<Button>();
                    Image cardImg = card.GetComponent<Image>();
                    if (cardImg != null)
                    {
                        cardImg.sprite = ProceduralUISprites.RoundedCard;
                        cardImg.type = Image.Type.Sliced;
                    }

                    Transform topBand = card.Find("TopBand");
                    if (topBand != null)
                    {
                        cardHeaders[i] = topBand.GetComponent<Image>();
                        if (cardHeaders[i] != null)
                        {
                            cardHeaders[i].sprite = ProceduralUISprites.RoundedButton;
                            cardHeaders[i].type = Image.Type.Sliced;
                        }
                        Transform titleTr = topBand.Find("Title");
                        if (titleTr != null) cardTitles[i] = titleTr.GetComponent<Text>();
                    }

                    Transform rankTr = card.Find("Rank");
                    if (rankTr != null) cardLevelLabels[i] = rankTr.GetComponent<Text>();

                    Transform descTr = card.Find("Desc");
                    if (descTr != null) cardDescriptions[i] = descTr.GetComponent<Text>();
                }
            }
        }

        public void Show(UpgradeSO[] options, GameManager gm)
        {
            EnsureBindings();
            manager = gm;
            currentOptions = options;

            rootPanel.SetActive(true);
            rootPanel.transform.SetAsLastSibling(); // guarantee on top of all HUD elements
            popInTimer = 0f;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }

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
                    cardLevelLabels[i].text = $"RANK {nextLvl}  ·  PRESS [{i + 1}] OR CLICK";

                if (cardButtons[i] != null)
                {
                    cardButtons[i].onClick.RemoveAllListeners();
                    cardButtons[i].onClick.AddListener(() => SelectCard(idx));
                }
            }
        }

        public void Hide()
        {
            EnsureBindings();
            if (rootPanel != null) rootPanel.SetActive(false);
        }

        private void Update()
        {
            if (rootPanel == null || !rootPanel.activeSelf || manager == null) return;
            if (manager.State != GameState.ChoosingUpgrade) return;

            // Smooth pop-in card scale animation using unscaledDeltaTime while paused
            if (popInTimer < 0.22f)
            {
                popInTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(popInTimer / 0.22f);
                float s = Mathf.Lerp(0.86f, 1f, 1f - Mathf.Pow(1f - t, 3f));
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
