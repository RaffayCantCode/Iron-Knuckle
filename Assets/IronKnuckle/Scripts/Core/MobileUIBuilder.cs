#pragma warning disable CS0649
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Commercial Mobile-Game UI Builder (1080x1920 Adaptive Portrait):
    /// - Persistent Top Resource Bar (Hero Power Trophy / Gold Stars / Bank Cash)
    /// - Persistent Bottom Mobile Nav Tab Bar (Home / Chapters / Shop + Red Dot / Settings)
    /// - Home Screen: Custom Metallic Logo + Live 3D Boxer Pedestal + Flanking RPG Rarity Gear Slots
    /// - Campaign Map: Custom City District Map + 5 Connected Interactive Chapter Medallions + Bottom Action Drawer
    /// - Fight Shop: Top 4 Hero Stat Chips + Evolution Banner + Rarity Gear Frame Upgrade Cards
    /// - Walkers-Attack-style Gameplay HUD: Heart HP Bar, Perk Bar, Cash Pill, Keycard Objective Pill, Arcade Stance Buttons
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

        private static Sprite LoadResourceSprite(string resourcePath)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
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

            // Safe-Area Root so Android notches, punch-holes & gesture bars never clip UI!
            GameObject safeRoot = new GameObject("SafeArea_Container", typeof(RectTransform));
            safeRoot.transform.SetParent(canvasObj.transform, false);
            safeRoot.AddComponent<SafeAreaPanel>();

            result.hud = BuildGameplayHUD(safeRoot.transform, whiteSprite, out VirtualJoystick joystick);
            result.joystick = joystick;
            result.upgradePanel = BuildUpgradeModal(safeRoot.transform);
            result.endPanel = BuildEndModal(safeRoot.transform);
            result.menuFlow = BuildMenuFlow(safeRoot.transform, whiteSprite, levels, metaUpgrades);

            return result;
        }

        // ====================================================================
        // GAMEPLAY HUD (WALKERS-ATTACK CHUNKY CARTOON MOBILE STYLE)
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
            RectTransform topBar = CreatePanel("TopHUD_Bar", hudRoot, new Color(0.05f, 0.08f, 0.15f, 0.88f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 212f));

            // Chapter Badge Pill (top-left)
            RectTransform chapPill = CreatePill("ChapterPill", topBar, new Color(0.14f, 0.24f, 0.42f, 0.98f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(460f, 64f));
            CreateIcon("ChapIcon", chapPill, MobileIconType.Map, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(48f, 48f));
            UILabel chapterTxt = CreateLabel("ChapterLabel", chapPill, "CH 1: BACK ALLEY", 27, TextAnchor.MiddleLeft, Color.white);
            SetRect(chapterTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(32f, 0f), new Vector2(-72f, 0f));

            // High-Contrast Emerald Cash Coin Pill (top-right)
            RectTransform cashBox = CreatePill("CashBox", topBar, new Color(0.08f, 0.34f, 0.20f, 1f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-148f, -14f), new Vector2(244f, 64f));
            CreateIcon("CoinIcon", cashBox, MobileIconType.Coin, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(54f, 54f));
            UILabel cashText = CreateLabel("CashText", cashBox, "$0", 32, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.26f));
            SetRect(cashText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-54f, 0f));

            // Chunky Purple Pause Button (top-right corner)
            Button pauseBtn = CreateArcadeButton("Btn_Pause", topBar, "", 28, new Color(0.52f, 0.24f, 0.92f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -14f), new Vector2(96f, 64f), out _);
            CreateIcon("PauseIcon", pauseBtn.transform, MobileIconType.Pause, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(36f, 36f));

            // Chunky Heart HP Bar with smooth white-gold damage-lag trail!
            RectTransform hpBg = CreatePill("PlayerHP_Bg", topBar, new Color(0.12f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -90f), new Vector2(900f, 50f));
            Image hpLagFill = CreateFilledBar("PlayerHP_LagFill", hpBg, whiteSprite, new Color(1f, 0.90f, 0.42f, 0.92f));
            Image hpFill = CreateFilledBar("PlayerHP_Fill", hpBg, whiteSprite, new Color(0.18f, 0.88f, 0.42f));
            UILabel hpText = CreateLabel("PlayerHP_Text", hpBg, "HP 100 / 100", 26, TextAnchor.MiddleCenter, Color.white);
            StretchFull(hpText.rectTransform);
            CreateIcon("HpHeartIcon", hpBg, MobileIconType.Heart, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(72f, 72f));

            // Glowing Gold Perk Progress Bar
            RectTransform upBg = CreatePill("UpgradeMilestone_Bg", topBar, new Color(0.12f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(16f, -150f), new Vector2(900f, 44f));
            Image upFill = CreateFilledBar("UpgradeMilestone_Fill", upBg, whiteSprite, new Color(1f, 0.68f, 0.12f));
            UILabel upText = CreateLabel("UpgradeMilestone_Text", upBg, "IN-RUN PERK: 0 / 4 KILLS", 22, TextAnchor.MiddleCenter, Color.white);
            StretchFull(upText.rectTransform);
            CreateIcon("PerkBoltIcon", upBg, MobileIconType.StarFilled, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(62f, 62f));

            // Keycard / Backtrack Objective Tracker Pill (illustrated VIP Keycard!)
            RectTransform keyObjRoot = CreatePill("KeycardObjective_Pill", hudRoot, new Color(0.88f, 0.44f, 0.10f, 0.98f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -224f), new Vector2(790f, 66f));
            keyObjRoot.GetComponent<Image>().raycastTarget = false;
            CreateIcon("KeyIcon", keyObjRoot, MobileIconType.Keycard, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(56f, 56f));
            UILabel keyObjTxt = CreateLabel("KeyObjText", keyObjRoot, "FIND KEYCARD IN SIDE WING!", 25, TextAnchor.MiddleCenter, Color.white);
            SetRect(keyObjTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(28f, 0f), new Vector2(-72f, 0f));
            keyObjTxt.raycastTarget = false;
            keyObjRoot.gameObject.SetActive(false);

            // Boss HP Bar
            RectTransform bossBarRoot = CreatePill("BossHP_Root", hudRoot, new Color(0.24f, 0.05f, 0.08f, 0.96f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -292f), new Vector2(880f, 56f));
            Image bossFill = CreateFilledBar("BossHP_Fill", bossBarRoot, whiteSprite, new Color(0.95f, 0.18f, 0.24f));
            UILabel bossNameText = CreateLabel("BossHP_Text", bossBarRoot, "BOSS", 26, TextAnchor.MiddleCenter, Color.white);
            StretchFull(bossNameText.rectTransform);

            // Combo Hype Counter Pill
            RectTransform comboRoot = CreateCartoonCard("Combo_Root", hudRoot, new Color(0.10f, 0.12f, 0.22f, 0.94f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -228f), new Vector2(320f, 78f));
            UILabel comboTxt = CreateLabel("ComboText", comboRoot, "4x COMBO!", 28, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.16f));
            SetRect(comboTxt.rectTransform, new Vector2(0f, 0.28f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform comboBarBg = CreatePanel("ComboBarBg", comboRoot, new Color(0.20f, 0.22f, 0.30f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(280f, 12f));
            Image comboBarFill = CreateFilledBar("ComboBarFill", comboBarBg, whiteSprite, new Color(1f, 0.65f, 0.12f));
            comboRoot.gameObject.SetActive(false);

            // Center Combat Banner & Hint Pill
            UILabel bannerText = CreateLabel("CenterBanner", hudRoot, "", 48, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.2f));
            SetRect(bannerText.rectTransform, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 150f));
            bannerText.raycastTarget = false;

            // Sleek bottom-above-controls Toast Hint Pill (never blocks arena combat or overhead signboards!)
            RectTransform hintPanel = CreatePill("TutorialHintPanel", hudRoot, new Color(0.07f, 0.11f, 0.20f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 342f), new Vector2(960f, 64f));
            hintPanel.GetComponent<Image>().raycastTarget = false;
            UILabel hintText = CreateLabel("HintText", hintPanel, "", 21, TextAnchor.MiddleCenter, new Color(0.94f, 0.98f, 1f));
            SetRect(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -10f));
            hintText.raycastTarget = false;
            hintPanel.gameObject.SetActive(false);

            // --- BOTTOM-LEFT: CIRCULAR VIRTUAL JOYSTICK ---
            RectTransform joyZone = CreatePanel("VirtualJoystick_TouchZone", hudRoot, new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 40f), new Vector2(320f, 320f));

            RectTransform joyRing = CreatePanel("Joystick_OuterRing", joyZone, new Color(0.86f, 0.92f, 1f, 0.80f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(240f, 240f));
            joyRing.GetComponent<Image>().sprite = ProceduralUISprites.JoystickBaseRing;
            joyRing.GetComponent<Image>().raycastTarget = false;

            RectTransform joyKnob = CreatePanel("Joystick_Knob", joyRing, new Color(0.24f, 0.86f, 1f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            joyKnob.GetComponent<Image>().sprite = ProceduralUISprites.JoystickKnob;
            joyKnob.GetComponent<Image>().raycastTarget = false;

            RectTransform joyPill = CreatePill("Joystick_CaptionPill", joyZone, new Color(0.08f, 0.12f, 0.20f, 0.90f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(246f, 38f));
            joyPill.GetComponent<Image>().raycastTarget = false;
            UILabel joyLabel = CreateLabel("Joystick_Label", joyPill, "MOVE (DRAG / WASD)", 18, TextAnchor.MiddleCenter, new Color(0.90f, 0.96f, 1f));
            StretchFull(joyLabel.rectTransform);
            joyLabel.raycastTarget = false;

            joystick = joyZone.gameObject.AddComponent<VirtualJoystick>();
            SetField(joystick, "backgroundRing", joyRing);
            SetField(joystick, "handleKnob", joyKnob);
            SetField(joystick, "handleRadius", 78f);

            // --- BOTTOM-RIGHT: 3 GLOSSY ARCADE STANCE BUTTONS ---
            RectTransform stanceGroup = CreateCartoonCard("StanceLock_Panel", hudRoot, new Color(0.07f, 0.10f, 0.18f, 0.92f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 44f), new Vector2(636f, 278f));

            UILabel stanceHdr = CreateLabel("ActiveStanceLabel", stanceGroup, "JAB LOCK (INTERRUPT)", 22, TextAnchor.MiddleCenter, new Color(0.45f, 0.94f, 1f));
            SetRect(stanceHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-20f, 34f));

            Button jabBtn = CreateStanceButton("Btn_Jab", stanceGroup, whiteSprite, new Vector2(-202f, -6f), "1", "JAB", "FAST / COUNTER",
                MobileIconType.StanceJab, new Color(0.14f, 0.72f, 0.96f), out Image jabBg, out Image jabCd);
            Button hookBtn = CreateStanceButton("Btn_Hook", stanceGroup, whiteSprite, new Vector2(0f, -6f), "2", "HOOK", "CROWD SWEEP",
                MobileIconType.StanceHook, new Color(0.96f, 0.48f, 0.14f), out Image hookBg, out Image hookCd);
            Button upperBtn = CreateStanceButton("Btn_Uppercut", stanceGroup, whiteSprite, new Vector2(202f, -6f), "3", "UPPER", "BREAK SHIELD",
                MobileIconType.StanceUppercut, new Color(0.96f, 0.76f, 0.14f), out Image upperBg, out Image upperCd);

            UILabel cdText = CreateLabel("CooldownText", stanceGroup, "STANCE READY  (TAP OR 1/2/3)", 21, TextAnchor.MiddleCenter, Color.white);
            SetRect(cdText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-20f, 32f));

            HUDController hud = hudRoot.gameObject.AddComponent<HUDController>();
            SetField(hud, "hudRoot", hudRoot.gameObject);
            SetField(hud, "hpFillImage", hpFill);
            SetField(hud, "hpLagFillImage", hpLagFill);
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
            SetField(hud, "cooldownOverlayImages", new Image[] { jabCd, hookCd, upperCd });
            SetField(hud, "cooldownTimerText", cdText);
            SetField(hud, "activeStanceLabel", stanceHdr);
            SetField(hud, "bannerText", bannerText);
            SetField(hud, "hintText", hintText);
            SetField(hud, "hintPanel", hintPanel.gameObject);
            SetField(hud, "hurtFlashOverlay", hurtOverlay);
            SetField(hud, "keycardObjectiveRoot", keyObjRoot.gameObject);
            SetField(hud, "keycardObjectiveBg", keyObjRoot.GetComponent<Image>());
            SetField(hud, "keycardObjectiveText", keyObjTxt);

            hudRoot.gameObject.SetActive(false);
            return hud;
        }

        private static Button CreateStanceButton(string name, Transform parent, Sprite whiteSprite,
            Vector2 anchoredPos, string keyNum, string title, string sub, MobileIconType iconType, Color color, out Image bgImg, out Image cdOverlay)
        {
            RectTransform rt = CreateCartoonCard(name, parent, color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(188f, 184f));
            bgImg = rt.GetComponent<Image>();
            bgImg.sprite = ProceduralUISprites.RoundedButton;
            bgImg.type = Image.Type.Sliced;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            rt.gameObject.AddComponent<UIButtonJuice>();

            RectTransform badge = CreatePanel("KeyBadge", rt, new Color(0.06f, 0.09f, 0.16f, 0.92f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(42f, 42f));
            badge.GetComponent<Image>().sprite = ProceduralUISprites.CircleDisc;
            badge.GetComponent<Image>().raycastTarget = false;
            UILabel keyTxt = CreateLabel("KeyText", badge, keyNum, 22, TextAnchor.MiddleCenter, Color.white);
            StretchFull(keyTxt.rectTransform);
            keyTxt.raycastTarget = false;

            CreateIcon("StanceIcon", rt, iconType, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(54f, 54f));

            UILabel t1 = CreateLabel("Title", rt, title, 38, TextAnchor.MiddleCenter, Color.white);
            SetRect(t1.rectTransform, new Vector2(0f, 0.30f), new Vector2(1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            t1.raycastTarget = false;

            RectTransform pill = CreatePill("RolePill", rt, new Color(0.05f, 0.08f, 0.14f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(168f, 40f));
            pill.GetComponent<Image>().raycastTarget = false;
            UILabel t2 = CreateLabel("Sub", pill, sub, 20, TextAnchor.MiddleCenter, Color.white);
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
        // IN-RUN PERK DRAFT MODAL
        // ====================================================================
        private static UpgradePanel BuildUpgradeModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("UpgradeModal_Root", canvasTr, new Color(0.03f, 0.05f, 0.10f, 0.90f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform hdrRibbon = CreateRibbonHeader("PerkHeaderRibbon", modal, new Color(1f, 0.76f, 0.14f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(880f, 118f));
            UILabel header = CreateLabel("Header", hdrRibbon, "CHOOSE BOXING PERK!", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(-120f, -16f));

            UILabel sub = CreateLabel("SubHeader", modal, "Tap a Card or Press [1] / [2] / [3]", 25, TextAnchor.MiddleCenter, new Color(0.84f, 0.93f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 456f), new Vector2(960f, 44f));

            Button[] btns = new Button[3];
            Image[] headers = new Image[3];
            Image[] icons = new Image[3];
            UILabel[] titles = new UILabel[3];
            UILabel[] descs = new UILabel[3];
            UILabel[] ranks = new UILabel[3];

            for (int i = 0; i < 3; i++)
            {
                float y = 205f - i * 305f;
                RectTransform card = CreateCartoonCard("PerkCard_" + i, modal, new Color(0.12f, 0.17f, 0.28f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 266f));
                btns[i] = card.gameObject.AddComponent<Button>();
                btns[i].targetGraphic = card.GetComponent<Image>();
                card.gameObject.AddComponent<UIButtonJuice>();
                UIModalPopIn pop = card.gameObject.AddComponent<UIModalPopIn>();
                pop.delay = i * 0.06f;

                RectTransform topBand = CreatePill("TopBand", card, new Color(0.92f, 0.28f, 0.22f, 1f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(-34f, 82f));
                headers[i] = topBand.GetComponent<Image>();
                headers[i].raycastTarget = false;

                icons[i] = CreateIcon("PerkIcon", topBand, MobileIconType.Glove, Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(64f, 64f));

                titles[i] = CreateLabel("Title", topBand, "PERK", 34, TextAnchor.MiddleCenter, Color.white);
                SetRect(titles[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(28f, 0f), new Vector2(-90f, 0f));
                titles[i].raycastTarget = false;

                ranks[i] = CreateLabel("Rank", card, "RANK 1", 23, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.26f));
                SetRect(ranks[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(-40f, 38f));
                ranks[i].raycastTarget = false;

                descs[i] = CreateLabel("Desc", card, "Description", 27, TextAnchor.MiddleCenter, new Color(0.94f, 0.97f, 1f));
                SetRect(descs[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(-60f, 96f));
                descs[i].raycastTarget = false;
            }

            UpgradePanel panel = modal.gameObject.AddComponent<UpgradePanel>();
            SetField(panel, "rootPanel", modal.gameObject);
            SetField(panel, "cardButtons", btns);
            SetField(panel, "cardHeaders", headers);
            SetField(panel, "cardIcons", icons);
            SetField(panel, "cardTitles", titles);
            SetField(panel, "cardDescriptions", descs);
            SetField(panel, "cardLevelLabels", ranks);
            modal.gameObject.SetActive(false);
            return panel;
        }

        // ====================================================================
        // END-OF-RUN VICTORY / DEFEAT MODAL (SUNBURST + 3 ANIMATED STARS!)
        // ====================================================================
        private static EndPanel BuildEndModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("EndRunModal_Root", canvasTr, new Color(0.02f, 0.04f, 0.09f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Rotating Golden Sunburst behind the Victory header!
            GameObject sunburstObj = null;
            Sprite sunSprite = ProceduralUISprites.VictorySunburst;
            if (sunSprite != null)
            {
                Image sunImg = CreateImage("VictorySunburst", modal, sunSprite, new Color(1f, 0.92f, 0.50f, 0.85f));
                sunImg.raycastTarget = false;
                SetRect(sunImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 580f), new Vector2(880f, 880f));
                sunImg.gameObject.AddComponent<UISpinSlow>().degreesPerSecond = 22f;
                sunburstObj = sunImg.gameObject;
            }

            RectTransform box = CreateCartoonCard("DialogBox", modal, new Color(0.11f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(940f, 1450f));
            box.gameObject.AddComponent<UIModalPopIn>();

            // Protruding Cartoon Ribbon Header Banner!
            RectTransform banner = CreateRibbonHeader("HeaderRibbon", box, new Color(0.16f, 0.84f, 0.36f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(960f, 146f));
            UILabel title = CreateLabel("TitleText", banner, "CHAPTER CLEARED!", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-140f, -18f));

            // 3 Giant Illustrated Star Medallions (pop in sequentially on Victory!)
            Image[] bigStars = new Image[3];
            Vector2[] starPos = { new Vector2(-150f, -138f), new Vector2(0f, -118f), new Vector2(150f, -138f) };
            float[] starSizes = { 112f, 142f, 112f };
            for (int s = 0; s < 3; s++)
            {
                bigStars[s] = CreateIcon("BigStar_" + s, box, MobileIconType.StarEmpty, Color.white,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), starPos[s], new Vector2(starSizes[s], starSizes[s]));
            }

            UILabel sub = CreateLabel("SubtitleText", box, "", 23, TextAnchor.MiddleCenter, new Color(0.88f, 0.95f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(860f, 58f));

            RectTransform statsBg = CreateCartoonCard("StatsBox", box, new Color(0.07f, 0.10f, 0.18f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -284f), new Vector2(860f, 224f));
            UILabel stats = CreateLabel("StatsText", statsBg, "", 26, TextAnchor.MiddleCenter, Color.white);
            SetRect(stats.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -20f));

            // Illustrated 3-Star Goals Card (zero ASCII [*] boxes!)
            RectTransform starsBg = CreateCartoonCard("StarsBox", box, new Color(0.07f, 0.10f, 0.18f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -524f), new Vector2(860f, 232f));
            UILabel stars = CreateLabel("StarsHeader", starsBg, "3-STAR GOALS (0 / 3)", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.26f));
            SetRect(stars.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-32f, 36f));

            Image[] goalIcons = new Image[3];
            UILabel[] goalLbls = new UILabel[3];
            for (int g = 0; g < 3; g++)
            {
                float gy = -66f - g * 54f;
                goalIcons[g] = CreateIcon("GoalStar_" + g, starsBg, MobileIconType.StarEmpty, Color.white,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(46f, gy), new Vector2(42f, 42f));
                goalLbls[g] = CreateLabel("GoalTxt_" + g, starsBg, "Goal", 24, TextAnchor.MiddleLeft, Color.white);
                SetRect(goalLbls[g].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(46f, gy), new Vector2(-130f, 42f));
            }

            Button watchAdBtn = CreateArcadeButton("Btn_WatchAd", box, "WATCH AD (3s) FOR 2x CASH!", 28, new Color(0.98f, 0.64f, 0.12f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 514f), new Vector2(840f, 108f), out UILabel watchAdTxt);
            CreateIcon("AdIcon", watchAdBtn.transform, MobileIconType.VideoAd, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 3f), new Vector2(62f, 62f));
            watchAdBtn.GetComponent<UIButtonJuice>().idlePulse = true;

            Button cpBtn = CreateArcadeButton("Btn_Checkpoint", box, "RESPAWN AT CHECKPOINT", 29, new Color(0.14f, 0.72f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 388f), new Vector2(840f, 102f), out _);

            Button nextBtn = CreateArcadeButton("Btn_NextLevel", box, "NEXT CHAPTER  ->", 34, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 388f), new Vector2(840f, 104f), out _);

            Button shopBtn = CreateArcadeButton("Btn_Shop", box, "FIGHT SHOP  (UPGRADE)", 31, new Color(0.60f, 0.28f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 264f), new Vector2(840f, 100f), out _);

            Button retryBtn = CreateArcadeButton("Btn_Retry", box, "RETRY [R]", 29, new Color(0.18f, 0.54f, 0.94f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-215f, 136f), new Vector2(405f, 100f), out _);

            Button menuBtn = CreateArcadeButton("Btn_MainMenu", box, "MAIN MENU", 29, new Color(0.28f, 0.33f, 0.44f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(215f, 136f), new Vector2(405f, 100f), out _);

            EndPanel ep = modal.gameObject.AddComponent<EndPanel>();
            SetField(ep, "rootPanel", modal.gameObject);
            SetField(ep, "victorySunburstObj", sunburstObj);
            SetField(ep, "headerBanner", banner.GetComponent<Image>());
            SetField(ep, "titleText", title);
            SetField(ep, "subtitleText", sub);
            SetField(ep, "statsText", stats);
            SetField(ep, "starsText", stars);
            SetField(ep, "bigStarImages", bigStars);
            SetField(ep, "goalCheckIcons", goalIcons);
            SetField(ep, "goalLabels", goalLbls);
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
        // COMMERCIAL MOBILE MENU FLOW (HOME / CAMPAIGN MAP / SHOP / SETTINGS)
        // ====================================================================
        private static MenuFlowController BuildMenuFlow(Transform canvasTr, Sprite whiteSprite, LevelDefinitionSO[] levels, MetaUpgradeSO[] metaUpgrades)
        {
            GameObject flowObj = new GameObject("MenuFlowController_Root");
            RectTransform flowRt = flowObj.AddComponent<RectTransform>();
            flowRt.SetParent(canvasTr, false);
            StretchFull(flowRt);
            MenuFlowController flow = flowObj.AddComponent<MenuFlowController>();

            // ----------------------------------------------------------------
            // 1. HOME SCREEN (MAIN MENU — LOGO + 3D BOXER + RPG GEAR SLOTS!)
            // ----------------------------------------------------------------
            RectTransform mainPanel = CreatePanel("Screen_MainMenu", flowRt, new Color(0f, 0f, 0f, 0f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mainPanel.GetComponent<Image>().raycastTarget = false;

            // Subtle translucent dark footer for crisp Play button contrast (keeping the Boxing Ring bright!)
            RectTransform bottomShade = CreatePanel("BottomVignette", mainPanel, new Color(0.05f, 0.08f, 0.16f, 0.52f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 385f));
            bottomShade.GetComponent<Image>().raycastTarget = false;

            // AAA Custom Metallic Logo at Top Center
            Sprite logoSprite = LoadResourceSprite("UI/IronKnuckleLogo");
            if (logoSprite != null)
            {
                Image logoImg = CreateImage("IronKnuckle_Logo", mainPanel, logoSprite, Color.white);
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
                SetRect(logoImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(610f, 385f));
            }
            else
            {
                UILabel fallbackTitle = CreateLabel("FallbackTitle", mainPanel, "IRON KNUCKLE", 68, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.18f));
                SetRect(fallbackTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(820f, 120f));
            }

            // 4 Interactive Illustrated RPG Gear Slots Flanking the Live 3D Boxer
            Image[] homeGearFrames = new Image[4];
            UILabel[] homeGearLvls = new UILabel[4];
            string[] gearLabels = { "GLOVES", "IRON CHIN", "FOOTWORK", "MAGNET" };
            MobileIconType[] gearIcons = { MobileIconType.Glove, MobileIconType.Shield, MobileIconType.Boot, MobileIconType.Magnet };
            Vector2[] gearPositions = {
                new Vector2(-415f, 100f),
                new Vector2(-415f, -125f),
                new Vector2(415f, 100f),
                new Vector2(415f, -125f)
            };

            for (int i = 0; i < 4; i++)
            {
                RectTransform slot = CreateGearSlot("HomeGearSlot_" + i, mainPanel, new Color(0.55f, 0.66f, 0.82f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), gearPositions[i], new Vector2(184f, 184f));
                homeGearFrames[i] = slot.GetComponent<Image>();

                Button slotBtn = slot.gameObject.AddComponent<Button>();
                slotBtn.targetGraphic = homeGearFrames[i];
                slotBtn.onClick.AddListener(() => flow.ShowShop(false));

                // Full-color illustrated 256x256 icon (Color.white preserves vibrant painted art!)
                CreateIcon("Icon", slot, gearIcons[i], Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(96f, 96f));

                RectTransform nameStrip = CreatePill("GearNamePill", slot, new Color(0.05f, 0.08f, 0.16f, 0.96f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(160f, 38f));
                nameStrip.GetComponent<Image>().raycastTarget = false;
                UILabel gLbl = CreateLabel("GearName", nameStrip, gearLabels[i], 23, TextAnchor.MiddleCenter, Color.white);
                StretchFull(gLbl.rectTransform);
                gLbl.raycastTarget = false;

                RectTransform lvBadge = CreatePill("LvBadge", slot, new Color(0.08f, 0.14f, 0.26f, 0.98f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(114f, 40f));
                lvBadge.GetComponent<Image>().raycastTarget = false;
                homeGearLvls[i] = CreateLabel("LvTxt", lvBadge, "LV 0", 23, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.24f));
                StretchFull(homeGearLvls[i].rectTransform);
                homeGearLvls[i].raycastTarget = false;
            }

            // Boxer Evolution Ribbon above Play Button
            RectTransform evoRibbon = CreatePill("EvolutionRibbon", mainPanel, new Color(0.10f, 0.16f, 0.28f, 0.96f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 320f), new Vector2(620f, 54f));
            UILabel menuEvoTxt = CreateLabel("EvoLabel", evoRibbon, "TIER 1: STREET TAPE WRAPS", 23, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.26f));
            StretchFull(menuEvoTxt.rectTransform);

            // Giant Juicy Green PLAY Button with subtle breathing CTA pulse!
            Button playBtn = CreateArcadeButton("Btn_Play", mainPanel, "PLAY  CH 1", 40, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(580f, 118f), out UILabel playLbl);
            playBtn.GetComponent<UIButtonJuice>().idlePulse = true;
            CreateIcon("PlayTriIcon", playBtn.transform, MobileIconType.Play, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 4f), new Vector2(52f, 52f));
            playBtn.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxType.ButtonClick);
                if (GameManager.Instance != null) GameManager.Instance.StartLevel(SaveManager.Data.highestUnlockedLevel);
            });

            // ----------------------------------------------------------------
            // 2. CAMPAIGN MAP SCREEN (5 CONNECTED CITY DISTRICT MEDALLIONS!)
            // ----------------------------------------------------------------
            RectTransform levelPanel = CreatePanel("Screen_CampaignMap", flowRt, new Color(0.05f, 0.08f, 0.15f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Stylized Illustrated City District Map Backdrop
            Sprite mapBgSprite = LoadResourceSprite("UI/CampaignMapBG");
            if (mapBgSprite != null)
            {
                Image mapBg = CreateImage("CampaignMapBG", levelPanel, mapBgSprite, new Color(0.88f, 0.90f, 0.96f, 1f));
                mapBg.preserveAspect = true;
                mapBg.raycastTarget = false;
                // Center portrait map cleanly in both 9:16 mobile & 16:9 desktop
                SetRect(mapBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1080f, 1620f));
            }

            // Map Container (centered coordinate space for winding nodes & connectors)
            RectTransform mapStage = CreatePanel("CampaignMap_Stage", levelPanel, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(1040f, 1280f));
            mapStage.GetComponent<Image>().raycastTarget = false;

            // Node positions mapped right onto the 5 city districts from bottom (Alley) -> top (Penthouse)!
            Vector2[] nodePos = new Vector2[]
            {
                new Vector2(-130f, -430f), // Ch 1 Back Alley
                new Vector2(145f, -215f),  // Ch 2 Underground Gym
                new Vector2(-125f, 15f),   // Ch 3 Parking Garage
                new Vector2(115f, 235f),   // Ch 4 Nightclub VIP
                new Vector2(-35f, 455f)    // Ch 5 Loan Shark Penthouse
            };

            // Glowing Winding Trail Connectors between Nodes 1->2->3->4->5
            Image[] pathSegments = new Image[4];
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = nodePos[s];
                Vector2 b = nodePos[s + 1];
                Vector2 mid = (a + b) * 0.5f;
                float dist = Vector2.Distance(a, b);
                float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

                RectTransform seg = CreatePill("MapPath_" + s, mapStage, new Color(1f, 0.84f, 0.22f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mid, new Vector2(dist, 22f));
                seg.localRotation = Quaternion.Euler(0f, 0f, angle);
                seg.GetComponent<Image>().raycastTarget = false;
                pathSegments[s] = seg.GetComponent<Image>();
            }

            Button[] chapBtns = new Button[5];
            Image[] chapMedallions = new Image[5];
            Image[] chapSelRings = new Image[5];
            UILabel[] chapNums = new UILabel[5];
            Image[] chapLocks = new Image[5];
            Image[] chapStars = new Image[15];
            string[] shortNames = { "BACK ALLEY", "GYM TURF", "GARAGE", "NIGHTCLUB", "PENTHOUSE" };

            for (int i = 0; i < 5; i++)
            {
                RectTransform nodeRoot = CreatePanel("ChapterNode_" + (i + 1), mapStage, new Color(0f, 0f, 0f, 0f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), nodePos[i], new Vector2(170f, 170f));
                nodeRoot.GetComponent<Image>().raycastTarget = false;

                // Outer golden selection glow ring
                RectTransform selRing = CreatePanel("SelRing", nodeRoot, new Color(1f, 0.92f, 0.24f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(154f, 154f));
                selRing.GetComponent<Image>().sprite = ProceduralUISprites.CircleDisc;
                selRing.GetComponent<Image>().raycastTarget = false;
                chapSelRings[i] = selRing.GetComponent<Image>();

                // Circular Chapter Medallion Button
                RectTransform med = CreatePanel("Medallion", nodeRoot, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
                Image medImg = med.GetComponent<Image>();
                medImg.sprite = ProceduralUISprites.ChapterMedallion;
                chapMedallions[i] = medImg;

                chapBtns[i] = med.gameObject.AddComponent<Button>();
                chapBtns[i].targetGraphic = medImg;

                // Big Chapter Number
                chapNums[i] = CreateLabel("Num", med, (i + 1).ToString(), 52, TextAnchor.MiddleCenter, Color.white);
                StretchFull(chapNums[i].rectTransform);
                chapNums[i].raycastTarget = false;

                // Padlock Icon (shown when locked)
                chapLocks[i] = CreateIcon("LockIcon", med, MobileIconType.Lock, new Color(0.82f, 0.86f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62f, 62f));

                // 3 Crisp Stars hovering above the medallion
                float[] starX = { -40f, 0f, 40f };
                float[] starY = { 76f, 86f, 76f };
                for (int st = 0; st < 3; st++)
                {
                    chapStars[i * 3 + st] = CreateIcon($"Star_{st}", nodeRoot, MobileIconType.StarEmpty, Color.white,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(starX[st], starY[st]), new Vector2(36f, 36f));
                }

                // Crisp District Name Tag Ribbon below medallion
                RectTransform tag = CreatePill("NameTag", nodeRoot, new Color(0.05f, 0.08f, 0.16f, 0.98f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(226f, 44f));
                tag.GetComponent<Image>().raycastTarget = false;
                UILabel tagLbl = CreateLabel("TagTxt", tag, shortNames[i], 23, TextAnchor.MiddleCenter, Color.white);
                StretchFull(tagLbl.rectTransform);
                tagLbl.raycastTarget = false;
            }

            // Bottom Selected Chapter Action Drawer (above Bottom Nav Bar)
            RectTransform drawer = CreateCartoonCard("SelectedChapter_Drawer", levelPanel, new Color(0.09f, 0.14f, 0.25f, 0.98f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 174f), new Vector2(990f, 206f));

            UILabel mapSelTitle = CreateLabel("SelTitle", drawer, "CHAPTER 1: BACK ALLEY", 36, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.22f));
            SetRect(mapSelTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -18f), new Vector2(650f, 54f));

            UILabel mapSelMeta = CreateLabel("SelMeta", drawer, "BOSS: Knuckles | STARS: 0/3", 25, TextAnchor.MiddleLeft, Color.white);
            SetRect(mapSelMeta.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 20f), new Vector2(650f, 108f));

            Button mapFightBtn = CreateArcadeButton("Btn_MapFight", drawer, "FIGHT!", 36, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(256f, 132f), out UILabel mapFightTxt);

            // ----------------------------------------------------------------
            // 3. FIGHT SHOP / HERO UPGRADES SCREEN (RPG GEAR CARD STYLE!)
            // ----------------------------------------------------------------
            RectTransform shopPanel = CreatePanel("Screen_FightShop", flowRt, new Color(0.05f, 0.08f, 0.14f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Top 4 Live Hero Stat Chips Row (Reference Image 2 style!)
            RectTransform statRow = CreatePanel("ShopStatRow", shopPanel, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(980f, 108f));
            statRow.GetComponent<Image>().raycastTarget = false;

            UILabel statHp = CreateStatChip(statRow, "HEALTH", "100", MobileIconType.Heart, Color.white, -366f);
            UILabel statDmg = CreateStatChip(statRow, "ATTACK", "100%", MobileIconType.Glove, Color.white, -122f);
            UILabel statSpd = CreateStatChip(statRow, "SPEED", "100%", MobileIconType.Boot, Color.white, 122f);
            UILabel statCash = CreateStatChip(statRow, "BONUS $", "+0%", MobileIconType.Coin, Color.white, 366f);

            // Evolution Milestone Strip
            RectTransform shopEvoPill = CreatePill("ShopEvoBanner", shopPanel, new Color(0.16f, 0.24f, 0.44f, 0.98f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(980f, 58f));
            UILabel shopEvoTxt = CreateLabel("ShopEvoTxt", shopEvoPill, "TIER 1: STREET TAPE WRAPS", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.24f));
            StretchFull(shopEvoTxt.rectTransform);

            // 6 Rich RPG Upgrade Cards with 6 Unique Illustrated Icons!
            MobileIconType[] shopIcons = {
                MobileIconType.Glove,
                MobileIconType.Shield,
                MobileIconType.Boot,
                MobileIconType.Magnet,
                MobileIconType.Crit,
                MobileIconType.Vampire
            };
            int shopCount = shopIcons.Length;
            GameObject[] shopCardRoots = new GameObject[shopCount];
            Button[] shopBuyBtns = new Button[shopCount];
            Image[] shopSlotFrames = new Image[shopCount];
            UILabel[] shopSlotLvs = new UILabel[shopCount];
            UILabel[] shopTitles = new UILabel[shopCount];
            UILabel[] shopDescs = new UILabel[shopCount];
            UILabel[] shopCosts = new UILabel[shopCount];
            Image[] shopFillBars = new Image[shopCount];

            for (int i = 0; i < shopCount; i++)
            {
                float y = -320f - i * 206f;
                RectTransform card = CreateCartoonCard("ShopCard_" + i, shopPanel, new Color(0.13f, 0.20f, 0.34f, 0.98f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(980f, 192f));
                shopCardRoots[i] = card.gameObject;

                // Left Chamfered Rarity Gear Slot Frame
                RectTransform slot = CreateGearSlot("RaritySlot", card, new Color(0.55f, 0.66f, 0.82f),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(142f, 142f));
                shopSlotFrames[i] = slot.GetComponent<Image>();

                CreateIcon("UpgradeIcon", slot, shopIcons[i], Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(92f, 92f));

                RectTransform lvPill = CreatePill("LvPill", slot, new Color(0.06f, 0.10f, 0.20f, 0.98f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(96f, 34f));
                shopSlotLvs[i] = CreateLabel("LvBadgeTxt", lvPill, "LV 0", 19, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.24f));
                StretchFull(shopSlotLvs[i].rectTransform);

                // Middle Info + Level Progress Bar
                shopTitles[i] = CreateLabel("Title", card, "UPGRADE", 28, TextAnchor.MiddleLeft, Color.white);
                SetRect(shopTitles[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -14f), new Vector2(536f, 40f));

                shopDescs[i] = CreateLabel("Desc", card, "Description", 21, TextAnchor.MiddleLeft, new Color(0.90f, 0.96f, 1f));
                SetRect(shopDescs[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(182f, -2f), new Vector2(536f, 82f));

                RectTransform barBg = CreatePill("LvBarBg", card, new Color(0.06f, 0.09f, 0.16f, 1f),
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(182f, 16f), new Vector2(510f, 22f));
                shopFillBars[i] = CreateFilledBar("LvBarFill", barBg, whiteSprite, new Color(0.24f, 0.84f, 1f));

                // Right Juicy 3D BUY Button
                shopBuyBtns[i] = CreateArcadeButton("Btn_Buy_" + i, card, "BUY\n$50", 27, new Color(0.16f, 0.84f, 0.36f),
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(218f, 134f), out shopCosts[i]);
            }

            // Gradual Unlock Teaser Pill (shows what unlocks after clearing the next chapter!)
            RectTransform shopUnlockPill = CreatePill("ShopUnlockHintPill", shopPanel, new Color(0.10f, 0.15f, 0.28f, 0.96f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 266f), new Vector2(940f, 68f));
            CreateIcon("UnlockLockIcon", shopUnlockPill, MobileIconType.Lock, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(44f, 44f));
            UILabel shopUnlockTxt = CreateLabel("ShopUnlockHintTxt", shopUnlockPill, "CLEAR CHAPTER 1 TO UNLOCK: DEBT MAGNET!", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f));
            SetRect(shopUnlockTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(22f, 0f), new Vector2(-64f, 0f));

            // Close Shop button (especially handy when opened from End Screen)
            Button shopCloseBtn = CreateArcadeButton("Btn_ShopClose", shopPanel, "DONE", 25, new Color(0.24f, 0.32f, 0.46f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(320f, 68f), out _);
            shopCloseBtn.onClick.AddListener(() => flow.CloseShop());

            // ----------------------------------------------------------------
            // 4. SETTINGS PANEL (AUDIO SLIDERS + RESET SAVE)
            // ----------------------------------------------------------------
            RectTransform settingsPanel = CreatePanel("Screen_Settings", flowRt, new Color(0.03f, 0.05f, 0.10f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform setBox = CreateCartoonCard("SettingsBox", settingsPanel, new Color(0.11f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 1020f));
            setBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform setHdr = CreateRibbonHeader("SetHeader", setBox, new Color(0.16f, 0.62f, 0.98f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(910f, 134f));
            UILabel setTitle = CreateLabel("Title", setHdr, "AUDIO & SETTINGS", 40, TextAnchor.MiddleCenter, Color.white);
            SetRect(setTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(-120f, -16f));

            Slider masterSl = CreateVolumeSlider(setBox, "MASTER VOLUME", -180f, whiteSprite, new Color(0.20f, 0.82f, 1f), out UILabel masterVal);
            Slider musicSl  = CreateVolumeSlider(setBox, "MUSIC VOLUME",  -345f, whiteSprite, new Color(0.68f, 0.38f, 0.98f), out UILabel musicVal);
            Slider sfxSl    = CreateVolumeSlider(setBox, "SFX VOLUME",    -510f, whiteSprite, new Color(1f, 0.68f, 0.16f), out UILabel sfxVal);

            Button resetSaveBtn = CreateArcadeButton("Btn_ResetSave", setBox, "RESET ALL SAVE DATA", 27, new Color(0.84f, 0.22f, 0.26f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 168f), new Vector2(740f, 94f), out _);
            resetSaveBtn.onClick.AddListener(() => flow.OnResetSaveClicked());

            Button setBackBtn = CreateArcadeButton("Btn_SettingsBack", setBox, "DONE & SAVE", 30, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(740f, 100f), out _);
            setBackBtn.onClick.AddListener(() => flow.CloseSettings());

            // ----------------------------------------------------------------
            // 5. PERSISTENT TOP RESOURCE BAR (POWER / STARS / BANK CASH)
            // ----------------------------------------------------------------
            RectTransform topChrome = CreatePanel("TopResourceBar", flowRt, new Color(0.05f, 0.08f, 0.14f, 0.90f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 112f));

            RectTransform topRow = CreatePanel("TopPillsContainer", topChrome, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 76f));
            topRow.GetComponent<Image>().raycastTarget = false;

            UILabel topPowerTxt = CreateCurrencyPill(topRow, "PowerPill", "100", MobileIconType.Trophy,
                new Color(1f, 0.82f, 0.18f), new Color(0.16f, 0.24f, 0.42f), Color.white, -334f, 304f);
            UILabel topStarsTxt = CreateCurrencyPill(topRow, "StarsPill", "0 / 15", MobileIconType.StarFilled,
                Color.white, new Color(0.16f, 0.24f, 0.42f), new Color(1f, 0.92f, 0.32f), 0f, 294f);
            UILabel topCashTxt = CreateCurrencyPill(topRow, "CashPill", "$0", MobileIconType.Coin,
                Color.white, new Color(0.08f, 0.34f, 0.20f), new Color(1f, 0.92f, 0.28f), 334f, 304f);

            // ----------------------------------------------------------------
            // 6. PERSISTENT BOTTOM MOBILE NAV BAR (HOME | CHAPTERS | SHOP | SETTINGS)
            // ----------------------------------------------------------------
            RectTransform bottomNav = CreatePanel("BottomMobileNavBar", flowRt, new Color(0.06f, 0.09f, 0.16f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 172f));

            // Bright top accent border line
            RectTransform navLine = CreatePanel("NavTopTrim", bottomNav, new Color(0.98f, 0.76f, 0.18f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            navLine.GetComponent<Image>().raycastTarget = false;

            RectTransform navTabsHolder = CreatePanel("NavTabsHolder", bottomNav, new Color(0f, 0f, 0f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1028f, 144f));
            navTabsHolder.GetComponent<Image>().raycastTarget = false;

            Image[] navBgs = new Image[4];
            string[] tabLabels = { "HOME", "CHAPTERS", "SHOP", "SETTINGS" };
            MobileIconType[] tabIcons = { MobileIconType.Home, MobileIconType.Map, MobileIconType.Shop, MobileIconType.Gear };
            GameObject shopDot = null;

            for (int t = 0; t < 4; t++)
            {
                float x = -381f + t * 254f;
                RectTransform tabRt = CreateArcadePanel("NavTab_" + tabLabels[t], navTabsHolder, new Color(0.14f, 0.19f, 0.28f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(240f, 136f));
                navBgs[t] = tabRt.GetComponent<Image>();

                Button tabBtn = tabRt.gameObject.AddComponent<Button>();
                tabBtn.targetGraphic = navBgs[t];
                tabRt.gameObject.AddComponent<UIButtonJuice>();

                CreateIcon("TabIcon", tabRt, tabIcons[t], Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(62f, 62f));

                // Crisp high-contrast dark pill backing behind bottom nav text so labels are 100% readable!
                RectTransform lblPill = CreatePill("TabLabelPill", tabRt, new Color(0.05f, 0.08f, 0.16f, 0.92f),
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(212f, 40f));
                lblPill.GetComponent<Image>().raycastTarget = false;
                UILabel tLbl = CreateLabel("TabLabel", lblPill, tabLabels[t], 26, TextAnchor.MiddleCenter, Color.white);
                StretchFull(tLbl.rectTransform);
                tLbl.raycastTarget = false;

                if (t == 0) tabBtn.onClick.AddListener(() => flow.ShowMainMenu());
                else if (t == 1) tabBtn.onClick.AddListener(() => flow.ShowLevelSelect());
                else if (t == 2)
                {
                    tabBtn.onClick.AddListener(() => flow.ShowShop(false));
                    RectTransform dot = CreatePanel("ShopNotifDot", tabRt, new Color(1f, 0.20f, 0.26f, 1f),
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-18f, -18f), new Vector2(30f, 30f));
                    dot.GetComponent<Image>().sprite = ProceduralUISprites.CircleDisc;
                    dot.GetComponent<Image>().raycastTarget = false;
                    shopDot = dot.gameObject;
                }
                else if (t == 3) tabBtn.onClick.AddListener(() => flow.ShowSettings(false));
            }

            // ----------------------------------------------------------------
            // 7. LOADING SCREEN
            // ----------------------------------------------------------------
            RectTransform loadPanel = CreatePanel("Screen_Loading", flowRt, new Color(0.05f, 0.08f, 0.14f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            UILabel loadTitle = CreateLabel("LoadTitle", loadPanel, "CHAPTER 1: BACK ALLEY", 48, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.22f));
            SetRect(loadTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(940f, 96f));

            RectTransform loadBarBg = CreatePill("LoadBarBg", loadPanel, new Color(0.14f, 0.18f, 0.28f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 44f));
            Image loadBarFill = CreateFilledBar("LoadBarFill", loadBarBg, whiteSprite, new Color(0.18f, 0.88f, 0.42f));

            UILabel loadTip = CreateLabel("LoadTip", loadPanel, "TIP: Watch for open Side Wings to grab Keycards!", 26, TextAnchor.MiddleCenter, new Color(0.86f, 0.94f, 1f));
            SetRect(loadTip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -108f), new Vector2(900f, 120f));

            // ----------------------------------------------------------------
            // 8. PAUSE MENU OVERLAY
            // ----------------------------------------------------------------
            RectTransform pausePanel = CreatePanel("Screen_Pause", flowRt, new Color(0.02f, 0.04f, 0.09f, 0.86f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform pauseBox = CreateCartoonCard("PauseBox", pausePanel, new Color(0.11f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 820f));
            pauseBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform pauseHdr = CreateRibbonHeader("PauseHeader", pauseBox, new Color(0.54f, 0.26f, 0.96f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(830f, 134f));
            UILabel pauseTitle = CreateLabel("PauseTitle", pauseHdr, "PAUSED", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(pauseTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(-120f, -16f));

            Button resumeBtn = CreateArcadeButton("Btn_Resume", pauseBox, "RESUME FIGHT", 32, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(680f, 108f), out _);
            resumeBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ResumeGame(); });

            Button pauseSetBtn = CreateArcadeButton("Btn_PauseSettings", pauseBox, "SETTINGS  (AUDIO)", 30, new Color(0.18f, 0.54f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -318f), new Vector2(680f, 104f), out _);
            pauseSetBtn.onClick.AddListener(() => flow.ShowSettings(true));

            Button pauseRestartBtn = CreateArcadeButton("Btn_PauseRestart", pauseBox, "RESTART CHAPTER", 30, new Color(0.96f, 0.56f, 0.12f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -454f), new Vector2(680f, 104f), out _);
            pauseRestartBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.Restart(); });

            Button pauseMenuBtn = CreateArcadeButton("Btn_PauseMainMenu", pauseBox, "MAIN MENU", 30, new Color(0.30f, 0.34f, 0.44f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -590f), new Vector2(680f, 104f), out _);
            pauseMenuBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu(); });

            // ----------------------------------------------------------------
            // 9. MOCK 3-SECOND REWARDED AD OVERLAY
            // ----------------------------------------------------------------
            RectTransform adPanel = CreatePanel("Screen_MockAd", flowRt, new Color(0.01f, 0.02f, 0.05f, 0.95f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform adBox = CreateCartoonCard("MockAdBox", adPanel, new Color(0.11f, 0.16f, 0.26f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 880f));

            UILabel adTag = CreateLabel("AdTag", adBox, "SPONSORED REWARDED AD  (MOCK)", 24, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.20f));
            SetRect(adTag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(820f, 44f));

            UILabel adBody = CreateLabel("AdBody", adBox, "IRON KNUCKLE GYM GEAR\nTRAIN HARDER. HIT HEAVIER.\n2x CASH BONUS UNLOCKING...", 36, TextAnchor.MiddleCenter, Color.white);
            SetRect(adBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 92f), new Vector2(800f, 240f));

            UILabel adCountTxt = CreateLabel("AdCountdown", adBox, "REWARD IN 3s...", 32, TextAnchor.MiddleCenter, new Color(0.45f, 0.95f, 1f));
            SetRect(adCountTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(760f, 52f));

            RectTransform adBarBg = CreatePill("AdBarBg", adBox, new Color(0.06f, 0.09f, 0.15f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -184f), new Vector2(760f, 38f));
            Image adBarFill = CreateFilledBar("AdBarFill", adBarBg, whiteSprite, new Color(0.18f, 0.88f, 0.42f));

            Button adClaimBtn = CreateArcadeButton("Btn_ClaimAd", adBox, "WATCHING SPONSOR...", 30, new Color(0.16f, 0.84f, 0.36f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(740f, 114f), out UILabel adClaimTxt);

            // Wire ALL MenuFlowController fields cleanly!
            SetField(flow, "topResourceBar", topChrome.gameObject);
            SetField(flow, "topPowerText", topPowerTxt);
            SetField(flow, "topStarsText", topStarsTxt);
            SetField(flow, "topCashText", topCashTxt);
            SetField(flow, "bottomNavBar", bottomNav.gameObject);
            SetField(flow, "navTabBackgrounds", navBgs);
            SetField(flow, "shopNotifDot", shopDot);

            SetField(flow, "mainMenuPanel", mainPanel.gameObject);
            SetField(flow, "levelSelectPanel", levelPanel.gameObject);
            SetField(flow, "shopPanel", shopPanel.gameObject);
            SetField(flow, "settingsPanel", settingsPanel.gameObject);
            SetField(flow, "loadingPanel", loadPanel.gameObject);
            SetField(flow, "pausePanel", pausePanel.gameObject);
            SetField(flow, "mockAdPanel", adPanel.gameObject);

            SetField(flow, "menuEvolutionText", menuEvoTxt);
            SetField(flow, "playButtonLabel", playLbl);
            SetField(flow, "homeGearSlotFrames", homeGearFrames);
            SetField(flow, "homeGearLevelTexts", homeGearLvls);

            SetField(flow, "chapterButtons", chapBtns);
            SetField(flow, "chapterNodeMedallions", chapMedallions);
            SetField(flow, "chapterNodeSelectionRings", chapSelRings);
            SetField(flow, "chapterNodeNumbers", chapNums);
            SetField(flow, "chapterNodeLockIcons", chapLocks);
            SetField(flow, "chapterNodeStars", chapStars);
            SetField(flow, "chapterPathSegments", pathSegments);
            SetField(flow, "mapSelectedTitle", mapSelTitle);
            SetField(flow, "mapSelectedMeta", mapSelMeta);
            SetField(flow, "mapFightButton", mapFightBtn);
            SetField(flow, "mapFightButtonText", mapFightTxt);

            SetField(flow, "shopStatHpText", statHp);
            SetField(flow, "shopStatDmgText", statDmg);
            SetField(flow, "shopStatSpdText", statSpd);
            SetField(flow, "shopStatCashText", statCash);
            SetField(flow, "shopEvolutionBanner", shopEvoTxt);
            SetField(flow, "shopCardRoots", shopCardRoots);
            SetField(flow, "shopUnlockHintRoot", shopUnlockPill.gameObject);
            SetField(flow, "shopUnlockHintText", shopUnlockTxt);
            SetField(flow, "shopBuyButtons", shopBuyBtns);
            SetField(flow, "shopSlotFrames", shopSlotFrames);
            SetField(flow, "shopSlotLevelBadges", shopSlotLvs);
            SetField(flow, "shopItemTitleTexts", shopTitles);
            SetField(flow, "shopItemDescTexts", shopDescs);
            SetField(flow, "shopItemCostTexts", shopCosts);
            SetField(flow, "shopLevelFillBars", shopFillBars);

            SetField(flow, "masterSlider", masterSl);
            SetField(flow, "musicSlider", musicSl);
            SetField(flow, "sfxSlider", sfxSl);
            SetField(flow, "masterValText", masterVal);
            SetField(flow, "musicValText", musicVal);
            SetField(flow, "sfxValText", sfxVal);

            SetField(flow, "loadingTitleText", loadTitle);
            SetField(flow, "loadingTipText", loadTip);
            SetField(flow, "loadingFillBar", loadBarFill);

            SetField(flow, "adCountdownText", adCountTxt);
            SetField(flow, "adProgressBar", adBarFill);
            SetField(flow, "adClaimCloseButton", adClaimBtn);
            SetField(flow, "adClaimButtonText", adClaimTxt);

            flow.Initialize(levels, metaUpgrades);
            flow.HideAllMenus();
            return flow;
        }

        // ====================================================================
        // MOBILE UI PRIMITIVE HELPERS
        // ====================================================================
        private static UILabel CreateCurrencyPill(Transform parent, string name, string initialText, MobileIconType icon,
            Color iconCol, Color bgCol, Color txtCol, float xPos, float width)
        {
            RectTransform pill = CreatePill(name, parent, bgCol,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(width, 64f));
            CreateIcon("Icon", pill, icon, iconCol,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(56f, 56f));
            UILabel lbl = CreateLabel("Val", pill, initialText, 30, TextAnchor.MiddleCenter, txtCol);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-56f, 0f));
            return lbl;
        }

        private static UILabel CreateStatChip(Transform parent, string label, string value, MobileIconType icon, Color iconCol, float xPos)
        {
            RectTransform chip = CreateCartoonCard("Stat_" + label, parent, new Color(0.14f, 0.21f, 0.36f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(232f, 106f));
            CreateIcon("Icon", chip, icon, iconCol,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(64f, 64f));
            UILabel valLbl = CreateLabel("Val", chip, value, 30, TextAnchor.MiddleLeft, Color.white);
            SetRect(valLbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(40f, -4f), new Vector2(-84f, 0f));
            UILabel subLbl = CreateLabel("Sub", chip, label, 18, TextAnchor.MiddleLeft, new Color(0.76f, 0.86f, 0.98f));
            SetRect(subLbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40f, 4f), new Vector2(-84f, 0f));
            return valLbl;
        }

        private static Slider CreateVolumeSlider(Transform parent, string label, float yOffset, Sprite whiteSprite, Color fillCol, out UILabel valLabel)
        {
            UILabel title = CreateLabel(label + "_Lbl", parent, label, 26, TextAnchor.MiddleLeft, Color.white);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, yOffset), new Vector2(520f, 42f));

            valLabel = CreateLabel(label + "_Val", parent, "85%", 26, TextAnchor.MiddleRight, fillCol);
            SetRect(valLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, yOffset), new Vector2(160f, 42f));

            GameObject slObj = new GameObject(label + "_Slider");
            RectTransform slRt = slObj.AddComponent<RectTransform>();
            slRt.SetParent(parent, false);
            SetRect(slRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset - 56f), new Vector2(760f, 52f));

            RectTransform bg = CreatePill("Background", slRt, new Color(0.06f, 0.09f, 0.14f, 1f),
                new Vector2(0f, 0.22f), new Vector2(1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform fillArea = CreatePanel("Fill Area", slRt, Color.clear,
                new Vector2(0f, 0.22f), new Vector2(1f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillArea.GetComponent<Image>().raycastTarget = false;
            RectTransform fill = CreatePanel("Fill", fillArea, fillCol, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fill.GetComponent<Image>().sprite = ProceduralUISprites.CartoonPill;
            fill.GetComponent<Image>().type = Image.Type.Sliced;

            RectTransform handleArea = CreatePanel("Handle Slide Area", slRt, Color.clear, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handleArea.GetComponent<Image>().raycastTarget = false;
            RectTransform handle = CreatePanel("Handle", handleArea, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            handle.GetComponent<Image>().sprite = ProceduralUISprites.JoystickKnob;

            Slider sl = slObj.AddComponent<Slider>();
            sl.minValue = 0f;
            sl.maxValue = 1f;
            sl.fillRect = fill;
            sl.handleRect = handle;
            sl.targetGraphic = handle.GetComponent<Image>();
            return sl;
        }

        private static Image CreateIcon(string name, Transform parent, MobileIconType type, Color color,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            Image img = CreateImage(name, parent, ProceduralUISprites.GetIcon(type), color);
            img.preserveAspect = true;
            img.raycastTarget = false;
            SetRect(img.rectTransform, aMin, aMax, pivot, pos, size);
            return img;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = ProceduralUISprites.WhiteSprite;
            img.color = col;
            SetRect(rt, aMin, aMax, pivot, pos, size);
            return rt;
        }

        private static RectTransform CreateCartoonCard(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreatePanel(name, parent, col, aMin, aMax, pivot, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.RoundedCard;
            img.type = Image.Type.Sliced;
            return rt;
        }

        private static RectTransform CreatePill(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreatePanel(name, parent, col, aMin, aMax, pivot, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.CartoonPill;
            img.type = Image.Type.Sliced;
            return rt;
        }

        private static RectTransform CreateGearSlot(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreatePanel(name, parent, col, aMin, aMax, pivot, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.GearSlotFrame;
            img.type = Image.Type.Sliced;
            return rt;
        }

        private static RectTransform CreateArcadePanel(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreatePanel(name, parent, col, aMin, aMax, pivot, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.RoundedButton;
            img.type = Image.Type.Sliced;
            return rt;
        }

        private static RectTransform CreateRibbonHeader(string name, Transform parent, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreatePanel(name, parent, col, aMin, aMax, pivot, pos, size);
            Image img = rt.GetComponent<Image>();
            img.sprite = ProceduralUISprites.HeaderRibbon;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return rt;
        }

        private static Button CreateArcadeButton(string name, Transform parent, string text, int fontSize, Color bgColor,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, out UILabel lbl)
        {
            RectTransform rt = CreateArcadePanel(name, parent, bgColor, aMin, aMax, pivot, pos, size);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            rt.gameObject.AddComponent<UIButtonJuice>();
            lbl = CreateLabel("Label", rt, text, fontSize, TextAnchor.MiddleCenter, Color.white);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(-16f, -10f));
            lbl.raycastTarget = false;
            return btn;
        }

        private static Image CreateFilledBar(string name, Transform parent, Sprite whiteSprite, Color col)
        {
            // Inset mask keeps the progress bar cleanly inside the rounded cartoon pill border!
            GameObject maskObj = new GameObject(name + "_Mask", typeof(RectTransform));
            RectTransform maskRt = maskObj.GetComponent<RectTransform>();
            maskRt.SetParent(parent, false);
            SetRect(maskRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, -12f));
            maskObj.AddComponent<RectMask2D>();

            Image img = CreateImage(name, maskRt, whiteSprite, col);
            StretchFull(img.rectTransform);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color col)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = col;
            return img;
        }

        private static UILabel CreateLabel(string name, Transform parent, string text, int fontSize, TextAnchor align, Color color)
        {
            return UILabel.Create(name, parent, text, fontSize, align, color);
        }

        private static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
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
            FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (f != null) f.SetValue(target, value);
        }
    }
}
