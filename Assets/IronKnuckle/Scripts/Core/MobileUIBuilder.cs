#pragma warning disable CS0649
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Builds the complete Assignment 4 Mobile Portrait (1080x1920) UGUI + UILabel
    /// interface: Main Menu, Level Select (1-5), Fight Shop, Settings, Loading Screen,
    /// Gameplay HUD (Circular Joystick + Stance Console), Pause Menu, 4-Kill Perk Modal,
    /// Win/Lose End Screen, and Mock 3-Second Rewarded Ad Modal.
    /// </summary>
    public static class MobileUIBuilder
    {
        public struct BuiltUI
        {
            public Canvas canvas;
            public MenuFlowController menuFlow;
            public HUDController hud;
            public UpgradePanel upgradePanel;
            public EndPanel endPanel;
            public VirtualJoystick joystick;
        }

        public static BuiltUI BuildFullPortraitUI(Transform parent, LevelDefinitionSO[] levels, MetaUpgradeSO[] metaUpgrades)
        {
            BuiltUI result = new BuiltUI();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            GameObject canvasObj = new GameObject("Canvas_IronKnuckle_MobilePortrait");
            canvasObj.transform.SetParent(parent, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<AdaptivePortraitScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            result.canvas = canvas;

            Sprite whiteSprite = ProceduralUISprites.WhiteSprite;

            result.hud = BuildGameplayHUD(canvasObj.transform, whiteSprite, out VirtualJoystick joystick);
            result.joystick = joystick;
            result.upgradePanel = BuildUpgradeModal(canvasObj.transform);
            result.endPanel = BuildEndModal(canvasObj.transform);
            result.menuFlow = BuildMenuFlow(canvasObj.transform, whiteSprite, levels, metaUpgrades);

            return result;
        }

        // ====================================================================
        // GAMEPLAY HUD (MOBILE PORTRAIT 1080x1920 + LANDSCAPE SAFE)
        // ====================================================================
        private static HUDController BuildGameplayHUD(Transform canvasTr, Sprite whiteSprite, out VirtualJoystick joystick)
        {
            RectTransform hudRoot = CreatePanel("GameplayHUD_Root", canvasTr, new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hudRoot.GetComponent<Image>().raycastTarget = false;

            Image hurtOverlay = CreateImage("HurtFlashOverlay", hudRoot, whiteSprite, new Color(0.95f, 0.1f, 0.1f, 0f));
            StretchFull(hurtOverlay.rectTransform);
            hurtOverlay.raycastTarget = false;

            // --- TOP HEADER BAR ---
            RectTransform topBar = CreatePanel("TopHUD_Bar", hudRoot, new Color(0.04f, 0.06f, 0.10f, 0.90f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 200f));

            UILabel chapterTxt = CreateLabel("ChapterLabel", topBar, "CH 1: BACK ALLEY", 30, TextAnchor.MiddleLeft, new Color(0.45f, 0.94f, 1f));
            SetRect(chapterTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -18f), new Vector2(620f, 54f));

            RectTransform cashBox = CreateRoundedPanel("CashBox", topBar, new Color(0.11f, 0.32f, 0.18f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -16f), new Vector2(236f, 58f));
            UILabel cashText = CreateLabel("CashText", cashBox, "$0", 34, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.25f));
            StretchFull(cashText.rectTransform);

            Button pauseBtn = CreateRoundedButton("Btn_Pause", topBar, "||", 32, new Color(0.20f, 0.25f, 0.36f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -16f), new Vector2(96f, 58f), out _);

            // Centered HP & Perk Bars (max width 980 so they look sleek in both Portrait & Landscape!)
            RectTransform hpBg = CreateRoundedPanel("PlayerHP_Bg", topBar, new Color(0.15f, 0.17f, 0.24f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(980f, 46f));
            Image hpFill = CreateFilledBar("PlayerHP_Fill", hpBg, whiteSprite, new Color(0.18f, 0.86f, 0.42f));
            UILabel hpText = CreateLabel("PlayerHP_Text", hpBg, "HP 100 / 100", 26, TextAnchor.MiddleCenter, Color.white);
            StretchFull(hpText.rectTransform);

            RectTransform upBg = CreateRoundedPanel("UpgradeMilestone_Bg", topBar, new Color(0.14f, 0.16f, 0.22f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(980f, 40f));
            Image upFill = CreateFilledBar("UpgradeMilestone_Fill", upBg, whiteSprite, new Color(0.96f, 0.66f, 0.14f));
            UILabel upText = CreateLabel("UpgradeMilestone_Text", upBg, "IN-RUN PERK: 0 / 4 KILLS", 22, TextAnchor.MiddleCenter, Color.white);
            StretchFull(upText.rectTransform);

            // Boss HP Bar
            RectTransform bossBarRoot = CreateRoundedPanel("BossHP_Root", hudRoot, new Color(0.20f, 0.05f, 0.06f, 0.95f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -216f), new Vector2(920f, 54f));
            Image bossFill = CreateFilledBar("BossHP_Fill", bossBarRoot, whiteSprite, new Color(0.92f, 0.2f, 0.22f));
            UILabel bossNameText = CreateLabel("BossHP_Text", bossBarRoot, "BOSS", 26, TextAnchor.MiddleCenter, Color.white);
            StretchFull(bossNameText.rectTransform);

            // Combo Hype Counter Pill (upper-left below top bar)
            RectTransform comboRoot = CreateRoundedPanel("Combo_Root", hudRoot, new Color(0.08f, 0.10f, 0.18f, 0.92f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -220f), new Vector2(360f, 76f));
            UILabel comboTxt = CreateLabel("ComboText", comboRoot, "4x COMBO!", 28, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.16f));
            SetRect(comboTxt.rectTransform, new Vector2(0f, 0.26f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform comboBarBg = CreatePanel("ComboBarBg", comboRoot, new Color(0.18f, 0.20f, 0.28f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(320f, 12f));
            Image comboBarFill = CreateFilledBar("ComboBarFill", comboBarBg, whiteSprite, new Color(1f, 0.65f, 0.12f));
            comboRoot.gameObject.SetActive(false);

            // Center Combat Banner & Hint Pill
            UILabel bannerText = CreateLabel("CenterBanner", hudRoot, "", 48, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.2f));
            SetRect(bannerText.rectTransform, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 150f));
            bannerText.raycastTarget = false;

            RectTransform hintPanel = CreateRoundedPanel("TutorialHintPanel", hudRoot, new Color(0.05f, 0.09f, 0.16f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -284f), new Vector2(920f, 98f));
            hintPanel.GetComponent<Image>().raycastTarget = false;
            UILabel hintText = CreateLabel("HintText", hintPanel, "", 24, TextAnchor.MiddleCenter, new Color(0.88f, 0.96f, 1f));
            SetRect(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -14f));
            hintText.raycastTarget = false;

            // --- BOTTOM-LEFT: CIRCULAR VIRTUAL JOYSTICK ---
            RectTransform joyZone = CreatePanel("VirtualJoystick_TouchZone", hudRoot, new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 42f), new Vector2(330f, 330f));

            RectTransform joyRing = CreatePanel("Joystick_OuterRing", joyZone, new Color(0.82f, 0.9f, 1f, 0.75f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(246f, 246f));
            joyRing.GetComponent<Image>().sprite = ProceduralUISprites.JoystickBaseRing;
            joyRing.GetComponent<Image>().raycastTarget = false;

            RectTransform joyKnob = CreatePanel("Joystick_Knob", joyRing, new Color(0.22f, 0.85f, 1f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(102f, 102f));
            joyKnob.GetComponent<Image>().sprite = ProceduralUISprites.JoystickKnob;
            joyKnob.GetComponent<Image>().raycastTarget = false;

            RectTransform joyPill = CreateRoundedPanel("Joystick_CaptionPill", joyZone, new Color(0.06f, 0.09f, 0.14f, 0.88f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(250f, 38f));
            joyPill.GetComponent<Image>().raycastTarget = false;
            UILabel joyLabel = CreateLabel("Joystick_Label", joyPill, "MOVE (DRAG / WASD)", 19, TextAnchor.MiddleCenter, new Color(0.85f, 0.94f, 1f));
            StretchFull(joyLabel.rectTransform);
            joyLabel.raycastTarget = false;

            joystick = joyZone.gameObject.AddComponent<VirtualJoystick>();
            SetField(joystick, "backgroundRing", joyRing);
            SetField(joystick, "handleKnob", joyKnob);
            SetField(joystick, "handleRadius", 80f);

            // --- BOTTOM-RIGHT: 3 STANCE-LOCK ARCADE BUTTONS ---
            RectTransform stanceGroup = CreateRoundedPanel("StanceLock_Panel", hudRoot, new Color(0.05f, 0.08f, 0.13f, 0.92f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 44f), new Vector2(640f, 304f));

            UILabel activeStanceLabel = CreateLabel("ActiveStanceLabel", stanceGroup, "JAB LOCK (INTERRUPT)", 24, TextAnchor.MiddleCenter, new Color(0.45f, 0.92f, 1f));
            SetRect(activeStanceLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-20f, 36f));

            UILabel cooldownText = CreateLabel("CooldownTimerLabel", stanceGroup, "STANCE READY (TAP OR 1/2/3)", 20, TextAnchor.MiddleCenter, new Color(0.65f, 0.96f, 0.75f));
            SetRect(cooldownText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-20f, 32f));

            Image[] cdOverlays = new Image[3];
            Button jabBtn = CreateStanceButton("Btn_Jab", stanceGroup, whiteSprite, new Vector2(-204f, -2f),
                "1", "JAB", "INTERRUPT", new Color(0.12f, 0.78f, 0.96f), out Image jabBg, out cdOverlays[0]);
            Button hookBtn = CreateStanceButton("Btn_Hook", stanceGroup, whiteSprite, new Vector2(0f, -2f),
                "2", "HOOK", "CROWD ARC", new Color(0.96f, 0.52f, 0.14f), out Image hookBg, out cdOverlays[1]);
            Button upperBtn = CreateStanceButton("Btn_Uppercut", stanceGroup, whiteSprite, new Vector2(204f, -2f),
                "3", "UPPER", "BREAK GUARD", new Color(0.96f, 0.78f, 0.14f), out Image upperBg, out cdOverlays[2]);

            HUDController hud = canvasTr.gameObject.AddComponent<HUDController>();
            SetField(hud, "hudRoot", hudRoot.gameObject);
            SetField(hud, "hpFillImage", hpFill);
            SetField(hud, "hpText", hpText);
            SetField(hud, "cashText", cashText);
            SetField(hud, "cashRoot", cashBox);
            SetField(hud, "chapterHeaderText", chapterTxt);
            SetField(hud, "pauseButton", pauseBtn);
            SetField(hud, "upgradeFillImage", upFill);
            SetField(hud, "upgradeProgressText", upText);
            SetField(hud, "comboRoot", comboRoot.gameObject);
            SetField(hud, "comboText", comboTxt);
            SetField(hud, "comboTimerBar", comboBarFill);
            SetField(hud, "bossBarRoot", bossBarRoot.gameObject);
            SetField(hud, "bossFillImage", bossFill);
            SetField(hud, "bossNameText", bossNameText);
            SetField(hud, "jabButton", jabBtn);
            SetField(hud, "hookButton", hookBtn);
            SetField(hud, "uppercutButton", upperBtn);
            SetField(hud, "jabBackground", jabBg);
            SetField(hud, "hookBackground", hookBg);
            SetField(hud, "uppercutBackground", upperBg);
            SetField(hud, "cooldownOverlayImages", cdOverlays);
            SetField(hud, "cooldownTimerText", cooldownText);
            SetField(hud, "activeStanceLabel", activeStanceLabel);
            SetField(hud, "bannerText", bannerText);
            SetField(hud, "hintText", hintText);
            SetField(hud, "hintPanel", hintPanel.gameObject);
            SetField(hud, "hurtFlashOverlay", hurtOverlay);
            hud.SetGameplayHudVisible(false);
            return hud;
        }

        private static Button CreateStanceButton(string name, Transform parent, Sprite whiteSprite,
            Vector2 anchoredPos, string keyNum, string title, string sub, Color color, out Image bgImg, out Image cdOverlay)
        {
            RectTransform rt = CreateRoundedPanel(name, parent, color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(188f, 184f));
            bgImg = rt.GetComponent<Image>();
            bgImg.sprite = ProceduralUISprites.RoundedButton;
            bgImg.type = Image.Type.Sliced;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            RectTransform badge = CreatePanel("KeyBadge", rt, new Color(0.05f, 0.07f, 0.12f, 0.85f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(44f, 44f));
            badge.GetComponent<Image>().sprite = ProceduralUISprites.CircleDisc;
            badge.GetComponent<Image>().raycastTarget = false;
            UILabel keyTxt = CreateLabel("KeyText", badge, keyNum, 24, TextAnchor.MiddleCenter, Color.white);
            StretchFull(keyTxt.rectTransform);
            keyTxt.raycastTarget = false;

            UILabel t1 = CreateLabel("Title", rt, title, 34, TextAnchor.MiddleCenter, Color.white);
            SetRect(t1.rectTransform, new Vector2(0f, 0.34f), new Vector2(1f, 0.82f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            t1.raycastTarget = false;

            RectTransform pill = CreateRoundedPanel("RolePill", rt, new Color(0.04f, 0.05f, 0.09f, 0.68f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(166f, 40f));
            pill.GetComponent<Image>().raycastTarget = false;
            UILabel t2 = CreateLabel("Sub", pill, sub, 18, TextAnchor.MiddleCenter, new Color(0.95f, 0.97f, 1f));
            StretchFull(t2.rectTransform);
            t2.raycastTarget = false;

            cdOverlay = CreateImage("CooldownOverlay", rt, whiteSprite, new Color(0.02f, 0.03f, 0.06f, 0.75f));
            StretchFull(cdOverlay.rectTransform);
            cdOverlay.type = Image.Type.Filled;
            cdOverlay.fillMethod = Image.FillMethod.Vertical;
            cdOverlay.fillOrigin = (int)Image.OriginVertical.Bottom;
            cdOverlay.fillAmount = 0f;
            cdOverlay.raycastTarget = false;

            return btn;
        }

        // ====================================================================
        // IN-RUN 4-KILL UPGRADE MODAL
        // ====================================================================
        private static UpgradePanel BuildUpgradeModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("UpgradeModal_Root", canvasTr, new Color(0.02f, 0.03f, 0.06f, 0.90f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            UILabel header = CreateLabel("Header", modal, "CHOOSE BOXING PERK!", 52, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.2f));
            SetRect(header.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(960f, 90f));

            UILabel sub = CreateLabel("SubHeader", modal, "Tap a Card or Press [1] / [2] / [3]", 28, TextAnchor.MiddleCenter, new Color(0.82f, 0.92f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 465f), new Vector2(960f, 50f));

            Button[] btns = new Button[3];
            Image[] headers = new Image[3];
            UILabel[] titles = new UILabel[3];
            UILabel[] descs = new UILabel[3];
            UILabel[] ranks = new UILabel[3];

            for (int i = 0; i < 3; i++)
            {
                float y = 210f - i * 310f;
                RectTransform card = CreateRoundedPanel("PerkCard_" + i, modal, new Color(0.13f, 0.16f, 0.24f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 270f));
                btns[i] = card.gameObject.AddComponent<Button>();
                btns[i].targetGraphic = card.GetComponent<Image>();

                RectTransform topBand = CreateRoundedPanel("TopBand", card, new Color(0.9f, 0.3f, 0.2f, 1f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-24f, 82f));
                headers[i] = topBand.GetComponent<Image>();
                headers[i].raycastTarget = false;

                titles[i] = CreateLabel("Title", topBand, "PERK", 36, TextAnchor.MiddleCenter, Color.white);
                StretchFull(titles[i].rectTransform);
                titles[i].raycastTarget = false;

                ranks[i] = CreateLabel("Rank", card, "RANK 1", 24, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.3f));
                SetRect(ranks[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(-40f, 38f));
                ranks[i].raycastTarget = false;

                descs[i] = CreateLabel("Desc", card, "Description", 28, TextAnchor.MiddleCenter, new Color(0.92f, 0.95f, 1f));
                SetRect(descs[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(-60f, 100f));
                descs[i].raycastTarget = false;
            }

            UpgradePanel panel = modal.gameObject.AddComponent<UpgradePanel>();
            SetField(panel, "rootPanel", modal.gameObject);
            SetField(panel, "cardButtons", btns);
            SetField(panel, "cardHeaders", headers);
            SetField(panel, "cardTitles", titles);
            SetField(panel, "cardDescriptions", descs);
            SetField(panel, "cardLevelLabels", ranks);
            modal.gameObject.SetActive(false);
            return panel;
        }

        // ====================================================================
        // END-OF-RUN VICTORY / DEFEAT MODAL
        // ====================================================================
        private static EndPanel BuildEndModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("EndRunModal_Root", canvasTr, new Color(0.02f, 0.03f, 0.06f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform box = CreateRoundedPanel("DialogBox", modal, new Color(0.11f, 0.13f, 0.20f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 1460f));

            RectTransform banner = CreateRoundedPanel("HeaderBanner", box, new Color(0.14f, 0.74f, 0.34f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-28f, 130f));
            UILabel title = CreateLabel("TitleText", banner, "CHAPTER CLEARED!", 48, TextAnchor.MiddleCenter, Color.white);
            StretchFull(title.rectTransform);

            UILabel sub = CreateLabel("SubtitleText", box, "", 26, TextAnchor.MiddleCenter, new Color(0.84f, 0.92f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(860f, 92f));

            RectTransform statsBg = CreateRoundedPanel("StatsBox", box, new Color(0.07f, 0.09f, 0.14f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(860f, 250f));
            UILabel stats = CreateLabel("StatsText", statsBg, "", 28, TextAnchor.MiddleCenter, Color.white);
            SetRect(stats.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, -24f));

            RectTransform starsBg = CreateRoundedPanel("StarsBox", box, new Color(0.07f, 0.09f, 0.14f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -552f), new Vector2(860f, 230f));
            UILabel stars = CreateLabel("StarsText", starsBg, "", 26, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));
            SetRect(stars.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, -20f));

            Button watchAdBtn = CreateRoundedButton("Btn_WatchAd", box, "WATCH AD (3s) FOR 2x CASH!", 30, new Color(0.95f, 0.62f, 0.12f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 515f), new Vector2(840f, 108f), out UILabel watchAdTxt);

            Button cpBtn = CreateRoundedButton("Btn_Checkpoint", box, "RESPAWN AT CHECKPOINT", 30, new Color(0.14f, 0.72f, 0.88f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 390f), new Vector2(840f, 100f), out _);

            Button nextBtn = CreateRoundedButton("Btn_NextLevel", box, "NEXT CHAPTER ->", 34, new Color(0.18f, 0.80f, 0.40f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 390f), new Vector2(840f, 104f), out _);

            Button shopBtn = CreateRoundedButton("Btn_Shop", box, "FIGHT SHOP  (UPGRADE)", 32, new Color(0.58f, 0.28f, 0.86f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 265f), new Vector2(840f, 100f), out _);

            Button retryBtn = CreateRoundedButton("Btn_Retry", box, "RETRY [R]", 30, new Color(0.22f, 0.46f, 0.82f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-215f, 138f), new Vector2(405f, 100f), out _);

            Button menuBtn = CreateRoundedButton("Btn_MainMenu", box, "MAIN MENU", 30, new Color(0.28f, 0.30f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(215f, 138f), new Vector2(405f, 100f), out _);

            EndPanel ep = modal.gameObject.AddComponent<EndPanel>();
            SetField(ep, "rootPanel", modal.gameObject);
            SetField(ep, "headerBanner", banner.GetComponent<Image>());
            SetField(ep, "titleText", title);
            SetField(ep, "subtitleText", sub);
            SetField(ep, "statsText", stats);
            SetField(ep, "starsText", stars);
            SetField(ep, "watchAdButton", watchAdBtn);
            SetField(ep, "watchAdButtonText", watchAdTxt);
            SetField(ep, "checkpointButton", cpBtn);
            SetField(ep, "nextLevelButton", nextBtn);
            SetField(ep, "shopButton", shopBtn);
            SetField(ep, "retryButton", retryBtn);
            SetField(ep, "menuButton", menuBtn);
            modal.gameObject.SetActive(false);
            return ep;
        }

        // ====================================================================
        // COMPLETE MENU FLOW (MAIN MENU, CHAPTERS, SHOP, SETTINGS, PAUSE, LOADING, AD)
        // ====================================================================
        private static MenuFlowController BuildMenuFlow(Transform canvasTr, Sprite whiteSprite, LevelDefinitionSO[] levels, MetaUpgradeSO[] metaUpgrades)
        {
            MenuFlowController flow = canvasTr.gameObject.AddComponent<MenuFlowController>();

            // ---------------- 1. MAIN MENU (LIVE 3D BOXER SHOWCASE BEHIND SLEEK ARCADE UI!) ----------------
            RectTransform mainMenu = CreatePanel("MainMenu_Panel", canvasTr, new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mainMenu.GetComponent<Image>().raycastTarget = false;

            // Subtle dark top & bottom vignette bands so the live 3D Boxer in the center shines clearly!
            Image topVignette = CreateImage("TopVignette", mainMenu, whiteSprite, new Color(0.04f, 0.06f, 0.11f, 0.72f));
            SetRect(topVignette.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 520f));
            topVignette.raycastTarget = false;

            Image botVignette = CreateImage("BotVignette", mainMenu, whiteSprite, new Color(0.04f, 0.06f, 0.11f, 0.78f));
            SetRect(botVignette.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 660f));
            botVignette.raycastTarget = false;

            // Top Stat Bar (Bank Cash + Stars)
            RectTransform topStatPill = CreateRoundedPanel("MenuStatsBar", mainMenu, new Color(0.08f, 0.12f, 0.22f, 0.96f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(920f, 84f));
            UILabel menuCashTxt = CreateLabel("MenuCash", topStatPill, "BANK: $0", 34, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.25f));
            SetRect(menuCashTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), Vector2.zero);
            UILabel menuStarsTxt = CreateLabel("MenuStars", topStatPill, "STARS: 0 / 15", 30, TextAnchor.MiddleRight, new Color(0.45f, 0.94f, 1f));
            SetRect(menuStarsTxt.rectTransform, new Vector2(0.45f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), Vector2.zero);

            // Clean Bold Title Emblem (positioned high so the 3D Boxer stands right below it!)
            RectTransform logoBacking = CreateRoundedPanel("LogoCard", mainMenu, new Color(0.07f, 0.11f, 0.20f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(900f, 325f));

            UILabel titleTop = CreateLabel("GameTitle", logoBacking, "IRON KNUCKLE", 96, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.88f));
            SetRect(titleTop.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(860f, 120f));

            Image goldLine = CreateImage("GoldAccentLine", logoBacking, whiteSprite, new Color(1f, 0.78f, 0.16f, 0.98f));
            SetRect(goldLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(620f, 7f));

            UILabel titleSub = CreateLabel("GameSubtitle", logoBacking, "DEBT COLLECTOR  -  STREET BRAWLER", 28, TextAnchor.MiddleCenter, new Color(0.35f, 0.94f, 1f));
            SetRect(titleSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(840f, 48f));

            RectTransform evoPill = CreateRoundedPanel("EvolutionBadge", logoBacking, new Color(0.15f, 0.22f, 0.36f, 0.96f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(720f, 60f));
            UILabel menuEvoTxt = CreateLabel("EvolutionText", evoPill, "TIER 1: STREET TAPE WRAPS", 25, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f));
            StretchFull(menuEvoTxt.rectTransform);

            // Beveled Arcade Action Buttons (tightly grouped in bottom third so the 3D Boxer shines in the middle!)
            Button playBtn = CreateRoundedButton("Btn_Play", mainMenu, "FIGHT  (CHAPTER 1)", 42, new Color(0.16f, 0.82f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 455f), new Vector2(820f, 140f), out UILabel playLabel);
            playBtn.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxType.ButtonClick);
                if (GameManager.Instance != null) GameManager.Instance.StartLevel(SaveManager.Data.highestUnlockedLevel);
            });

            Button chaptersBtn = CreateRoundedButton("Btn_Chapters", mainMenu, "CHAPTERS  (5 TURFS)", 32, new Color(0.16f, 0.58f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 310f), new Vector2(820f, 118f), out _);
            chaptersBtn.onClick.AddListener(() => flow.ShowLevelSelect());

            // Side-by-side Shop + Settings row for a clean commercial mobile layout!
            Button shopMenuBtn = CreateRoundedButton("Btn_FightShop", mainMenu, "FIGHT SHOP", 32, new Color(0.95f, 0.52f, 0.14f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 160f), new Vector2(400f, 122f), out _);
            shopMenuBtn.onClick.AddListener(() => flow.ShowShop(false));

            Button settingsMenuBtn = CreateRoundedButton("Btn_Settings", mainMenu, "SETTINGS", 32, new Color(0.26f, 0.32f, 0.44f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(210f, 160f), new Vector2(400f, 122f), out _);
            settingsMenuBtn.onClick.AddListener(() => flow.ShowSettings(false));

            // ---------------- 2. LEVEL SELECT PANEL (5 CHAPTERS) ----------------
            RectTransform levelPanel = CreatePanel("LevelSelect_Panel", canvasTr, new Color(0.05f, 0.06f, 0.11f, 0.98f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            UILabel lvlHeader = CreateLabel("Header", levelPanel, "SELECT CHAPTER (1 - 5)", 48, TextAnchor.MiddleCenter, new Color(0.45f, 0.92f, 1f));
            SetRect(lvlHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(940f, 80f));

            Button[] chBtns = new Button[5];
            UILabel[] chTitles = new UILabel[5];
            UILabel[] chMetas = new UILabel[5];
            Image[] chBgs = new Image[5];

            for (int i = 0; i < 5; i++)
            {
                float y = -188f - i * 272f;
                RectTransform card = CreateRoundedPanel("ChapterCard_" + (i + 1), levelPanel, new Color(0.14f, 0.19f, 0.28f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(940f, 240f));
                chBgs[i] = card.GetComponent<Image>();
                chBtns[i] = card.gameObject.AddComponent<Button>();
                chBtns[i].targetGraphic = chBgs[i];

                chTitles[i] = CreateLabel("Title", card, $"CH {i + 1}", 36, TextAnchor.MiddleLeft, Color.white);
                SetRect(chTitles[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-72f, 58f));
                chTitles[i].raycastTarget = false;

                chMetas[i] = CreateLabel("Meta", card, "", 25, TextAnchor.MiddleLeft, new Color(0.82f, 0.92f, 1f));
                SetRect(chMetas[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(-72f, 118f));
                chMetas[i].raycastTarget = false;
            }

            Button lvlBackBtn = CreateRoundedButton("Btn_Back", levelPanel, "<- BACK TO MENU", 32, new Color(0.28f, 0.30f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(760f, 108f), out _);
            lvlBackBtn.onClick.AddListener(() => { SfxPlayer.Play(SfxType.ButtonClick); flow.ShowMainMenu(); });

            // ---------------- 3. FIGHT SHOP PANEL ----------------
            RectTransform shopPanel = CreatePanel("Shop_Panel", canvasTr, new Color(0.05f, 0.06f, 0.11f, 0.98f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            UILabel shopHeader = CreateLabel("Header", shopPanel, "FIGHT SHOP", 52, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.22f));
            SetRect(shopHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(940f, 80f));

            RectTransform shopTopRow = CreateRoundedPanel("ShopTopRow", shopPanel, new Color(0.10f, 0.14f, 0.22f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(940f, 128f));
            UILabel shopCashTxt = CreateLabel("ShopCash", shopTopRow, "BANK: $0", 40, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.25f));
            SetRect(shopCashTxt.rectTransform, new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UILabel shopEvoTxt = CreateLabel("ShopEvo", shopTopRow, "TIER 1: STREET TAPE WRAPS", 24, TextAnchor.MiddleCenter, new Color(0.42f, 0.94f, 1f));
            SetRect(shopEvoTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.48f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Button[] buyBtns = new Button[4];
            UILabel[] itemTitles = new UILabel[4];
            UILabel[] itemDescs = new UILabel[4];
            UILabel[] itemCosts = new UILabel[4];

            for (int i = 0; i < 4; i++)
            {
                float y = -318f - i * 315f;
                RectTransform card = CreateRoundedPanel("ShopCard_" + i, shopPanel, new Color(0.13f, 0.16f, 0.24f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(940f, 282f));

                itemTitles[i] = CreateLabel("Title", card, "UPGRADE", 32, TextAnchor.MiddleLeft, Color.white);
                SetRect(itemTitles[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -22f), new Vector2(630f, 52f));

                itemDescs[i] = CreateLabel("Desc", card, "Details", 24, TextAnchor.MiddleLeft, new Color(0.84f, 0.92f, 1f));
                SetRect(itemDescs[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 22f), new Vector2(630f, 175f));

                buyBtns[i] = CreateRoundedButton("Btn_Buy_" + i, card, "BUY\n$50", 30, new Color(0.18f, 0.78f, 0.36f),
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(226f, 172f), out itemCosts[i]);
            }

            Button shopBackBtn = CreateRoundedButton("Btn_ShopClose", shopPanel, "<- BACK", 34, new Color(0.28f, 0.30f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(760f, 108f), out _);
            shopBackBtn.onClick.AddListener(() => flow.CloseShop());

            // ---------------- 4. SETTINGS PANEL ----------------
            RectTransform settingsPanel = CreatePanel("Settings_Panel", canvasTr, new Color(0.04f, 0.05f, 0.10f, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform setBox = CreateRoundedPanel("SettingsBox", settingsPanel, new Color(0.11f, 0.14f, 0.22f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 1040f));

            UILabel setHeader = CreateLabel("Header", setBox, "AUDIO & SETTINGS", 48, TextAnchor.MiddleCenter, new Color(0.45f, 0.92f, 1f));
            SetRect(setHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(840f, 74f));

            Slider masterSl = CreateVolumeSliderRow(setBox, whiteSprite, "MASTER VOLUME", -200f, out UILabel masterVal);
            Slider musicSl = CreateVolumeSliderRow(setBox, whiteSprite, "MUSIC VOLUME", -380f, out UILabel musicVal);
            Slider sfxSl = CreateVolumeSliderRow(setBox, whiteSprite, "SFX VOLUME", -560f, out UILabel sfxVal);

            Button resetSaveBtn = CreateRoundedButton("Btn_ResetSave", setBox, "RESET ALL SAVE DATA", 28, new Color(0.76f, 0.20f, 0.22f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(740f, 96f), out _);
            resetSaveBtn.onClick.AddListener(() => flow.OnResetSaveClicked());

            Button setCloseBtn = CreateRoundedButton("Btn_CloseSettings", setBox, "DONE & SAVE", 34, new Color(0.16f, 0.72f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(740f, 108f), out _);
            setCloseBtn.onClick.AddListener(() => flow.CloseSettings());

            // ---------------- 5. PAUSE PANEL ----------------
            RectTransform pausePanel = CreatePanel("Pause_Panel", canvasTr, new Color(0.02f, 0.03f, 0.06f, 0.86f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform pauseBox = CreateRoundedPanel("PauseBox", pausePanel, new Color(0.11f, 0.14f, 0.22f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 820f));

            UILabel pauseTitle = CreateLabel("Title", pauseBox, "PAUSED", 56, TextAnchor.MiddleCenter, Color.white);
            SetRect(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(720f, 80f));

            Button resumeBtn = CreateRoundedButton("Btn_Resume", pauseBox, "RESUME FIGHT", 34, new Color(0.16f, 0.78f, 0.38f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(700f, 118f), out _);
            resumeBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ResumeGame(); });

            Button pauseSetBtn = CreateRoundedButton("Btn_PauseSettings", pauseBox, "SETTINGS (AUDIO)", 32, new Color(0.18f, 0.52f, 0.85f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(700f, 112f), out _);
            pauseSetBtn.onClick.AddListener(() => flow.ShowSettings(true));

            Button pauseRetryBtn = CreateRoundedButton("Btn_PauseRetry", pauseBox, "RESTART CHAPTER", 32, new Color(0.88f, 0.52f, 0.14f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -486f), new Vector2(700f, 112f), out _);
            pauseRetryBtn.onClick.AddListener(() => { SfxPlayer.Play(SfxType.ButtonClick); if (GameManager.Instance != null) GameManager.Instance.Restart(); });

            Button pauseMenuBtn = CreateRoundedButton("Btn_PauseMenu", pauseBox, "MAIN MENU", 32, new Color(0.32f, 0.34f, 0.42f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -632f), new Vector2(700f, 112f), out _);
            pauseMenuBtn.onClick.AddListener(() => { SfxPlayer.Play(SfxType.ButtonClick); if (GameManager.Instance != null) GameManager.Instance.EnterMainMenu(); });

            // ---------------- 6. LOADING SCREEN ----------------
            RectTransform loadingPanel = CreatePanel("Loading_Panel", canvasTr, new Color(0.04f, 0.05f, 0.09f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            UILabel loadTitle = CreateLabel("LoadTitle", loadingPanel, "LOADING CHAPTER...", 52, TextAnchor.MiddleCenter, new Color(0.35f, 0.92f, 1f));
            SetRect(loadTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(940f, 110f));

            UILabel loadTip = CreateLabel("LoadTip", loadingPanel, "TIP: Use Jab [1] during red flashes to interrupt!", 28, TextAnchor.MiddleCenter, new Color(0.85f, 0.92f, 1f));
            SetRect(loadTip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(900f, 120f));

            RectTransform loadBarBg = CreateRoundedPanel("LoadBarBg", loadingPanel, new Color(0.14f, 0.16f, 0.24f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(820f, 44f));
            Image loadFill = CreateFilledBar("LoadBarFill", loadBarBg, whiteSprite, new Color(0.2f, 0.88f, 1f));

            // ---------------- 7. MOCK 3-SECOND REWARDED AD MODAL ----------------
            RectTransform adPanel = CreatePanel("MockAd_Panel", canvasTr, new Color(0.02f, 0.02f, 0.04f, 0.98f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform adCard = CreateRoundedPanel("AdCard", adPanel, new Color(0.12f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 880f));

            UILabel adTag = CreateLabel("AdTag", adCard, "SPONSORED REWARDED AD (MOCK)", 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            SetRect(adTag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(820f, 44f));

            UILabel adPromo = CreateLabel("AdPromo", adCard, "IRON KNUCKLE GYM GEAR\nTRAIN HARDER. HIT HEAVIER.\n2x CASH BONUS UNLOCKING...", 42, TextAnchor.MiddleCenter, Color.white);
            SetRect(adPromo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(820f, 280f));

            UILabel adCount = CreateLabel("AdCountdown", adCard, "REWARD IN 3s...", 34, TextAnchor.MiddleCenter, new Color(0.35f, 0.94f, 1f));
            SetRect(adCount.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), new Vector2(820f, 60f));

            RectTransform adBarBg = CreateRoundedPanel("AdBarBg", adCard, new Color(0.07f, 0.09f, 0.14f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -210f), new Vector2(760f, 38f));
            Image adBarFill = CreateFilledBar("AdBarFill", adBarBg, whiteSprite, new Color(0.22f, 0.88f, 0.42f));

            Button adClaimBtn = CreateRoundedButton("Btn_AdClaim", adCard, "WATCHING AD...", 32, new Color(0.18f, 0.78f, 0.38f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(760f, 114f), out UILabel adClaimTxt);

            SetField(flow, "mainMenuPanel", mainMenu.gameObject);
            SetField(flow, "levelSelectPanel", levelPanel.gameObject);
            SetField(flow, "shopPanel", shopPanel.gameObject);
            SetField(flow, "settingsPanel", settingsPanel.gameObject);
            SetField(flow, "loadingPanel", loadingPanel.gameObject);
            SetField(flow, "pausePanel", pausePanel.gameObject);
            SetField(flow, "mockAdPanel", adPanel.gameObject);

            SetField(flow, "menuCashText", menuCashTxt);
            SetField(flow, "menuEvolutionText", menuEvoTxt);
            SetField(flow, "menuStarsText", menuStarsTxt);
            SetField(flow, "playButtonLabel", playLabel);

            SetField(flow, "chapterButtons", chBtns);
            SetField(flow, "chapterTitleTexts", chTitles);
            SetField(flow, "chapterMetaTexts", chMetas);
            SetField(flow, "chapterCardBgs", chBgs);

            SetField(flow, "shopCashText", shopCashTxt);
            SetField(flow, "shopEvolutionBanner", shopEvoTxt);
            SetField(flow, "shopBuyButtons", buyBtns);
            SetField(flow, "shopItemTitleTexts", itemTitles);
            SetField(flow, "shopItemDescTexts", itemDescs);
            SetField(flow, "shopItemCostTexts", itemCosts);

            SetField(flow, "masterSlider", masterSl);
            SetField(flow, "musicSlider", musicSl);
            SetField(flow, "sfxSlider", sfxSl);
            SetField(flow, "masterValText", masterVal);
            SetField(flow, "musicValText", musicVal);
            SetField(flow, "sfxValText", sfxVal);

            SetField(flow, "loadingTitleText", loadTitle);
            SetField(flow, "loadingTipText", loadTip);
            SetField(flow, "loadingFillBar", loadFill);

            SetField(flow, "adCountdownText", adCount);
            SetField(flow, "adProgressBar", adBarFill);
            SetField(flow, "adClaimCloseButton", adClaimBtn);
            SetField(flow, "adClaimButtonText", adClaimTxt);

            flow.Initialize(levels, metaUpgrades);
            flow.ShowMainMenu();
            return flow;
        }

        private static Slider CreateVolumeSliderRow(Transform parent, Sprite whiteSprite, string label, float yOffset, out UILabel valueText)
        {
            UILabel lbl = CreateLabel("Lbl_" + label, parent, label, 28, TextAnchor.MiddleLeft, Color.white);
            SetRect(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, yOffset), new Vector2(540f, 44f));

            valueText = CreateLabel("Val_" + label, parent, "80%", 28, TextAnchor.MiddleRight, new Color(0.45f, 0.92f, 1f));
            SetRect(valueText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70f, yOffset), new Vector2(200f, 44f));

            GameObject slObj = new GameObject("Slider_" + label, typeof(RectTransform), typeof(Slider));
            slObj.transform.SetParent(parent, false);
            RectTransform slRt = slObj.GetComponent<RectTransform>();
            SetRect(slRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset - 62f), new Vector2(780f, 52f));

            Image bg = CreateImage("Background", slRt, whiteSprite, new Color(0.06f, 0.08f, 0.14f, 1f));
            SetRect(bg.rectTransform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(slRt, false);
            SetRect(fillArea, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image fill = CreateImage("Fill", fillArea, whiteSprite, new Color(0.2f, 0.85f, 1f, 1f));
            StretchFull(fill.rectTransform);

            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(slRt, false);
            StretchFull(handleArea);
            Image handle = CreateImage("Handle", handleArea, ProceduralUISprites.CircleDisc, Color.white);
            SetRect(handle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));

            Slider slider = slObj.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }

        // ====================================================================
        // UI PRIMITIVE HELPERS
        // ====================================================================
        private static RectTransform CreatePanel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            return rt;
        }

        private static RectTransform CreateRoundedPanel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            RectTransform rt = CreatePanel(name, parent, color, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.RoundedCard;
            img.type = Image.Type.Sliced;
            return rt;
        }

        private static Button CreateRoundedButton(string name, Transform parent, string label, float fontSize, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, out UILabel labelText)
        {
            RectTransform rt = CreateRoundedPanel(name, parent, color, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.RoundedButton;
            img.type = Image.Type.Sliced;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateLabel("Label", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white);
            StretchFull(labelText.rectTransform);
            labelText.raycastTarget = false;
            return btn;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static Image CreateFilledBar(string name, Transform parent, Sprite whiteSprite, Color color)
        {
            Image img = CreateImage(name, parent, whiteSprite, color);
            StretchFull(img.rectTransform);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static UILabel CreateLabel(string name, Transform parent, string content, float fontSize, TextAnchor align, Color color)
        {
            return UILabel.Create(name, parent, content, fontSize, align, color, true);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            if (target == null) return;
            System.Type type = target.GetType();
            while (type != null)
            {
                FieldInfo fi = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null) { fi.SetValue(target, value); return; }
                type = type.BaseType;
            }
        }
    }
}
