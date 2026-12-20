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
    /// Powered by real downloaded HiDPI 9-sliced UI packs (Flat Casual UI Free + Kenney UI Pack)
    /// and 32 crisp 256px vector icons (Game-icons.net CC BY 3.0 + CC0):
    /// - Opening Splash Screen + Smooth UIScreenTransition on every menu/modal
    /// - Spring-Elevated Bottom Mobile Nav Dock (+16px active lift)
    /// - Full-Bleed 9:16 Chapters Map with visual pill badges (zero dev-speak / letterboxing)
    /// - Balanced 2x3 6-Card Fight Shop Grid (zero empty void, 3-state glossy CTAs)
    /// - Settings with aspect-locked circular slider knobs + Credits & Licenses attribution modal
    /// - Pure mobile Gameplay HUD (zero desktop WASD / 1-2-3 keybind leaks!)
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
            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            canvasObj.AddComponent<AdaptivePortraitScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            result.canvas = canvas;

            Sprite whiteSprite = ProceduralUISprites.WhiteSprite;

            GameObject safeRoot = new GameObject("SafeArea_Container", typeof(RectTransform));
            safeRoot.transform.SetParent(canvasObj.transform, false);
            safeRoot.AddComponent<SafeAreaPanel>();

            result.hud = BuildGameplayHUD(safeRoot.transform, whiteSprite, out VirtualJoystick joystick);
            result.joystick = joystick;
            result.upgradePanel = BuildUpgradeModal(safeRoot.transform);
            result.endPanel = BuildEndModal(safeRoot.transform);
            result.menuFlow = BuildMenuFlow(safeRoot.transform, canvasObj.transform, whiteSprite, levels, metaUpgrades);

            return result;
        }

        // ====================================================================
        // 1. PURE MOBILE GAMEPLAY HUD (ZERO DESKTOP KEYBIND LEAKS!)
        // ====================================================================
        private static HUDController BuildGameplayHUD(Transform canvasTr, Sprite whiteSprite, out VirtualJoystick joystick)
        {
            RectTransform hudRoot = CreatePanel("GameplayHUD_Root", canvasTr, Color.clear,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hudRoot.GetComponent<Image>().raycastTarget = false;

            Image hurtOverlay = CreateImage("HurtFlashOverlay", hudRoot, whiteSprite, new Color(0.95f, 0.1f, 0.1f, 0f));
            StretchFull(hurtOverlay.rectTransform);
            hurtOverlay.raycastTarget = false;

            // Compact Slim Top HUD Bar (keeps middle >55% wide open for brawling!)
            RectTransform topBar = CreatePanel("TopHUD_Bar", hudRoot, new Color(0.06f, 0.09f, 0.18f, 0.84f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 156f));

            // Chapter Badge Well (top-left — keeps top-center ~300px notch zone open!)
            RectTransform chapPill = CreateWell("ChapterPill", topBar,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(376f, 56f));
            CreateIcon("ChapIcon", chapPill, MobileIconType.BoxingRing, new Color(0.35f, 0.86f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(36f, 36f));
            UILabel chapterTxt = CreateLabel("ChapterLabel", chapPill, "CH 1: BACK ALLEY", 22, TextAnchor.MiddleLeft, Color.white);
            SetRect(chapterTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(26f, 0f), new Vector2(-64f, 0f));

            // Cash Well (top-right next to Pause — clean chunky single gold coin!)
            RectTransform cashBox = CreateWell("CashBox", topBar,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-104f, -10f), new Vector2(196f, 56f));
            Image hudCoinImg = CreateImage("CoinIcon", cashBox, ProceduralUISprites.SingleCoinIcon, Color.white);
            hudCoinImg.preserveAspect = true;
            hudCoinImg.raycastTarget = false;
            SetRect(hudCoinImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(44f, 44f));
            UILabel cashText = CreateLabel("CashText", cashBox, "$0", 30, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.26f));
            SetRect(cashText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-56f, 0f));

            // Glossy Circular Pause Button (top-right corner)
            Button pauseBtn = CreateRoundIconButton("Btn_Pause", topBar, UIButtonStyle.Blue, MobileIconType.Pause, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -8f), 68f);

            // Compact Rounded Capsule Player HP Bar
            RectTransform hpBg = CreateProgressFrame("PlayerHP_Bg", topBar,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(10f, -72f), new Vector2(620f, 38f));
            Image hpLagFill = CreateFilledBar("PlayerHP_LagFill", hpBg, new Color(1f, 0.92f, 0.42f, 0.95f));
            Image hpFill = CreateFilledBar("PlayerHP_Fill", hpBg, new Color(0.22f, 0.90f, 0.42f));
            UILabel hpText = CreateLabel("PlayerHP_Text", hpBg, "HP 100 / 100", 22, TextAnchor.MiddleCenter, Color.white);
            StretchFull(hpText.rectTransform);
            CreateIcon("HpHeartIcon", hpBg, MobileIconType.Heart, new Color(1f, 0.30f, 0.36f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(50f, 50f));

            // Compact Gold Perk Charge Bar
            RectTransform upBg = CreateProgressFrame("UpgradeMilestone_Bg", topBar,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(10f, -116f), new Vector2(620f, 30f));
            Image upFill = CreateFilledBar("UpgradeMilestone_Fill", upBg, new Color(1f, 0.72f, 0.14f));
            UILabel upText = CreateLabel("UpgradeMilestone_Text", upBg, "PERK CHARGE: 0 / 4", 18, TextAnchor.MiddleCenter, Color.white);
            StretchFull(upText.rectTransform);
            CreateIcon("PerkStarIcon", upBg, MobileIconType.StarFilled, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, 0f), new Vector2(42f, 42f));

            // Keycard Objective Pill
            RectTransform keyObjRoot = CreateToast("KeycardObjective_Pill", hudRoot,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -208f), new Vector2(760f, 60f));
            keyObjRoot.GetComponent<Image>().raycastTarget = false;
            CreateIcon("KeyIcon", keyObjRoot, MobileIconType.Keycard, new Color(1f, 0.86f, 0.24f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(44f, 44f));
            UILabel keyObjTxt = CreateLabel("KeyObjText", keyObjRoot, "FIND KEYCARD IN SIDE WING!", 24, TextAnchor.MiddleCenter, Color.white);
            SetRect(keyObjTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-68f, 0f));
            keyObjTxt.raycastTarget = false;
            keyObjRoot.gameObject.SetActive(false);

            // Boss HP Bar
            RectTransform bossBarRoot = CreateProgressFrame("BossHP_Root", hudRoot,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -276f), new Vector2(860f, 54f));
            Image bossFill = CreateFilledBar("BossHP_Fill", bossBarRoot, new Color(0.96f, 0.20f, 0.26f));
            UILabel bossNameText = CreateLabel("BossHP_Text", bossBarRoot, "BOSS", 26, TextAnchor.MiddleCenter, Color.white);
            StretchFull(bossNameText.rectTransform);
            CreateIcon("BossSkull", bossBarRoot, MobileIconType.Skull, new Color(1f, 0.86f, 0.22f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8f, 0f), new Vector2(62f, 62f));

            // Combo Hype Counter Badge (upper-right)
            RectTransform comboRoot = CreateCard("Combo_Root", hudRoot,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -210f), new Vector2(310f, 76f));
            UILabel comboTxt = CreateLabel("ComboText", comboRoot, "4x COMBO!", 28, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.16f));
            SetRect(comboTxt.rectTransform, new Vector2(0f, 0.30f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform comboBarBg = CreateProgressFrame("ComboBarBg", comboRoot,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(268f, 16f));
            Image comboBarFill = CreateFilledBar("ComboBarFill", comboBarBg, new Color(1f, 0.65f, 0.14f));
            comboRoot.gameObject.SetActive(false);

            // Center Combat Banner & Non-Blocking Toast Hint
            UILabel bannerText = CreateLabel("CenterBanner", hudRoot, "", 34, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.2f));
            SetRect(bannerText.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 100f));
            bannerText.raycastTarget = false;

            RectTransform hintPanel = CreateToast("TutorialHintPanel", hudRoot,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 336f), new Vector2(900f, 60f));
            hintPanel.GetComponent<Image>().raycastTarget = false;
            UILabel hintText = CreateLabel("HintText", hintPanel, "", 22, TextAnchor.MiddleCenter, new Color(0.94f, 0.98f, 1f));
            SetRect(hintText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -8f));
            hintText.raycastTarget = false;
            hintPanel.gameObject.SetActive(false);

            // --- BOTTOM-LEFT: CLEAN FLOATING VIRTUAL JOYSTICK (NO DESKTOP TEXT!) ---
            RectTransform joyZone = CreatePanel("VirtualJoystick_TouchZone", hudRoot, Color.clear,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 54f), new Vector2(300f, 300f));

            RectTransform joyRing = CreatePanel("Joystick_OuterRing", joyZone, new Color(0.86f, 0.94f, 1f, 0.72f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 236f));
            joyRing.GetComponent<Image>().sprite = ProceduralUISprites.JoystickBaseRing;
            joyRing.GetComponent<Image>().raycastTarget = false;

            RectTransform joyKnob = CreatePanel("Joystick_Knob", joyRing, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
            Image knobImg = joyKnob.GetComponent<Image>();
            knobImg.sprite = ProceduralUISprites.GetRoundButton(UIButtonStyle.Blue);
            knobImg.preserveAspect = true;
            knobImg.raycastTarget = false;

            joystick = joyZone.gameObject.AddComponent<VirtualJoystick>();
            SetField(joystick, "backgroundRing", joyRing);
            SetField(joystick, "handleKnob", joyKnob);
            SetField(joystick, "handleRadius", 78f);

            // --- BOTTOM-RIGHT: 3 CIRCULAR GLOSSY MOBILE STANCE BUTTONS (NO 1/2/3 BADGES!) ---
            RectTransform stanceGroup = CreatePanel("StanceLock_Panel", hudRoot, Color.clear,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 44f), new Vector2(560f, 276f));
            stanceGroup.GetComponent<Image>().raycastTarget = false;

            RectTransform hdrWell = CreateWell("ActiveStanceWell", stanceGroup,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(520f, 46f));
            hdrWell.GetComponent<Image>().raycastTarget = false;
            UILabel stanceHdr = CreateLabel("ActiveStanceLabel", hdrWell, "", 22, TextAnchor.MiddleCenter, new Color(0.45f, 0.94f, 1f));
            StretchFull(stanceHdr.rectTransform);
            stanceHdr.raycastTarget = false;
            hdrWell.gameObject.SetActive(false);

            Button jabBtn = CreateStanceCircleButton("Btn_Jab", stanceGroup, new Vector2(-178f, -4f), "JAB",
                MobileIconType.StanceJab, UIButtonStyle.Blue, out Image jabBg, out Image jabCd);
            Button hookBtn = CreateStanceCircleButton("Btn_Hook", stanceGroup, new Vector2(0f, -4f), "HOOK",
                MobileIconType.StanceHook, UIButtonStyle.Gold, out Image hookBg, out Image hookCd);
            hookBg.color = new Color(1f, 0.54f, 0.17f, 1f);
            Button upperBtn = CreateStanceCircleButton("Btn_Uppercut", stanceGroup, new Vector2(178f, -4f), "UPPER",
                MobileIconType.StanceUppercut, UIButtonStyle.Gold, out Image upperBg, out Image upperCd);
            upperBg.color = new Color(1f, 0.80f, 0.16f, 1f);

            UILabel cdText = null;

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

        private static Button CreateStanceCircleButton(string name, Transform parent, Vector2 anchoredPos,
            string title, MobileIconType iconType, UIButtonStyle style, out Image bgImg, out Image cdOverlay)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(158f, 158f));

            bgImg = go.AddComponent<Image>();
            bgImg.sprite = ProceduralUISprites.GetRoundButton(style);
            bgImg.preserveAspect = true;
            bgImg.color = Color.white;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            go.AddComponent<UIButtonJuice>();

            CreateIcon("StanceIcon", rt, iconType, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(72f, 72f));

            UILabel t1 = CreateLabel("Title", rt, title, 26, TextAnchor.MiddleCenter, Color.white);
            SetRect(t1.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-12f, 38f));
            t1.raycastTarget = false;

            cdOverlay = CreateImage("CooldownOverlay", rt, ProceduralUISprites.CircleDisc, new Color(0.03f, 0.05f, 0.12f, 0.72f));
            StretchFull(cdOverlay.rectTransform);
            cdOverlay.type = Image.Type.Filled;
            cdOverlay.fillMethod = Image.FillMethod.Radial360;
            cdOverlay.fillOrigin = (int)Image.Origin360.Top;
            cdOverlay.fillClockwise = false;
            cdOverlay.fillAmount = 0f;
            cdOverlay.raycastTarget = false;

            return btn;
        }

        // ====================================================================
        // 2. IN-RUN PERK DRAFT MODAL
        // ====================================================================
        private static UpgradePanel BuildUpgradeModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("UpgradeModal_Root", canvasTr, new Color(0.05f, 0.07f, 0.14f, 0.86f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform hdrRibbon = CreateRibbonHeader("PerkHeaderRibbon", modal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(820f, 134f));
            UILabel header = CreateLabel("Header", hdrRibbon, "PICK AN AUGMENT!", 40, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-140f, -18f));

            UILabel sub = CreateLabel("SubHeader", modal, "TEMPORARY — THIS RUN ONLY", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 444f), new Vector2(900f, 44f));

            Button[] btns = new Button[3];
            Image[] headers = new Image[3];
            Image[] icons = new Image[3];
            UILabel[] titles = new UILabel[3];
            UILabel[] descs = new UILabel[3];
            UILabel[] ranks = new UILabel[3];

            for (int i = 0; i < 3; i++)
            {
                float y = 200f - i * 300f;
                RectTransform card = CreateCard("PerkCard_" + i, modal,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(880f, 260f));
                btns[i] = card.gameObject.AddComponent<Button>();
                btns[i].targetGraphic = card.GetComponent<Image>();
                card.gameObject.AddComponent<UIButtonJuice>();
                UIModalPopIn pop = card.gameObject.AddComponent<UIModalPopIn>();
                pop.delay = i * 0.06f;

                RectTransform topBand = CreateNeutralSliced("TopBand", card, ProceduralUISprites.SlotSquareNeutral, new Color(0.92f, 0.28f, 0.22f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(-40f, 78f));
                headers[i] = topBand.GetComponent<Image>();
                headers[i].raycastTarget = false;

                icons[i] = CreateIcon("PerkIcon", topBand, MobileIconType.Glove, Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(56f, 56f));

                titles[i] = CreateLabel("Title", topBand, "PERK", 34, TextAnchor.MiddleCenter, Color.white);
                SetRect(titles[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-92f, 0f));
                titles[i].raycastTarget = false;

                ranks[i] = CreateLabel("Rank", card, "RANK 1", 22, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.26f));
                SetRect(ranks[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(-48f, 36f));
                ranks[i].raycastTarget = false;

                descs[i] = CreateLabel("Desc", card, "Description", 24, TextAnchor.MiddleCenter, new Color(0.92f, 0.96f, 1f));
                SetRect(descs[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(-68f, 88f));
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
        // 3. VICTORY / DEFEAT MODAL (GLOSSY SUNBURST + 3 BIG STARS!)
        // ====================================================================
        private static EndPanel BuildEndModal(Transform canvasTr)
        {
            RectTransform modal = CreatePanel("EndRunModal_Root", canvasTr, new Color(0.04f, 0.06f, 0.13f, 0.88f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(modal);

            GameObject sunburstObj = null;
            Sprite sunSprite = ProceduralUISprites.VictorySunburst;
            if (sunSprite != null)
            {
                Image sunImg = CreateImage("VictorySunburst", modal, sunSprite, new Color(1f, 0.90f, 0.44f, 0.85f));
                sunImg.raycastTarget = false;
                SetRect(sunImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 560f), new Vector2(880f, 880f));
                sunImg.gameObject.AddComponent<UISpinSlow>().degreesPerSecond = 20f;
                sunburstObj = sunImg.gameObject;
            }

            RectTransform box = CreateWindow("DialogBox", modal,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(920f, 1420f));
            box.gameObject.AddComponent<UIModalPopIn>();

            RectTransform banner = CreateRibbonHeader("HeaderRibbon", box,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(840f, 140f));
            UILabel title = CreateLabel("TitleText", banner, "CHAPTER CLEARED!", 42, TextAnchor.MiddleCenter, Color.white);
            SetRect(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-140f, -18f));

            // 3 Glossy FlatCasualUI Star Medallions
            Image[] bigStars = new Image[3];
            Vector2[] starPos = { new Vector2(-148f, -138f), new Vector2(0f, -118f), new Vector2(148f, -138f) };
            float[] starSizes = { 112f, 142f, 112f };
            for (int s = 0; s < 3; s++)
            {
                bigStars[s] = CreateImage("BigStar_" + s, box, ProceduralUISprites.StarEmptyGlossy, Color.white);
                bigStars[s].preserveAspect = true;
                bigStars[s].raycastTarget = false;
                SetRect(bigStars[s].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), starPos[s], new Vector2(starSizes[s], starSizes[s]));
            }

            UILabel sub = CreateLabel("SubtitleText", box, "", 22, TextAnchor.MiddleCenter, new Color(0.88f, 0.94f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(820f, 54f));

            RectTransform statsBg = CreateWell("StatsBox", box,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(820f, 210f));
            UILabel stats = CreateLabel("StatsText", statsBg, "", 24, TextAnchor.MiddleCenter, Color.white);
            SetRect(stats.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-40f, -20f));

            RectTransform starsBg = CreateWell("StarsBox", box,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -504f), new Vector2(820f, 224f));
            UILabel stars = CreateLabel("StarsHeader", starsBg, "3-STAR GOALS (0 / 3)", 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.26f));
            SetRect(stars.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-32f, 36f));

            Image[] goalIcons = new Image[3];
            UILabel[] goalLbls = new UILabel[3];
            for (int g = 0; g < 3; g++)
            {
                float gy = -66f - g * 50f;
                goalIcons[g] = CreateImage("GoalStar_" + g, starsBg, ProceduralUISprites.StarEmptyGlossy, Color.white);
                goalIcons[g].preserveAspect = true;
                goalIcons[g].raycastTarget = false;
                SetRect(goalIcons[g].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(44f, gy), new Vector2(40f, 40f));
                goalLbls[g] = CreateLabel("GoalTxt_" + g, starsBg, "Goal", 22, TextAnchor.MiddleLeft, Color.white);
                SetRect(goalLbls[g].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(44f, gy), new Vector2(-130f, 40f));
            }

            Button watchAdBtn = CreateThemedButton("Btn_WatchAd", box, "WATCH AD FOR 2x CASH!", 28, UIButtonStyle.Gold,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 504f), new Vector2(800f, 108f), out UILabel watchAdTxt);
            CreateIcon("AdIcon", watchAdBtn.transform, MobileIconType.VideoAd, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 4f), new Vector2(54f, 54f));
            watchAdBtn.GetComponent<UIButtonJuice>().idlePulse = true;

            Button cpBtn = CreateThemedButton("Btn_Checkpoint", box, "CHECKPOINT (3 LEFT)", 29, UIButtonStyle.Blue,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 380f), new Vector2(800f, 102f), out UILabel cpBtnTxt);

            Button nextBtn = CreateThemedButton("Btn_NextLevel", box, "NEXT CHAPTER", 34, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 380f), new Vector2(800f, 104f), out _);

            Button shopBtn = CreateThemedButton("Btn_Shop", box, "UPGRADES", 30, UIButtonStyle.Blue,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 258f), new Vector2(800f, 100f), out _);
            CreateIcon("ShopIcon", shopBtn.transform, MobileIconType.Shop, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 4f), new Vector2(48f, 48f));

            Button retryBtn = CreateThemedButton("Btn_Retry", box, "RESTART LEVEL", 30, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-204f, 134f), new Vector2(388f, 100f), out UILabel retryBtnTxt);

            Button menuBtn = CreateThemedButton("Btn_MainMenu", box, "MAIN MENU", 28, UIButtonStyle.Slate,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(204f, 134f), new Vector2(388f, 100f), out _);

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
            SetField(ep, "checkpointButtonText", cpBtnTxt);
            SetField(ep, "nextLevelButton", nextBtn);
            SetField(ep, "shopButton", shopBtn);
            SetField(ep, "retryButton", retryBtn);
            SetField(ep, "retryButtonText", retryBtnTxt);
            SetField(ep, "menuButton", menuBtn);
            modal.gameObject.SetActive(false);
            return ep;
        }

        // ====================================================================
        // 4. COMMERCIAL MOBILE MENU FLOW
        // ====================================================================
        private static MenuFlowController BuildMenuFlow(Transform canvasTr, Transform fullCanvasTr, Sprite whiteSprite, LevelDefinitionSO[] levels, MetaUpgradeSO[] metaUpgrades)
        {
            GameObject flowObj = new GameObject("MenuFlowController_Root");
            RectTransform flowRt = flowObj.AddComponent<RectTransform>();
            flowRt.SetParent(canvasTr, false);
            StretchFull(flowRt);
            MenuFlowController flow = flowObj.AddComponent<MenuFlowController>();

            // ----------------------------------------------------------------
            // 0. OPENING SPLASH SCREEN (FULL-BLEED EDGE-TO-EDGE ON TOP CANVAS — ZERO NOTCH BARS!)
            // ----------------------------------------------------------------
            Transform splashParent = fullCanvasTr != null ? fullCanvasTr : flowRt;
            RectTransform splashPanel = CreatePanel("Screen_Splash", splashParent, Color.black,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            CanvasGroup splashCg = splashPanel.gameObject.AddComponent<CanvasGroup>();
            Button splashSkip = splashPanel.gameObject.AddComponent<Button>();
            splashSkip.transition = Selectable.Transition.None;
            splashSkip.onClick.AddListener(() => flow.SkipSplash());

            RectTransform splashSunRt = null;
            RectTransform splashEmblemRt = null;

            // Official Portrait Splash Artwork ONLY (deterministic full-bleed cover on 16:9..21:9, never 0x0!)
            RectTransform splashHeroRt = null;
            Sprite splashHeroSprite = LoadResourceSprite("UI/splashscreen");
            if (splashHeroSprite != null)
            {
                Image sHero = CreateImage("SplashHeroArt", splashPanel, splashHeroSprite, Color.white);
                sHero.preserveAspect = false;
                sHero.raycastTarget = false;
                SetRect(sHero.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 1920f));
                UIFullBleedCover cover = sHero.gameObject.AddComponent<UIFullBleedCover>();
                float rawAspect = (splashHeroSprite.rect.height > 1f)
                    ? (splashHeroSprite.rect.width / splashHeroSprite.rect.height)
                    : (9f / 16f);
                cover.sourceAspect = Mathf.Clamp(rawAspect, 0.35f, 2.5f);
                cover.ApplyCover();
                splashHeroRt = sHero.rectTransform;
            }

            splashPanel.gameObject.SetActive(false);

            // ----------------------------------------------------------------
            // 1. HOME SCREEN (CLEAN MAIN MENU — UNOBSTRUCTED 3D BOXER + BILATERAL SLOTS!)
            // ----------------------------------------------------------------
            RectTransform mainPanel = CreatePanel("Screen_MainMenu", flowRt, Color.clear,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mainPanel.GetComponent<Image>().raycastTarget = false;
            AddScreenTransition(mainPanel.gameObject);

            // Subtle dark footer vignette for crisp CTA contrast
            RectTransform bottomShade = CreatePanel("BottomVignette", mainPanel, new Color(0.04f, 0.06f, 0.14f, 0.56f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 410f));
            bottomShade.GetComponent<Image>().raycastTarget = false;

            // Active Chapter Badge Pill (cleanly centered below Top Resource Bar — zero logo clutter!)
            RectTransform chBadge = CreateWell("ActiveChapterPill", mainPanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(520f, 52f));
            CreateIcon("ChMapIcon", chBadge, MobileIconType.BoxingRing, new Color(1f, 0.84f, 0.22f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(36f, 36f));
            UILabel menuChPillTxt = CreateLabel("ChBadgeTxt", chBadge, "CH 1  ·  BACK ALLEY", 25, TextAnchor.MiddleCenter, Color.white);
            SetRect(menuChPillTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(-56f, 0f));

            // Pulsing Gold STARTER PACK quick-promo button (upper-right sky, clearly below ActiveChapterPill)
            // HOT! badge pinned cleanly to the TOP-RIGHT corner of the button so it never overlaps the chapter pill!
            Button starterPromoBtn = CreateThemedButton("Btn_StarterPromo", mainPanel, "STARTER\nPACK", 24, UIButtonStyle.Gold,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -196f), new Vector2(216f, 112f), out _);
            starterPromoBtn.GetComponent<UIButtonJuice>().idlePulse = true;
            CreateCornerBadge("PromoBadge", starterPromoBtn.transform, "HOT!", new Color(0.95f, 0.22f, 0.28f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, 4f), new Vector2(88f, 34f));
            starterPromoBtn.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxType.ButtonClick);
                flow.ShowStore();
            });

            // 4 Interactive Bilateral RPG Gear Slots Flanking Live 3D Boxer (Kenney Neutral 9-Slice + Crisp Vector Icons!)
            Image[] homeGearFrames = new Image[4];
            UILabel[] homeGearLvls = new UILabel[4];
            string[] gearLabels = { "GLOVES", "CHIN", "SPEED", "MAGNET" };
            MobileIconType[] gearIcons = { MobileIconType.Glove, MobileIconType.Shield, MobileIconType.Boot, MobileIconType.Magnet };
            Color[] gearIconCols = {
                new Color(1f, 0.42f, 0.28f),
                new Color(0.28f, 0.84f, 1f),
                new Color(0.32f, 0.94f, 0.56f),
                new Color(1f, 0.82f, 0.24f)
            };
            Vector2[] gearPositions = {
                new Vector2(-408f, 68f),
                new Vector2(-408f, -148f),
                new Vector2(408f, 68f),
                new Vector2(408f, -148f)
            };

            for (int i = 0; i < 4; i++)
            {
                RectTransform slot = CreateNeutralSliced("HomeGearSlot_" + i, mainPanel, ProceduralUISprites.SlotSquareNeutral, new Color(0.68f, 0.76f, 0.88f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), gearPositions[i], new Vector2(174f, 174f));
                homeGearFrames[i] = slot.GetComponent<Image>();

                Button slotBtn = slot.gameObject.AddComponent<Button>();
                slotBtn.targetGraphic = homeGearFrames[i];
                slot.gameObject.AddComponent<UIButtonJuice>();
                slotBtn.onClick.AddListener(() =>
                {
                    SfxPlayer.Play(SfxType.ButtonClick);
                    flow.ShowShop(false);
                });

                CreateIcon("Icon", slot, gearIcons[i], gearIconCols[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(96f, 96f));

                RectTransform nameStrip = CreateWell("GearNamePill", slot,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(146f, 36f));
                nameStrip.GetComponent<Image>().raycastTarget = false;
                UILabel gLbl = CreateLabel("GearName", nameStrip, gearLabels[i], 20, TextAnchor.MiddleCenter, Color.white);
                StretchFull(gLbl.rectTransform);
                gLbl.raycastTarget = false;

                // Clean dark-navy pill badge so LV 0..5 is centered with zero top highlight clipping!
                RectTransform lvBadge = CreateWell("LvBadge", slot,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(106f, 44f));
                lvBadge.GetComponent<Image>().raycastTarget = false;
                homeGearLvls[i] = CreateLabel("LvTxt", lvBadge, "LV 0", 20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.30f));
                SetRect(homeGearLvls[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, 0f));
                homeGearLvls[i].raycastTarget = false;
            }

            // Boxer Evolution Ribbon above Play Button
            RectTransform evoRibbon = CreateWell("EvolutionRibbon", mainPanel,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 350f), new Vector2(620f, 52f));
            UILabel menuEvoTxt = CreateLabel("EvoLabel", evoRibbon, "TIER 1: STREET TAPE WRAPS", 23, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f));
            StretchFull(menuEvoTxt.rectTransform);

            // Oversized Glossy 3D-Beveled Green FIGHT CTA (Kenney Green Button + Breathing Pulse!)
            Button playBtn = CreateThemedButton("Btn_Play", mainPanel, "FIGHT  CH 1", 44, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 206f), new Vector2(560f, 126f), out UILabel playLbl);
            playBtn.GetComponent<UIButtonJuice>().idlePulse = true;
            CreateIcon("PlayFistIcon", playBtn.transform, MobileIconType.Fist, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 6f), new Vector2(58f, 58f));
            playBtn.onClick.AddListener(() =>
            {
                SfxPlayer.Play(SfxType.FightStart);
                if (GameManager.Instance != null) GameManager.Instance.StartLevel(SaveManager.Data.highestUnlockedLevel);
            });

            // ----------------------------------------------------------------
            // 2. CAMPAIGN MAP SCREEN (FULL-BLEED 9:16 + GLOSSY MEDALLIONS!)
            // ----------------------------------------------------------------
            RectTransform levelPanel = CreatePanel("Screen_CampaignMap", flowRt, new Color(0.05f, 0.08f, 0.16f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddScreenTransition(levelPanel.gameObject);

            Sprite mapBgSprite = LoadResourceSprite("UI/CampaignMapBG");
            if (mapBgSprite != null)
            {
                Image mapBg = CreateImage("CampaignMapBG", levelPanel, mapBgSprite, new Color(0.84f, 0.88f, 0.96f, 1f));
                mapBg.raycastTarget = false;
                StretchFull(mapBg.rectTransform);
                AspectRatioFitter arf = mapBg.gameObject.AddComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = (float)mapBgSprite.texture.width / Mathf.Max(1f, mapBgSprite.texture.height);
            }

            // Subtle atmospheric dark veil so nodes & golden road pop cleanly
            RectTransform mapVeil = CreatePanel("MapAtmosphericVeil", levelPanel, new Color(0.05f, 0.08f, 0.18f, 0.28f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mapVeil.GetComponent<Image>().raycastTarget = false;

            RectTransform mapStage = CreatePanel("CampaignMap_Stage", levelPanel, Color.clear,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 68f), new Vector2(1040f, 1240f));
            mapStage.GetComponent<Image>().raycastTarget = false;

            Vector2[] nodePos = new Vector2[]
            {
                new Vector2(-140f, -410f), // Ch 1 Back Alley
                new Vector2(150f, -200f),  // Ch 2 Underground Gym
                new Vector2(-130f, 15f),   // Ch 3 Parking Garage
                new Vector2(130f, 225f),   // Ch 4 Nightclub VIP
                new Vector2(-20f, 435f)    // Ch 5 Penthouse
            };

            Image[] pathSegments = new Image[4];
            for (int s = 0; s < 4; s++)
            {
                Vector2 a = nodePos[s];
                Vector2 b = nodePos[s + 1];
                Vector2 mid = (a + b) * 0.5f;
                float dist = Vector2.Distance(a, b);
                float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

                RectTransform seg = CreateNeutralSliced("MapPath_" + s, mapStage, ProceduralUISprites.ProgressFillBlue, new Color(1f, 0.84f, 0.22f, 0.95f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), mid, new Vector2(dist, 20f));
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
                RectTransform nodeRoot = CreatePanel("ChapterNode_" + (i + 1), mapStage, Color.clear,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), nodePos[i], new Vector2(180f, 180f));
                nodeRoot.GetComponent<Image>().raycastTarget = false;

                RectTransform selRing = CreatePanel("SelRing", nodeRoot, new Color(1f, 0.88f, 0.20f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(158f, 158f));
                selRing.GetComponent<Image>().sprite = ProceduralUISprites.CircleDisc;
                selRing.GetComponent<Image>().raycastTarget = false;
                chapSelRings[i] = selRing.GetComponent<Image>();

                RectTransform med = CreatePanel("Medallion", nodeRoot, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140f, 140f));
                Image medImg = med.GetComponent<Image>();
                medImg.sprite = ProceduralUISprites.GetRoundButton(UIButtonStyle.Green);
                medImg.preserveAspect = true;
                chapMedallions[i] = medImg;

                chapBtns[i] = med.gameObject.AddComponent<Button>();
                chapBtns[i].targetGraphic = medImg;
                med.gameObject.AddComponent<UIButtonJuice>();

                chapNums[i] = CreateLabel("Num", med, (i + 1).ToString(), 54, TextAnchor.MiddleCenter, Color.white);
                SetRect(chapNums[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), Vector2.zero);
                chapNums[i].raycastTarget = false;

                // Clean metallic circular Lock Badge with centered preserveAspect padlock icon (zero stretching/overlap!)
                RectTransform lockBadge = CreatePanel("LockBadge", med, new Color(0.08f, 0.12f, 0.22f, 0.94f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f));
                Image lockBadgeImg = lockBadge.GetComponent<Image>();
                lockBadgeImg.sprite = ProceduralUISprites.CircleDisc;
                lockBadgeImg.preserveAspect = true;
                lockBadgeImg.raycastTarget = false;

                Image lockRim = CreateImage("LockRim", lockBadge, ProceduralUISprites.JoystickBaseRing, new Color(0.66f, 0.74f, 0.88f, 0.75f));
                lockRim.preserveAspect = true;
                lockRim.raycastTarget = false;
                SetRect(lockRim.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));

                Image lockGlyph = CreateIcon("LockIcon", lockBadge, MobileIconType.Lock, new Color(1f, 0.86f, 0.28f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(44f, 44f));
                lockGlyph.preserveAspect = true;
                chapLocks[i] = lockBadgeImg;

                // Small Boss Skull Crest on bottom-right corner of medallion
                RectTransform bossCrest = CreateWell("BossCrest", med,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-12f, 12f), new Vector2(40f, 40f));
                bossCrest.GetComponent<Image>().raycastTarget = false;
                CreateIcon("Skull", bossCrest, MobileIconType.Skull, new Color(1f, 0.42f, 0.42f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));

                // Dark backing pill behind 1-3 star triad so stars pop cleanly
                RectTransform starBg = CreateWell("StarBacking", nodeRoot,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 86f), new Vector2(154f, 46f));
                starBg.GetComponent<Image>().raycastTarget = false;

                float[] starX = { -42f, 0f, 42f };
                float[] starY = { 84f, 92f, 84f };
                for (int st = 0; st < 3; st++)
                {
                    Image starImg = CreateImage($"Star_{st}", nodeRoot, ProceduralUISprites.StarEmptyGlossy, Color.white);
                    starImg.preserveAspect = true;
                    starImg.raycastTarget = false;
                    SetRect(starImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(starX[st], starY[st]), new Vector2(40f, 40f));
                    chapStars[i * 3 + st] = starImg;
                }

                RectTransform tag = CreateWell("NameTag", nodeRoot,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(210f, 44f));
                tag.GetComponent<Image>().raycastTarget = false;
                UILabel tagLbl = CreateLabel("TagTxt", tag, shortNames[i], 22, TextAnchor.MiddleCenter, Color.white);
                StretchFull(tagLbl.rectTransform);
                tagLbl.raycastTarget = false;
            }

            // Bottom Selected Chapter Action Drawer (Vibrant Ribbon Header + Clean Visual Badges!)
            RectTransform drawer = CreateWindow("SelectedChapter_Drawer", levelPanel,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 184f), new Vector2(1000f, 232f));

            RectTransform drawerRib = CreateRibbonHeader("DrawerRibbon", drawer,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(24f, 4f), new Vector2(640f, 92f));
            UILabel mapSelTitle = CreateLabel("SelTitle", drawerRib, "CH 1 · BACK ALLEY", 30, TextAnchor.MiddleCenter, Color.white);
            SetRect(mapSelTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(-80f, -14f));

            // 4 Clean Pill Badges (2x2 neat grid inside drawer left side)
            RectTransform badgesRow = CreatePanel("MapBadgesGrid", drawer, Color.clear,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 26f), new Vector2(656f, 114f));
            badgesRow.GetComponent<Image>().raycastTarget = false;

            UILabel mapBossTxt = CreateDrawerBadge(badgesRow, "BossBadge", MobileIconType.Skull, new Color(1f, 0.44f, 0.44f), "KNUCKLES", new Vector2(0f, 60f), 316f);
            UILabel mapStarsTxt = CreateDrawerBadge(badgesRow, "StarsBadge", MobileIconType.StarFilled, Color.white, "0 / 3", new Vector2(332f, 60f), 316f);
            UILabel mapBountyTxt = CreateDrawerBadge(badgesRow, "BountyBadge", MobileIconType.Coin, new Color(1f, 0.86f, 0.24f), "+$25", new Vector2(0f, 4f), 316f);
            UILabel mapPowerTxt = CreateDrawerBadge(badgesRow, "PowerBadge", MobileIconType.Trophy, new Color(0.38f, 0.86f, 1f), "PWR 100", new Vector2(332f, 4f), 316f);

            UILabel mapLockedNotice = CreateLabel("LockedNotice", drawer, "Clear Chapter 1 to unlock!", 24, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.72f));
            SetRect(mapLockedNotice.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(38f, 40f), new Vector2(640f, 84f));
            mapLockedNotice.gameObject.SetActive(false);

            Button mapFightBtn = CreateThemedButton("Btn_MapFight", drawer, "FIGHT!", 36, UIButtonStyle.Green,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(256f, 134f), out UILabel mapFightTxt);

            // ----------------------------------------------------------------
            // 3. FIGHT SHOP (2x3 6-CARD GRID — ZERO 45% DEAD VOID!)
            // ----------------------------------------------------------------
            RectTransform shopPanel = CreatePanel("Screen_FightShop", flowRt, new Color(0.05f, 0.08f, 0.16f, 0.95f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(shopPanel);
            AddScreenTransition(shopPanel.gameObject);

            // Top 4 Hero Stat Chips
            RectTransform statRow = CreatePanel("ShopStatRow", shopPanel, Color.clear,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(990f, 100f));
            statRow.GetComponent<Image>().raycastTarget = false;

            UILabel statHp   = CreateStatChip(statRow, "HEALTH", "100",  MobileIconType.Heart, new Color(1f, 0.34f, 0.40f), -372f);
            UILabel statDmg  = CreateStatChip(statRow, "ATTACK", "100%", MobileIconType.Glove, new Color(1f, 0.56f, 0.24f), -124f);
            UILabel statSpd  = CreateStatChip(statRow, "SPEED",  "100%", MobileIconType.Boot,  new Color(0.30f, 0.88f, 1f),  124f);
            UILabel statCash = CreateStatChip(statRow, "BONUS",  "+0%",  MobileIconType.Coin,  new Color(1f, 0.86f, 0.24f),  372f);

            // Evolution Milestone Strip
            RectTransform shopEvoPill = CreateWell("ShopEvoBanner", shopPanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -236f), new Vector2(990f, 56f));
            UILabel shopEvoTxt = CreateLabel("ShopEvoTxt", shopEvoPill, "TIER 1: STREET TAPE WRAPS", 23, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.26f));
            StretchFull(shopEvoTxt.rectTransform);

            // 2-Column x 3-Row 6-Card Grid filling the viewport cleanly (ZERO bottom void!)
            MobileIconType[] shopIcons = {
                MobileIconType.Glove, MobileIconType.Shield,
                MobileIconType.Boot,  MobileIconType.Magnet,
                MobileIconType.Crit,  MobileIconType.Vampire
            };
            Color[] shopIconCols = {
                new Color(1f, 0.44f, 0.28f), new Color(0.28f, 0.84f, 1f),
                new Color(0.32f, 0.94f, 0.56f), new Color(1f, 0.82f, 0.24f),
                new Color(1f, 0.62f, 0.20f), new Color(0.96f, 0.30f, 0.56f)
            };

            const int shopCount = 6;
            GameObject[] shopCardRoots = new GameObject[shopCount];
            GameObject[] shopLockOverlays = new GameObject[shopCount];
            UILabel[] shopLockLabels = new UILabel[shopCount];
            Button[] shopBuyBtns = new Button[shopCount];
            Image[] shopSlotFrames = new Image[shopCount];
            UILabel[] shopSlotLvs = new UILabel[shopCount];
            UILabel[] shopTitles = new UILabel[shopCount];
            UILabel[] shopDescs = new UILabel[shopCount];
            UILabel[] shopCosts = new UILabel[shopCount];
            Image[] shopFillBars = new Image[shopCount];
            GameObject[] shopBarRoots = new GameObject[shopCount];
            GameObject[] shopBuyCoinIcons = new GameObject[shopCount];

            for (int i = 0; i < shopCount; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? -248f : 248f;
                float cy = -308f - row * 412f;

                RectTransform card = CreateCard("ShopCard_" + i, shopPanel,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, cy), new Vector2(476f, 394f));
                shopCardRoots[i] = card.gameObject;

                // Top Row: Rarity Slot Icon (enlarged 88x88) + Clean Dark Level Pill (zero top rim clipping)
                RectTransform slot = CreateNeutralSliced("RaritySlot", card, ProceduralUISprites.SlotSquareNeutral, new Color(0.68f, 0.76f, 0.88f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(122f, 122f));
                shopSlotFrames[i] = slot.GetComponent<Image>();
                CreateIcon("UpgradeIcon", slot, shopIcons[i], shopIconCols[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(88f, 88f));

                RectTransform lvPill = CreateWell("LvPill", card,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -22f), new Vector2(144f, 46f));
                shopSlotLvs[i] = CreateLabel("LvBadgeTxt", lvPill, "LV 0/5", 22, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.28f));
                SetRect(shopSlotLvs[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, 0f));

                // Upgrade Title + Bold High-Contrast Stat Delta
                shopTitles[i] = CreateLabel("Title", card, "UPGRADE", 28, TextAnchor.MiddleLeft, Color.white);
                SetRect(shopTitles[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(70f, -84f), new Vector2(-176f, 46f));

                shopDescs[i] = CreateLabel("Desc", card, "+0% → +20%", 25, TextAnchor.MiddleCenter, new Color(0.38f, 0.96f, 0.58f));
                SetRect(shopDescs[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(-36f, 54f));

                // Non-Spearing 9-Sliced Progress Track
                RectTransform barBg = CreateProgressFrame("LvBarBg", card,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(420f, 34f));
                shopBarRoots[i] = barBg.gameObject;
                shopFillBars[i] = CreateFilledBar("LvBarFill", barBg, new Color(0.24f, 0.86f, 1f));

                // Glossy 3-State BUY Button (clean chunky single gold coin!)
                shopBuyBtns[i] = CreateThemedButton("Btn_Buy_" + i, card, "$50", 30, UIButtonStyle.Green,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(420f, 94f), out shopCosts[i]);
                Image buyCoinImg = CreateImage("BuyCoinIcon", shopBuyBtns[i].transform, ProceduralUISprites.SingleCoinIcon, Color.white);
                buyCoinImg.preserveAspect = true;
                buyCoinImg.raycastTarget = false;
                SetRect(buyCoinImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 4f), new Vector2(46f, 46f));
                shopBuyCoinIcons[i] = buyCoinImg.gameObject;

                // Sleek Aspirational Lock Overlay for Ch 2-4 preview cards (zero overlap with text!)
                RectTransform lockOv = CreatePanel("LockOverlay", card, new Color(0.05f, 0.08f, 0.16f, 0.52f),
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                lockOv.GetComponent<Image>().sprite = ProceduralUISprites.CardDark;
                lockOv.GetComponent<Image>().type = Image.Type.Sliced;
                CreateIcon("BigLock", lockOv, MobileIconType.Lock, new Color(1f, 0.84f, 0.26f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(126f, -120f), new Vector2(44f, 44f));
                RectTransform lockBanner = CreateWell("LockBanner", lockOv,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(360f, 44f));
                shopLockLabels[i] = CreateLabel("LockTxt", lockBanner, "UNLOCKS CH 2", 21, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.30f));
                StretchFull(shopLockLabels[i].rectTransform);
                lockOv.gameObject.SetActive(false);
                shopLockOverlays[i] = lockOv.gameObject;
            }

            // Contextual Close Button (ONLY shown when Shop opens over End Screen — NEVER redundant over Bottom Nav!)
            Button shopCloseBtn = CreateThemedButton("Btn_ShopCloseOverlay", shopPanel, "BACK TO RESULTS", 28, UIButtonStyle.Blue,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(460f, 96f), out _);
            shopCloseBtn.onClick.AddListener(() => flow.CloseShop());
            shopCloseBtn.gameObject.SetActive(false);

            // ----------------------------------------------------------------
            // 3B. REAL-MONEY IAP STORE TAB (FEATURED PACKS + 2x2 CASH BUNDLES!)
            // ----------------------------------------------------------------
            RectTransform storePanel = CreatePanel("Screen_Store", flowRt, new Color(0.06f, 0.10f, 0.20f, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(storePanel);
            AddScreenTransition(storePanel.gameObject);

            RectTransform storeHdr = CreateRibbonHeader("StoreHeader", storePanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(720f, 118f));
            UILabel storeTitle = CreateLabel("StoreTitle", storeHdr, "FIGHT STORE", 42, TextAnchor.MiddleCenter, Color.white);
            SetRect(storeTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-120f, -18f));

            Color darkInk = new Color(0.12f, 0.16f, 0.29f, 1f);
            Color tealInk = new Color(0.06f, 0.48f, 0.34f, 1f);

            // Featured Packs Row (Starter Pack + Remove Ads VIP on creamy WindowLight cards!)
            string[] featIds = { "starter_pack", "vip_remove_ads" };
            string[] featNames = { "STARTER PACK", "REMOVE ADS VIP" };
            string[] featRewards = { "+$1,000 Cash\n+2 Glove Lv", "No Ads +\n2x Victory Cash" };
            string[] featPrices = { "$1.99", "$4.99" };
            string[] featBadges = { "POPULAR", "VIP" };
            Color[] featBadgeCols = { new Color(0.96f, 0.34f, 0.20f), new Color(0.95f, 0.66f, 0.10f) };
            MobileIconType[] featIcons = { MobileIconType.Glove, MobileIconType.Crown };
            Color[] featIconCols = { new Color(1f, 0.44f, 0.22f), new Color(1f, 0.78f, 0.14f) };

            Button[] storeFeatBtns = new Button[2];
            UILabel[] storeFeatBtnTexts = new UILabel[2];

            for (int f = 0; f < 2; f++)
            {
                float fx = f == 0 ? -246f : 246f;
                RectTransform fCard = CreateLightCard("StoreFeatCard_" + f, storePanel,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(fx, -252f), new Vector2(474f, 424f));

                CreateCornerBadge("FeatBadge_" + f, fCard, featBadges[f], featBadgeCols[f],
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -14f), new Vector2(146f, 40f));

                CreateIcon("FeatIcon_" + f, fCard, featIcons[f], featIconCols[f],
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(114f, 114f));

                UILabel fName = CreateLabel("FeatName_" + f, fCard, featNames[f], 30, TextAnchor.MiddleCenter, darkInk, false);
                SetRect(fName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -156f), new Vector2(-24f, 46f));

                UILabel fRew = CreateLabel("FeatReward_" + f, fCard, featRewards[f], 26, TextAnchor.MiddleCenter, tealInk, false);
                SetRect(fRew.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(-24f, 88f));

                int idx = f;
                storeFeatBtns[f] = CreateThemedButton("Btn_FeatBuy_" + f, fCard, featPrices[f], 32, UIButtonStyle.Gold,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(416f, 94f), out storeFeatBtnTexts[f]);
                storeFeatBtns[f].onClick.AddListener(() => flow.OpenIapConfirm(featIds[idx]));
            }

            // Cash Bundles Section Header
            RectTransform cashSecPill = CreateWell("StoreCashHeader", storePanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -692f), new Vector2(966f, 50f));
            UILabel cashSecLbl = CreateLabel("CashSecTxt", cashSecPill, "CASH BUNDLES", 25, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f));
            StretchFull(cashSecLbl.rectTransform);

            // 2x2 Cash Bundles Grid
            string[] cashIds = { "cash_handful", "cash_lootbag", "cash_vault", "cash_kingpin" };
            string[] cashNames = { "HANDFUL", "LOOT BAG", "VAULT STASH", "KINGPIN" };
            string[] cashAmounts = { "+$250", "+$750", "+$2,000", "+$5,500" };
            string[] cashPrices = { "$0.99", "$2.99", "$4.99", "$9.99" };
            string[] cashTags = { "", "+20%", "BEST VALUE!", "+80% MEGA!" };
            Color[] cashTagCols = { Color.clear, new Color(0.18f, 0.72f, 0.96f), new Color(0.95f, 0.28f, 0.24f), new Color(0.68f, 0.28f, 0.96f) };

            for (int c = 0; c < 4; c++)
            {
                int col = c % 2;
                int row = c / 2;
                float cx = col == 0 ? -246f : 246f;
                float cy = -756f - row * 394f;

                RectTransform cCard = CreateLightCard("StoreCashCard_" + c, storePanel,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, cy), new Vector2(474f, 376f));

                if (!string.IsNullOrEmpty(cashTags[c]))
                {
                    CreateCornerBadge("CashTag_" + c, cCard, cashTags[c], cashTagCols[c],
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-92f, -14f), new Vector2(178f, 38f));
                }

                CreateIcon("CashIcon_" + c, cCard, MobileIconType.Coin, new Color(1f, 0.82f, 0.16f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(112f, 112f));

                UILabel cName = CreateLabel("CashName_" + c, cCard, cashNames[c], 28, TextAnchor.MiddleCenter, darkInk, false);
                SetRect(cName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(-24f, 44f));

                UILabel cAmt = CreateLabel("CashAmt_" + c, cCard, cashAmounts[c], 38, TextAnchor.MiddleCenter, tealInk, false);
                SetRect(cAmt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(-24f, 56f));

                int idx = c;
                Button cBtn = CreateThemedButton("Btn_CashBuy_" + c, cCard, cashPrices[c], 32, UIButtonStyle.Green,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(416f, 94f), out _);
                cBtn.onClick.AddListener(() => flow.OpenIapConfirm(cashIds[idx]));
            }

            // Simulated IAP Confirmation Modal (with BUY NOW, CANCEL, and top-right Close X)
            RectTransform confirmIapPanel = CreatePanel("Screen_ConfirmIAP", flowRt, new Color(0.03f, 0.05f, 0.12f, 0.88f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(confirmIapPanel);
            AddScreenTransition(confirmIapPanel.gameObject);
            confirmIapPanel.GetComponent<UIScreenTransition>().slideY = 0f;
            RectTransform confirmBox = CreateLightCard("ConfirmIapBox", confirmIapPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 700f));
            confirmBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform confirmHdr = CreateRibbonHeader("ConfirmHdr", confirmBox,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(760f, 132f));
            UILabel confirmHdrTxt = CreateLabel("ConfirmHdrTxt", confirmHdr, "CONFIRM PURCHASE", 38, TextAnchor.MiddleCenter, Color.white);
            SetRect(confirmHdrTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-120f, -18f));

            Button iapCloseXBtn = CreateThemedButton("Btn_IapCloseX", confirmBox, "X", 30, UIButtonStyle.Red,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(74f, 74f), out _);
            iapCloseXBtn.onClick.AddListener(() => flow.CancelIapPurchase());

            UILabel iapItemTitle = CreateLabel("IapItemTitle", confirmBox, "STARTER PACK", 38, TextAnchor.MiddleCenter, darkInk, false);
            SetRect(iapItemTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(-48f, 64f));

            UILabel iapItemReward = CreateLabel("IapItemReward", confirmBox, "+$1,000 Cash + 2 Glove Lv", 28, TextAnchor.MiddleCenter, tealInk, false);
            SetRect(iapItemReward.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -204f), new Vector2(-48f, 86f));

            UILabel iapItemPrice = CreateLabel("IapItemPrice", confirmBox, "$1.99", 44, TextAnchor.MiddleCenter, new Color(0.86f, 0.46f, 0.04f), false);
            SetRect(iapItemPrice.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(-48f, 68f));

            RectTransform simPill = CreateWell("SimIapPill", confirmBox,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -396f), new Vector2(620f, 54f));
            UILabel simPillTxt = CreateLabel("SimTxt", simPill, "SIMULATED IAP · NO REAL CHARGE", 22, TextAnchor.MiddleCenter, new Color(0.62f, 0.94f, 1f));
            StretchFull(simPillTxt.rectTransform);

            Button iapBuyBtn = CreateThemedButton("Btn_IapConfirmBuy", confirmBox, "BUY NOW", 34, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 44f), new Vector2(356f, 114f), out _);
            iapBuyBtn.onClick.AddListener(() => flow.ConfirmIapPurchase());

            Button iapCancelBtn = CreateThemedButton("Btn_IapCancel", confirmBox, "CANCEL", 32, UIButtonStyle.Slate,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 44f), new Vector2(356f, 114f), out _);
            iapCancelBtn.onClick.AddListener(() => flow.CancelIapPurchase());
            confirmIapPanel.gameObject.SetActive(false);

            // Celebratory Store Purchase Toast Banner (positioned cleanly below FIGHT STORE ribbon — zero overlap!)
            RectTransform storeToastRt = CreateToast("StorePurchaseToast", flowRt,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(860f, 82f));
            storeToastRt.GetComponent<Image>().color = new Color(0.10f, 0.62f, 0.34f, 0.98f);
            storeToastRt.GetComponent<Image>().raycastTarget = false;
            storeToastRt.gameObject.AddComponent<UIModalPopIn>();
            UILabel storeToastTxt = CreateLabel("StoreToastTxt", storeToastRt, "PURCHASED! +$1,000 CASH!", 28, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.36f));
            SetRect(storeToastTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-36f, -8f));
            storeToastTxt.raycastTarget = false;
            storeToastRt.gameObject.SetActive(false);

            // ----------------------------------------------------------------
            // 4. SETTINGS PANEL (FIXED SLIDERS + SAFE RESET + CREDITS MODAL!)
            // ----------------------------------------------------------------
            RectTransform settingsPanel = CreatePanel("Screen_Settings", flowRt, new Color(0.04f, 0.06f, 0.14f, 0.90f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(settingsPanel);
            AddScreenTransition(settingsPanel.gameObject);

            RectTransform setBox = CreateWindow("SettingsBox", settingsPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(900f, 1120f));
            setBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform setHdr = CreateRibbonHeader("SetHeader", setBox,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(780f, 134f));
            UILabel setTitle = CreateLabel("Title", setHdr, "AUDIO & SETTINGS", 38, TextAnchor.MiddleCenter, Color.white);
            SetRect(setTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-130f, -18f));

            Slider masterSl = CreateVolumeSlider(setBox, "MASTER VOLUME", -150f, new Color(0.24f, 0.84f, 1f), out UILabel masterVal);
            Slider musicSl  = CreateVolumeSlider(setBox, "MUSIC VOLUME",  -310f, new Color(0.68f, 0.42f, 1f), out UILabel musicVal);
            Slider sfxSl    = CreateVolumeSlider(setBox, "SFX VOLUME",    -470f, new Color(1f, 0.72f, 0.20f), out UILabel sfxVal);

            // Bubbly Segmented Difficulty Selector (EASY | NORMAL | HARD)
            UILabel diffLbl = CreateLabel("Diff_Lbl", setBox, "DIFFICULTY", 26, TextAnchor.MiddleLeft, Color.white);
            SetRect(diffLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -624f), new Vector2(520f, 42f));

            string[] diffNames = { "EASY", "NORMAL", "HARD" };
            Button[] diffBtns = new Button[3];
            Image[] diffImgs = new Image[3];
            for (int d = 0; d < 3; d++)
            {
                float dx = -252f + d * 252f;
                int diffIdx = d;
                diffBtns[d] = CreateThemedButton("Btn_Diff_" + diffNames[d], setBox, diffNames[d], 26, UIButtonStyle.Slate,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(dx, -678f), new Vector2(236f, 88f), out _);
                diffImgs[d] = diffBtns[d].GetComponent<Image>();
                diffBtns[d].onClick.AddListener(() => flow.SetDifficulty(diffIdx));
            }

            // Safe side-by-side footer: Credits & Licenses (Blue) + 2-Step Confirm Reset Save (Red)
            Button creditsBtn = CreateThemedButton("Btn_Credits", setBox, "CREDITS", 28, UIButtonStyle.Blue,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-194f, 178f), new Vector2(368f, 96f), out _);
            creditsBtn.onClick.AddListener(() => flow.ShowCredits(true));

            Button resetSaveBtn = CreateThemedButton("Btn_ResetSave", setBox, "RESET SAVE", 26, UIButtonStyle.Red,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(194f, 178f), new Vector2(368f, 96f), out UILabel resetTxt);
            resetSaveBtn.onClick.AddListener(() => flow.OnResetSaveClicked());

            // Back button ONLY shown when opened from Pause (zero redundant DONE over Bottom Nav!)
            Button setBackBtn = CreateThemedButton("Btn_SettingsPauseBack", setBox, "BACK TO PAUSE", 30, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(756f, 102f), out _);
            setBackBtn.onClick.AddListener(() => flow.CloseSettings());
            setBackBtn.gameObject.SetActive(false);

            // ----------------------------------------------------------------
            // 4B. CREDITS & LICENSES MODAL (CC BY 3.0 & CC0 COMPLIANCE!)
            // ----------------------------------------------------------------
            RectTransform creditsPanel = CreatePanel("Screen_Credits", flowRt, new Color(0.03f, 0.05f, 0.12f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(creditsPanel);
            AddScreenTransition(creditsPanel.gameObject);

            RectTransform credBox = CreateWindow("CreditsBox", creditsPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 1040f));
            credBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform credHdr = CreateRibbonHeader("CredHeader", credBox,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(780f, 134f));
            UILabel credTitle = CreateLabel("CredTitle", credHdr, "CREDITS & LICENSES", 36, TextAnchor.MiddleCenter, Color.white);
            SetRect(credTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-130f, -18f));

            RectTransform credWell = CreateWell("CredWell", credBox,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(810f, 690f));
            string creditsCopy =
                "COMBAT & UI VECTOR ICONS (CC BY 3.0)\n" +
                "Lorc, Delapouite, Skoll, sbed & guard13007 via Game-icons.net (CC BY 3.0) — rasterized & outlined for Iron Knuckle.\n\n" +
                "3D CHARACTERS, PROPS & UI PACKS (CC0 1.0)\n" +
                "• Quaternius — Animated Characters & City/Street Packs\n" +
                "• Kay Lousberg (KayKit) — City, Furniture, Prototype & Restaurant Bits\n" +
                "• Poly Haven — 1K Surface Textures\n" +
                "• khurdbeen — Flat Casual UI Free\n" +
                "• Kenney — Kenney UI Pack\n\n" +
                "TYPOGRAPHY (SIL OFL 1.1)\n" +
                "Lilita One & Fredoka via Google Fonts";
            UILabel credBody = CreateLabel("CredBody", credWell, creditsCopy, 21, TextAnchor.UpperLeft, new Color(0.92f, 0.96f, 1f));
            SetRect(credBody.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-52f, -44f));

            Button credClose = CreateThemedButton("Btn_CredClose", credBox, "CLOSE", 30, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(460f, 96f), out _);
            credClose.onClick.AddListener(() => flow.ShowCredits(false));
            creditsPanel.gameObject.SetActive(false);

            // ----------------------------------------------------------------
            // 5. NOTCH-SMART OPEN-CENTER TOP BAR (GENEROUS >= 28px MARGINS FOR 20:9 PHONES!)
            // ----------------------------------------------------------------
            RectTransform topChrome = CreatePanel("TopResourceBar", flowRt, Color.clear,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));
            topChrome.GetComponent<Image>().raycastTarget = false;

            RectTransform topRow = CreatePanel("TopPillsContainer", topChrome, Color.clear,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1024f, 68f));
            topRow.GetComponent<Image>().raycastTarget = false;

            UILabel topPowerTxt = CreateCurrencyPill(topRow, "PowerPill", "100", MobileIconType.Trophy,
                new Color(1f, 0.84f, 0.22f), Color.white, -418f, 164f);
            UILabel topStarsTxt = CreateCurrencyPill(topRow, "StarsPill", "0 / 15", MobileIconType.StarFilled,
                Color.white, new Color(1f, 0.90f, 0.30f), -244f, 164f);
            UILabel topCashTxt = CreateCurrencyPill(topRow, "CashPill", "$0", MobileIconType.Coin,
                new Color(1f, 0.86f, 0.24f), new Color(0.42f, 0.98f, 0.62f), 308f, 212f);
            if (topCashTxt.transform.parent != null)
            {
                Button cashPillBtn = topCashTxt.transform.parent.gameObject.AddComponent<Button>();
                cashPillBtn.targetGraphic = topCashTxt.transform.parent.GetComponent<Image>();
                topCashTxt.transform.parent.gameObject.AddComponent<UIButtonJuice>();
                cashPillBtn.onClick.AddListener(() => flow.ShowStore());
            }

            Button topSetBtn = CreateRoundIconButton("Btn_TopSettings", topRow, UIButtonStyle.Slate, MobileIconType.Gear, Color.white,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), 64f);
            topSetBtn.GetComponent<Image>().color = new Color(0.28f, 0.33f, 0.41f, 1f);
            topSetBtn.onClick.AddListener(() => flow.ToggleTopSettings());

            // ----------------------------------------------------------------
            // 6. SPRING-ELEVATED 5-TAB BOTTOM MOBILE NAV BAR (HOME | MAP | UPGRADES | STORE | SETTINGS)
            // Generous bottom clearance + gesture-bar bleed so all 5 icons & labels are 100% visible on 16:9, 20:9 & 540x960!
            // ----------------------------------------------------------------
            RectTransform bottomNav = CreatePanel("BottomMobileNavBar", flowRt, new Color(0.06f, 0.09f, 0.18f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 178f));

            // Seamless dark skirt below safe area for gesture bar / tall 20:9 phones
            RectTransform navBottomBleed = CreatePanel("NavBottomBleed", bottomNav, new Color(0.06f, 0.09f, 0.18f, 0.98f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(0f, 240f));
            navBottomBleed.GetComponent<Image>().raycastTarget = false;
            navBottomBleed.SetAsFirstSibling();

            RectTransform navLine = CreatePanel("NavTopTrim", bottomNav, new Color(0.28f, 0.62f, 1f, 0.85f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            navLine.GetComponent<Image>().raycastTarget = false;

            RectTransform navTabsHolder = CreatePanel("NavTabsHolder", bottomNav, Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1048f, 144f));
            navTabsHolder.GetComponent<Image>().raycastTarget = false;

            Image[] navBgs = new Image[5];
            UINavTabSpring[] navSprings = new UINavTabSpring[5];
            string[] tabLabels = { "HOME", "MAP", "UPGRADES", "STORE", "SETTINGS" };
            MobileIconType[] tabIcons = { MobileIconType.Home, MobileIconType.Map, MobileIconType.Glove, MobileIconType.Shop, MobileIconType.Gear };
            GameObject shopDot = null;
            GameObject storeHotBadgeObj = null;

            for (int t = 0; t < 5; t++)
            {
                float x = -408f + t * 204f;
                RectTransform tabRt = CreateNeutralSliced("NavTab_" + tabLabels[t], navTabsHolder, ProceduralUISprites.TabInactiveDark, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 2f), new Vector2(194f, 124f));
                navBgs[t] = tabRt.GetComponent<Image>();

                Button tabBtn = tabRt.gameObject.AddComponent<Button>();
                tabBtn.targetGraphic = navBgs[t];

                UINavTabSpring spring = tabRt.gameObject.AddComponent<UINavTabSpring>();
                spring.baseY = 2f;
                spring.activeLiftY = 14f;
                spring.activeScale = 1.06f;
                navSprings[t] = spring;

                CreateIcon("TabIcon", tabRt, tabIcons[t], Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(46f, 46f));

                UILabel tLbl = CreateLabel("TabLabel", tabRt, tabLabels[t], 19, TextAnchor.MiddleCenter, Color.white);
                SetRect(tLbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(-10f, 34f));
                tLbl.raycastTarget = false;

                if (t == 0) tabBtn.onClick.AddListener(() => flow.ShowMainMenu());
                else if (t == 1) tabBtn.onClick.AddListener(() => flow.ShowLevelSelect());
                else if (t == 2)
                {
                    tabBtn.onClick.AddListener(() => flow.ShowShop(false));
                    Image dot = CreateImage("ShopNotifDot", tabRt, ProceduralUISprites.BadgeDot, new Color(1f, 0.26f, 0.30f));
                    dot.preserveAspect = true;
                    dot.raycastTarget = false;
                    SetRect(dot.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(32f, 32f));
                    shopDot = dot.gameObject;
                }
                else if (t == 3)
                {
                    tabBtn.onClick.AddListener(() => flow.ShowStore());
                    RectTransform hotRt = CreateCornerBadge("StoreHotBadge", tabRt, "HOT!", new Color(1f, 0.30f, 0.22f),
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -6f), new Vector2(82f, 32f));
                    storeHotBadgeObj = hotRt.gameObject;
                }
                else if (t == 4) tabBtn.onClick.AddListener(() => flow.ShowSettings(false));
            }

            // ----------------------------------------------------------------
            // 7. ANIMATED LOADING SCREEN
            // ----------------------------------------------------------------
            RectTransform loadPanel = CreatePanel("Screen_Loading", flowRt, new Color(0.05f, 0.08f, 0.16f, 1f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddScreenTransition(loadPanel.gameObject);

            UILabel loadTitle = CreateLabel("LoadTitle", loadPanel, "CHAPTER 1: BACK ALLEY", 46, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.22f));
            SetRect(loadTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(920f, 92f));

            RectTransform loadBarBg = CreateProgressFrame("LoadBarBg", loadPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 52f));
            Image loadBarFill = CreateFilledBar("LoadBarFill", loadBarBg, new Color(0.22f, 0.90f, 0.44f));

            UILabel loadTip = CreateLabel("LoadTip", loadPanel, "TIP: Tap UPPERCUT to shatter enemy riot shields!", 24, TextAnchor.MiddleCenter, new Color(0.86f, 0.94f, 1f));
            SetRect(loadTip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -108f), new Vector2(880f, 110f));

            // ----------------------------------------------------------------
            // 8. PAUSE MENU OVERLAY (3-TIER HIERARCHY + CRISP ICONS!)
            // ----------------------------------------------------------------
            RectTransform pausePanel = CreatePanel("Screen_Pause", flowRt, new Color(0.04f, 0.06f, 0.14f, 0.86f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddNotchBleed(pausePanel);
            AddScreenTransition(pausePanel.gameObject);

            RectTransform pauseBox = CreateWindow("PauseBox", pausePanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 680f));
            pauseBox.gameObject.AddComponent<UIModalPopIn>();

            RectTransform pauseHdr = CreateRibbonHeader("PauseHeader", pauseBox,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(720f, 134f));
            UILabel pauseTitle = CreateLabel("PauseTitle", pauseHdr, "PAUSED", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(pauseTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(-120f, -18f));

            // Tier 1 Primary CTA: Oversized Green RESUME
            Button resumeBtn = CreateThemedButton("Btn_Resume", pauseBox, "RESUME FIGHT", 36, UIButtonStyle.Green,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(680f, 122f), out _);
            CreateIcon("ResIcon", resumeBtn.transform, MobileIconType.Play, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 5f), new Vector2(52f, 52f));
            resumeBtn.GetComponent<UIButtonJuice>().idlePulse = true;
            resumeBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ResumeGame(); });

            // Tier 2 Side-by-Side Secondary CTAs: SETTINGS (Blue) + RESTART (Gold)
            Button pauseSetBtn = CreateThemedButton("Btn_PauseSettings", pauseBox, "AUDIO", 30, UIButtonStyle.Blue,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-174f, -326f), new Vector2(332f, 112f), out _);
            CreateIcon("SetIcon", pauseSetBtn.transform, MobileIconType.Gear, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 4f), new Vector2(44f, 44f));
            pauseSetBtn.onClick.AddListener(() => flow.ShowSettings(true));

            Button pauseRestartBtn = CreateThemedButton("Btn_PauseRestart", pauseBox, "RESTART", 30, UIButtonStyle.Gold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(174f, -326f), new Vector2(332f, 112f), out _);
            pauseRestartBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.Restart(); });

            // Tier 3 Footer Exit CTA: Slate MAIN MENU
            Button pauseMenuBtn = CreateThemedButton("Btn_PauseMainMenu", pauseBox, "MAIN MENU", 28, UIButtonStyle.Slate,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(680f, 98f), out _);
            CreateIcon("HomeIcon", pauseMenuBtn.transform, MobileIconType.Home, Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 4f), new Vector2(46f, 46f));
            pauseMenuBtn.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu(); });

            // ----------------------------------------------------------------
            // 9. MOCK 3-SECOND REWARDED AD OVERLAY
            // ----------------------------------------------------------------
            RectTransform adPanel = CreatePanel("Screen_MockAd", flowRt, new Color(0.02f, 0.03f, 0.08f, 0.94f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform adBox = CreateWindow("MockAdBox", adPanel,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 840f));

            UILabel adTag = CreateLabel("AdTag", adBox, "SPONSORED REWARDED AD", 24, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.20f));
            SetRect(adTag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(800f, 44f));

            UILabel adBody = CreateLabel("AdBody", adBox, "IRON KNUCKLE GYM GEAR\nTRAIN HARDER · HIT HEAVIER\n2x CASH BONUS UNLOCKING...", 34, TextAnchor.MiddleCenter, Color.white);
            SetRect(adBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 84f), new Vector2(780f, 230f));

            UILabel adCountTxt = CreateLabel("AdCountdown", adBox, "REWARD IN 3s...", 30, TextAnchor.MiddleCenter, new Color(0.45f, 0.95f, 1f));
            SetRect(adCountTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -104f), new Vector2(740f, 50f));

            RectTransform adBarBg = CreateProgressFrame("AdBarBg", adBox,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -176f), new Vector2(740f, 46f));
            Image adBarFill = CreateFilledBar("AdBarFill", adBarBg, new Color(0.22f, 0.90f, 0.44f));

            Button adClaimBtn = CreateThemedButton("Btn_ClaimAd", adBox, "WATCHING SPONSOR...", 30, UIButtonStyle.Green,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(720f, 110f), out UILabel adClaimTxt);

            // Wire ALL MenuFlowController fields
            SetField(flow, "splashPanel", splashPanel.gameObject);
            SetField(flow, "splashCanvasGroup", splashCg);
            SetField(flow, "splashHeroRoot", splashHeroRt);
            SetField(flow, "splashEmblemRoot", splashEmblemRt);
            SetField(flow, "splashSunburstRoot", splashSunRt);
            SetField(flow, "topResourceBar", topChrome.gameObject);
            SetField(flow, "topPowerText", topPowerTxt);
            SetField(flow, "topStarsText", topStarsTxt);
            SetField(flow, "topCashText", topCashTxt);
            SetField(flow, "bottomNavBar", bottomNav.gameObject);
            SetField(flow, "navTabBackgrounds", navBgs);
            SetField(flow, "navTabSprings", navSprings);
            SetField(flow, "shopNotifDot", shopDot);

            SetField(flow, "mainMenuPanel", mainPanel.gameObject);
            SetField(flow, "levelSelectPanel", levelPanel.gameObject);
            SetField(flow, "shopPanel", shopPanel.gameObject);
            SetField(flow, "storePanel", storePanel.gameObject);
            SetField(flow, "confirmIapPanel", confirmIapPanel.gameObject);
            SetField(flow, "settingsPanel", settingsPanel.gameObject);
            SetField(flow, "storeFeatButtons", storeFeatBtns);
            SetField(flow, "storeFeatButtonTexts", storeFeatBtnTexts);
            SetField(flow, "iapConfirmTitleText", iapItemTitle);
            SetField(flow, "iapConfirmRewardText", iapItemReward);
            SetField(flow, "iapConfirmPriceText", iapItemPrice);
            SetField(flow, "starterPromoButtonObj", starterPromoBtn.gameObject);
            SetField(flow, "storeHotBadgeObj", storeHotBadgeObj);
            SetField(flow, "storeToastRoot", storeToastRt.gameObject);
            SetField(flow, "storeToastText", storeToastTxt);
            SetField(flow, "creditsPanel", creditsPanel.gameObject);
            SetField(flow, "loadingPanel", loadPanel.gameObject);
            SetField(flow, "pausePanel", pausePanel.gameObject);
            SetField(flow, "mockAdPanel", adPanel.gameObject);

            SetField(flow, "shopOverlayCloseObj", shopCloseBtn.gameObject);
            SetField(flow, "settingsPauseBackObj", setBackBtn.gameObject);

            SetField(flow, "menuChapterPillText", menuChPillTxt);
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
            SetField(flow, "mapBossBadgeText", mapBossTxt);
            SetField(flow, "mapStarsBadgeText", mapStarsTxt);
            SetField(flow, "mapBountyBadgeText", mapBountyTxt);
            SetField(flow, "mapPowerBadgeText", mapPowerTxt);
            SetField(flow, "mapLockedNoticeText", mapLockedNotice);
            SetField(flow, "mapBadgesRowObj", badgesRow.gameObject);
            SetField(flow, "mapFightButton", mapFightBtn);
            SetField(flow, "mapFightButtonText", mapFightTxt);

            SetField(flow, "shopStatHpText", statHp);
            SetField(flow, "shopStatDmgText", statDmg);
            SetField(flow, "shopStatSpdText", statSpd);
            SetField(flow, "shopStatCashText", statCash);
            SetField(flow, "shopEvolutionBanner", shopEvoTxt);
            SetField(flow, "shopCardRoots", shopCardRoots);
            SetField(flow, "shopLockOverlays", shopLockOverlays);
            SetField(flow, "shopLockLabels", shopLockLabels);
            SetField(flow, "shopBuyButtons", shopBuyBtns);
            SetField(flow, "shopSlotFrames", shopSlotFrames);
            SetField(flow, "shopSlotLevelBadges", shopSlotLvs);
            SetField(flow, "shopItemTitleTexts", shopTitles);
            SetField(flow, "shopItemDescTexts", shopDescs);
            SetField(flow, "shopItemCostTexts", shopCosts);
            SetField(flow, "shopLevelFillBars", shopFillBars);
            SetField(flow, "shopBarRoots", shopBarRoots);
            SetField(flow, "shopBuyCoinIcons", shopBuyCoinIcons);

            SetField(flow, "masterSlider", masterSl);
            SetField(flow, "musicSlider", musicSl);
            SetField(flow, "sfxSlider", sfxSl);
            SetField(flow, "masterValText", masterVal);
            SetField(flow, "musicValText", musicVal);
            SetField(flow, "sfxValText", sfxVal);
            SetField(flow, "difficultyButtons", diffBtns);
            SetField(flow, "difficultyButtonImages", diffImgs);
            SetField(flow, "resetSaveBtnText", resetTxt);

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
        // REAL-SPRITE THEME HELPERS (FlatCasualUI + KenneyUIPack)
        // ====================================================================
        private static void AddNotchBleed(RectTransform panel)
        {
            if (panel == null) return;
            Image img = panel.GetComponent<Image>();
            Color col = img != null ? img.color : new Color(0.04f, 0.06f, 0.14f, 0.92f);

            RectTransform topBleed = CreatePanel("TopNotchBleed", panel, col,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -1f), new Vector2(0f, 240f));
            topBleed.GetComponent<Image>().raycastTarget = false;
            topBleed.SetAsFirstSibling();

            RectTransform botBleed = CreatePanel("BottomNotchBleed", panel, col,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(0f, 240f));
            botBleed.GetComponent<Image>().raycastTarget = false;
            botBleed.SetAsFirstSibling();
        }

        private static void AddScreenTransition(GameObject go)
        {
            if (go.GetComponent<CanvasGroup>() == null) go.AddComponent<CanvasGroup>();
            UIScreenTransition tr = go.AddComponent<UIScreenTransition>();
            tr.duration = 0.18f;
            tr.slideY = -16f;
            tr.slideXDistance = 88f;
        }

        private static UILabel CreateCurrencyPill(Transform parent, string name, string initialText, MobileIconType icon,
            Color iconCol, Color txtCol, float xPos, float width)
        {
            RectTransform pill = CreateWell(name, parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(width, 66f));
            if (icon == MobileIconType.Coin)
            {
                // Chunky single gold coin medallion (crisp at small pill size — zero busy stack lines!)
                Image coinImg = CreateImage("Icon", pill, ProceduralUISprites.SingleCoinIcon, Color.white);
                coinImg.preserveAspect = true;
                coinImg.raycastTarget = false;
                SetRect(coinImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(50f, 50f));
            }
            else
            {
                CreateIcon("Icon", pill, icon, iconCol,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(50f, 50f));
            }
            UILabel lbl = CreateLabel("Val", pill, initialText, 28, TextAnchor.MiddleCenter, txtCol);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-58f, 0f));
            return lbl;
        }

        private static UILabel CreateDrawerBadge(Transform parent, string name, MobileIconType icon, Color iconCol, string initialText, Vector2 pos, float width)
        {
            RectTransform pill = CreateWell(name, parent,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), pos, new Vector2(width, 48f));
            CreateIcon("Icon", pill, icon, iconCol,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(32f, 32f));
            UILabel lbl = CreateLabel("Val", pill, initialText, 22, TextAnchor.MiddleLeft, Color.white);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(-56f, 0f));
            return lbl;
        }

        private static UILabel CreateStatChip(Transform parent, string label, string value, MobileIconType icon, Color iconCol, float xPos)
        {
            RectTransform chip = CreateCard("Stat_" + label, parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 0f), new Vector2(236f, 96f));
            CreateIcon("Icon", chip, icon, iconCol,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(52f, 52f));
            UILabel valLbl = CreateLabel("Val", chip, value, 28, TextAnchor.MiddleLeft, Color.white);
            SetRect(valLbl.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(38f, -4f), new Vector2(-80f, 0f));
            UILabel subLbl = CreateLabel("Sub", chip, label, 20, TextAnchor.MiddleLeft, new Color(0.76f, 0.86f, 0.98f));
            SetRect(subLbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.45f), new Vector2(0.5f, 0.5f), new Vector2(38f, 6f), new Vector2(-80f, 0f));
            return valLbl;
        }

        /// <summary>Clean aspect-locked circular knob slider with non-distorting 9-sliced track (fixes #9!).</summary>
        private static Slider CreateVolumeSlider(Transform parent, string label, float yOffset, Color fillCol, out UILabel valLabel)
        {
            UILabel title = CreateLabel(label + "_Lbl", parent, label, 26, TextAnchor.MiddleLeft, Color.white);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, yOffset), new Vector2(520f, 42f));

            valLabel = CreateLabel(label + "_Val", parent, "85%", 26, TextAnchor.MiddleRight, fillCol);
            SetRect(valLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, yOffset), new Vector2(160f, 42f));

            GameObject slObj = new GameObject(label + "_Slider");
            RectTransform slRt = slObj.AddComponent<RectTransform>();
            slRt.SetParent(parent, false);
            SetRect(slRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yOffset - 56f), new Vector2(750f, 64f));

            // Non-spearing 9-sliced FlatCasualUI slider track
            RectTransform bg = CreateNeutralSliced("Background", slRt, ProceduralUISprites.SliderTrackDark, Color.white,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 34f));

            RectTransform fillArea = CreatePanel("Fill Area", slRt, Color.clear,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, 24f));
            fillArea.GetComponent<Image>().raycastTarget = false;
            RectTransform fill = CreateNeutralSliced("Fill", fillArea, ProceduralUISprites.ProgressFillBlue, fillCol,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform handleArea = CreatePanel("Handle Slide Area", slRt, Color.clear,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-48f, 64f));
            handleArea.GetComponent<Image>().raycastTarget = false;

            // Aspect-locked glossy circular knob (ZERO squashed tall oval distortion!)
            GameObject handleObj = new GameObject("Handle", typeof(RectTransform));
            RectTransform handle = handleObj.GetComponent<RectTransform>();
            handle.SetParent(handleArea, false);
            SetRect(handle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 62f));
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.sprite = ProceduralUISprites.SliderKnobBlue;
            handleImg.preserveAspect = true;
            handleImg.color = Color.white;

            Slider sl = slObj.AddComponent<Slider>();
            sl.minValue = 0f;
            sl.maxValue = 1f;
            sl.fillRect = fill;
            sl.handleRect = handle;
            sl.targetGraphic = handleImg;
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

        private static RectTransform CreateWindow(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
            => CreateNeutralSliced(name, parent, ProceduralUISprites.WindowDark, Color.white, aMin, aMax, pivot, pos, size);

        private static RectTransform CreateCard(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
            => CreateNeutralSliced(name, parent, ProceduralUISprites.CardDark, Color.white, aMin, aMax, pivot, pos, size);

        private static RectTransform CreateWell(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
            => CreateNeutralSliced(name, parent, ProceduralUISprites.WellDark, Color.white, aMin, aMax, pivot, pos, size);

        private static RectTransform CreateToast(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
            => CreateNeutralSliced(name, parent, ProceduralUISprites.ToastDark, Color.white, aMin, aMax, pivot, pos, size);

        private static RectTransform CreateProgressFrame(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreateNeutralSliced(name, parent, ProceduralUISprites.WellDark, Color.white, aMin, aMax, pivot, pos, size);
            return rt;
        }

        private static RectTransform CreateRibbonHeader(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreateNeutralSliced(name, parent, ProceduralUISprites.RibbonBlue, Color.white, aMin, aMax, pivot, pos, size);
            rt.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateNeutralSliced(string name, Transform parent, Sprite sprite, Color col,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            SetRect(rt, aMin, aMax, pivot, pos, size);
            return rt;
        }

        private static Button CreateThemedButton(string name, Transform parent, string text, int fontSize, UIButtonStyle style,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, out UILabel lbl)
        {
            Color bgTint = Color.white;
            if (style == UIButtonStyle.Slate) bgTint = new Color(0.28f, 0.33f, 0.41f, 1f);
            else if (style == UIButtonStyle.Gold) bgTint = new Color(0.92f, 0.64f, 0.12f, 1f);

            RectTransform rt = CreateNeutralSliced(name, parent, ProceduralUISprites.GetRectButton(style), bgTint, aMin, aMax, pivot, pos, size);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            rt.gameObject.AddComponent<UIButtonJuice>();
            lbl = CreateLabel("Label", rt, text, fontSize, TextAnchor.MiddleCenter, Color.white);
            SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 5f), new Vector2(-20f, -14f));
            lbl.raycastTarget = false;
            return btn;
        }

        private static Button CreateRoundIconButton(string name, Transform parent, UIButtonStyle style, MobileIconType icon, Color iconCol,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, float diameter)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            SetRect(rt, aMin, aMax, pivot, pos, new Vector2(diameter, diameter));
            Image img = go.AddComponent<Image>();
            img.sprite = ProceduralUISprites.GetRoundButton(style);
            img.preserveAspect = true;
            img.color = Color.white;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            go.AddComponent<UIButtonJuice>();

            CreateIcon("Icon", rt, icon, iconCol,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(diameter * 0.48f, diameter * 0.48f));
            return btn;
        }

        private static Image CreateFilledBar(string name, Transform parent, Color col)
        {
            GameObject maskObj = new GameObject(name + "_Mask", typeof(RectTransform));
            RectTransform maskRt = maskObj.GetComponent<RectTransform>();
            maskRt.SetParent(parent, false);
            SetRect(maskRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-14f, -12f));
            maskObj.AddComponent<RectMask2D>();

            Image img = CreateImage(name, maskRt, ProceduralUISprites.WhiteSprite, col);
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

        private static UILabel CreateLabel(string name, Transform parent, string text, int fontSize, TextAnchor align, Color color, bool addOutline = true)
        {
            return UILabel.Create(name, parent, text, fontSize, align, color, addOutline);
        }

        private static RectTransform CreateLightCard(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
            => CreateNeutralSliced(name, parent, ProceduralUISprites.WindowLight, Color.white, aMin, aMax, pivot, pos, size);

        private static RectTransform CreateCornerBadge(string name, Transform parent, string text, Color bgCol,
            Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreateNeutralSliced(name, parent, ProceduralUISprites.BadgeBlue, bgCol, aMin, aMax, new Vector2(0.5f, 0.5f), pos, size);
            rt.GetComponent<Image>().raycastTarget = false;
            UILabel lbl = CreateLabel("BadgeTxt", rt, text, 20, TextAnchor.MiddleCenter, Color.white);
            StretchFull(lbl.rectTransform);
            lbl.raycastTarget = false;
            return rt;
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
