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
        }

        [Header("Player & Enemy Data Assets")]
        public PlayerStatsSO playerStats;
        public EnemyDataSO basicThugData;
        public EnemyDataSO fastKnifeThugData;
        public EnemyDataSO armoredBouncerData;
        public BossDataSO bossKnucklesData;

        [Header("In-Run Perk Assets (Every 4 Kills)")]
        public UpgradeSO heavyGlovesUpgrade;
        public UpgradeSO adrenalineRushUpgrade;
        public UpgradeSO ironChinUpgrade;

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
                new UpgradeSO[] { heavyGlovesUpgrade, adrenalineRushUpgrade, ironChinUpgrade });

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
        // LIVE 3D MAIN MENU BOXER SHOWCASE DIORAMA
        // ====================================================================
        private void BuildMainMenuShowcaseStage()
        {
            mainMenuShowcaseRoot = new GameObject("MainMenu_3DShowcase");
            mainMenuShowcaseRoot.transform.SetParent(persistentRoot.transform, false);
            mainMenuShowcaseRoot.transform.position = new Vector3(0f, 0f, -100f);
            Transform sRoot = mainMenuShowcaseRoot.transform;

            // Bright stylized gym ring diorama floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ShowcaseFloor";
            floor.transform.SetParent(sRoot, false);
            floor.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(14f, 0.5f, 14f);
            DestroyCollider(floor);
            floor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(
                new Color(0.82f, 0.85f, 0.90f), new Color(0.70f, 0.74f, 0.82f), 14f, 14f, 1.8f);

            // Stylized backdrop walls + props
            StylizedProps.BuildStyledWall("ShowcaseBackWall", sRoot, new Vector3(0f, 1.6f, 4.8f), new Vector3(14f, 3.2f, 0.6f), new Color(0.95f, 0.84f, 0.54f), Color.white);
            StylizedProps.BuildBoxingRingCornerPosts(sRoot, Vector3.zero, 3.6f);
            StylizedProps.BuildPottedPlant(sRoot, new Vector3(-4.2f, 0f, 3.6f));
            StylizedProps.BuildPottedPlant(sRoot, new Vector3(4.2f, 0f, 3.6f));
            StylizedProps.BuildLockers(sRoot, new Vector3(-2.6f, 0f, 3.9f), 0f);
            StylizedProps.BuildPunchingBag(sRoot, new Vector3(2.8f, 0f, 3.2f));
            StylizedProps.BuildWhiteOvalZone("ShowcasePedestal", sRoot, Vector3.zero, 3.2f, 2.6f, new Color(0.32f, 0.94f, 1f));

            // Live 3D Articulated Boxer standing center-stage!
            GameObject heroObj = new GameObject("ShowcaseBoxer");
            heroObj.transform.SetParent(sRoot, false);
            heroObj.transform.localPosition = Vector3.zero;
            heroObj.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
            showcaseBoxerRig = CharacterAnimatorRig.BuildHumanoidOn(heroObj, CharacterArchetype.PlayerBoxer, new Color(0.16f, 0.62f, 0.96f), 1.35f);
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
                // LEVEL 1 (TUTORIAL — SHORT & CRISP ~60-75s): Safe Alley -> Loan Office Wave Building -> Knuckles Boss
                list.Add(new ZoneSpec
                {
                    zoneName = "South Alley Entrance", centerX = 0f, width = 9.0f, length = 20f,
                    hasWaveBuilding = false, staticEnemyCount = 2
                });
                list.Add(new ZoneSpec
                {
                    zoneName = "Loan Office Courtyard", centerX = 4.2f, width = 12.6f, length = 20f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "LOAN OFFICE",
                    staticEnemyCount = 1,
                    doorWaves = new List<int[]> { new int[] { 0, 0 }, new int[] { 0, 2 } }
                });
            }
            else if (levelNumber == 2)
            {
                // LEVEL 2 (LONG 5-ZONE GYM GAUNTLET + BOSS RING — ~2.5-3 MIN!)
                list.Add(new ZoneSpec
                {
                    zoneName = "Gym Reception Hall", centerX = 0f, width = 9.0f, length = 21f,
                    hasWaveBuilding = false, staticEnemyCount = 3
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
                    hasWaveBuilding = false, staticEnemyCount = 4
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
                // LEVEL 3 (LONG 5-ZONE MULTI-DECK PARKING GARAGE + BOSS DECK — ~3 MIN!)
                list.Add(new ZoneSpec
                {
                    zoneName = "Garage Entry Ramp", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3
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
                    hasWaveBuilding = false, staticEnemyCount = 5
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
                // LEVEL 4 (HUGE 6-ZONE NIGHTCLUB VIP GAUNTLET + STAGE BOSS — ~3.5-4 MIN!)
                list.Add(new ZoneSpec
                {
                    zoneName = "Neon Club Foyer", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 4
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
                    hasWaveBuilding = false, staticEnemyCount = 5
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
                // LEVEL 5 (EPIC 7-ZONE PENTHOUSE FINALE + CHAIRMAN KANG — ~4.5-5 MIN!)
                list.Add(new ZoneSpec
                {
                    zoneName = "Penthouse Lobby", centerX = 0f, width = 9.4f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 4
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
                    hasWaveBuilding = false, staticEnemyCount = 5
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
                    hasWaveBuilding = false, staticEnemyCount = 5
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

            // Iconic Walkers-Attack White Glowing Oval Start Pad + Corner Potted Plants!
            StylizedProps.BuildWhiteOvalZone("StartZone_OvalPad", env, Vector3.zero, 3.0f, 2.2f, new Color(0.45f, 1f, 0.55f));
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

                // Cutaway Baseboarded Side Walls
                StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West", env, new Vector3(leftX - 0.25f, wallH * 0.5f, zMid),
                    new Vector3(0.55f, wallH, zSpec.length + 0.3f), roomWallCol, def.trimColor);
                StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East", env, new Vector3(rightX + 0.25f, wallH * 0.5f, zMid),
                    new Vector3(0.55f, wallH, zSpec.length + 0.3f), roomWallCol, def.trimColor);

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
                    gateWidth, new Color(0.95f, 0.26f, 0.24f), unlockMsg, 25 + def.levelNumber * 10, null, null);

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

            // Stylized Boss Arena Decor
            StylizedProps.BuildPottedPlant(env, new Vector3(-5.2f, 0f, bossZEnd - 1.5f));
            StylizedProps.BuildPottedPlant(env, new Vector3(5.2f, 0f, bossZEnd - 1.5f));
            StylizedProps.BuildExitFloorSign(env, new Vector3(3.6f, 0f, bossZEnd - 2.2f));
            if (def.levelNumber == 2) StylizedProps.BuildBoxingRingCornerPosts(env, new Vector3(0f, 0f, bossZMid + 0.5f), 4.4f);
            else if (def.levelNumber == 3) StylizedProps.BuildLowPolyCar(env, new Vector3(-4.4f, 0f, bossZStart + 3.8f), 18f, new Color(0.20f, 0.48f, 0.96f));
            else StylizedProps.BuildOfficeDesk(env, new Vector3(-4.4f, 0f, bossZStart + 2.4f), 20f);

            if (def.levelNumber >= 2)
            {
                BuildExplosiveBarrel(env, new Vector3(-4.3f, 0f, bossZMid + 0.5f));
                BuildExplosiveBarrel(env, new Vector3(4.3f, 0f, bossZMid + 0.5f));
            }

            // Iconic White Oval Boss Arena Ring!
            StylizedProps.BuildWhiteOvalZone("BossArena_OvalRing", env, new Vector3(0f, 0f, bossZMid + 1.0f), 6.2f, 5.2f, new Color(1f, 0.38f, 0.38f));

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
            chapterBossData.cashDropCount = 5 + def.levelNumber * 2;
            chapterBossData.cashValue = 20 + def.levelNumber * 5;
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

        private void PopulateStylizedZoneProps(Transform env, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec, float zStart, float zEnd)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            float leftX = zSpec.centerX - zSpec.width * 0.5f;
            float rightX = zSpec.centerX + zSpec.width * 0.5f;

            // Corner Potted Plants in every room (Walkers Attack signature!)
            StylizedProps.BuildPottedPlant(env, new Vector3(leftX + 1.0f, 0f, zEnd - 1.5f));
            StylizedProps.BuildPottedPlant(env, new Vector3(rightX - 1.0f, 0f, zEnd - 1.5f));

            float coverSideX = zSpec.hasWaveBuilding
                ? (zSpec.buildingOnRight ? leftX + 1.55f : rightX - 1.55f)
                : leftX + 1.45f;

            if (def.levelNumber == 1)
            {
                if (zoneIdx == 0)
                {
                    StylizedProps.BuildOfficeDesk(env, new Vector3(leftX + 1.5f, 0f, zStart + 8.0f), 90f);
                    StylizedProps.BuildLockers(env, new Vector3(rightX - 1.1f, 0f, zStart + 10.5f), -90f);
                }
                else
                {
                    StylizedProps.BuildOfficeDesk(env, new Vector3(coverSideX, 0f, zMid - 2.6f), 90f);
                    StylizedProps.BuildLockers(env, new Vector3(coverSideX - 0.3f, 0f, zMid + 3.2f), 90f);
                }
            }
            else if (def.levelNumber == 2)
            {
                StylizedProps.BuildLockers(env, new Vector3(coverSideX - 0.3f, 0f, zMid - 3.0f), 90f);
                StylizedProps.BuildPunchingBag(env, new Vector3(coverSideX + 0.5f, 0f, zMid + 2.8f));
            }
            else if (def.levelNumber == 3)
            {
                // Iconic Low-Poly Parked Cars in the Parking Garage (like Walkers Attack Screenshot 2!)
                Color carCol = zoneIdx % 2 == 0 ? new Color(0.20f, 0.48f, 0.96f) : new Color(0.92f, 0.26f, 0.24f);
                StylizedProps.BuildLowPolyCar(env, new Vector3(coverSideX + 0.4f, 0f, zMid), 0f, carCol);
            }
            else
            {
                StylizedProps.BuildOfficeDesk(env, new Vector3(coverSideX, 0f, zMid - 2.4f), 90f);
                StylizedProps.BuildPottedPlant(env, new Vector3(coverSideX, 0f, zMid + 3.0f));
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

            GameObject sign = BuildWorldLabel(doorFrame, new Vector3(-sideSign * 0.45f, 3.95f, 0f),
                zSpec.buildingSign, new Color(1f, 0.86f, 0.24f), 0.10f);
            sign.transform.rotation = Quaternion.Euler(35f, 0f, 0f);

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

            LootPickup.SpawnRuntimeCash(new Vector3(zSpec.centerX, 0.45f, zoneIdx == 0 ? 7.5f : zStart + 4.2f), 15 + def.levelNumber * 4);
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
            // Keep parent unscaled (1,1,1) so the world label is NEVER stretched horizontally!
            GameObject fogRoot = new GameObject(name);
            fogRoot.transform.SetParent(parent, false);
            fogRoot.transform.position = pos;

            GameObject slab = MakeBox("FogSlab", fogRoot.transform, Vector3.zero, scale, new Color(0.11f, 0.12f, 0.16f, 0.96f));
            DestroyCollider(slab);
            Renderer r = slab.GetComponent<Renderer>();
            if (r != null)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            GameObject lbl = BuildWorldLabel(fogRoot.transform, new Vector3(0f, 0.25f, 0f), "CLEAR ROOM TO UNLOCK", new Color(1f, 0.92f, 0.45f), 0.11f);
            lbl.transform.rotation = Quaternion.Euler(63f, 0f, 0f);
            return fogRoot;
        }

        private static CheckpointPad BuildCheckpointPad(Transform parent, Vector3 pos, bool startReady)
        {
            GameObject cpObj = StylizedProps.BuildWhiteOvalZone("CheckpointPad", parent, pos, 3.0f, 2.2f, new Color(0.35f, 0.92f, 1f));
            SphereCollider trig = cpObj.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 0.55f;

            CheckpointPad cp = cpObj.AddComponent<CheckpointPad>();
            cp.Configure(cpObj.GetComponent<Renderer>(), startReady);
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

            StylizedProps.BuildWhiteOvalZone("ExitOvalPad", gateRoot.transform, new Vector3(0f, 0f, -1.5f), 3.6f, 2.0f, new Color(0.45f, 1f, 0.55f));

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

            BuildWorldLabel(gateRoot.transform, new Vector3(0f, 3.0f, 0f), $"EXIT (BEAT {bossName.ToUpper()})", new Color(1f, 0.92f, 0.32f), 0.11f);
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
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;

            CharacterAnimatorRig rig = CharacterAnimatorRig.BuildHumanoidOn(player, CharacterArchetype.PlayerBoxer, new Color(0.16f, 0.62f, 0.96f), 1.08f);

            GameObject trailObj = new GameObject("PunchSwingTrail");
            trailObj.transform.SetParent(rig.rightHandSocket, false);
            TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.05f;
            Shader trailShader = Shader.Find("Sprites/Default");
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
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;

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
                basicThugData.maxHealth = 40f;
                basicThugData.wakeRadius = 6.8f;
                basicThugData.moveSpeed = 3.5f;
                basicThugData.attackDamage = 12f;
                basicThugData.cashDropCount = 2;
                basicThugData.cashValue = 15;
                basicThugData.bodyColor = new Color(0.92f, 0.44f, 0.16f);
            }

            if (fastKnifeThugData == null)
            {
                fastKnifeThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                fastKnifeThugData.displayName = "Knife Thug";
                fastKnifeThugData.maxHealth = 32f;
                fastKnifeThugData.wakeRadius = 6.8f;
                fastKnifeThugData.moveSpeed = 4.6f;
                fastKnifeThugData.windUpTime = 0.48f;
                fastKnifeThugData.attackDamage = 15f;
                fastKnifeThugData.cashDropCount = 2;
                fastKnifeThugData.cashValue = 18;
                fastKnifeThugData.bodyColor = new Color(0.84f, 0.22f, 0.62f);
            }

            if (armoredBouncerData == null)
            {
                armoredBouncerData = ScriptableObject.CreateInstance<EnemyDataSO>();
                armoredBouncerData.displayName = "Armored Bouncer";
                armoredBouncerData.maxHealth = 70f;
                armoredBouncerData.startsArmored = true;
                armoredBouncerData.wakeRadius = 6.8f;
                armoredBouncerData.moveSpeed = 2.6f;
                armoredBouncerData.attackDamage = 18f;
                armoredBouncerData.cashDropCount = 3;
                armoredBouncerData.cashValue = 22;
                armoredBouncerData.bodyColor = new Color(0.24f, 0.36f, 0.62f);
            }

            if (bossKnucklesData == null)
            {
                bossKnucklesData = ScriptableObject.CreateInstance<BossDataSO>();
                bossKnucklesData.displayName = "Knuckles";
                bossKnucklesData.maxHealth = 220f;
                bossKnucklesData.wakeRadius = 8.2f;
                bossKnucklesData.moveSpeed = 3.1f;
                bossKnucklesData.attackDamage = 20f;
                bossKnucklesData.cashDropCount = 6;
                bossKnucklesData.cashValue = 25;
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
                ironChinUpgrade.description = "+30 Max Health and immediately restore +30 HP.";
                ironChinUpgrade.type = UpgradeType.IronChin;
                ironChinUpgrade.color = new Color(0.2f, 0.78f, 0.38f);
            }

            if (metaUpgrades == null || metaUpgrades.Length < 4)
            {
                metaUpgrades = new MetaUpgradeSO[4];
                metaUpgrades[0] = MakeMetaUpgrade("punch_power", "Punch Power (Gloves)", "Permanent +20% damage & evolves Gloves at Lv 2 & Lv 4!", MetaUpgradeType.PunchPower, 50, 1.5f, 0.20f, "%", true, new Color(0.95f, 0.3f, 0.22f));
                metaUpgrades[1] = MakeMetaUpgrade("max_health", "Iron Chin (Max HP)", "Permanent +25 Max Health to survive tough turf bosses.", MetaUpgradeType.MaxHealth, 50, 1.5f, 25f, " HP", false, new Color(0.2f, 0.82f, 0.42f));
                metaUpgrades[2] = MakeMetaUpgrade("move_speed", "Footwork (Move Speed)", "Permanent +8% movement speed to dodge boss slams.", MetaUpgradeType.MoveSpeed, 60, 1.5f, 0.08f, "%", true, new Color(0.2f, 0.75f, 0.96f));
                metaUpgrades[3] = MakeMetaUpgrade("cash_magnet", "Debt Magnet (Cash +)", "Permanent +20% Cash earned & wider loot magnet pull.", MetaUpgradeType.CashMagnet, 75, 1.5f, 0.20f, "%", true, new Color(0.96f, 0.78f, 0.15f));
            }

            if (levelDefinitions == null || levelDefinitions.Length < 5)
            {
                levelDefinitions = new LevelDefinitionSO[5];
                levelDefinitions[0] = MakeLevelDef(1, "Back Alley", "Knuckles", "TUTORIAL: Clear the LOAN OFFICE Door Waves -> Unlock the Loading Dock -> Beat Knuckles!", LevelTheme.BackAlley,
                    1.00f, 1.00f, 65, 0, 90f, 0.70f, 3,
                    new Color(0.92f, 0.76f, 0.68f), new Color(0.84f, 0.86f, 0.89f), new Color(0.95f, 0.85f, 0.56f), new Color(0.18f, 0.72f, 0.28f), new Color(0.2f, 0.85f, 1f));
                levelDefinitions[1] = MakeLevelDef(2, "Underground Gym", "Twin Blades", "5-ZONE TURF: Fast Knife Thugs & 3 Wave Doors! Upgrade Gloves & HP in Fight Shop!", LevelTheme.UndergroundGym,
                    1.55f, 1.35f, 120, 1, 180f, 0.60f, 5,
                    new Color(0.88f, 0.78f, 0.66f), new Color(0.76f, 0.86f, 0.94f), new Color(0.88f, 0.56f, 0.42f), new Color(0.86f, 0.22f, 0.22f), new Color(1f, 0.52f, 0.14f));
                levelDefinitions[2] = MakeLevelDef(3, "Parking Garage", "Bulldozer", "5-ZONE TURF: Heavy Armored Bouncers & Oil Barrels! Brass Gloves (Lv 2+) strongly recommended!", LevelTheme.ParkingGarage,
                    2.15f, 1.65f, 190, 2, 210f, 0.55f, 6,
                    new Color(0.82f, 0.84f, 0.86f), new Color(0.72f, 0.74f, 0.78f), new Color(0.94f, 0.80f, 0.36f), new Color(0.20f, 0.48f, 0.96f), new Color(1f, 0.82f, 0.15f));
                levelDefinitions[3] = MakeLevelDef(4, "Nightclub VIP Hall", "The Twin Enforcers", "6-ZONE GAUNTLET: 4 Wave Doors & Elite Squads! Shop Lv 3+ Power & HP required to survive!", LevelTheme.NightclubVIP,
                    2.90f, 2.05f, 280, 3, 250f, 0.50f, 7,
                    new Color(0.68f, 0.62f, 0.82f), new Color(0.58f, 0.52f, 0.74f), new Color(0.74f, 0.42f, 0.78f), new Color(0.82f, 0.22f, 0.52f), new Color(0.92f, 0.24f, 0.88f));
                levelDefinitions[4] = MakeLevelDef(5, "Loan Shark Penthouse", "Chairman Kang", "7-ZONE FINALE: Kang's Elite Guard & 4 Barracks Doors! Evolve to Champion Gold (Lv 4+)!", LevelTheme.LoanSharkPenthouse,
                    3.80f, 2.50f, 450, 4, 300f, 0.45f, 8,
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
