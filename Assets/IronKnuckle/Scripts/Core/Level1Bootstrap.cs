#pragma warning disable CS0649
using System.Reflection;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Lean persistent Game Bootstrap & Chapter Dispatcher.
    /// Delegates data initialization to GameDataFactory, Main Menu diorama to MainMenuShowcaseBuilder,
    /// and each chapter's layout, palette, and props to its dedicated script under Scripts/Levels/
    /// (Chapter1_BackAlleyBuilder .. Chapter5_PenthouseBuilder).
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class Level1Bootstrap : MonoBehaviour
    {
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

        [Header("5 Chapter Level Definitions")]
        public LevelDefinitionSO[] levelDefinitions;

        public static Level1Bootstrap PersistentInstance { get; private set; }

        private GameObject persistentRoot;
        private GameObject activeLevelWorld;
        private GameObject mainMenuShowcaseRoot;
        private CharacterAnimatorRig showcaseBoxerRig;
        private MobileUIBuilder.BuiltUI builtUI;
        private GameManager gameManager;

        private static readonly LevelBuilderBase[] ChapterBuilders = new LevelBuilderBase[]
        {
            new Chapter1_BackAlleyBuilder(),
            new Chapter2_UndergroundGymBuilder(),
            new Chapter3_ParkingGarageBuilder(),
            new Chapter4_NightclubVipBuilder(),
            new Chapter5_PenthouseBuilder()
        };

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
            try { StylizedArtFactory.ConfigureStylizedLighting(); }
            catch (System.Exception ex) { Debug.LogWarning("[Level1Bootstrap] Lighting init warning: " + ex.Message); }

            persistentRoot = new GameObject("IronKnuckle_AppSystems");
            DontDestroyOnLoad(persistentRoot);

            if (AudioManager.Instance == null)
            {
                try
                {
                    GameObject audioObj = new GameObject("AudioManager");
                    audioObj.AddComponent<AudioManager>();
                }
                catch (System.Exception ex) { Debug.LogWarning("[Level1Bootstrap] AudioManager init warning: " + ex.Message); }
            }
            if (Object.FindFirstObjectByType<SfxPlayer>() == null)
            {
                try
                {
                    GameObject sfxObj = new GameObject("SfxPlayer");
                    sfxObj.AddComponent<SfxPlayer>();
                }
                catch (System.Exception ex) { Debug.LogWarning("[Level1Bootstrap] SfxPlayer init warning: " + ex.Message); }
            }

            try { mainMenuShowcaseRoot = MainMenuShowcaseBuilder.Build(persistentRoot.transform, out showcaseBoxerRig); }
            catch (System.Exception ex) { Debug.LogWarning("[Level1Bootstrap] Showcase build warning: " + ex.Message); }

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

            SceneLevelMarker marker = Object.FindFirstObjectByType<SceneLevelMarker>();
            int startLevelNum = marker != null ? marker.sceneLevelNumber : 0;
            if (startLevelNum >= 1 && startLevelNum <= 5)
                gameManager.InitializeAlreadyLoadedLevel(startLevelNum);
            else
                gameManager.EnterMainMenu();
        }

        public void ShowMainMenuShowcase(bool visible)
        {
            if (mainMenuShowcaseRoot != null) mainMenuShowcaseRoot.SetActive(visible);
            if (!visible) return;

            StylizedArtFactory.ConfigureChapterLighting(0);
            RefreshShowcaseEvolution();

            Camera cam = Camera.main;
            if (cam != null)
            {
                CameraFollow follow = cam.GetComponent<CameraFollow>();
                if (follow != null) follow.enabled = false;
                cam.fieldOfView = 38f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.11f, 0.14f, 0.23f);
                cam.transform.position = new Vector3(1.95f, 2.75f, -105.8f);
                cam.transform.LookAt(new Vector3(0f, 1.48f, -100f));
            }
        }

        public void RefreshShowcaseEvolution()
        {
            MainMenuShowcaseBuilder.RefreshEvolution(showcaseBoxerRig);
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
            StylizedArtFactory.ConfigureChapterLighting(levelNumber);

            LevelDefinitionSO def = GetLevelDefinition(levelNumber);
            activeLevelWorld = new GameObject($"Level{def.levelNumber}_{def.chapterName}_World");
            Transform root = activeLevelWorld.transform;

            PlayerHealth playerHealth = BuildPlayer(root, Vector3.zero,
                out PlayerMovement playerMove, out PlayerCombat playerCombat, out PlayerInputReader inputReader);
            SetPrivateField(inputReader, "joystick", builtUI.joystick);

            SetupPortraitCamera(playerHealth.transform, new Color(0.10f, 0.13f, 0.20f));

            int idx = Mathf.Clamp(def.levelNumber - 1, 0, ChapterBuilders.Length - 1);
            LevelBuilderBase.BuildContext ctx = new LevelBuilderBase.BuildContext
            {
                playerStats = playerStats,
                basicThugData = basicThugData,
                fastKnifeThugData = fastKnifeThugData,
                armoredBouncerData = armoredBouncerData,
                bossKnucklesData = bossKnucklesData
            };
            ExitGate exitGate = ChapterBuilders[idx].Build(root, def, ctx);

            if (gameManager != null)
            {
                gameManager.BindLevelEntities(def, playerHealth, playerCombat, playerMove, exitGate);
            }
        }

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
            if (trailShader != null) trail.sharedMaterial = StylizedArtFactory.MakeTrailMaterial();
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
            cam.farClipPlane = 85f; // Tight frustum culling for low-end mobile GPUs!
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

        public void EnsureDefaultDataAssets()
        {
            GameDataFactory.EnsureAllData(
                ref playerStats,
                ref basicThugData,
                ref fastKnifeThugData,
                ref armoredBouncerData,
                ref bossKnucklesData,
                ref heavyGlovesUpgrade,
                ref adrenalineRushUpgrade,
                ref ironChinUpgrade,
                ref vampireKnucklesUpgrade,
                ref thunderFistsUpgrade,
                ref critKnucklesUpgrade,
                ref cashSurgeUpgrade,
                ref metaUpgrades,
                ref levelDefinitions);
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

        public static void SendPrivateMethod(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (mi != null) mi.Invoke(target, null);
        }
    }
}
