#pragma warning disable CS0649
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Complete Assignment 4 Commercial-Polish Bootstrap & 5-Chapter Stylized World Builder.
    /// Features:
    /// - Live 3D Articulated Boxer Showcase Pedestal behind the Main Menu (evolves with Shop upgrades!)
    /// - Walkers-Attack-inspired bright cutaway rooms: checkered tile floors, hallway carpet runners,
    ///   baseboarded walls, glowing white oval zones, potted plants, desks, lockers, parked cars,
    ///   boxing ring posts, punching bags, and 3D Wave-Spawning Buildings.
    /// - Full articulated 3D humanoid rigs for Player Boxer, 3 Enemy Archetypes, and 5 Chapter Bosses.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class Level1Bootstrap : MonoBehaviour
    {
        private struct ZoneSpec
        {
            public string zoneName;
            public float centerX;
            public float width;
            public float length;
            public bool hasWaveBuilding;
            public bool buildingOnRight;
            public string buildingSign;
            public int staticEnemyCount;
            public List<int[]> doorWaves; // 0 = Street Thug, 1 = Fast Knife Thug, 2 = Armored Bouncer
            // Non-linear branching Side-Wing Room + Keycard Backtracking!
            public bool hasSideWing;
            public bool sideWingOnRight;
            public string sideWingName;
            public int[] sideWingEnemies;
        }

        [Header("Player & Enemy Data Assets")]
        public PlayerStatsSO playerStats;
        public EnemyDataSO basicThugData;
        public EnemyDataSO fastKnifeThugData;
        public EnemyDataSO armoredBouncerData;
        public BossDataSO bossKnucklesData;

        [Header("In-Run Perk Assets (Randomly Drafted 3 of 7 Every Milestone)")]
        public UpgradeSO heavyGlovesUpgrade;
        public UpgradeSO adrenalineRushUpgrade;
        public UpgradeSO ironChinUpgrade;
        public UpgradeSO vampireKnucklesUpgrade;
        public UpgradeSO thunderFistsUpgrade;
        public UpgradeSO critKnucklesUpgrade;
        public UpgradeSO cashSurgeUpgrade;

        [Header("Meta Shop Upgrade Assets (Permanent Progression)")]
        public MetaUpgradeSO[] metaUpgrades;

        [Header("5 Chapter Level Definitions (From Assignment 2)")]
        public LevelDefinitionSO[] levelDefinitions;

        public static Level1Bootstrap PersistentInstance { get; private set; }

        private GameObject persistentRoot;
        private GameObject activeLevelWorld;
        private GameObject mainMenuShowcaseRoot;
        private CharacterAnimatorRig showcaseBoxerRig;
        private MobileUIBuilder.BuiltUI builtUI;
        private GameManager gameManager;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootGame()
        {
            if (PersistentInstance != null) return;
            Level1Bootstrap existing = Object.FindFirstObjectByType<Level1Bootstrap>();
            if (existing == null)
            {
                GameObject bootObj = new GameObject("IronKnuckle_GameBootstrap");
                existing = bootObj.AddComponent<Level1Bootstrap>();
            }
            existing.InitializeGameApp();
        }

        private void Awake()
        {
            // Keep exactly ONE persistent bootstrap across all 6 scenes!
            if (PersistentInstance != null && PersistentInstance != this)
            {
                Destroy(gameObject);
                return;
            }
            PersistentInstance = this;
            DontDestroyOnLoad(gameObject);

            GameObject oldRoot = GameObject.Find("Level1_BackAlley_Greybox");
            if (oldRoot != null)
            {
                oldRoot.SetActive(false);
                Destroy(oldRoot);
            }
            InitializeGameApp();
        }

        public void InitializeGameApp()
        {
            if (gameManager != null) return;
            EnsureDefaultDataAssets();
            StylizedArtFactory.ConfigureStylizedLighting();

            persistentRoot = new GameObject("IronKnuckle_AppSystems");
            DontDestroyOnLoad(persistentRoot);

            if (AudioManager.Instance == null)
            {
                GameObject audioObj = new GameObject("AudioManager");
                audioObj.AddComponent<AudioManager>();
            }
            if (Object.FindFirstObjectByType<SfxPlayer>() == null)
            {
                GameObject sfxObj = new GameObject("SfxPlayer");
                sfxObj.AddComponent<SfxPlayer>();
            }

            BuildMainMenuShowcaseStage();

            builtUI = MobileUIBuilder.BuildFullPortraitUI(persistentRoot.transform, levelDefinitions, metaUpgrades);

            GameObject gmObj = new GameObject("GameManager");
            gmObj.transform.SetParent(persistentRoot.transform, false);
            gameManager = gmObj.AddComponent<GameManager>();
            gameManager.BindRuntimeReferences(
                this,
                builtUI.menuFlow,
                builtUI.hud,
                builtUI.upgradePanel,
                builtUI.endPanel,
                new UpgradeSO[]
                {
                    heavyGlovesUpgrade,
                    adrenalineRushUpgrade,
                    ironChinUpgrade,
                    vampireKnucklesUpgrade,
                    thunderFistsUpgrade,
                    critKnucklesUpgrade,
                    cashSurgeUpgrade
                });

            // Check which scene we started Play Mode in (MainMenu = 0, or direct Level1..5 scene!)
            SceneLevelMarker marker = Object.FindFirstObjectByType<SceneLevelMarker>();
            int startLevelNum = marker != null ? marker.sceneLevelNumber : 0;
            if (startLevelNum >= 1 && startLevelNum <= 5)
            {
                gameManager.InitializeAlreadyLoadedLevel(startLevelNum);
            }
            else
            {
                gameManager.EnterMainMenu();
            }
        }

        // ====================================================================
        // LIVE 3D MAIN MENU BOXING ARENA SHOWCASE DIORAMA (FULL RING + ROPES!)
        // ====================================================================
        private void BuildMainMenuShowcaseStage()
        {
            mainMenuShowcaseRoot = new GameObject("MainMenu_3DShowcase");
            mainMenuShowcaseRoot.transform.SetParent(persistentRoot.transform, false);
            Vector3 stageOrigin = new Vector3(0f, 0f, -100f);
            mainMenuShowcaseRoot.transform.position = stageOrigin;
            Transform sRoot = mainMenuShowcaseRoot.transform;

            // Wide Gym Floor (fills 100% of both Portrait & 16:9 screens — zero awkward void!)
            GameObject gymFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gymFloor.name = "GymFloor_Wide";
            gymFloor.transform.SetParent(sRoot, false);
            gymFloor.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            gymFloor.transform.localScale = new Vector3(32f, 0.5f, 24f);
            DestroyCollider(gymFloor);
            gymFloor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(
                new Color(0.22f, 0.25f, 0.34f), new Color(0.18f, 0.20f, 0.28f), 32f, 24f, 2.0f);

            // Elevated Championship Boxing Ring Mat (Royal Blue & Light Sky Checkered Canvas!)
            GameObject ringMat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ringMat.name = "BoxingRing_Canvas";
            ringMat.transform.SetParent(sRoot, false);
            ringMat.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            ringMat.transform.localScale = new Vector3(7.4f, 0.30f, 7.4f);
            DestroyCollider(ringMat);
            ringMat.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(
                new Color(0.84f, 0.90f, 0.98f), new Color(0.72f, 0.80f, 0.92f), 7.4f, 7.4f, 1.4f);

            // Crimson & Gold Boxing Ring Apron Trim
            GameObject apron = MakeBox("BoxingRing_Apron", sRoot, new Vector3(0f, -0.34f, 0f), new Vector3(7.8f, 0.26f, 7.8f), new Color(0.76f, 0.16f, 0.22f));
            DestroyCollider(apron);
            GameObject goldTrim = MakeBox("BoxingRing_GoldTrim", sRoot, new Vector3(0f, -0.18f, 0f), new Vector3(7.6f, 0.08f, 7.6f), new Color(0.98f, 0.78f, 0.16f));
            DestroyCollider(goldTrim);

            // 4 Boxing Ring Corner Posts (Red & Blue Corner Pads!) + 3 Tiers of Ropes
            Vector3[] corners = {
                new Vector3(-3.55f, 0f, -3.55f),
                new Vector3( 3.55f, 0f, -3.55f),
                new Vector3(-3.55f, 0f,  3.55f),
                new Vector3( 3.55f, 0f,  3.55f)
            };
            Color[] postCols = {
                new Color(0.16f, 0.56f, 0.96f),
                new Color(0.94f, 0.22f, 0.26f),
                new Color(0.94f, 0.22f, 0.26f),
                new Color(0.16f, 0.56f, 0.96f)
            };
            for (int c = 0; c < 4; c++)
            {
                GameObject post = MakeBox("RingPost_" + c, sRoot, corners[c] + Vector3.up * 0.88f, new Vector3(0.32f, 1.76f, 0.32f), postCols[c]);
                DestroyCollider(post);
                GameObject cap = MakeBox("RingPostCap_" + c, sRoot, corners[c] + Vector3.up * 1.80f, new Vector3(0.38f, 0.12f, 0.38f), new Color(0.98f, 0.82f, 0.20f));
                DestroyCollider(cap);
            }

            // 3 Ropes along Back, Left, and Right edges (leaving Front open so Boxer is crystal clear!)
            float[] ropeHeights = { 0.55f, 1.00f, 1.45f };
            Color[] ropeCols = { new Color(0.96f, 0.22f, 0.24f), Color.white, new Color(0.18f, 0.62f, 0.98f) };
            for (int r = 0; r < 3; r++)
            {
                GameObject backRope = MakeBox("BackRope_" + r, sRoot, new Vector3(0f, ropeHeights[r], 3.55f), new Vector3(7.1f, 0.08f, 0.08f), ropeCols[r]);
                DestroyCollider(backRope);
                GameObject leftRope = MakeBox("LeftRope_" + r, sRoot, new Vector3(-3.55f, ropeHeights[r], 0f), new Vector3(0.08f, 0.08f, 7.1f), ropeCols[r]);
                DestroyCollider(leftRope);
                GameObject rightRope = MakeBox("RightRope_" + r, sRoot, new Vector3(3.55f, ropeHeights[r], 0f), new Vector3(0.08f, 0.08f, 7.1f), ropeCols[r]);
                DestroyCollider(rightRope);
            }

            // Wide Dramatic Arena Backdrop Wall (Warm Slate-Navy + Golden Accent Trim — ZERO side voids!)
            StylizedProps.BuildStyledWall("ShowcaseBackWall", sRoot, stageOrigin + new Vector3(0f, 2.4f, 6.4f),
                new Vector3(32f, 5.4f, 0.6f), new Color(0.18f, 0.23f, 0.34f), new Color(0.96f, 0.76f, 0.18f));
            // Decorative Vertical Gold Arena Pillars on Back Wall
            for (int px = -9; px <= 9; px += 6)
            {
                GameObject pil = MakeBox("ArenaPillar_" + px, sRoot, new Vector3(px, 2.4f, 6.0f), new Vector3(0.55f, 5.2f, 0.55f), new Color(0.28f, 0.34f, 0.48f));
                DestroyCollider(pil);
                GameObject lightBar = MakeBox("ArenaLightStrip_" + px, sRoot, new Vector3(px, 2.4f, 5.70f), new Vector3(0.16f, 4.4f, 0.08f), new Color(1f, 0.78f, 0.18f));
                DestroyCollider(lightBar);
                lightBar.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.78f, 0.18f), 0.5f, 0f, true);
            }

            // Properly Positioned Gym Props IN STAGE WORLD SPACE (stageOrigin + offset!)
            StylizedProps.BuildPottedPlant(sRoot, stageOrigin + new Vector3(-5.8f, -0.3f, 4.6f));
            StylizedProps.BuildPottedPlant(sRoot, stageOrigin + new Vector3(5.8f, -0.3f, 4.6f));
            StylizedProps.BuildLockers(sRoot, stageOrigin + new Vector3(-5.2f, -0.3f, 5.1f), 15f);
            StylizedProps.BuildPunchingBag(sRoot, stageOrigin + new Vector3(5.2f, -0.3f, 4.2f));
            StylizedProps.BuildPunchingBag(sRoot, stageOrigin + new Vector3(-6.8f, -0.3f, 2.4f));
            StylizedProps.BuildWhiteOvalZone("ShowcasePedestal", sRoot, stageOrigin + new Vector3(0f, 0.01f, 0f), 3.1f, 2.6f, new Color(0.26f, 0.90f, 1f));

            // Warm Hero Spotlight right above the Boxing Ring!
            GameObject spotObj = new GameObject("ArenaHeroSpotlight");
            spotObj.transform.SetParent(sRoot, false);
            spotObj.transform.localPosition = new Vector3(0f, 6.8f, -1.5f);
            spotObj.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 62f;
            spot.range = 16f;
            spot.intensity = 3.2f;
            spot.color = new Color(1f, 0.94f, 0.80f);

            // Live 3D Articulated Boxer standing center-stage inside the Boxing Ring!
            GameObject heroObj = new GameObject("ShowcaseBoxer");
            heroObj.transform.SetParent(sRoot, false);
            heroObj.transform.localPosition = Vector3.zero;
            heroObj.transform.localRotation = Quaternion.Euler(0f, 168f, 0f);
            showcaseBoxerRig = CharacterAnimatorRig.BuildHumanoidOn(heroObj, CharacterArchetype.PlayerBoxer, new Color(0.14f, 0.60f, 0.98f), 1.38f);
            RefreshShowcaseEvolution();
        }

        public void ShowMainMenuShowcase(bool visible)
        {
            if (mainMenuShowcaseRoot != null) mainMenuShowcaseRoot.SetActive(visible);
            if (!visible) return;

            StylizedArtFactory.ConfigureStylizedLighting();
            RefreshShowcaseEvolution();

            Camera cam = Camera.main;
            if (cam != null)
            {
                CameraFollow follow = cam.GetComponent<CameraFollow>();
                if (follow != null) follow.enabled = false;
                cam.fieldOfView = 45f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.14f, 0.16f, 0.21f);
                cam.transform.position = new Vector3(0f, 3.5f, -106.2f);
                cam.transform.rotation = Quaternion.Euler(19f, 0f, 0f);
            }
        }

        public void RefreshShowcaseEvolution()
        {
            if (showcaseBoxerRig == null) return;
            int tier = SaveManager.GetBoxerEvolutionTier();
            if (showcaseBoxerRig.evolutionTier2Visual != null) showcaseBoxerRig.evolutionTier2Visual.SetActive(tier >= 1);
            if (showcaseBoxerRig.evolutionTier3Aura != null) showcaseBoxerRig.evolutionTier3Aura.SetActive(tier >= 2);
            Color gloveCol = tier == 2 ? new Color(1f, 0.84f, 0.16f) : (tier == 1 ? new Color(0.95f, 0.52f, 0.14f) : new Color(0.16f, 0.88f, 1f));
            if (showcaseBoxerRig.leftGloveRenderer != null) showcaseBoxerRig.leftGloveRenderer.material.color = gloveCol;
            if (showcaseBoxerRig.rightGloveRenderer != null) showcaseBoxerRig.rightGloveRenderer.material.color = gloveCol;
            if (showcaseBoxerRig.headbandRenderer != null) showcaseBoxerRig.headbandRenderer.material.color = gloveCol;
        }

        public LevelDefinitionSO GetLevelDefinition(int levelNumber)
        {
            EnsureDefaultDataAssets();
            int idx = Mathf.Clamp(levelNumber - 1, 0, levelDefinitions.Length - 1);
            return levelDefinitions[idx];
        }

        public void ClearActiveLevelWorld()
        {
            FxSpawner.ResetPool();
            FloatingText.ResetPool();
            LootPickup.ResetPool();

            if (activeLevelWorld != null)
            {
                activeLevelWorld.SetActive(false);
                Destroy(activeLevelWorld);
                activeLevelWorld = null;
            }
        }

        public void BuildLevelWorld(int levelNumber)
        {
            ClearActiveLevelWorld();
            EnsureDefaultDataAssets();
            StylizedArtFactory.ConfigureStylizedLighting();

            LevelDefinitionSO def = GetLevelDefinition(levelNumber);
            activeLevelWorld = new GameObject($"Level{def.levelNumber}_{def.chapterName}_World");
            Transform root = activeLevelWorld.transform;

            PlayerHealth playerHealth = BuildPlayer(root, new Vector3(0f, 0f, 0f),
                out PlayerMovement playerMove, out PlayerCombat playerCombat, out PlayerInputReader inputReader);
            SetPrivateField(inputReader, "joystick", builtUI.joystick);

            SetupPortraitCamera(playerHealth.transform, new Color(0.16f, 0.17f, 0.21f)); // Clean Walkers-Attack charcoal void

            ExitGate exitGate = BuildChapterMap(root, def);

            if (gameManager != null)
            {
                gameManager.BindLevelEntities(def, playerHealth, playerCombat, playerMove, exitGate);
            }
        }

        // ====================================================================
        // MULTI-ZONE ZIG-ZAGGING CHAPTER ARCHITECT (STYLIZED CUTAWAY ROOMS)
        // ====================================================================
        private List<ZoneSpec> GetChapterZoneBlueprint(int levelNumber)
        {
            List<ZoneSpec> list = new List<ZoneSpec>();

            if (levelNumber == 1)
            {
                // LEVEL 1 (TACTICAL INTRO + BRANCHING KEYCARD DETOUR): Teaches JAB (Interrupt), HOOK (Crowd Sweep), UPPERCUT (Armor Break) & DODGE!
                list.Add(new ZoneSpec
                {
                    zoneName = "South Alley Entrance", centerX = 0f, width = 9.0f, length = 20f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "SECURITY OFFICE",
                    sideWingEnemies = new int[] { 0, 2, 0 } // Armored Bouncer + 2 Thugs forces UPPERCUT [3] & HOOK [2]!
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Loan Office Courtyard", centerX = 4.2f, width = 12.6f, length = 20f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "LOAN OFFICE",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 1, 0 }, new int[] { 0, 1, 2, 0 } }
                });
            }
            else if (levelNumber == 2)
            {
                // LEVEL 2 (5-ZONE GYM GAUNTLET + 2 BRANCHING KEYCARD WINGS + BOSS RING)
                list.Add(new ZoneSpec
                {
                    zoneName = "Gym Reception Hall", centerX = 0f, width = 9.0f, length = 21f,
                    hasWaveBuilding = false, staticEnemyCount = 2,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "LOCKER ANNEX",
                    sideWingEnemies = new int[] { 0, 1, 0 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Locker Courtyard", centerX = -4.2f, width = 12.6f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "LOCKER ROOM",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 1, 0 }, new int[] { 1, 1, 0 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Heavy Bag Corridor", centerX = 2.6f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "COACH VAULT",
                    sideWingEnemies = new int[] { 1, 2, 0 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Sparring Floor", centerX = -3.4f, width = 12.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "SPARRING DOOR",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 0, 2 }, new int[] { 1, 1, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Coach's Back Hall", centerX = 2.4f, width = 11.4f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "COACH OFFICE",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 1, 1 }, new int[] { 2, 1, 1 } }
                });
            }
            else if (levelNumber == 3)
            {
                // LEVEL 3 (5-ZONE PARKING GARAGE + 2 BRANCHING KEYCARD WINGS + BOSS DECK)
                list.Add(new ZoneSpec
                {
                    zoneName = "Garage Entry Ramp", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 2,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "SECURITY BOOTH",
                    sideWingEnemies = new int[] { 0, 2, 1 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Parking Bay A", centerX = 4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "SECURITY LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 2, 0 }, new int[] { 2, 1, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Pillar Chokepoint", centerX = -2.2f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "GENERATOR ROOM",
                    sideWingEnemies = new int[] { 2, 1, 2 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Parking Bay B", centerX = -4.2f, width = 12.8f, length = 23f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "FREIGHT BAY",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 0 }, new int[] { 2, 1, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Upper Deck Tollway", centerX = 2.6f, width = 12.4f, length = 23f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "TOLL BOOTH",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 0, 2 }, new int[] { 1, 2, 2 } }
                });
            }
            else if (levelNumber == 4)
            {
                // LEVEL 4 (6-ZONE NIGHTCLUB VIP + 2 BRANCHING KEYCARD WINGS + STAGE BOSS)
                list.Add(new ZoneSpec
                {
                    zoneName = "Neon Club Foyer", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "BOUNCER DEN",
                    sideWingEnemies = new int[] { 1, 2, 1 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Main Dancefloor", centerX = -4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "STAFF LOUNGE",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 1, 0 }, new int[] { 2, 1, 1 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Velvet Rope Corridor", centerX = 2.6f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "VIP CONTROL",
                    sideWingEnemies = new int[] { 2, 1, 2, 1 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "DJ Backstage Yard", centerX = 4.2f, width = 12.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "DJ BACKROOM",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 1, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "VIP Champagne Hall", centerX = -3.4f, width = 12.6f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "BOUNCER HQ",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 1, 2 }, new int[] { 1, 2, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Rooftop Lift Approach", centerX = 1.8f, width = 11.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "VIP LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 2, 1 } }
                });
            }
            else
            {
                // LEVEL 5 (7-ZONE PENTHOUSE FINALE + 3 BRANCHING KEYCARD WINGS + CHAIRMAN KANG)
                list.Add(new ZoneSpec
                {
                    zoneName = "Penthouse Lobby", centerX = 0f, width = 9.4f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "ARMORY WING",
                    sideWingEnemies = new int[] { 2, 1, 2 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Executive Atrium", centerX = 4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "PRIVATE LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 2, 1 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Marble Gallery West", centerX = -3.2f, width = 10.0f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "SERVER VAULT",
                    sideWingEnemies = new int[] { 1, 2, 2, 1 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Security Wing", centerX = -4.2f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "SECURITY WING",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 1, 2 }, new int[] { 1, 2, 2 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Golden Hallway", centerX = 2.8f, width = 10.0f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "EXECUTIVE OFFICE",
                    sideWingEnemies = new int[] { 2, 2, 1, 2 }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Vault Antechamber", centerX = 3.8f, width = 13.2f, length = 24f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "VAULT BARRACKS",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 1, 2 }, new int[] { 2, 2, 1 } }
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Kang's Inner Guardroom", centerX = -2.0f, width = 12.6f, length = 24f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "ELITE QUARTERS",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 2, 1 }, new int[] { 2, 1, 2, 1 } }
                });
            }

            return list;
        }

        private ExitGate BuildChapterMap(Transform root, LevelDefinitionSO def)
        {
            Transform env = new GameObject("Environment").transform;
            env.SetParent(root, false);
            Transform entities = new GameObject("Enemies_And_Loot").transform;
            entities.SetParent(root, false);

            List<ZoneSpec> zones = GetChapterZoneBlueprint(def.levelNumber);
            float wallH = 2.7f;
            float currentZ = -4.0f;

            // Clean corner potted plants framing the starting hallway (no confusing green floor oval!)
            StylizedProps.BuildPottedPlant(env, new Vector3(-3.4f, 0f, -2.6f));
            StylizedProps.BuildPottedPlant(env, new Vector3(3.4f, 0f, -2.6f));

            // South Closing Cutaway Wall
            StylizedProps.BuildStyledWall("Wall_SouthStartCap", env, new Vector3(0f, wallH * 0.5f, currentZ),
                new Vector3(zones[0].width + 0.8f, wallH, 0.55f), GetRoomWallColor(def, 0), def.trimColor);

            for (int r = 0; r < zones.Count; r++)
            {
                ZoneSpec zSpec = zones[r];
                float zStart = currentZ;
                float zEnd = zStart + zSpec.length;
                float zMid = (zStart + zEnd) * 0.5f;
                float leftX = zSpec.centerX - zSpec.width * 0.5f;
                float rightX = zSpec.centerX + zSpec.width * 0.5f;

                GetRoomColors(def, r, out Color tileA, out Color tileB, out Color roomWallCol, out Color runnerCol);

                // Crisp Checkered Tile Floor (Walkers Attack signature look!)
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = $"Floor_Z{r + 1}_{zSpec.zoneName}";
                floor.transform.SetParent(env, false);
                floor.transform.position = new Vector3(zSpec.centerX, -0.25f, zMid);
                floor.transform.localScale = new Vector3(zSpec.width, 0.5f, zSpec.length);
                floor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(tileA, tileB, zSpec.width, zSpec.length, 2.0f);

                // Hallway Carpet Runner in straight approach rooms (like Screenshot 2!)
                if (!zSpec.hasWaveBuilding)
                {
                    StylizedProps.BuildCarpetRunner($"Carpet_Z{r + 1}", env, new Vector3(zSpec.centerX, 0f, zMid),
                        zSpec.width * 0.36f, zSpec.length - 3.0f, runnerCol);
                }

                // Cutaway Baseboarded Side Walls (with a 4.6m open archway when this zone has a branching Side-Wing!)
                float doorGap = 4.6f;
                float sideSegLen = Mathf.Max(1.0f, (zSpec.length - doorGap) * 0.5f);
                if (zSpec.hasSideWing && !zSpec.sideWingOnRight)
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West_South", env, new Vector3(leftX - 0.25f, wallH * 0.5f, zStart + sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), roomWallCol, def.trimColor);
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West_North", env, new Vector3(leftX - 0.25f, wallH * 0.5f, zEnd - sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), roomWallCol, def.trimColor);
                }
                else
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West", env, new Vector3(leftX - 0.25f, wallH * 0.5f, zMid),
                        new Vector3(0.55f, wallH, zSpec.length + 0.3f), roomWallCol, def.trimColor);
                }

                if (zSpec.hasSideWing && zSpec.sideWingOnRight)
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East_South", env, new Vector3(rightX + 0.25f, wallH * 0.5f, zStart + sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), roomWallCol, def.trimColor);
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East_North", env, new Vector3(rightX + 0.25f, wallH * 0.5f, zEnd - sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), roomWallCol, def.trimColor);
                }
                else
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East", env, new Vector3(rightX + 0.25f, wallH * 0.5f, zMid),
                        new Vector3(0.55f, wallH, zSpec.length + 0.3f), roomWallCol, def.trimColor);
                }

                // Connect S-bend shoulders cleanly
                float nextCenterX = (r < zones.Count - 1) ? zones[r + 1].centerX : 0f;
                float nextWidth = (r < zones.Count - 1) ? zones[r + 1].width : 12.8f;
                float nextLeftX = nextCenterX - nextWidth * 0.5f;
                float nextRightX = nextCenterX + nextWidth * 0.5f;

                float unionLeft = Mathf.Min(leftX, nextLeftX);
                float unionRight = Mathf.Max(rightX, nextRightX);
                GameObject bendFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bendFloor.name = $"BendFloor_Z{r + 1}";
                bendFloor.transform.SetParent(env, false);
                bendFloor.transform.position = new Vector3((unionLeft + unionRight) * 0.5f, -0.245f, zEnd);
                bendFloor.transform.localScale = new Vector3(unionRight - unionLeft, 0.5f, 4.2f);
                bendFloor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(tileA, tileB, unionRight - unionLeft, 4.2f, 2.0f);

                if (Mathf.Abs(leftX - nextLeftX) > 0.2f)
                {
                    float segMin = Mathf.Min(leftX, nextLeftX) - 0.25f;
                    float segMax = Mathf.Max(leftX, nextLeftX) + 0.25f;
                    StylizedProps.BuildStyledWall($"ShoulderWall_Left_Z{r + 1}", env, new Vector3((segMin + segMax) * 0.5f, wallH * 0.5f, zEnd),
                        new Vector3(segMax - segMin, wallH, 0.55f), roomWallCol, def.trimColor);
                }
                if (Mathf.Abs(rightX - nextRightX) > 0.2f)
                {
                    float segMin = Mathf.Min(rightX, nextRightX) - 0.25f;
                    float segMax = Mathf.Max(rightX, nextRightX) + 0.25f;
                    StylizedProps.BuildStyledWall($"ShoulderWall_Right_Z{r + 1}", env, new Vector3((segMin + segMax) * 0.5f, wallH * 0.5f, zEnd),
                        new Vector3(segMax - segMin, wallH, 0.55f), roomWallCol, def.trimColor);
                }

                float overlapLeft = Mathf.Max(leftX, nextLeftX);
                float overlapRight = Mathf.Min(rightX, nextRightX);
                float gateWidth = Mathf.Max(4.2f, overlapRight - overlapLeft);
                float gateCenterX = (overlapLeft + overlapRight) * 0.5f;

                // Place Mid-Level Checkpoints every 2 zones on long maps (Ch 2-5) so progress feels rewarding!
                CheckpointPad cpPad = null;
                if (r > 0 && (r % 2 == 0 || zones.Count <= 2))
                {
                    float prevLeft = zones[r - 1].centerX - zones[r - 1].width * 0.5f;
                    float prevRight = zones[r - 1].centerX + zones[r - 1].width * 0.5f;
                    float entryX = (Mathf.Max(leftX, prevLeft) + Mathf.Min(rightX, prevRight)) * 0.5f;
                    cpPad = BuildCheckpointPad(env, new Vector3(entryX, 0.03f, zStart + 2.6f), false);
                }

                GameObject fogShroud = null;
                if (r > 0)
                {
                    fogShroud = BuildFogShroud(env, $"FogShroud_Z{r + 1}", new Vector3(zSpec.centerX, 2.55f, zMid),
                        new Vector3(zSpec.width + 1.2f, 0.25f, zSpec.length + 1.0f));
                }

                string unlockMsg = (r == zones.Count - 1) ? "BOSS ARENA UNLOCKED!" : $"{zones[r + 1].zoneName.ToUpper()} UNLOCKED!";
                RoomZoneGate gate = BuildRoomZoneGate(env, $"RoomGate_{r + 1}", new Vector3(gateCenterX, 0f, zEnd),
                    gateWidth, new Color(0.95f, 0.26f, 0.24f), unlockMsg, 5 + def.levelNumber * 2, null, null);

                if (r > 0)
                {
                    RoomZoneGate prevGate = env.Find($"RoomGate_{r}")?.GetComponent<RoomZoneGate>();
                    if (prevGate != null)
                    {
                        SetPrivateField(prevGate, "fogShroudRoot", fogShroud);
                        SetPrivateField(prevGate, "linkedCheckpoint", cpPad);
                    }
                }

                PopulateStylizedZoneProps(env, def, r, zSpec, zStart, zEnd);

                if (zSpec.hasWaveBuilding)
                {
                    BuildCrimeBuildingWithWaveDoor(env, entities, def, zSpec, zStart, zEnd, gate);
                }

                if (zSpec.hasSideWing)
                {
                    BuildBranchingSideWing(env, entities, def, r, zSpec, zMid, leftX, rightX, wallH, gate);
                }

                PopulateZoneStaticEnemiesAndLoot(entities, def, r, zSpec, zStart, zEnd, gate);

                currentZ = zEnd;
            }

            // ====================================================================
            // BOSS ARENA (COOL BLUE/STEEL CHECKERED TILE ROOM + WHITE OVAL PAD)
            // ====================================================================
            float bossWidth = 12.8f;
            float bossLength = 18.5f;
            float bossZStart = currentZ;
            float bossZEnd = bossZStart + bossLength;
            float bossZMid = (bossZStart + bossZEnd) * 0.5f;

            GetRoomColors(def, 99, out Color bTileA, out Color bTileB, out Color bWallCol, out _);

            GameObject bossFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bossFloor.name = "Floor_BossArena";
            bossFloor.transform.SetParent(env, false);
            bossFloor.transform.position = new Vector3(0f, -0.25f, bossZMid);
            bossFloor.transform.localScale = new Vector3(bossWidth, 0.5f, bossLength);
            bossFloor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(bTileA, bTileB, bossWidth, bossLength, 2.0f);

            StylizedProps.BuildStyledWall("Wall_Boss_West", env, new Vector3(-bossWidth * 0.5f - 0.25f, wallH * 0.5f, bossZMid),
                new Vector3(0.55f, wallH, bossLength + 0.4f), bWallCol, def.trimColor);
            StylizedProps.BuildStyledWall("Wall_Boss_East", env, new Vector3(bossWidth * 0.5f + 0.25f, wallH * 0.5f, bossZMid),
                new Vector3(0.55f, wallH, bossLength + 0.4f), bWallCol, def.trimColor);

            StylizedProps.BuildStyledWall("Wall_Boss_NorthLeft", env, new Vector3(-4.7f, wallH * 0.5f, bossZEnd + 0.25f),
                new Vector3(3.6f, wallH, 0.55f), bWallCol, def.trimColor);
            StylizedProps.BuildStyledWall("Wall_Boss_NorthRight", env, new Vector3(4.7f, wallH * 0.5f, bossZEnd + 0.25f),
                new Vector3(3.6f, wallH, 0.55f), bWallCol, def.trimColor);

            // Stylized Boss Arena Decor + Structural Corner Pillars + Glowing Wall Sconces!
            StylizedProps.BuildPottedPlant(env, new Vector3(-5.2f, 0f, bossZEnd - 1.5f));
            StylizedProps.BuildPottedPlant(env, new Vector3(5.2f, 0f, bossZEnd - 1.5f));
            StylizedProps.BuildCornerPillar(env, new Vector3(-bossWidth * 0.5f - 0.1f, 0f, bossZEnd + 0.1f), wallH, bWallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(env, new Vector3( bossWidth * 0.5f + 0.1f, 0f, bossZEnd + 0.1f), wallH, bWallCol, def.accentNeonColor);
            StylizedProps.BuildWallSconce(env, new Vector3(-bossWidth * 0.5f + 0.08f, 1.85f, bossZMid), 90f, def.accentNeonColor);
            StylizedProps.BuildWallSconce(env, new Vector3( bossWidth * 0.5f - 0.08f, 1.85f, bossZMid), -90f, def.accentNeonColor);
            StylizedProps.BuildWallArtOrWindow(env, new Vector3(-bossWidth * 0.5f + 0.08f, 1.75f, bossZMid - 4.2f), 90f, new Color(0.20f, 0.24f, 0.34f), new Color(0.75f, 0.90f, 1f), true);
            StylizedProps.BuildWallArtOrWindow(env, new Vector3( bossWidth * 0.5f - 0.08f, 1.75f, bossZMid - 4.2f), -90f, new Color(0.20f, 0.24f, 0.34f), new Color(0.75f, 0.90f, 1f), true);
            StylizedProps.BuildExitFloorSign(env, new Vector3(3.6f, 0f, bossZEnd - 2.2f));
            if (def.levelNumber == 2) StylizedProps.BuildBoxingRingCornerPosts(env, new Vector3(0f, 0f, bossZMid + 0.5f), 4.4f);
            else if (def.levelNumber == 3) StylizedProps.BuildLowPolyCar(env, new Vector3(-4.4f, 0f, bossZStart + 3.8f), 18f, new Color(0.20f, 0.48f, 0.96f));
            else if (def.levelNumber == 4) StylizedProps.BuildVipLoungeBooth(env, new Vector3(-4.5f, 0f, bossZStart + 3.2f), 90f, def.accentNeonColor);
            else if (def.levelNumber == 5)
            {
                StylizedProps.BuildPenthouseMarbleColumn(env, new Vector3(-4.8f, 0f, bossZStart + 3.6f));
                StylizedProps.BuildPenthouseMarbleColumn(env, new Vector3( 4.8f, 0f, bossZStart + 3.6f));
            }
            else StylizedProps.BuildOfficeDesk(env, new Vector3(-4.4f, 0f, bossZStart + 2.4f), 20f);

            // Grounded Architectural Urban Cutaway Exterior Deck & Surrounding City Silhouettes!
            BuildChapterExteriorBackdrop(env, def, -6.0f, bossZEnd + 10.0f);

            if (def.levelNumber >= 2)
            {
                BuildExplosiveBarrel(env, new Vector3(-4.3f, 0f, bossZMid + 0.5f));
                BuildExplosiveBarrel(env, new Vector3(4.3f, 0f, bossZMid + 0.5f));
            }

            CheckpointPad bossCp = BuildCheckpointPad(env, new Vector3(0f, 0.03f, bossZStart + 2.5f), false);
            GameObject bossFog = BuildFogShroud(env, "FogShroud_BossArena", new Vector3(0f, 2.55f, bossZMid),
                new Vector3(bossWidth + 1.0f, 0.25f, bossLength + 0.6f));

            RoomZoneGate finalZoneGate = env.Find($"RoomGate_{zones.Count}")?.GetComponent<RoomZoneGate>();
            if (finalZoneGate != null)
            {
                SetPrivateField(finalZoneGate, "fogShroudRoot", bossFog);
                SetPrivateField(finalZoneGate, "linkedCheckpoint", bossCp);
            }

            SpawnCornermansSponge(entities, new Vector3(-2.6f, 0.55f, bossZStart + 2.8f));
            // Boss Arena Powerup on opposite flank (Rage Fury or Shockwave Blast for epic boss comeback!)
            PowerupType bossPowerup = (def.levelNumber % 2 == 1) ? PowerupType.RageFury : PowerupType.ShockwaveNova;
            PowerupPickup.SpawnInWorld(entities, new Vector3(2.8f, 0f, bossZStart + 3.2f), bossPowerup);

            int backupCount = def.levelNumber == 1 ? 2 : Mathf.Min(4, 1 + def.levelNumber);
            EnemyController[] backups = new EnemyController[backupCount];
            Vector3[] backupSpots = new Vector3[]
            {
                new Vector3(-2.8f, 0f, bossZMid + 2.8f),
                new Vector3(2.8f, 0f, bossZMid + 2.8f),
                new Vector3(-3.0f, 0f, bossZMid - 0.6f),
                new Vector3(3.0f, 0f, bossZMid - 0.6f)
            };
            for (int b = 0; b < backupCount; b++)
            {
                int code = (b % 2 == 1 && def.levelNumber >= 3) ? 2 : ((def.levelNumber >= 2 && b == 0) ? 1 : 0);
                backups[b] = SpawnEnemyByCode(entities, $"BossBackup_{b + 1}", code, backupSpots[b], def);
            }

            BossDataSO chapterBossData = Instantiate(bossKnucklesData);
            chapterBossData.displayName = def.bossName;
            chapterBossData.maxHealth = bossKnucklesData.maxHealth * def.enemyHpMultiplier;
            chapterBossData.wakeRadius = 8.2f;
            chapterBossData.cashDropCount = 2 + def.levelNumber;
            chapterBossData.cashValue = 5 + def.levelNumber * 2;
            chapterBossData.bodyColor = Color.Lerp(new Color(0.86f, 0.18f, 0.22f), def.accentNeonColor, 0.22f);

            EnemyController boss = SpawnEnemy(entities, $"Boss_{def.bossName}", chapterBossData,
                new Vector3(0f, 0f, bossZMid + 1.8f), true, 1.48f, 1.0f, def.enemyDamageMultiplier, false, CharacterArchetype.Boss);
            SetPrivateField(boss, "bossBackupEnemies", backups);

            return BuildExitGate(env, new Vector3(0f, 0f, bossZEnd + 0.1f), def.bossName);
        }

        // ====================================================================
        // VIBRANT WALKERS-ATTACK-STYLE COLOR-CODED ROOM PALETTES
        // ====================================================================
        private static Color GetRoomWallColor(LevelDefinitionSO def, int roomIndex)
        {
            GetRoomColors(def, roomIndex, out _, out _, out Color wallCol, out _);
            return wallCol;
        }

        private static void GetRoomColors(LevelDefinitionSO def, int roomIndex, out Color tileA, out Color tileB, out Color wallCol, out Color runnerCol)
        {
            if (roomIndex == 99) // Boss Arena: iconic icy-blue or gold-tiled finale room!
            {
                if (def.levelNumber == 5)
                {
                    tileA = new Color(0.92f, 0.88f, 0.78f); tileB = new Color(0.84f, 0.78f, 0.64f);
                    wallCol = new Color(0.86f, 0.72f, 0.36f); runnerCol = new Color(0.76f, 0.18f, 0.22f);
                }
                else
                {
                    tileA = new Color(0.72f, 0.84f, 0.96f); tileB = new Color(0.62f, 0.76f, 0.90f);
                    wallCol = new Color(0.58f, 0.72f, 0.88f); runnerCol = new Color(0.24f, 0.44f, 0.72f);
                }
                return;
            }

            switch (def.levelNumber)
            {
                case 1: // Back Alley & Loan Office — Warm Cream/Peach Corridors -> Clean Grey-White Office Tiles (Screenshot 1 & 2!)
                    if (roomIndex % 2 == 0)
                    {
                        tileA = new Color(0.92f, 0.76f, 0.68f); tileB = new Color(0.87f, 0.70f, 0.62f);
                        wallCol = new Color(0.95f, 0.85f, 0.56f); runnerCol = new Color(0.76f, 0.50f, 0.48f);
                    }
                    else
                    {
                        tileA = new Color(0.84f, 0.86f, 0.89f); tileB = new Color(0.75f, 0.77f, 0.81f);
                        wallCol = new Color(0.76f, 0.80f, 0.86f); runnerCol = new Color(0.26f, 0.54f, 0.82f);
                    }
                    break;
                case 2: // Underground Gym — Crisp Gym Mat Blue & Warm Wood/Tan Locker Halls
                    if (roomIndex % 2 == 0)
                    {
                        tileA = new Color(0.88f, 0.78f, 0.66f); tileB = new Color(0.82f, 0.71f, 0.58f);
                        wallCol = new Color(0.88f, 0.56f, 0.42f); runnerCol = new Color(0.84f, 0.26f, 0.22f);
                    }
                    else
                    {
                        tileA = new Color(0.76f, 0.86f, 0.94f); tileB = new Color(0.66f, 0.78f, 0.88f);
                        wallCol = new Color(0.62f, 0.74f, 0.86f); runnerCol = new Color(0.92f, 0.44f, 0.18f);
                    }
                    break;
                case 3: // Parking Garage — Clean Bright Concrete Checkerboard + Safety Yellow Walls!
                    tileA = new Color(0.82f, 0.84f, 0.86f); tileB = new Color(0.72f, 0.74f, 0.78f);
                    wallCol = roomIndex % 2 == 0 ? new Color(0.74f, 0.78f, 0.84f) : new Color(0.94f, 0.80f, 0.36f);
                    runnerCol = new Color(0.42f, 0.46f, 0.52f);
                    break;
                case 4: // Nightclub VIP — Rich Lavender/Plum Tiles & Hot Neon Magenta Walls
                    tileA = new Color(0.68f, 0.62f, 0.82f); tileB = new Color(0.58f, 0.52f, 0.74f);
                    wallCol = roomIndex % 2 == 0 ? new Color(0.74f, 0.42f, 0.78f) : new Color(0.48f, 0.58f, 0.88f);
                    runnerCol = new Color(0.82f, 0.22f, 0.52f);
                    break;
                default: // Loan Shark Penthouse — Gleaming Ivory Marble & Gold Luxury
                    tileA = new Color(0.94f, 0.91f, 0.84f); tileB = new Color(0.85f, 0.81f, 0.72f);
                    wallCol = new Color(0.88f, 0.76f, 0.48f);
                    runnerCol = new Color(0.78f, 0.18f, 0.22f);
                    break;
            }
        }

        private void BuildChapterExteriorBackdrop(Transform env, LevelDefinitionSO def, float zMin, float zMax)
        {
            float totalLen = (zMax - zMin) + 28f;
            float zMid = (zMin + zMax) * 0.5f;

            // Sleek dark architectural cutaway deck underneath the diorama (replaces raw void!)
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "CityExteriorDeck";
            deck.transform.SetParent(env, false);
            deck.transform.position = new Vector3(0f, -1.65f, zMid);
            deck.transform.localScale = new Vector3(84f, 0.5f, totalLen);
            DestroyCollider(deck);
            Color deckA = Color.Lerp(new Color(0.11f, 0.13f, 0.19f), def.accentNeonColor, 0.06f);
            Color deckB = Color.Lerp(new Color(0.09f, 0.11f, 0.16f), def.accentNeonColor, 0.04f);
            Renderer deckR = deck.GetComponent<Renderer>();
            deckR.sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(deckA, deckB, 84f, totalLen, 4.5f);
            deckR.receiveShadows = false;

            // Stylized surrounding distant rooftop silhouettes along outer West & East edges (strictly outside side wings!)
            Color roofBlock = new Color(0.15f, 0.18f, 0.26f);
            Color roofTrim  = Color.Lerp(roofBlock, def.accentNeonColor, 0.35f);
            for (float z = zMin; z <= zMax; z += 18f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float bx = side * (24.5f + ((Mathf.Abs(Mathf.RoundToInt(z)) % 3) * 2.2f));
                    float bh = 3.2f + (Mathf.Abs(Mathf.RoundToInt(z + side * 7)) % 4) * 1.4f;
                    GameObject bldg = MakeBox($"CityBlock_{side}_{Mathf.RoundToInt(z)}", env,
                        new Vector3(bx, -1.4f + bh * 0.5f, z), new Vector3(7.5f, bh, 11.0f), roofBlock);
                    DestroyCollider(bldg);
                    GameObject cap = MakeBox("RoofTrim", bldg.transform, new Vector3(0f, 0.51f, 0f), new Vector3(1.03f, 0.08f, 1.03f), roofTrim);
                    DestroyCollider(cap);
                }
            }
        }

        private void PopulateStylizedZoneProps(Transform env, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec, float zStart, float zEnd)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            float leftX = zSpec.centerX - zSpec.width * 0.5f;
            float rightX = zSpec.centerX + zSpec.width * 0.5f;
            float wallH = 2.7f;
            Color wallCol = GetRoomWallColor(def, zoneIdx);

            // Structural Corner Pillars framing every room cleanly!
            StylizedProps.BuildCornerPillar(env, new Vector3(leftX - 0.15f, 0f, zStart + 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(env, new Vector3(rightX + 0.15f, 0f, zStart + 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(env, new Vector3(leftX - 0.15f, 0f, zEnd - 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(env, new Vector3(rightX + 0.15f, 0f, zEnd - 0.15f), wallH, wallCol, def.accentNeonColor);

            // Architectural Wall Dressing: Glowing Sconces + Framed Art/Windows (avoiding side-wing archway & wave door!)
            bool leftOpen = zSpec.hasSideWing && !zSpec.sideWingOnRight;
            bool rightOpen = zSpec.hasSideWing && zSpec.sideWingOnRight;
            bool leftDoor = zSpec.hasWaveBuilding && !zSpec.buildingOnRight;
            bool rightDoor = zSpec.hasWaveBuilding && zSpec.buildingOnRight;

            if (!leftOpen && !leftDoor)
            {
                StylizedProps.BuildWallSconce(env, new Vector3(leftX + 0.06f, 2.05f, zStart + 5.6f), 90f, def.accentNeonColor);
                StylizedProps.BuildWallArtOrWindow(env, new Vector3(leftX + 0.06f, 1.72f, zMid), 90f, new Color(0.22f, 0.24f, 0.30f),
                    def.levelNumber <= 2 ? new Color(0.74f, 0.90f, 1f) : def.accentNeonColor, def.levelNumber != 4);
                StylizedProps.BuildWallSconce(env, new Vector3(leftX + 0.06f, 2.05f, zEnd - 3.6f), 90f, def.accentNeonColor);
            }
            if (!rightOpen && !rightDoor)
            {
                StylizedProps.BuildWallSconce(env, new Vector3(rightX - 0.06f, 2.05f, zStart + 5.6f), -90f, def.accentNeonColor);
                StylizedProps.BuildWallArtOrWindow(env, new Vector3(rightX - 0.06f, 1.72f, zMid), -90f, new Color(0.22f, 0.24f, 0.30f),
                    def.levelNumber <= 2 ? new Color(0.74f, 0.90f, 1f) : def.accentNeonColor, def.levelNumber != 4);
                StylizedProps.BuildWallSconce(env, new Vector3(rightX - 0.06f, 2.05f, zEnd - 3.6f), -90f, def.accentNeonColor);
            }

            // Lush Corner Potted Plants in every room (Walkers Attack signature!)
            StylizedProps.BuildPottedPlant(env, new Vector3(leftX + 1.0f, 0f, zEnd - 1.4f));
            StylizedProps.BuildPottedPlant(env, new Vector3(rightX - 1.0f, 0f, zEnd - 1.4f));

            // Always place heavy cover props on the solid wall opposite any Wave Building OR branching Side-Wing archway!
            bool placeOnRight = (zSpec.hasWaveBuilding && !zSpec.buildingOnRight)
                || (zSpec.hasSideWing && !zSpec.sideWingOnRight);
            float coverSideX = placeOnRight ? (rightX - 1.55f) : (leftX + 1.55f);
            float coverRot = placeOnRight ? -90f : 90f;

            if (def.levelNumber == 1)
            {
                if (zoneIdx == 0)
                {
                    // Keep the West Side-Wing archway completely clear! Dress the East wall cleanly!
                    StylizedProps.BuildVendingMachine(env, new Vector3(rightX - 0.95f, 0f, zStart + 4.2f), 90f, new Color(0.86f, 0.22f, 0.24f));
                    StylizedProps.BuildOfficeDesk(env, new Vector3(rightX - 1.65f, 0f, zStart + 9.2f), -90f);
                    StylizedProps.BuildLockers(env, new Vector3(rightX - 1.05f, 0f, zStart + 14.5f), -90f);
                    StylizedProps.BuildCrateStack(env, new Vector3(leftX + 1.25f, 0f, zStart + 4.2f), 12f);
                }
                else
                {
                    StylizedProps.BuildOfficeDesk(env, new Vector3(coverSideX, 0f, zMid - 3.6f), coverRot);
                    StylizedProps.BuildVendingMachine(env, new Vector3(coverSideX - 0.45f, 0f, zMid + 0.6f), -coverRot, new Color(0.18f, 0.56f, 0.92f));
                    StylizedProps.BuildLockers(env, new Vector3(coverSideX - 0.35f, 0f, zMid + 4.6f), coverRot);
                }
            }
            else if (def.levelNumber == 2)
            {
                StylizedProps.BuildGymWeightBench(env, new Vector3(coverSideX, 0f, zMid - 3.4f), 0f);
                StylizedProps.BuildLockers(env, new Vector3(coverSideX + (placeOnRight ? 0.40f : -0.40f), 0f, zMid + 1.4f), coverRot);
                StylizedProps.BuildPunchingBag(env, new Vector3(coverSideX + (placeOnRight ? -0.35f : 0.35f), 0f, zMid + 4.6f));
                if (!leftOpen && !leftDoor && placeOnRight)
                    StylizedProps.BuildVendingMachine(env, new Vector3(leftX + 0.95f, 0f, zStart + 4.2f), -90f, new Color(0.20f, 0.68f, 0.92f));
            }
            else if (def.levelNumber == 3)
            {
                // Iconic Low-Poly Parked Cars + Cargo Crates in the Parking Garage!
                Color carCol = zoneIdx % 2 == 0 ? new Color(0.20f, 0.48f, 0.96f) : new Color(0.92f, 0.26f, 0.24f);
                StylizedProps.BuildLowPolyCar(env, new Vector3(coverSideX + 0.45f, 0f, zMid - 0.6f), 0f, carCol);
                StylizedProps.BuildCrateStack(env, new Vector3(coverSideX, 0f, zEnd - 3.6f), 15f);
            }
            else if (def.levelNumber == 4)
            {
                // Nightclub VIP Lounge Booths + Glowing Neon Accents!
                StylizedProps.BuildVipLoungeBooth(env, new Vector3(coverSideX + 0.2f, 0f, zMid - 2.6f), coverRot, def.accentNeonColor);
                StylizedProps.BuildVipLoungeBooth(env, new Vector3(coverSideX + 0.2f, 0f, zMid + 3.2f), coverRot, new Color(0.22f, 0.90f, 1f));
            }
            else
            {
                // Loan Shark Penthouse: Luxury Marble Columns + Executive Desks!
                StylizedProps.BuildPenthouseMarbleColumn(env, new Vector3(coverSideX, 0f, zMid - 3.6f));
                StylizedProps.BuildOfficeDesk(env, new Vector3(coverSideX + 0.2f, 0f, zMid + 0.8f), coverRot);
                StylizedProps.BuildPenthouseMarbleColumn(env, new Vector3(coverSideX, 0f, zMid + 4.6f));
            }

            // Explosive Red Oil Barrels
            if (def.levelNumber >= 3 || zSpec.hasWaveBuilding)
            {
                float barrelX = zSpec.centerX + (zSpec.buildingOnRight ? -1.8f : 1.8f);
                BuildExplosiveBarrel(env, new Vector3(barrelX, 0f, zMid + 1.2f));
                if (def.levelNumber >= 3)
                {
                    BuildExplosiveBarrel(env, new Vector3(zSpec.centerX - (barrelX - zSpec.centerX), 0f, zMid - 3.2f));
                }
            }
        }

        // ====================================================================
        // 3D CRIME BUILDING WITH ANIMATED WAVE DOOR (WaveDoorSpawner)
        // ====================================================================
        private void BuildCrimeBuildingWithWaveDoor(Transform env, Transform entities, LevelDefinitionSO def,
            ZoneSpec zSpec, float zStart, float zEnd, RoomZoneGate roomGate)
        {
            float zMid = (zStart + zEnd) * 0.5f + 0.8f;
            float sideSign = zSpec.buildingOnRight ? 1f : -1f;
            float wallEdgeX = zSpec.centerX + sideSign * (zSpec.width * 0.5f);

            GameObject bldg = new GameObject($"Building_{zSpec.buildingSign}");
            bldg.transform.SetParent(env, false);
            bldg.transform.position = new Vector3(wallEdgeX + sideSign * 2.1f, 0f, zMid);

            Color facadeCol = new Color(0.84f, 0.78f, 0.72f);
            Color roofCol = new Color(0.32f, 0.36f, 0.44f);

            MakeBox("BuildingMass_Upper", bldg.transform, new Vector3(sideSign * 0.6f, 3.6f, 0f), new Vector3(4.6f, 4.2f, 9.2f), facadeCol);
            MakeBox("RoofLedge", bldg.transform, new Vector3(sideSign * 0.4f, 5.8f, 0f), new Vector3(5.0f, 0.38f, 9.6f), roofCol);

            Color winGlow = new Color(1f, 0.88f, 0.42f);
            for (int w = -1; w <= 1; w++)
            {
                GameObject win = MakeBox($"Window_{w}", bldg.transform, new Vector3(-sideSign * 1.72f, 4.1f, w * 2.5f),
                    new Vector3(0.14f, 1.15f, 1.45f), winGlow);
                DestroyCollider(win);
            }

            float doorFaceX = wallEdgeX - sideSign * 0.45f;
            // Crisp Yellow-Black Hazard Floor Mat outside the Wave Door so players anticipate ambushes!
            StylizedProps.BuildHazardZoneStripes(env, new Vector3(doorFaceX - sideSign * 1.35f, 0f, zMid), 2.3f, 3.8f);
            Transform doorFrame = new GameObject("WaveDoorFrame").transform;
            doorFrame.SetParent(env, false);
            doorFrame.position = new Vector3(doorFaceX, 0f, zMid);

            MakeBox("FrameLeft", doorFrame, new Vector3(0f, 1.4f, -1.65f), new Vector3(0.6f, 2.8f, 0.45f), roofCol);
            MakeBox("FrameRight", doorFrame, new Vector3(0f, 1.4f, 1.65f), new Vector3(0.6f, 2.8f, 0.45f), roofCol);
            MakeBox("FrameHeader", doorFrame, new Vector3(0f, 2.95f, 0f), new Vector3(0.75f, 0.5f, 3.8f), roofCol);

            GameObject darkInside = MakeBox("DoorInteriorDark", doorFrame, new Vector3(sideSign * 0.45f, 1.35f, 0f),
                new Vector3(0.4f, 2.7f, 2.85f), new Color(0.06f, 0.06f, 0.10f));
            DestroyCollider(darkInside);

            GameObject doorSlab = MakeBox("SlidingDoorSlab", doorFrame, new Vector3(0.05f * -sideSign, 1.35f, 0f),
                new Vector3(0.22f, 2.65f, 2.8f), new Color(0.95f, 0.72f, 0.16f)); // Bright yellow garage shutter like Walkers Attack!
            DestroyCollider(doorSlab);

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "AlarmBeacon";
            beacon.transform.SetParent(doorFrame, false);
            beacon.transform.localPosition = new Vector3(-sideSign * 0.35f, 3.35f, 0f);
            beacon.transform.localScale = Vector3.one * 0.48f;
            DestroyCollider(beacon);
            SetColor(beacon, new Color(1f, 0.2f, 0.2f));

            BuildCrispWorldSignboard(doorFrame, "WaveDoorSign", new Vector3(-sideSign * 0.45f, 4.05f, 0f),
                Quaternion.Euler(42f, 0f, 0f), zSpec.buildingSign, new Color(1f, 0.90f, 0.24f), new Color(1f, 0.72f, 0.14f), 3.6f, 0.85f);

            GameObject trigObj = new GameObject($"WaveTrigger_{zSpec.buildingSign}");
            trigObj.transform.SetParent(env, false);
            trigObj.transform.position = new Vector3(zSpec.centerX, 1.0f, Mathf.Lerp(zStart, zEnd, 0.32f));
            BoxCollider bc = trigObj.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(zSpec.width, 2.5f, 5.5f);

            Vector3 spawnWorldPos = new Vector3(doorFaceX - sideSign * 1.45f, 0f, zMid);
            Vector3 exitDir = new Vector3(-sideSign, 0f, 0f);

            WaveDoorSpawner spawner = trigObj.AddComponent<WaveDoorSpawner>();
            spawner.Configure(
                doorSlab.transform,
                beacon.GetComponent<Renderer>(),
                spawnWorldPos,
                exitDir,
                zSpec.doorWaves,
                (enemyCode, pos) => SpawnEnemyByCode(entities, $"Wave_{zSpec.buildingSign}_Thug", enemyCode, pos, def),
                roomGate);
        }

        /// <summary>
        /// Builds a non-linear branching Side-Wing Room (West or East off the main corridor)
        /// housing guards, props, and a spinning 3D Golden Keycard. Players detour off the main path,
        /// fight for the Keycard, and traverse back to unlock the main Security Gate!
        /// </summary>
        private void BuildBranchingSideWing(Transform env, Transform entities, LevelDefinitionSO def, int zoneIdx,
            ZoneSpec zSpec, float zMid, float leftX, float rightX, float wallH, RoomZoneGate mainGate)
        {
            float sideSign = zSpec.sideWingOnRight ? 1f : -1f;
            float wingW = 11.4f;
            float wingL = 11.0f;
            float doorEdgeX = zSpec.sideWingOnRight ? rightX : leftX;
            float wingCenterX = doorEdgeX + sideSign * (wingW * 0.5f + 0.25f);

            // Contrasting vibrant Walkers-Attack room color palette (cool blue-teal or warm gold)
            Color wTileA = zSpec.sideWingOnRight ? new Color(0.76f, 0.88f, 0.98f) : new Color(0.78f, 0.94f, 0.88f);
            Color wTileB = zSpec.sideWingOnRight ? new Color(0.66f, 0.80f, 0.94f) : new Color(0.68f, 0.86f, 0.80f);
            Color wWall  = zSpec.sideWingOnRight ? new Color(0.42f, 0.64f, 0.86f) : new Color(0.36f, 0.72f, 0.62f);

            // Side-Wing Floor + Archway Threshold Bridge
            GameObject wFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wFloor.name = $"Floor_SideWing_Z{zoneIdx + 1}_{zSpec.sideWingName}";
            wFloor.transform.SetParent(env, false);
            wFloor.transform.position = new Vector3(wingCenterX, -0.25f, zMid);
            wFloor.transform.localScale = new Vector3(wingW, 0.5f, wingL);
            wFloor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(wTileA, wTileB, wingW, wingL, 2.0f);

            GameObject bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridge.name = $"Threshold_SideWing_Z{zoneIdx + 1}";
            bridge.transform.SetParent(env, false);
            bridge.transform.position = new Vector3(doorEdgeX + sideSign * 0.15f, -0.245f, zMid);
            bridge.transform.localScale = new Vector3(2.2f, 0.5f, 4.6f);
            bridge.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.95f, 0.80f, 0.22f), 0.22f);

            // 3 Outer Cutaway Baseboarded Walls around the Side Wing
            float farX = wingCenterX + sideSign * (wingW * 0.5f + 0.25f);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_Far", env, new Vector3(farX, wallH * 0.5f, zMid),
                new Vector3(0.55f, wallH, wingL + 0.5f), wWall, def.trimColor);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_North", env, new Vector3(wingCenterX, wallH * 0.5f, zMid + wingL * 0.5f + 0.25f),
                new Vector3(wingW + 0.6f, wallH, 0.55f), wWall, def.trimColor);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_South", env, new Vector3(wingCenterX, wallH * 0.5f, zMid - wingL * 0.5f - 0.25f),
                new Vector3(wingW + 0.6f, wallH, 0.55f), wWall, def.trimColor);

            // Archway Framing Pillars + Bright Side-Wing Sign!
            Color frameDark = new Color(0.18f, 0.22f, 0.30f);
            MakeBox($"ArchPillar_S_{zoneIdx}", env, new Vector3(doorEdgeX + sideSign * 0.25f, wallH * 0.5f, zMid - 2.35f),
                new Vector3(0.75f, wallH + 0.2f, 0.45f), frameDark);
            MakeBox($"ArchPillar_N_{zoneIdx}", env, new Vector3(doorEdgeX + sideSign * 0.25f, wallH * 0.5f, zMid + 2.35f),
                new Vector3(0.75f, wallH + 0.2f, 0.45f), frameDark);

            // Glowing golden carpet path leading from main corridor into the side room!
            StylizedProps.BuildCarpetRunner($"WingLeadCarpet_{zoneIdx}", env, new Vector3(doorEdgeX + sideSign * 2.2f, 0f, zMid),
                6.4f, 1.8f, new Color(0.98f, 0.78f, 0.18f));

            // Crisp Dark-Backed Overhead Signboard at the Archway (100% readable against bright yellow carpet!)
            string dirArrow = zSpec.sideWingOnRight ? $"{zSpec.sideWingName}\nKEYCARD ->" : $"{zSpec.sideWingName}\n<- KEYCARD";
            BuildCrispWorldSignboard(env, $"WingSign_{zoneIdx}", new Vector3(doorEdgeX + sideSign * 1.1f, 3.15f, zMid),
                Quaternion.Euler(52f, 0f, 0f), dirArrow, new Color(1f, 0.92f, 0.28f), new Color(1f, 0.78f, 0.14f), 4.6f, 1.35f);

            // Stylized Props inside the Side-Wing Room
            StylizedProps.BuildPottedPlant(env, new Vector3(wingCenterX - sideSign * 3.8f, 0f, zMid + 4.1f));
            StylizedProps.BuildPottedPlant(env, new Vector3(wingCenterX - sideSign * 3.8f, 0f, zMid - 4.1f));
            StylizedProps.BuildOfficeDesk(env, new Vector3(wingCenterX + sideSign * 2.2f, 0f, zMid + 3.6f), zSpec.sideWingOnRight ? -90f : 90f);
            StylizedProps.BuildLockers(env, new Vector3(wingCenterX + sideSign * 1.2f, 0f, zMid - 4.2f), 0f);
            BuildExplosiveBarrel(env, new Vector3(wingCenterX, 0f, zMid - 2.0f));

            // Bonus Heal Sponge & Action Powerup inside Side Wing to strongly reward detour exploration!
            SpawnCornermansSponge(entities, new Vector3(wingCenterX + sideSign * 3.5f, 0.55f, zMid - 3.6f));
            PowerupType wingPowerup = (zoneIdx % 2 == 0) ? PowerupType.ShockwaveNova : PowerupType.RageFury;
            PowerupPickup.SpawnInWorld(entities, new Vector3(wingCenterX + sideSign * 3.2f, 0f, zMid + 3.1f), wingPowerup);

            // Guards defending the Golden Keycard inside the Side Wing!
            int[] guardCodes = (zSpec.sideWingEnemies != null && zSpec.sideWingEnemies.Length > 0)
                ? zSpec.sideWingEnemies
                : new int[] { 0, 0 };
            for (int g = 0; g < guardCodes.Length; g++)
            {
                float gx = wingCenterX + sideSign * (g % 2 == 0 ? 0.6f : 2.6f);
                float gz = zMid + ((g - (guardCodes.Length - 1) * 0.5f) * 2.4f);
                SpawnEnemyByCode(entities, $"WingGuard_Z{zoneIdx + 1}_{g + 1}", guardCodes[g], new Vector3(gx, 0f, gz), def);
            }

            // Clean metallic Golden Keycard Pedestal Stand at the far end of the Side Wing (no confusing floor oval!)
            Vector3 keyPos = new Vector3(wingCenterX + sideSign * 3.6f, 0f, zMid);
            GameObject keyPed = MakeBox($"KeycardPedestal_Z{zoneIdx + 1}", env, keyPos + new Vector3(0f, 0.14f, 0f), new Vector3(1.10f, 0.28f, 1.10f), new Color(0.18f, 0.22f, 0.32f));
            DestroyCollider(keyPed);
            GameObject keyRim = MakeBox("PedestalGoldTop", keyPed.transform, new Vector3(0f, 0.54f, 0f), new Vector3(1.06f, 0.16f, 1.06f), new Color(1f, 0.84f, 0.16f));
            DestroyCollider(keyRim);
            keyRim.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.16f), 0.7f, 0.3f, true);

            GameObject keyObj = new GameObject($"GoldenKeycard_Z{zoneIdx + 1}");
            keyObj.transform.SetParent(entities, false);
            keyObj.transform.position = keyPos;
            SphereCollider trig = keyObj.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.6f;

            // Stylized 3D Keycard Mesh (Glowing Gold Card + Dark Magnetic Stripe + Cyan Chip)
            GameObject cardVis = new GameObject("KeycardVisual");
            cardVis.transform.SetParent(keyObj.transform, false);
            cardVis.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            cardVis.transform.localRotation = Quaternion.Euler(14f, 0f, 10f);
            GameObject cardBody = MakeBox("CardPlate", cardVis.transform, Vector3.zero, new Vector3(1.15f, 0.72f, 0.12f), new Color(1f, 0.84f, 0.14f));
            DestroyCollider(cardBody);
            cardBody.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.14f), 0.65f, 0.45f, true);
            GameObject stripe = MakeBox("MagStripe", cardVis.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.17f, 0.16f, 0.14f), new Color(0.12f, 0.14f, 0.20f));
            DestroyCollider(stripe);
            GameObject chip = MakeBox("Chip", cardVis.transform, new Vector3(-0.28f, -0.10f, 0f), new Vector3(0.24f, 0.20f, 0.15f), new Color(0.22f, 0.92f, 1f));
            DestroyCollider(chip);

            KeycardPickup pickup = keyObj.AddComponent<KeycardPickup>();
            pickup.Configure(mainGate, zSpec.sideWingName, cardVis.transform);

            // Attach crisp dark-backed overhead LOCKED! signboard to the Main Gate
            if (mainGate != null)
            {
                string hint = zSpec.sideWingOnRight
                    ? $"KEYCARD IN EAST WING ->"
                    : $"<- KEYCARD IN WEST WING";
                TextMesh gateTm = BuildCrispWorldSignboard(mainGate.transform, "KeycardGateSign", new Vector3(0f, 2.75f, -0.55f),
                    Quaternion.Euler(54f, 0f, 0f), "LOCKED!\n" + hint, new Color(1f, 0.92f, 0.30f), new Color(0.95f, 0.24f, 0.24f), 5.6f, 1.35f);
                mainGate.ConfigureKeycardRequirement(hint, gateTm);
            }
        }

        /// <summary>Creates a razor-sharp high-res 3D signboard (dark navy backing + colored trim + crisp high-DPI text).</summary>
        private static TextMesh BuildCrispWorldSignboard(Transform parent, string name, Vector3 localPos, Quaternion localRot,
            string text, Color textColor, Color borderColor, float width, float height)
        {
            GameObject board = new GameObject(name);
            board.transform.SetParent(parent, false);
            board.transform.localPosition = localPos;
            board.transform.localRotation = localRot;

            // Outer bright trim frame
            GameObject rim = MakeBox("SignRim", board.transform, Vector3.zero, new Vector3(width + 0.16f, height + 0.16f, 0.06f), borderColor);
            DestroyCollider(rim);
            rim.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Deep dark navy backing plate for 100% contrast
            GameObject back = MakeBox("SignBack", board.transform, new Vector3(0f, 0f, -0.02f), new Vector3(width, height, 0.06f), new Color(0.05f, 0.08f, 0.15f));
            DestroyCollider(back);
            back.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject txtObj = new GameObject("SignText");
            txtObj.transform.SetParent(board.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.07f);
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.font = UILabel.GameFont;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.058f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = textColor;
            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        private EnemyController SpawnEnemyByCode(Transform parent, string name, int code, Vector3 pos, LevelDefinitionSO def)
        {
            EnemyDataSO d = code == 2 ? armoredBouncerData : (code == 1 ? fastKnifeThugData : basicThugData);
            CharacterArchetype arch = code == 2 ? CharacterArchetype.ArmoredBouncer
                : (code == 1 ? CharacterArchetype.FastKnifeThug : CharacterArchetype.StreetThug);
            float scale = code == 2 ? 1.15f : (code == 1 ? 0.96f : 1.02f);
            return SpawnEnemy(parent, name, d, pos, false, scale, def.enemyHpMultiplier, def.enemyDamageMultiplier, code == 1, arch);
        }

        private void PopulateZoneStaticEnemiesAndLoot(Transform entities, LevelDefinitionSO def, int zoneIdx,
            ZoneSpec zSpec, float zStart, float zEnd, RoomZoneGate gate)
        {
            for (int i = 0; i < zSpec.staticEnemyCount; i++)
            {
                float zPos = zoneIdx == 0
                    ? (13.0f + i * 2.4f) // Safe spawn guarantee!
                    : Mathf.Lerp(zStart + 5.5f, zEnd - 3.5f, (i + 0.5f) / Mathf.Max(1, zSpec.staticEnemyCount));

                float xPos = zSpec.centerX + ((i % 2 == 0) ? -1.6f : 1.6f);
                int code = 0;
                if (def.levelNumber >= 2 && i % 2 == 1) code = 1;
                if (def.levelNumber >= 3 && i == zSpec.staticEnemyCount - 1) code = 2;

                EnemyController ec = SpawnEnemyByCode(entities, $"Z{zoneIdx + 1}_Lookout_{i + 1}", code, new Vector3(xPos, 0f, zPos), def);
                if (gate != null) gate.RegisterEnemy(ec);
            }

            LootPickup.SpawnRuntimeCash(new Vector3(zSpec.centerX, 0.45f, zoneIdx == 0 ? 7.5f : zStart + 4.2f), 6 + def.levelNumber * 2);

            // Spawn exciting rotating 3D World Powerups across rooms so gameplay stays dynamic!
            float pX = zSpec.centerX + ((zoneIdx % 2 == 0) ? 2.1f : -2.1f);
            float pZ = zoneIdx == 0 ? 11.2f : Mathf.Lerp(zStart, zEnd, 0.52f);
            PowerupType[] cycle = new PowerupType[]
            {
                PowerupType.RageFury,
                PowerupType.SpeedOverdrive,
                PowerupType.ShockwaveNova,
                PowerupType.MedkitShield
            };
            if (zoneIdx == 0 || zoneIdx % 2 == 0 || zSpec.hasWaveBuilding)
            {
                PowerupType chosen = cycle[(zoneIdx + def.levelNumber - 1) % cycle.Length];
                PowerupPickup.SpawnInWorld(entities, new Vector3(pX, 0f, pZ), chosen);
            }

            // Place Cornerman's Sponge heal + shield every 2 zones on long chapters!
            if (zoneIdx > 0 && zoneIdx % 2 == 1)
            {
                SpawnCornermansSponge(entities, new Vector3(zSpec.centerX - 2.2f, 0.55f, (zStart + zEnd) * 0.5f - 2.5f));
            }
        }

        // ====================================================================
        // WORLD PREFAB HELPERS (WHITE OVAL CHECKPOINTS, GATES, BARRELS)
        // ====================================================================
        private static RoomZoneGate BuildRoomZoneGate(Transform parent, string name, Vector3 pos, float width,
            Color barColor, string unlockMsg, int bonusCash, GameObject fogRoot, CheckpointPad cp)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Transform barsRoot = new GameObject("Bars").transform;
            barsRoot.SetParent(go.transform, false);

            Renderer[] rends = new Renderer[5];
            GameObject beam = MakeBox("TopBeam", barsRoot, new Vector3(0f, 2.1f, 0f), new Vector3(width - 0.3f, 0.30f, 0.32f), barColor);
            DestroyCollider(beam);
            rends[0] = beam.GetComponent<Renderer>();

            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(-width * 0.36f, width * 0.36f, i / 3f);
                GameObject bar = MakeBox("Bar_" + i, barsRoot, new Vector3(x, 1.05f, 0f), new Vector3(0.22f, 2.1f, 0.22f), barColor);
                DestroyCollider(bar);
                rends[i + 1] = bar.GetComponent<Renderer>();
            }

            BoxCollider blockCol = go.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 1.1f, 0f);
            blockCol.size = new Vector3(width, 2.2f, 0.5f);

            RoomZoneGate gate = go.AddComponent<RoomZoneGate>();
            gate.Configure(unlockMsg, bonusCash, barsRoot, rends, blockCol, fogRoot, cp);
            return gate;
        }

        private static GameObject BuildFogShroud(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            // Build 5 sequential horizontal curtain slats (South -> North) so RoomZoneGate can
            // sweep/roll them open smoothly in a cascading ripple wave when a new zone unlocks!
            GameObject fogRoot = new GameObject(name);
            fogRoot.transform.SetParent(parent, false);
            fogRoot.transform.position = pos;

            const int slatCount = 5;
            float slatLen = scale.z / slatCount;
            Color fogA = new Color(0.10f, 0.12f, 0.18f);
            Color fogB = new Color(0.13f, 0.16f, 0.24f);

            for (int i = 0; i < slatCount; i++)
            {
                float localZ = -scale.z * 0.5f + slatLen * (i + 0.5f);
                GameObject slat = MakeBox($"FogSlat_{i}", fogRoot.transform,
                    new Vector3(0f, 0f, localZ),
                    new Vector3(scale.x, scale.y, slatLen + 0.08f),
                    i % 2 == 0 ? fogA : fogB);
                DestroyCollider(slat);
                Renderer r = slat.GetComponent<Renderer>();
                if (r != null)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }

            // Glowing South leading edge trim strip on the Fog Curtain
            GameObject edge = MakeBox("FogLeadEdge", fogRoot.transform,
                new Vector3(0f, 0.04f, -scale.z * 0.5f + 0.15f),
                new Vector3(scale.x, scale.y + 0.08f, 0.24f),
                new Color(1f, 0.78f, 0.18f));
            DestroyCollider(edge);
            Renderer edgeR = edge.GetComponent<Renderer>();
            if (edgeR != null)
            {
                edgeR.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.78f, 0.18f), 0.5f, 0f, true);
                edgeR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            BuildCrispWorldSignboard(fogRoot.transform, "FogUnlockSign", new Vector3(0f, 0.36f, -scale.z * 0.12f),
                Quaternion.Euler(63f, 0f, 0f), "CLEAR ROOM TO UNLOCK", Color.white, new Color(1f, 0.78f, 0.16f), 5.6f, 0.95f);
            return fogRoot;
        }

        private static CheckpointPad BuildCheckpointPad(Transform parent, Vector3 pos, bool startReady)
        {
            // Clean labeled rectangular Checkpoint Floor Strip (crystal-clear purpose, never a mystery blue circle!)
            GameObject cpRoot = new GameObject("CheckpointPad");
            cpRoot.transform.SetParent(parent, false);
            cpRoot.transform.position = pos;

            GameObject frame = MakeBox("PadFrame", cpRoot.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.8f, 0.04f, 1.45f), new Color(0.12f, 0.16f, 0.24f));
            DestroyCollider(frame);
            GameObject strip = MakeBox("PadGlow", cpRoot.transform, new Vector3(0f, 0.045f, 0f), new Vector3(2.55f, 0.03f, 1.20f), new Color(0.22f, 0.84f, 1f));
            DestroyCollider(strip);

            GameObject lblObj = new GameObject("CheckpointLabel");
            lblObj.transform.SetParent(cpRoot.transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            lblObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            TextMesh tm = lblObj.AddComponent<TextMesh>();
            tm.font = UILabel.GameFont;
            tm.text = "CHECKPOINT";
            tm.fontSize = 48;
            tm.characterSize = 0.062f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = Color.white;
            MeshRenderer mr = lblObj.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;

            SphereCollider trig = cpRoot.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.45f;

            CheckpointPad cp = cpRoot.AddComponent<CheckpointPad>();
            cp.Configure(strip.GetComponent<Renderer>(), startReady);
            return cp;
        }

        private static void BuildExplosiveBarrel(Transform parent, Vector3 pos)
        {
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "ExplosiveOilBarrel";
            barrel.transform.SetParent(parent, false);
            barrel.transform.position = pos + Vector3.up * 0.72f;
            barrel.transform.localScale = new Vector3(0.92f, 0.72f, 0.92f);
            SetColor(barrel, new Color(0.92f, 0.18f, 0.16f));

            GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stripe.name = "HazardBand";
            stripe.transform.SetParent(barrel.transform, false);
            stripe.transform.localScale = new Vector3(1.05f, 0.28f, 1.05f);
            DestroyCollider(stripe);
            SetColor(stripe, new Color(1f, 0.86f, 0.14f));

            barrel.AddComponent<ExplosiveBarrel>();
        }

        private static ExitGate BuildExitGate(Transform parent, Vector3 pos, string bossName)
        {
            GameObject gateRoot = new GameObject("ExitGate_NorthGoal");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;

            MakeBox("GatePillar_Left", gateRoot.transform, new Vector3(-3.0f, 1.5f, 0f), new Vector3(0.65f, 3f, 0.8f), new Color(0.28f, 0.30f, 0.36f));
            MakeBox("GatePillar_Right", gateRoot.transform, new Vector3(3.0f, 1.5f, 0f), new Vector3(0.65f, 3f, 0.8f), new Color(0.28f, 0.30f, 0.36f));

            GameObject strip = MakeBox("GateFloorStrip", gateRoot.transform, new Vector3(0f, 0.03f, -0.5f), new Vector3(5.6f, 0.05f, 1.0f), new Color(0.92f, 0.22f, 0.22f));
            DestroyCollider(strip);

            Transform barsRoot = new GameObject("SlidingBars").transform;
            barsRoot.SetParent(gateRoot.transform, false);

            Renderer[] rends = new Renderer[6];
            rends[0] = strip.GetComponent<Renderer>();

            GameObject topBeam = MakeBox("GateTopBeam", barsRoot, new Vector3(0f, 2.2f, 0f), new Vector3(5.6f, 0.35f, 0.35f), new Color(0.92f, 0.22f, 0.22f));
            DestroyCollider(topBeam);
            rends[1] = topBeam.GetComponent<Renderer>();

            for (int i = 0; i < 4; i++)
            {
                float x = -2.0f + i * 1.33f;
                GameObject bar = MakeBox("GateBar_" + i, barsRoot, new Vector3(x, 1.1f, 0f), new Vector3(0.24f, 2.2f, 0.24f), new Color(0.92f, 0.22f, 0.22f));
                DestroyCollider(bar);
                rends[i + 2] = bar.GetComponent<Renderer>();
            }

            BoxCollider blockCol = gateRoot.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 1.2f, 0f);
            blockCol.size = new Vector3(5.6f, 2.4f, 0.5f);

            GameObject trigObj = new GameObject("ExitTrigger");
            trigObj.transform.SetParent(gateRoot.transform, false);
            BoxCollider trigCol = trigObj.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 1.0f, -0.5f);
            trigCol.size = new Vector3(5.4f, 2.0f, 1.8f);

            ExitGate gate = trigObj.AddComponent<ExitGate>();
            SetPrivateField(gate, "gateBarVisual", barsRoot);
            SetPrivateField(gate, "gateRenderers", rends);
            SetPrivateField(gate, "blockingCollider", blockCol);

            BuildCrispWorldSignboard(gateRoot.transform, "ExitGateSign", new Vector3(0f, 3.15f, -0.35f),
                Quaternion.Euler(50f, 0f, 0f), $"EXIT\nBEAT {bossName.ToUpper()}", new Color(1f, 0.92f, 0.30f), new Color(0.20f, 0.92f, 0.48f), 5.2f, 1.25f);
            return gate;
        }

        // ====================================================================
        // ARTICULATED 3D HUMANOID PLAYER & ENEMY BUILDERS
        // ====================================================================
        private PlayerHealth BuildPlayer(Transform parent, Vector3 spawnPos,
            out PlayerMovement movement, out PlayerCombat combat, out PlayerInputReader inputReader)
        {
            GameObject player = new GameObject("Player_IronKnuckle");
            player.transform.SetParent(parent, false);
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity;

            CapsuleCollider cap = player.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.0f, 0f);
            cap.height = 2.0f;
            cap.radius = 0.45f;

            Rigidbody rb = player.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

            CharacterAnimatorRig rig = CharacterAnimatorRig.BuildHumanoidOn(player, CharacterArchetype.PlayerBoxer, new Color(0.16f, 0.62f, 0.96f), 1.08f);

            GameObject trailObj = new GameObject("PunchSwingTrail");
            trailObj.transform.SetParent(rig.rightHandSocket, false);
            TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.05f;
            Shader trailShader = StylizedArtFactory.SpriteShader;
            if (trailShader != null) trail.material = new Material(trailShader);
            trail.emitting = false;

            PlayerHealth health = player.AddComponent<PlayerHealth>();
            inputReader = player.AddComponent<PlayerInputReader>();
            combat = player.AddComponent<PlayerCombat>();
            movement = player.AddComponent<PlayerMovement>();

            SetPrivateField(health, "stats", playerStats);
            SetPrivateField(health, "animatorRig", rig);
            SetPrivateField(health, "shieldVisual", rig.shieldVisual);
            SendPrivateMethod(health, "Awake");

            SetPrivateField(combat, "stats", playerStats);
            SetPrivateField(combat, "health", health);
            SetPrivateField(combat, "animatorRig", rig);
            SetPrivateField(combat, "visualRoot", rig.visualRoot);
            SetPrivateField(combat, "leftGlove", rig.leftHandSocket);
            SetPrivateField(combat, "rightGlove", rig.rightHandSocket);
            SetPrivateField(combat, "headbandRenderer", rig.headbandRenderer);
            SetPrivateField(combat, "leftGloveRenderer", rig.leftGloveRenderer);
            SetPrivateField(combat, "rightGloveRenderer", rig.rightGloveRenderer);
            SetPrivateField(combat, "punchTrail", trail);
            SetPrivateField(combat, "evolutionTier2Visual", rig.evolutionTier2Visual);
            SetPrivateField(combat, "evolutionTier3Aura", rig.evolutionTier3Aura);
            SendPrivateMethod(combat, "Awake");

            SetPrivateField(movement, "stats", playerStats);
            SetPrivateField(movement, "input", inputReader);
            SetPrivateField(movement, "combat", combat);
            SetPrivateField(movement, "health", health);
            SendPrivateMethod(movement, "Awake");

            SetPrivateField(inputReader, "combat", combat);
            return health;
        }

        private static void SetupPortraitCamera(Transform playerTarget, Color bgColor)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            Vector3 offset = new Vector3(0f, 18.2f, -8.8f);
            cam.fieldOfView = 52f;
            cam.transform.position = playerTarget.position + offset;
            cam.transform.rotation = Quaternion.Euler(63f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.enabled = true;
            SetPrivateField(follow, "target", playerTarget);
            SetPrivateField(follow, "offset", offset);
        }

        private EnemyController SpawnEnemy(Transform parent, string name, EnemyDataSO data, Vector3 pos, bool isBoss, float scale,
            float hpMult, float dmgMult, bool fastDash, CharacterArchetype archetype)
        {
            GameObject enemyObj = new GameObject(name);
            enemyObj.transform.SetParent(parent, false);
            enemyObj.transform.position = pos;
            enemyObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            CapsuleCollider cap = enemyObj.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.0f * scale, 0f);
            cap.height = 2.0f * scale;
            cap.radius = 0.45f * scale;

            Rigidbody rb = enemyObj.AddComponent<Rigidbody>();
            rb.mass = isBoss ? 180f : (data.startsArmored ? 110f : 65f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;

            // Vibrant Walkers-Attack-style character jacket color!
            Color outfitCol = archetype == CharacterArchetype.StreetThug
                ? new Color(0.92f, 0.44f, 0.16f) // Bright orange/street jacket pops against light floors!
                : (archetype == CharacterArchetype.FastKnifeThug
                    ? new Color(0.84f, 0.22f, 0.62f) // Vivid punk magenta
                    : (archetype == CharacterArchetype.ArmoredBouncer
                        ? new Color(0.24f, 0.36f, 0.62f) // Navy riot armor
                        : data.bodyColor));

            CharacterAnimatorRig rig = CharacterAnimatorRig.BuildHumanoidOn(enemyObj, archetype, outfitCol, scale);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TelegraphDangerRing";
            ring.transform.SetParent(enemyObj.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(2.2f, 0.02f, 2.2f);
            DestroyCollider(ring);
            Renderer ringRend = ring.GetComponent<Renderer>();
            ringRend.material = new Material(StylizedArtFactory.LitShader);
            ringRend.material.color = new Color(1f, 0.15f, 0.15f, 0.65f);

            GameObject zzz = BuildWorldLabel(enemyObj.transform, new Vector3(0f, 2.35f * scale, 0f), "Zzz", new Color(0.35f, 0.85f, 1f), 0.10f);

            GameObject hpRoot = new GameObject("FloatingHpBar");
            hpRoot.transform.SetParent(enemyObj.transform, false);
            hpRoot.transform.localPosition = new Vector3(0f, 2.15f * scale, 0f);
            GameObject hpBg = MakeBox("HpBg", hpRoot.transform, Vector3.zero, new Vector3(1.15f * scale, 0.14f, 0.05f), new Color(0.14f, 0.14f, 0.18f));
            DestroyCollider(hpBg);

            GameObject hpFillPivot = new GameObject("HpFillWrapper");
            hpFillPivot.transform.SetParent(hpRoot.transform, false);
            hpFillPivot.transform.localScale = new Vector3(1.08f * scale, 0.10f, 0.07f);
            GameObject hpFill = MakeBox("HpFill", hpFillPivot.transform, Vector3.zero, Vector3.one, isBoss ? new Color(1f, 0.22f, 0.20f) : new Color(0.96f, 0.30f, 0.22f));
            DestroyCollider(hpFill);

            EnemyController ec = enemyObj.AddComponent<EnemyController>();
            SetPrivateField(ec, "data", data);
            SetPrivateField(ec, "isBoss", isBoss);
            SetPrivateField(ec, "visualRoot", rig.visualRoot);
            SetPrivateField(ec, "animatorRig", rig);
            SetPrivateField(ec, "armorShieldVisual", rig.armorShieldVisual);
            SetPrivateField(ec, "telegraphRing", ring.transform);
            SetPrivateField(ec, "telegraphRingRenderer", ringRend);
            SetPrivateField(ec, "sleepIndicator", zzz);
            SetPrivateField(ec, "hpBarFill", hpFill.transform);
            SetPrivateField(ec, "hpBarRoot", hpRoot);

            SendPrivateMethod(ec, "Awake");
            ec.ApplyDifficultyScaling(hpMult, dmgMult, fastDash);
            return ec;
        }

        private static void SpawnCornermansSponge(Transform parent, Vector3 pos)
        {
            GameObject sponge = new GameObject("CornermansSponge_HealPickup");
            sponge.transform.SetParent(parent, false);
            sponge.transform.position = pos;

            GameObject hBar = MakeBox("CrossH", sponge.transform, Vector3.zero, new Vector3(0.85f, 0.28f, 0.28f), new Color(0.18f, 0.85f, 1f));
            GameObject vBar = MakeBox("CrossV", sponge.transform, Vector3.zero, new Vector3(0.28f, 0.28f, 0.85f), new Color(0.18f, 0.85f, 1f));
            DestroyCollider(hBar);
            DestroyCollider(vBar);

            SphereCollider sc = sponge.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.75f;

            LootPickup lp = sponge.AddComponent<LootPickup>();
            SetPrivateField(lp, "lootType", LootType.CornermansSponge);
            SetPrivateField(lp, "healPercent", 0.25f);
            SetPrivateField(lp, "grantOneHitShield", true);

            BuildWorldLabel(sponge.transform, new Vector3(0f, 0.78f, 0f), "HEAL + SHIELD", new Color(0.2f, 0.92f, 1f), 0.08f);
        }

        public void EnsureDefaultDataAssets()
        {
            if (playerStats == null) playerStats = ScriptableObject.CreateInstance<PlayerStatsSO>();

            if (basicThugData == null)
            {
                basicThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                basicThugData.displayName = "Street Thug";
                basicThugData.maxHealth = 60f;
                basicThugData.wakeRadius = 7.4f;
                basicThugData.moveSpeed = 3.9f;
                basicThugData.windUpTime = 0.62f;
                basicThugData.attackDamage = 15f;
                basicThugData.cashDropCount = 1;
                basicThugData.cashValue = 4;
                basicThugData.bodyColor = new Color(0.92f, 0.44f, 0.16f);
            }

            if (fastKnifeThugData == null)
            {
                fastKnifeThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                fastKnifeThugData.displayName = "Knife Thug";
                fastKnifeThugData.maxHealth = 48f;
                fastKnifeThugData.wakeRadius = 7.6f;
                fastKnifeThugData.moveSpeed = 5.0f;
                fastKnifeThugData.windUpTime = 0.44f;
                fastKnifeThugData.attackDamage = 18f;
                fastKnifeThugData.cashDropCount = 1;
                fastKnifeThugData.cashValue = 6;
                fastKnifeThugData.bodyColor = new Color(0.84f, 0.22f, 0.62f);
            }

            if (armoredBouncerData == null)
            {
                armoredBouncerData = ScriptableObject.CreateInstance<EnemyDataSO>();
                armoredBouncerData.displayName = "Armored Bouncer";
                armoredBouncerData.maxHealth = 105f;
                armoredBouncerData.startsArmored = true;
                armoredBouncerData.armoredDamageMultiplier = 0.05f;
                armoredBouncerData.wakeRadius = 7.6f;
                armoredBouncerData.moveSpeed = 2.9f;
                armoredBouncerData.attackDamage = 22f;
                armoredBouncerData.cashDropCount = 2;
                armoredBouncerData.cashValue = 5;
                armoredBouncerData.bodyColor = new Color(0.24f, 0.36f, 0.62f);
            }

            if (bossKnucklesData == null)
            {
                bossKnucklesData = ScriptableObject.CreateInstance<BossDataSO>();
                bossKnucklesData.displayName = "Knuckles";
                bossKnucklesData.maxHealth = 300f;
                bossKnucklesData.armoredDamageMultiplier = 0.05f;
                bossKnucklesData.wakeRadius = 8.4f;
                bossKnucklesData.moveSpeed = 3.4f;
                bossKnucklesData.attackDamage = 24f;
                bossKnucklesData.cashDropCount = 3;
                bossKnucklesData.cashValue = 7;
                bossKnucklesData.bodyColor = new Color(0.86f, 0.18f, 0.22f);
            }

            if (heavyGlovesUpgrade == null)
            {
                heavyGlovesUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                heavyGlovesUpgrade.title = "Heavy Gloves";
                heavyGlovesUpgrade.description = "+25% Punch Power across Jab, Hook, and Uppercut.";
                heavyGlovesUpgrade.type = UpgradeType.HeavyGloves;
                heavyGlovesUpgrade.color = new Color(0.92f, 0.26f, 0.22f);
            }

            if (adrenalineRushUpgrade == null)
            {
                adrenalineRushUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                adrenalineRushUpgrade.title = "Adrenaline Rush";
                adrenalineRushUpgrade.description = "+25% Auto-Punch Speed & +15% Footwork Speed.";
                adrenalineRushUpgrade.type = UpgradeType.AdrenalineRush;
                adrenalineRushUpgrade.color = new Color(0.95f, 0.62f, 0.12f);
            }

            if (ironChinUpgrade == null)
            {
                ironChinUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                ironChinUpgrade.title = "Iron Chin";
                ironChinUpgrade.description = "+35 Max Health and immediately restore +35 HP.";
                ironChinUpgrade.type = UpgradeType.IronChin;
                ironChinUpgrade.color = new Color(0.2f, 0.78f, 0.38f);
            }

            if (vampireKnucklesUpgrade == null)
            {
                vampireKnucklesUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                vampireKnucklesUpgrade.title = "Vampire Knuckles";
                vampireKnucklesUpgrade.description = "Life-Steal: Heal +12 HP on every single enemy KO!";
                vampireKnucklesUpgrade.type = UpgradeType.VampireKnuckles;
                vampireKnucklesUpgrade.color = new Color(0.88f, 0.16f, 0.42f);
            }

            if (thunderFistsUpgrade == null)
            {
                thunderFistsUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                thunderFistsUpgrade.title = "Thunder Fists";
                thunderFistsUpgrade.description = "Every 4th punch blasts an Electric AoE Shockwave!";
                thunderFistsUpgrade.type = UpgradeType.ThunderFists;
                thunderFistsUpgrade.color = new Color(0.16f, 0.76f, 0.98f);
            }

            if (critKnucklesUpgrade == null)
            {
                critKnucklesUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                critKnucklesUpgrade.title = "Crit Knuckles";
                critKnucklesUpgrade.description = "+22% Critical Hit Chance for devastating 2x Gold KOs!";
                critKnucklesUpgrade.type = UpgradeType.CritKnuckles;
                critKnucklesUpgrade.color = new Color(0.98f, 0.74f, 0.12f);
            }

            if (cashSurgeUpgrade == null)
            {
                cashSurgeUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                cashSurgeUpgrade.title = "Cash Surge";
                cashSurgeUpgrade.description = "+30% Bonus Cash from all drops & room clears this run!";
                cashSurgeUpgrade.type = UpgradeType.CashSurge;
                cashSurgeUpgrade.color = new Color(0.22f, 0.86f, 0.52f);
            }

            if (metaUpgrades == null || metaUpgrades.Length < 6)
            {
                metaUpgrades = new MetaUpgradeSO[6];
                metaUpgrades[0] = MakeMetaUpgrade("punch_power", "Punch Power (Gloves)", "Permanent +20% damage & evolves Gloves at Lv 2 & Lv 4!", MetaUpgradeType.PunchPower, 50, 1.5f, 0.20f, "%", true, new Color(0.95f, 0.3f, 0.22f));
                metaUpgrades[1] = MakeMetaUpgrade("max_health", "Iron Chin (Max HP)", "Permanent +25 Max Health to survive tough turf bosses.", MetaUpgradeType.MaxHealth, 50, 1.5f, 25f, " HP", false, new Color(0.2f, 0.82f, 0.42f));
                metaUpgrades[2] = MakeMetaUpgrade("move_speed", "Footwork (Move Speed)", "Permanent +8% movement speed to dodge boss slams.", MetaUpgradeType.MoveSpeed, 60, 1.5f, 0.08f, "%", true, new Color(0.2f, 0.75f, 0.96f));
                metaUpgrades[3] = MakeMetaUpgrade("cash_magnet", "Debt Magnet (Cash +)", "Permanent +20% Cash earned & wider loot magnet pull.", MetaUpgradeType.CashMagnet, 75, 1.5f, 0.20f, "%", true, new Color(0.96f, 0.78f, 0.15f));
                metaUpgrades[4] = MakeMetaUpgrade("crit_mastery", "Knockout Crit (2x)", "Permanent +6% Critical Hit chance for explosive 2x Gold KOs!", MetaUpgradeType.CritMastery, 70, 1.5f, 0.06f, "%", true, new Color(1f, 0.74f, 0.14f));
                metaUpgrades[5] = MakeMetaUpgrade("life_steal", "Vampire Knuckles", "Permanent +5 HP Life-Steal healed on every single enemy KO!", MetaUpgradeType.LifeSteal, 80, 1.5f, 5f, " HP/KO", false, new Color(0.92f, 0.20f, 0.48f));
            }

            if (levelDefinitions == null || levelDefinitions.Length < 5)
            {
                levelDefinitions = new LevelDefinitionSO[5];
                levelDefinitions[0] = MakeLevelDef(1, "Back Alley", "Knuckles", "TUTORIAL: Clear the LOAN OFFICE Door Waves -> Unlock the Loading Dock -> Beat Knuckles!", LevelTheme.BackAlley,
                    1.00f, 1.00f, 25, 0, 90f, 0.70f, 3,
                    new Color(0.92f, 0.76f, 0.68f), new Color(0.84f, 0.86f, 0.89f), new Color(0.95f, 0.85f, 0.56f), new Color(0.18f, 0.72f, 0.28f), new Color(0.2f, 0.85f, 1f));
                levelDefinitions[1] = MakeLevelDef(2, "Underground Gym", "Twin Blades", "5-ZONE TURF: Fast Knife Thugs & 3 Wave Doors! Upgrade Gloves & HP in Fight Shop!", LevelTheme.UndergroundGym,
                    1.55f, 1.35f, 45, 1, 180f, 0.60f, 5,
                    new Color(0.88f, 0.78f, 0.66f), new Color(0.76f, 0.86f, 0.94f), new Color(0.88f, 0.56f, 0.42f), new Color(0.86f, 0.22f, 0.22f), new Color(1f, 0.52f, 0.14f));
                levelDefinitions[2] = MakeLevelDef(3, "Parking Garage", "Bulldozer", "5-ZONE TURF: Heavy Armored Bouncers & Oil Barrels! Brass Gloves (Lv 2+) strongly recommended!", LevelTheme.ParkingGarage,
                    2.15f, 1.65f, 75, 2, 210f, 0.55f, 6,
                    new Color(0.82f, 0.84f, 0.86f), new Color(0.72f, 0.74f, 0.78f), new Color(0.94f, 0.80f, 0.36f), new Color(0.20f, 0.48f, 0.96f), new Color(1f, 0.82f, 0.15f));
                levelDefinitions[3] = MakeLevelDef(4, "Nightclub VIP Hall", "The Twin Enforcers", "6-ZONE GAUNTLET: 4 Wave Doors & Elite Squads! Shop Lv 3+ Power & HP required to survive!", LevelTheme.NightclubVIP,
                    2.90f, 2.05f, 110, 3, 250f, 0.50f, 7,
                    new Color(0.68f, 0.62f, 0.82f), new Color(0.58f, 0.52f, 0.74f), new Color(0.74f, 0.42f, 0.78f), new Color(0.82f, 0.22f, 0.52f), new Color(0.92f, 0.24f, 0.88f));
                levelDefinitions[4] = MakeLevelDef(5, "Loan Shark Penthouse", "Chairman Kang", "7-ZONE FINALE: Kang's Elite Guard & 4 Barracks Doors! Evolve to Champion Gold (Lv 4+)!", LevelTheme.LoanSharkPenthouse,
                    3.80f, 2.50f, 160, 4, 300f, 0.45f, 8,
                    new Color(0.94f, 0.91f, 0.84f), new Color(0.85f, 0.81f, 0.72f), new Color(0.88f, 0.76f, 0.48f), new Color(0.78f, 0.18f, 0.22f), new Color(1f, 0.85f, 0.25f));
            }
        }

        private static MetaUpgradeSO MakeMetaUpgrade(string id, string name, string desc, MetaUpgradeType type, int baseCost, float growth, float val, string suffix, bool pct, Color col)
        {
            MetaUpgradeSO u = ScriptableObject.CreateInstance<MetaUpgradeSO>();
            u.upgradeId = id; u.upgradeName = name; u.description = desc; u.type = type;
            u.baseCost = baseCost; u.costGrowth = growth; u.valuePerLevel = val;
            u.valueSuffix = suffix; u.displayAsPercent = pct; u.accentColor = col;
            return u;
        }

        private static LevelDefinitionSO MakeLevelDef(int num, string name, string boss, string sub, LevelTheme theme,
            float hpMult, float dmgMult, int bonusCash, int recPower, float tTime, float tHp, int tInt,
            Color floor, Color arena, Color wall, Color prop, Color neon)
        {
            LevelDefinitionSO d = ScriptableObject.CreateInstance<LevelDefinitionSO>();
            d.levelNumber = num; d.chapterName = name; d.bossName = boss; d.subtitle = sub; d.theme = theme;
            d.enemyHpMultiplier = hpMult; d.enemyDamageMultiplier = dmgMult; d.clearBonusCash = bonusCash;
            d.recommendedPowerLevel = recPower; d.targetTimeSeconds = tTime; d.targetHealthPercent = tHp; d.targetInterrupts = tInt;
            d.floorColor = floor; d.arenaFloorColor = arena; d.wallColor = wall; d.propColor = prop; d.accentNeonColor = neon;
            return d;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            SetColor(go, color);
            return go;
        }

        private static GameObject BuildWorldLabel(Transform parent, Vector3 localPos, string text, Color color, float charSize)
        {
            GameObject go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 44;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            return go;
        }

        private static void SetColor(GameObject go, Color c)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(c, 0.28f);
        }

        private static void DestroyCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
        }

        public static void SetPrivateField(object target, string fieldName, object value)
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

        private static void SendPrivateMethod(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (mi != null) mi.Invoke(target, null);
        }
    }
}
