#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Mobile Portrait In-Run Kill-Milestone Perk Draft popup.
    /// Randomly drafts 3 distinct perks from the 7-perk pool every milestone so every run feels fresh!
    /// </summary>
    public class UpgradePanel : MonoBehaviour
    {
        [SerializeField] private GameObject rootPanel;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardHeaders;
        [SerializeField] private Image[] cardIcons;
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

        public void Show(UpgradeSO[] pool, GameManager gm)
        {
            if (rootPanel == null) rootPanel = gameObject;
            manager = gm;

            // Shuffle full 11-augment pool and draft 3 distinct temporary run-only augments!
            UpgradeSO[] effectivePool = (pool != null && pool.Length >= 10) ? pool : UpgradeSO.BuildRunAugmentPool();
            List<UpgradeSO> candidates = new List<UpgradeSO>();
            for (int i = 0; i < effectivePool.Length; i++)
            {
                if (effectivePool[i] != null) candidates.Add(effectivePool[i]);
            }
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                UpgradeSO tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            int count = Mathf.Min(cardButtons != null ? cardButtons.Length : 0, candidates.Count);
            currentOptions = new UpgradeSO[count];
            for (int i = 0; i < count; i++) currentOptions[i] = candidates[i];

            rootPanel.SetActive(true);
            rootPanel.transform.SetAsLastSibling();
            popInTimer = 0f;

            for (int i = 0; i < count; i++)
            {
                int idx = i;
                UpgradeSO up = currentOptions[i];
                int nextLvl = gm.GetUpgradeLevel(up) + 1;

                if (cardHeaders != null && i < cardHeaders.Length && cardHeaders[i] != null)
                    cardHeaders[i].color = up.color;

                if (cardIcons != null && i < cardIcons.Length && cardIcons[i] != null)
                {
                    cardIcons[i].sprite = ProceduralUISprites.GetIcon(GetIconForUpgrade(up.type));
                    cardIcons[i].color = Color.white;
                }

                if (cardTitles != null && i < cardTitles.Length && cardTitles[i] != null)
                    cardTitles[i].text = up.title.ToUpper();

                if (cardDescriptions != null && i < cardDescriptions.Length && cardDescriptions[i] != null)
                    cardDescriptions[i].text = up.description;

                if (cardLevelLabels != null && i < cardLevelLabels.Length && cardLevelLabels[i] != null)
                {
                    string rarityTag = up.rarity == AugmentRarity.Epic ? "EPIC"
                        : (up.rarity == AugmentRarity.Rare ? "RARE" : "COMMON");
                    cardLevelLabels[i].text = $"{rarityTag}  ·  LV {nextLvl}  ·  THIS RUN ONLY";
                    cardLevelLabels[i].color = up.rarity == AugmentRarity.Epic
                        ? new Color(1f, 0.86f, 0.22f)
                        : (up.rarity == AugmentRarity.Rare ? new Color(0.38f, 0.92f, 1f) : new Color(0.84f, 0.92f, 1f));
                }

                if (cardButtons[i] != null)
                {
                    cardButtons[i].onClick.RemoveAllListeners();
                    cardButtons[i].onClick.AddListener(() => SelectCard(idx));
                }
            }
        }

        private static MobileIconType GetIconForUpgrade(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.HeavyGloves: return MobileIconType.Glove;
                case UpgradeType.AdrenalineRush: return MobileIconType.Boot;
                case UpgradeType.IronChin: return MobileIconType.Shield;
                case UpgradeType.VampireKnuckles: return MobileIconType.Vampire;
                case UpgradeType.ThunderFists: return MobileIconType.Thunder;
                case UpgradeType.CritKnuckles: return MobileIconType.Crit;
                case UpgradeType.CashSurge: return MobileIconType.CashSurge;
                case UpgradeType.GlassCannon: return MobileIconType.Punch;
                case UpgradeType.ShieldBreaker: return MobileIconType.Fist;
                case UpgradeType.ShockwaveStep: return MobileIconType.Thunder;
                case UpgradeType.SecondWind: return MobileIconType.Heart;
                default: return MobileIconType.StarFilled;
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
