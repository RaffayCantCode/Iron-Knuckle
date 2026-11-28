#pragma warning disable CS0649
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace IronKnuckle
{
    /// <summary>
    /// Builds the complete Level 1 â€” "Back Alley" 3D Greybox Scene matching Figure 2.3
    /// (Start Zone -> Dumpster Chokepoint -> North Loading Dock Boss Arena) if not already
    /// present in the scene, and also exposes an Editor builder so every object and
    /// ScriptableObject is visible and tunable in the Hierarchy and Inspector.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public class Level1Bootstrap : MonoBehaviour
    {
        [Header("Tunable Data Assets (Editable in Inspector)")]
        public PlayerStatsSO playerStats;
        public EnemyDataSO basicThugData;
        public EnemyDataSO armoredBouncerData;
        public BossDataSO bossKnucklesData;
        public UpgradeSO heavyGlovesUpgrade;
        public UpgradeSO adrenalineRushUpgrade;
        public UpgradeSO ironChinUpgrade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureLevelBuilt()
        {
            if (Object.FindFirstObjectByType<GameManager>() != null) return;
            GameObject bootstrapObj = new GameObject("Level1_BackAlley_Bootstrap");
            Level1Bootstrap bootstrap = bootstrapObj.AddComponent<Level1Bootstrap>();
            bootstrap.BuildCompleteLevel();
        }

        private void Awake()
        {
            // Always rebuild a fresh runtime hierarchy in Play mode so all procedural
            // sprites, upgrade modals, and listeners are 100% live and clean.
            GameObject oldRoot = GameObject.Find("Level1_BackAlley_Greybox");
            if (oldRoot != null)
            {
                oldRoot.SetActive(false);
                Destroy(oldRoot);
            }
            BuildCompleteLevel();
        }

        public void EnsureDefaultDataAssets()
        {
            if (playerStats == null)
            {
                playerStats = ScriptableObject.CreateInstance<PlayerStatsSO>();
                playerStats.name = "PlayerStats_Default";
            }

            if (basicThugData == null)
            {
                basicThugData = ScriptableObject.CreateInstance<EnemyDataSO>();
                basicThugData.name = "EnemyData_StreetThug";
                basicThugData.displayName = "Street Thug";
                basicThugData.maxHealth = 40f;
                basicThugData.startsArmored = false;
                basicThugData.wakeRadius = 7.5f;
                basicThugData.alertRadius = 4.2f;
                basicThugData.moveSpeed = 3.5f;
                basicThugData.attackRange = 1.75f;
                basicThugData.hitRadius = 2.2f;
                basicThugData.windUpTime = 0.6f;
                basicThugData.attackDamage = 12f;
                basicThugData.attackCooldown = 1.25f;
                basicThugData.cashDropCount = 2;
                basicThugData.cashValue = 15;
                basicThugData.bodyColor = new Color(0.55f, 0.36f, 0.28f);
            }

            if (armoredBouncerData == null)
            {
                armoredBouncerData = ScriptableObject.CreateInstance<EnemyDataSO>();
                armoredBouncerData.name = "EnemyData_ArmoredBouncer";
                armoredBouncerData.displayName = "Armored Bouncer";
                armoredBouncerData.maxHealth = 70f;
                armoredBouncerData.startsArmored = true;
                armoredBouncerData.armoredDamageMultiplier = 0.2f;
                armoredBouncerData.knockbackMultiplier = 0.7f;
                armoredBouncerData.wakeRadius = 7.5f;
                armoredBouncerData.alertRadius = 4.5f;
                armoredBouncerData.moveSpeed = 2.6f;
                armoredBouncerData.attackRange = 1.85f;
                armoredBouncerData.hitRadius = 2.35f;
                armoredBouncerData.windUpTime = 0.65f;
                armoredBouncerData.attackDamage = 18f;
                armoredBouncerData.attackCooldown = 1.4f;
                armoredBouncerData.cashDropCount = 3;
                armoredBouncerData.cashValue = 20;
                armoredBouncerData.bodyColor = new Color(0.28f, 0.36f, 0.55f);
            }

            if (bossKnucklesData == null)
            {
                bossKnucklesData = ScriptableObject.CreateInstance<BossDataSO>();
                bossKnucklesData.name = "BossData_Knuckles";
                bossKnucklesData.displayName = "Mini-Boss 'Knuckles'";
                bossKnucklesData.maxHealth = 220f;
                bossKnucklesData.startsArmored = false;
                bossKnucklesData.armoredDamageMultiplier = 0.15f;
                bossKnucklesData.knockbackMultiplier = 0.35f;
                bossKnucklesData.wakeRadius = 9.0f;
                bossKnucklesData.alertRadius = 7.0f;
                bossKnucklesData.moveSpeed = 3.1f;
                bossKnucklesData.attackRange = 2.1f;
                bossKnucklesData.hitRadius = 2.6f;
                bossKnucklesData.windUpTime = 0.5f;
                bossKnucklesData.attackDamage = 20f;
                bossKnucklesData.attackCooldown = 1.2f;
                bossKnucklesData.cashDropCount = 6;
                bossKnucklesData.cashValue = 25;
                bossKnucklesData.bodyColor = new Color(0.75f, 0.18f, 0.18f);
            }

            if (heavyGlovesUpgrade == null)
            {
                heavyGlovesUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                heavyGlovesUpgrade.name = "Upgrade_HeavyGloves";
                heavyGlovesUpgrade.title = "Heavy Gloves";
                heavyGlovesUpgrade.description = "+25% Punch Power across Jab, Hook, and Uppercut.";
                heavyGlovesUpgrade.type = UpgradeType.HeavyGloves;
                heavyGlovesUpgrade.color = new Color(0.92f, 0.26f, 0.22f);
                heavyGlovesUpgrade.damageMultiplier = 1.25f;
            }

            if (adrenalineRushUpgrade == null)
            {
                adrenalineRushUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                adrenalineRushUpgrade.name = "Upgrade_AdrenalineRush";
                adrenalineRushUpgrade.title = "Adrenaline Rush";
                adrenalineRushUpgrade.description = "+25% Auto-Punch Speed & +15% Footwork Move Speed.";
                adrenalineRushUpgrade.type = UpgradeType.AdrenalineRush;
                adrenalineRushUpgrade.color = new Color(0.95f, 0.62f, 0.12f);
                adrenalineRushUpgrade.attackSpeedMultiplier = 1.25f;
                adrenalineRushUpgrade.moveSpeedMultiplier = 1.15f;
            }

            if (ironChinUpgrade == null)
            {
                ironChinUpgrade = ScriptableObject.CreateInstance<UpgradeSO>();
                ironChinUpgrade.name = "Upgrade_IronChin";
                ironChinUpgrade.title = "Iron Chin";
                ironChinUpgrade.description = "+30 Max Health and immediately restore +30 HP.";
                ironChinUpgrade.type = UpgradeType.IronChin;
                ironChinUpgrade.color = new Color(0.2f, 0.78f, 0.38f);
                ironChinUpgrade.bonusMaxHealth = 30f;
            }
        }

        public void BuildCompleteLevel()
        {
            EnsureDefaultDataAssets();

            Transform root = new GameObject("Level1_BackAlley_Greybox").transform;

            // 1. Environment Geometry (L-Shaped Alley -> Dumpster Chokepoint -> North Loading Dock)
            ExitGate exitGate = BuildBackAlleyEnvironment(root);

            // 2. Boxer Player at South-West Start Zone
            PlayerHealth playerHealth = BuildPlayer(root, new Vector3(0f, 0f, 0f),
                out PlayerMovement playerMovement, out PlayerCombat playerCombat, out PlayerInputReader inputReader);

            // 3. Configure Top-Down Camera
            SetupCamera(playerHealth.transform);

            // 4. Spawn Enemies & Pickups matching the A2 Level 1 Map
            BuildEnemiesAndLoot(root);

            // 5. Build Full Canvas UI (HUD, Virtual Joystick, Stance Buttons, Upgrade Popup, End Screen)
            BuildUI(root, playerHealth, playerCombat, inputReader,
                out HUDController hud, out UpgradePanel upgradePanel, out EndPanel endPanel);

            // 6. Create & Wire GameManager
            GameObject gmObj = new GameObject("GameManager");
            gmObj.transform.SetParent(root, false);
            gmObj.AddComponent<SfxPlayer>();
            GameManager gm = gmObj.AddComponent<GameManager>();

            SetPrivateField(gm, "playerHealth", playerHealth);
            SetPrivateField(gm, "playerCombat", playerCombat);
            SetPrivateField(gm, "playerMovement", playerMovement);
            SetPrivateField(gm, "hud", hud);
            SetPrivateField(gm, "upgradePanel", upgradePanel);
            SetPrivateField(gm, "endPanel", endPanel);
            SetPrivateField(gm, "exitGate", exitGate);
            SetPrivateField(gm, "killsPerUpgrade", 4);
            SetPrivateField(gm, "upgradePool", new UpgradeSO[] { heavyGlovesUpgrade, adrenalineRushUpgrade, ironChinUpgrade });
        }

        // ====================================================================
        // 1. ENVIRONMENT: LEVEL 1 MAP - BACK ALLEY (TOP-DOWN L-SHAPED CORRIDOR)
        // ====================================================================
        private ExitGate BuildBackAlleyEnvironment(Transform parent)
        {
            Transform env = new GameObject("Environment_BackAlley").transform;
            env.SetParent(parent, false);

            Color asphaltColor = new Color(0.18f, 0.19f, 0.22f);
            Color dockFloorColor = new Color(0.23f, 0.24f, 0.27f);
            Color brickWallColor = new Color(0.32f, 0.25f, 0.23f);
            Color wallTrimColor = new Color(0.45f, 0.46f, 0.5f);
            Color dumpsterColor = new Color(0.16f, 0.38f, 0.26f);
            Color dumpsterLidColor = new Color(0.12f, 0.14f, 0.13f);
            Color crateColor = new Color(0.58f, 0.42f, 0.22f);

            // --- FLOORS ---
            // South Start Alley (X: -3 to 19, Z: -3.5 to 3.5 -> 22m x 7m)
            MakeBox("Floor_SouthStartAlley", env, new Vector3(8f, -0.25f, 0f), new Vector3(22f, 0.5f, 7f), asphaltColor);
            // Mid Dumpster Chokepoint Corridor (X: 11 to 19, Z: 3.5 to 23.5 -> 8m x 20m)
            MakeBox("Floor_MidChokepointAlley", env, new Vector3(15f, -0.25f, 13.5f), new Vector3(8f, 0.5f, 20f), asphaltColor);
            // North-East Loading Dock Arena (X: 19 to 37, Z: 13.5 to 29.5 -> 18m x 16m)
            MakeBox("Floor_LoadingDockArena", env, new Vector3(28f, -0.25f, 21.5f), new Vector3(18f, 0.5f, 16f), dockFloorColor);
            // Corner Transition Connector (X: 11 to 19, Z: 23.5 to 29.5 -> 8m x 6m)
            MakeBox("Floor_NorthCorner", env, new Vector3(15f, -0.25f, 26.5f), new Vector3(8f, 0.5f, 6f), dockFloorColor);

            // --- START PAD & PATH ARROWS (matching the green circle & dotted path on A2 map) ---
            GameObject startPad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            startPad.name = "StartZone_Marker";
            startPad.transform.SetParent(env, false);
            startPad.transform.position = new Vector3(0f, 0.02f, 0f);
            startPad.transform.localScale = new Vector3(2.4f, 0.02f, 2.4f);
            DestroyCollider(startPad);
            SetColor(startPad, new Color(0.2f, 0.8f, 0.32f));

            // --- OUTER ALLEY WALLS ---
            float wallH = 2.6f;
            float wallY = wallH * 0.5f;
            // South Alley West cap
            MakeWall("Wall_SouthWestEnd", env, new Vector3(-3.25f, wallY, 0f), new Vector3(0.5f, wallH, 7.5f), brickWallColor, wallTrimColor);
            // South Alley North wall (from X=-3 to X=11)
            MakeWall("Wall_SouthAlley_Top", env, new Vector3(4f, wallY, 3.75f), new Vector3(14.5f, wallH, 0.5f), brickWallColor, wallTrimColor);
            // South Alley Bottom wall (from X=-3 to X=19)
            MakeWall("Wall_SouthAlley_Bottom", env, new Vector3(8f, wallY, -3.75f), new Vector3(22.5f, wallH, 0.5f), brickWallColor, wallTrimColor);

            // Mid Alley West wall (from Z=3.5 to Z=29.5 at X=10.75)
            MakeWall("Wall_MidAlley_West", env, new Vector3(10.75f, wallY, 16.5f), new Vector3(0.5f, wallH, 26.5f), brickWallColor, wallTrimColor);
            // Mid Alley East wall lower segment (from Z=-3.5 to Z=13.5 at X=19.25)
            MakeWall("Wall_MidAlley_East", env, new Vector3(19.25f, wallY, 5f), new Vector3(0.5f, wallH, 17.5f), brickWallColor, wallTrimColor);

            // Loading Dock South wall (from X=19 to X=37 at Z=13.25)
            MakeWall("Wall_Dock_South", env, new Vector3(28f, wallY, 13.25f), new Vector3(18.5f, wallH, 0.5f), brickWallColor, wallTrimColor);
            // Loading Dock East wall (from Z=13.5 to Z=29.5 at X=37.25)
            MakeWall("Wall_Dock_East", env, new Vector3(37.25f, wallY, 21.5f), new Vector3(0.5f, wallH, 16.5f), brickWallColor, wallTrimColor);
            // Loading Dock North wall Left of Exit Gate (X=11 to X=25 at Z=29.75)
            MakeWall("Wall_Dock_NorthLeft", env, new Vector3(18f, wallY, 29.75f), new Vector3(14.5f, wallH, 0.5f), brickWallColor, wallTrimColor);
            // Loading Dock North wall Right of Exit Gate (X=33 to X=37 at Z=29.75)
            MakeWall("Wall_Dock_NorthRight", env, new Vector3(35f, wallY, 29.75f), new Vector3(4.5f, wallH, 0.5f), brickWallColor, wallTrimColor);

            // --- DUMPSTERS (CHOKEPOINT OBSTACLES FROM A2 MAP) ---
            // Left Dumpster on West side of Mid Alley + Right Dumpster staggered on East side -> narrows path to ~3.6m
            BuildDumpster("Dumpster_WestChokepoint", env, new Vector3(12.2f, 0f, 13.5f), new Vector3(2.2f, 1.5f, 5.2f), dumpsterColor, dumpsterLidColor);
            BuildDumpster("Dumpster_EastChokepoint", env, new Vector3(17.8f, 0f, 9.5f), new Vector3(2.2f, 1.5f, 5.2f), dumpsterColor, dumpsterLidColor);

            // --- LOADING DOCK CRATE CLUSTERS (MATCHING THE 3 CRATE CORNERS IN A2 MAP) ---
            // Top-Left Dock Crates
            BuildCrateStack("Crates_TopLeft_1", env, new Vector3(21.2f, 0f, 27.6f), 1.6f, crateColor);
            BuildCrateStack("Crates_TopLeft_2", env, new Vector3(23.1f, 0f, 27.8f), 1.4f, crateColor);
            BuildCrateStack("Crates_TopLeft_3", env, new Vector3(21.4f, 0f, 25.8f), 1.3f, crateColor);
            // Bottom-Left Dock Crates
            BuildCrateStack("Crates_BottomLeft_1", env, new Vector3(21.2f, 0f, 15.2f), 1.5f, crateColor);
            BuildCrateStack("Crates_BottomLeft_2", env, new Vector3(23.0f, 0f, 15.0f), 1.3f, crateColor);
            // Bottom-Right Dock Crates
            BuildCrateStack("Crates_BottomRight_1", env, new Vector3(35.0f, 0f, 15.2f), 1.7f, crateColor);
            BuildCrateStack("Crates_BottomRight_2", env, new Vector3(33.1f, 0f, 15.1f), 1.4f, crateColor);
            BuildCrateStack("Crates_BottomRight_3", env, new Vector3(35.2f, 0f, 17.2f), 1.5f, crateColor);

            // --- BOSS ARENA FLOOR RING (Red Circle on Loading Dock floor matching A2 diagram) ---
            GameObject bossArenaFloor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bossArenaFloor.name = "BossArena_RingMarker";
            bossArenaFloor.transform.SetParent(env, false);
            bossArenaFloor.transform.position = new Vector3(28.5f, 0.02f, 21.5f);
            bossArenaFloor.transform.localScale = new Vector3(6.5f, 0.02f, 6.5f);
            DestroyCollider(bossArenaFloor);
            SetColor(bossArenaFloor, new Color(0.45f, 0.14f, 0.14f));

            // --- NORTH EXIT GATE (X=25 to X=33 at Z=29.75) ---
            ExitGate exitGate = BuildExitGate(env, new Vector3(29f, 0f, 29.6f));

            // --- CONTEXTUAL ZONE HINT TRIGGERS ---
            BuildZoneHint(env, "ZoneTrigger_Chokepoint", new Vector3(15f, 1f, 6.5f), new Vector3(8f, 2f, 3f),
                "MID ALLEY CHOKEPOINT:\nTap HOOK [2] for crowds, or UPPERCUT [3] to break Blue Armored Bouncer Shields!\nGrab the blue Cornerman's Sponge ahead to heal +25% HP & gain a Shield!",
                "CHOKEPOINT: HOOK & UPPERCUT TEST");

            BuildZoneHint(env, "ZoneTrigger_LoadingDock", new Vector3(19.5f, 1f, 22f), new Vector3(3f, 2f, 10f),
                "LOADING DOCK ARENA:\nDefeat Mini-Boss 'KNUCKLES' to unlock the North Exit Gate!\nInterrupt his red flashes with JAB [1] and break his Blue Guard phase with UPPERCUT [3]!",
                "LOADING DOCK: BOSS FIGHT!");

            return exitGate;
        }

        private static void MakeWall(string name, Transform parent, Vector3 pos, Vector3 scale, Color wallColor, Color trimColor)
        {
            GameObject wall = MakeBox(name, parent, pos, scale, wallColor);
            GameObject cap = MakeBox(name + "_Trim", wall.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.02f, 0.08f, 1.02f), trimColor);
            DestroyCollider(cap);
        }

        private static void BuildDumpster(string name, Transform parent, Vector3 pos, Vector3 size, Color bodyColor, Color lidColor)
        {
            GameObject dump = MakeBox(name, parent, pos + new Vector3(0f, size.y * 0.5f, 0f), size, bodyColor);
            GameObject lid = MakeBox(name + "_Lid", dump.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.04f, 0.12f, 1.02f), lidColor);
            DestroyCollider(lid);
        }

        private static void BuildCrateStack(string name, Transform parent, Vector3 pos, float size, Color crateColor)
        {
            MakeBox(name, parent, pos + new Vector3(0f, size * 0.5f, 0f), new Vector3(size, size, size), crateColor);
        }

        private static ExitGate BuildExitGate(Transform parent, Vector3 pos)
        {
            GameObject gateRoot = new GameObject("ExitGate_NorthGoal");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;

            // Left & Right Pillars
            MakeBox("GatePillar_Left", gateRoot.transform, new Vector3(-4.1f, 1.5f, 0f), new Vector3(0.7f, 3f, 0.8f), new Color(0.25f, 0.25f, 0.28f));
            MakeBox("GatePillar_Right", gateRoot.transform, new Vector3(4.1f, 1.5f, 0f), new Vector3(0.7f, 3f, 0.8f), new Color(0.25f, 0.25f, 0.28f));

            // Glowing Floor Threshold Strip
            GameObject strip = MakeBox("GateFloorStrip", gateRoot.transform, new Vector3(0f, 0.03f, -0.6f), new Vector3(7.6f, 0.05f, 1.2f), new Color(0.85f, 0.2f, 0.2f));
            DestroyCollider(strip);

            // Sliding Bar Visual Container
            Transform barsRoot = new GameObject("SlidingBars").transform;
            barsRoot.SetParent(gateRoot.transform, false);

            Renderer[] rends = new Renderer[6];
            rends[0] = strip.GetComponent<Renderer>();

            GameObject topBeam = MakeBox("GateTopBeam", barsRoot, new Vector3(0f, 2.2f, 0f), new Vector3(7.6f, 0.35f, 0.35f), new Color(0.85f, 0.2f, 0.2f));
            DestroyCollider(topBeam);
            rends[1] = topBeam.GetComponent<Renderer>();

            for (int i = 0; i < 4; i++)
            {
                float x = -2.7f + i * 1.8f;
                GameObject bar = MakeBox("GateBar_" + i, barsRoot, new Vector3(x, 1.1f, 0f), new Vector3(0.25f, 2.2f, 0.25f), new Color(0.85f, 0.2f, 0.2f));
                DestroyCollider(bar);
                rends[i + 2] = bar.GetComponent<Renderer>();
            }

            // Solid Collider while locked
            BoxCollider blockCol = gateRoot.AddComponent<BoxCollider>();
            blockCol.center = new Vector3(0f, 1.2f, 0f);
            blockCol.size = new Vector3(7.6f, 2.4f, 0.5f);

            // Trigger Collider for walking through once open
            GameObject trigObj = new GameObject("ExitTrigger");
            trigObj.transform.SetParent(gateRoot.transform, false);
            BoxCollider trigCol = trigObj.AddComponent<BoxCollider>();
            trigCol.isTrigger = true;
            trigCol.center = new Vector3(0f, 1.0f, -0.5f);
            trigCol.size = new Vector3(7.4f, 2.0f, 1.8f);

            ExitGate gate = trigObj.AddComponent<ExitGate>();
            SetPrivateField(gate, "gateBarVisual", barsRoot);
            SetPrivateField(gate, "gateRenderers", rends);
            SetPrivateField(gate, "blockingCollider", blockCol);

            // 3D Label above the gate
            BuildWorldLabel(gateRoot.transform, new Vector3(0f, 3.1f, 0f), "EXIT GATE (DEFEAT KNUCKLES)", new Color(0.95f, 0.9f, 0.3f), 0.13f);
            return gate;
        }

        private static void BuildZoneHint(Transform parent, string name, Vector3 pos, Vector3 size, string hint, string banner)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            ZoneHintTrigger zt = go.AddComponent<ZoneHintTrigger>();
            SetPrivateField(zt, "hintMessage", hint);
            SetPrivateField(zt, "bannerMessage", banner);
        }

        // ====================================================================
        // 2. PLAYER BOXER GREYBOX PREFAB
        // ====================================================================
        private PlayerHealth BuildPlayer(Transform parent, Vector3 spawnPos,
            out PlayerMovement movement, out PlayerCombat combat, out PlayerInputReader inputReader)
        {
            GameObject player = new GameObject("Player_IronKnuckle");
            player.transform.SetParent(parent, false);
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // face East down the start alley

            CapsuleCollider cap = player.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.0f, 0f);
            cap.height = 2.0f;
            cap.radius = 0.45f;

            Rigidbody rb = player.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY;

            // Visual hierarchy
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(player.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BoxerBody";
            body.transform.SetParent(visualRoot, false);
            body.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            body.transform.localScale = new Vector3(0.9f, 1.0f, 0.9f);
            DestroyCollider(body);
            Renderer bodyRend = body.GetComponent<Renderer>();
            bodyRend.material.color = new Color(0.18f, 0.52f, 0.88f);

            // Stance-colored Headband / Visor
            GameObject headband = MakeBox("StanceHeadband", visualRoot, new Vector3(0f, 1.62f, 0.14f), new Vector3(0.76f, 0.18f, 0.72f), Color.cyan);
            DestroyCollider(headband);
            Renderer headbandRend = headband.GetComponent<Renderer>();

            // Left & Right Boxing Gloves
            GameObject lGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lGlove.name = "LeftGlove";
            lGlove.transform.SetParent(visualRoot, false);
            lGlove.transform.localPosition = new Vector3(-0.48f, 1.12f, 0.48f);
            lGlove.transform.localScale = new Vector3(0.38f, 0.38f, 0.45f);
            DestroyCollider(lGlove);
            Renderer lGloveRend = lGlove.GetComponent<Renderer>();

            GameObject rGlove = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rGlove.name = "RightGlove";
            rGlove.transform.SetParent(visualRoot, false);
            rGlove.transform.localPosition = new Vector3(0.48f, 1.12f, 0.48f);
            rGlove.transform.localScale = new Vector3(0.38f, 0.38f, 0.45f);
            DestroyCollider(rGlove);
            Renderer rGloveRend = rGlove.GetComponent<Renderer>();

            // Punch TrailRenderer
            GameObject trailObj = new GameObject("PunchSwingTrail");
            trailObj.transform.SetParent(rGlove.transform, false);
            TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.startWidth = 0.26f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.05f;
            Shader trailShader = Shader.Find("Sprites/Default");
            if (trailShader != null) trail.material = new Material(trailShader);
            trail.emitting = false;

            // 1-Hit Guard Shield Ring (from Cornerman's Sponge)
            GameObject shieldVis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shieldVis.name = "CornermanShieldVisual";
            shieldVis.transform.SetParent(visualRoot, false);
            shieldVis.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            shieldVis.transform.localScale = new Vector3(1.45f, 0.06f, 1.45f);
            DestroyCollider(shieldVis);
            SetColor(shieldVis, new Color(0.25f, 0.95f, 1f));
            shieldVis.SetActive(false);

            // Components
            PlayerHealth health = player.AddComponent<PlayerHealth>();
            inputReader = player.AddComponent<PlayerInputReader>();
            combat = player.AddComponent<PlayerCombat>();
            movement = player.AddComponent<PlayerMovement>();

            SetPrivateField(health, "stats", playerStats);
            SetPrivateField(health, "bodyRenderer", bodyRend);
            SetPrivateField(health, "shieldVisual", shieldVis);

            SetPrivateField(combat, "stats", playerStats);
            SetPrivateField(combat, "health", health);
            SetPrivateField(combat, "visualRoot", visualRoot);
            SetPrivateField(combat, "leftGlove", lGlove.transform);
            SetPrivateField(combat, "rightGlove", rGlove.transform);
            SetPrivateField(combat, "headbandRenderer", headbandRend);
            SetPrivateField(combat, "leftGloveRenderer", lGloveRend);
            SetPrivateField(combat, "rightGloveRenderer", rGloveRend);
            SetPrivateField(combat, "punchTrail", trail);

            SetPrivateField(movement, "stats", playerStats);
            SetPrivateField(movement, "input", inputReader);
            SetPrivateField(movement, "combat", combat);
            SetPrivateField(movement, "health", health);

            SetPrivateField(inputReader, "combat", combat);

            return health;
        }

        private static void SetupCamera(Transform playerTarget)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            Vector3 offset = new Vector3(0f, 15.5f, -7.2f);
            cam.transform.position = playerTarget.position + offset;
            cam.transform.rotation = Quaternion.Euler(64f, 0f, 0f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            SetPrivateField(follow, "target", playerTarget);
            SetPrivateField(follow, "offset", offset);
        }

        // ====================================================================
        // 3. ENEMIES & PICKUPS (2 NORMAL ENEMY TYPES + 1 BOSS 'KNUCKLES' + LOOT)
        // ====================================================================
        private void BuildEnemiesAndLoot(Transform parent)
        {
            Transform enemiesRoot = new GameObject("Enemies_And_Loot").transform;
            enemiesRoot.SetParent(parent, false);

            // --- ZONE 1: START ALLEY (TEACH - 3 Basic Street Thugs matching the 3 red dots in Figure 2.3) ---
            SpawnEnemy(enemiesRoot, "Thug_Teach_1", basicThugData, new Vector3(5.0f, 0f, 0.9f), false, 1f);
            SpawnEnemy(enemiesRoot, "Thug_Teach_2", basicThugData, new Vector3(8.2f, 0f, -0.6f), false, 1f);
            SpawnEnemy(enemiesRoot, "Thug_Teach_3", basicThugData, new Vector3(11.5f, 0f, 0.8f), false, 1f);

            // --- ZONE 2: MID ALLEY DUMPSTER CHOKEPOINT (TEST - Crowd Thugs + 2 Armored Bouncers + Cash + Heal) ---
            SpawnEnemy(enemiesRoot, "Thug_Chokepoint_1", basicThugData, new Vector3(14.3f, 0f, 8.2f), false, 1f);
            SpawnEnemy(enemiesRoot, "Thug_Chokepoint_2", basicThugData, new Vector3(15.6f, 0f, 8.8f), false, 1f);
            SpawnEnemy(enemiesRoot, "Bouncer_Chokepoint_1", armoredBouncerData, new Vector3(15.0f, 0f, 11.8f), false, 1.15f);
            SpawnEnemy(enemiesRoot, "Thug_Chokepoint_3", basicThugData, new Vector3(14.5f, 0f, 16.5f), false, 1f);
            SpawnEnemy(enemiesRoot, "Bouncer_Chokepoint_2", armoredBouncerData, new Vector3(15.8f, 0f, 18.2f), false, 1.15f);

            // Pre-placed Cash trail & Cornerman's Sponge Heal (+) in Mid Alley matching A2 map
            LootPickup.SpawnRuntimeCash(new Vector3(14.8f, 0.45f, 5.5f), 15).transform.SetParent(enemiesRoot, true);
            LootPickup.SpawnRuntimeCash(new Vector3(14.5f, 0.45f, 13.2f), 15).transform.SetParent(enemiesRoot, true);
            LootPickup.SpawnRuntimeCash(new Vector3(14.6f, 0.45f, 20.5f), 15).transform.SetParent(enemiesRoot, true);
            SpawnCornermansSponge(enemiesRoot, new Vector3(16.2f, 0.55f, 15.2f));

            // --- ZONE 3: LOADING DOCK ARENA (NORTH GOAL - Mini-Boss 'Knuckles' + 4 Backup Enemies around him) ---
            EnemyController b1 = SpawnEnemy(enemiesRoot, "DockBackup_Thug_NW", basicThugData, new Vector3(25.5f, 0f, 24.2f), false, 1f);
            EnemyController b2 = SpawnEnemy(enemiesRoot, "DockBackup_Thug_SW", basicThugData, new Vector3(25.5f, 0f, 18.8f), false, 1f);
            EnemyController b3 = SpawnEnemy(enemiesRoot, "DockBackup_Bouncer_NE", armoredBouncerData, new Vector3(31.5f, 0f, 24.2f), false, 1.15f);
            EnemyController b4 = SpawnEnemy(enemiesRoot, "DockBackup_Thug_SE", basicThugData, new Vector3(31.5f, 0f, 18.8f), false, 1f);

            EnemyController boss = SpawnEnemy(enemiesRoot, "MiniBoss_Knuckles", bossKnucklesData, new Vector3(28.5f, 0f, 21.5f), true, 1.55f);
            SetPrivateField(boss, "bossBackupEnemies", new EnemyController[] { b1, b2, b3, b4 });
        }

        private EnemyController SpawnEnemy(Transform parent, string name, EnemyDataSO data, Vector3 pos, bool isBoss, float scale)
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

            // Visual Root
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(enemyObj.transform, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "EnemyBody";
            body.transform.SetParent(visualRoot, false);
            body.transform.localPosition = new Vector3(0f, 1.0f * scale, 0f);
            body.transform.localScale = new Vector3(0.9f * scale, 1.0f * scale, 0.9f * scale);
            DestroyCollider(body);
            Renderer bodyRend = body.GetComponent<Renderer>();
            bodyRend.material.color = data.bodyColor;

            // Fists / Shoulders so facing direction is clear
            GameObject fistL = MakeBox("FistL", visualRoot, new Vector3(-0.45f * scale, 1.1f * scale, 0.42f * scale), Vector3.one * (0.28f * scale), data.bodyColor * 0.75f);
            GameObject fistR = MakeBox("FistR", visualRoot, new Vector3(0.45f * scale, 1.1f * scale, 0.42f * scale), Vector3.one * (0.28f * scale), data.bodyColor * 0.75f);
            DestroyCollider(fistL);
            DestroyCollider(fistR);

            // Boss Crown / Belt accent
            if (isBoss)
            {
                GameObject belt = MakeBox("BossBelt", visualRoot, new Vector3(0f, 1.05f * scale, 0f), new Vector3(1.05f * scale, 0.22f * scale, 1.05f * scale), new Color(1f, 0.82f, 0.15f));
                DestroyCollider(belt);
            }

            // Blue Front Guard Shield Visual (for Armored Bouncer & Boss Guard Phase)
            GameObject armorShield = MakeBox("ArmorGuardShield", visualRoot,
                new Vector3(0f, 1.1f * scale, 0.56f * scale),
                new Vector3(1.15f * scale, 1.25f * scale, 0.16f * scale),
                new Color(0.2f, 0.82f, 1f));
            DestroyCollider(armorShield);

            // Red Ground Telegraph Ring (Card 5)
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TelegraphDangerRing";
            ring.transform.SetParent(enemyObj.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(2.2f, 0.02f, 2.2f);
            DestroyCollider(ring);
            Renderer ringRend = ring.GetComponent<Renderer>();
            ringRend.material.color = new Color(1f, 0.15f, 0.15f, 0.65f);

            // Sleeping "Zzz" indicator (Card 4)
            GameObject zzz = BuildWorldLabel(enemyObj.transform, new Vector3(0f, 2.3f * scale, 0f), "Zzz", new Color(0.75f, 0.88f, 1f), 0.09f);

            // Floating World HP Bar above enemy
            GameObject hpRoot = new GameObject("FloatingHpBar");
            hpRoot.transform.SetParent(enemyObj.transform, false);
            hpRoot.transform.localPosition = new Vector3(0f, 2.1f * scale, 0f);
            GameObject hpBg = MakeBox("HpBg", hpRoot.transform, Vector3.zero, new Vector3(1.1f * scale, 0.13f, 0.05f), new Color(0.12f, 0.12f, 0.12f));
            DestroyCollider(hpBg);

            GameObject hpFillPivot = new GameObject("HpFillWrapper");
            hpFillPivot.transform.SetParent(hpRoot.transform, false);
            hpFillPivot.transform.localScale = new Vector3(1.06f * scale, 0.1f, 0.07f);
            GameObject hpFill = MakeBox("HpFill", hpFillPivot.transform, Vector3.zero, Vector3.one, isBoss ? new Color(1f, 0.25f, 0.2f) : new Color(0.95f, 0.32f, 0.22f));
            DestroyCollider(hpFill);

            EnemyController ec = enemyObj.AddComponent<EnemyController>();
            SetPrivateField(ec, "data", data);
            SetPrivateField(ec, "isBoss", isBoss);
            SetPrivateField(ec, "visualRoot", visualRoot);
            SetPrivateField(ec, "bodyRenderer", bodyRend);
            SetPrivateField(ec, "armorShieldVisual", armorShield);
            SetPrivateField(ec, "telegraphRing", ring.transform);
            SetPrivateField(ec, "telegraphRingRenderer", ringRend);
            SetPrivateField(ec, "sleepIndicator", zzz);
            SetPrivateField(ec, "hpBarFill", hpFill.transform);
            SetPrivateField(ec, "hpBarRoot", hpRoot);

            // Send Awake updates now that fields are wired
            SendPrivateMethod(ec, "Awake");
            return ec;
        }

        private static void SpawnCornermansSponge(Transform parent, Vector3 pos)
        {
            GameObject sponge = new GameObject("CornermansSponge_HealPickup");
            sponge.transform.SetParent(parent, false);
            sponge.transform.position = pos;

            // Blue medical cross matching the blue "+" on the A2 Level 1 Map
            GameObject hBar = MakeBox("CrossH", sponge.transform, Vector3.zero, new Vector3(0.85f, 0.28f, 0.28f), new Color(0.2f, 0.78f, 1f));
            GameObject vBar = MakeBox("CrossV", sponge.transform, Vector3.zero, new Vector3(0.28f, 0.28f, 0.85f), new Color(0.2f, 0.78f, 1f));
            DestroyCollider(hBar);
            DestroyCollider(vBar);

            SphereCollider sc = sponge.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.75f;

            LootPickup lp = sponge.AddComponent<LootPickup>();
            SetPrivateField(lp, "lootType", LootType.CornermansSponge);
            SetPrivateField(lp, "healPercent", 0.25f);
            SetPrivateField(lp, "grantOneHitShield", true);

            BuildWorldLabel(sponge.transform, new Vector3(0f, 0.75f, 0f), "HEAL + SHIELD", new Color(0.3f, 0.95f, 1f), 0.08f);
        }

        // ====================================================================
        // 4. FULL UGUI CANVAS (HUD, VIRTUAL JOYSTICK, STANCES, UPGRADES, END)
        // ====================================================================
        private void BuildUI(Transform parent, PlayerHealth playerHealth, PlayerCombat playerCombat, PlayerInputReader inputReader,
            out HUDController hud, out UpgradePanel upgradePanel, out EndPanel endPanel)
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            GameObject canvasObj = new GameObject("Canvas_IronKnuckleHUD");
            canvasObj.transform.SetParent(parent, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Sprite whiteSprite = ProceduralUISprites.WhiteSprite;

            // Red Screen Hurt Flash Overlay
            Image hurtOverlay = CreateImage("HurtFlashOverlay", canvasObj.transform, whiteSprite, new Color(0.95f, 0.1f, 0.1f, 0f));
            StretchFull(hurtOverlay.rectTransform);
            hurtOverlay.raycastTarget = false;

            // --- TOP BAR: PLAYER HP, KILL-MILESTONE UPGRADE BAR, CASH COUNTER ---
            RectTransform topBar = CreatePanel("TopBar", canvasObj.transform, new Color(0.05f, 0.06f, 0.09f, 0.88f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 76f));

            // Player HP Bar (Top-Left)
            RectTransform hpBg = CreateRoundedPanel("PlayerHP_Bg", topBar, new Color(0.14f, 0.16f, 0.2f, 1f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(315f, 40f));
            Image hpFill = CreateFilledBar("PlayerHP_Fill", hpBg, whiteSprite, new Color(0.18f, 0.86f, 0.42f));
            Text hpText = CreateText("PlayerHP_Text", hpBg, font, "HP: 100 / 100", 18, TextAnchor.MiddleCenter, Color.white);
            StretchFull(hpText.rectTransform);

            // Kill-Milestone Upgrade Bar (Top-Center, Card 7)
            RectTransform upBg = CreateRoundedPanel("UpgradeMilestone_Bg", topBar, new Color(0.14f, 0.16f, 0.22f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(365f, 38f));
            Image upFill = CreateFilledBar("UpgradeMilestone_Fill", upBg, whiteSprite, new Color(0.96f, 0.68f, 0.14f));
            Text upText = CreateText("UpgradeMilestone_Text", upBg, font, "NEXT PERK: 0 / 4 KILLS", 17, TextAnchor.MiddleCenter, Color.white);
            StretchFull(upText.rectTransform);

            // Cash Counter (Top-Right, Card 6)
            RectTransform cashBox = CreateRoundedPanel("CashBox", topBar, new Color(0.12f, 0.28f, 0.17f, 1f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(185f, 44f));
            Text cashText = CreateText("CashText", cashBox, font, "$0", 24, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.25f));
            StretchFull(cashText.rectTransform);

            // --- BOSS HP BAR (Below Top Bar) ---
            RectTransform bossBarRoot = CreateRoundedPanel("BossHP_Root", canvasObj.transform, new Color(0.14f, 0.05f, 0.06f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(540f, 42f));
            Image bossFill = CreateFilledBar("BossHP_Fill", bossBarRoot, whiteSprite, new Color(0.92f, 0.2f, 0.2f));
            Text bossNameText = CreateText("BossHP_Text", bossBarRoot, font, "MINI-BOSS 'KNUCKLES'", 18, TextAnchor.MiddleCenter, Color.white);
            StretchFull(bossNameText.rectTransform);

            // --- CENTER BANNER & TUTORIAL HINT BOX ---
            Text bannerText = CreateText("CenterBanner", canvasObj.transform, font, "", 34, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f));
            SetRect(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(820f, 95f));
            bannerText.raycastTarget = false;

            RectTransform hintPanel = CreateRoundedPanel("TutorialHintPanel", canvasObj.transform, new Color(0.06f, 0.09f, 0.15f, 0.9f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-50f, 24f), new Vector2(490f, 78f));
            Text hintText = CreateText("HintText", hintPanel, font, "", 15, TextAnchor.MiddleCenter, new Color(0.86f, 0.95f, 1f));
            StretchFull(hintText.rectTransform);

            // --- BOTTOM-LEFT: PREMIUM CIRCULAR VIRTUAL JOYSTICK (Card 1) ---
            // Invisible touch zone so there's no ugly grey box, with a crisp circular ring & thumbstick inside!
            RectTransform joyZone = CreatePanel("VirtualJoystick_TouchZone", canvasObj.transform, new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(230f, 230f));

            RectTransform joyRing = CreatePanel("Joystick_OuterRing", joyZone, new Color(0.82f, 0.9f, 1f, 0.72f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(168f, 168f));
            Image joyRingImg = joyRing.GetComponent<Image>();
            joyRingImg.sprite = ProceduralUISprites.JoystickBaseRing;
            joyRingImg.raycastTarget = false;

            RectTransform joyKnob = CreatePanel("Joystick_Knob", joyRing, new Color(0.22f, 0.85f, 1f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            Image joyKnobImg = joyKnob.GetComponent<Image>();
            joyKnobImg.sprite = ProceduralUISprites.JoystickKnob;
            joyKnobImg.raycastTarget = false;

            // Subtle pill caption under the circular joystick
            RectTransform joyPill = CreateRoundedPanel("Joystick_CaptionPill", joyZone, new Color(0.06f, 0.08f, 0.12f, 0.78f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(174f, 24f));
            joyPill.GetComponent<Image>().raycastTarget = false;
            Text joyLabel = CreateText("Joystick_Label", joyPill, font, "MOVE  (DRAG / WASD)", 12, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f, 0.9f));
            StretchFull(joyLabel.rectTransform);
            joyLabel.raycastTarget = false;

            VirtualJoystick vj = joyZone.gameObject.AddComponent<VirtualJoystick>();
            SetPrivateField(vj, "backgroundRing", joyRing);
            SetPrivateField(vj, "handleKnob", joyKnob);
            SetPrivateField(vj, "handleRadius", 54f);
            SetPrivateField(inputReader, "joystick", vj);

            // --- BOTTOM-RIGHT: PREMIUM ARCADE STANCE-LOCK CONSOLE + 5-SECOND COOLDOWN (Card 3) ---
            RectTransform stanceGroup = CreateRoundedPanel("StanceLock_Panel", canvasObj.transform, new Color(0.06f, 0.08f, 0.12f, 0.9f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 20f), new Vector2(456f, 184f));

            Text activeStanceLabel = CreateText("ActiveStanceLabel", stanceGroup, font, "JAB LOCK  (FAST + INTERRUPT)", 15, TextAnchor.UpperCenter, new Color(0.45f, 0.92f, 1f));
            SetRect(activeStanceLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(0f, 24f));

            Text cooldownText = CreateText("CooldownTimerLabel", stanceGroup, font, "STANCE READY  ·  TAP OR PRESS [1] [2] [3]", 13, TextAnchor.LowerCenter, new Color(0.65f, 0.96f, 0.75f));
            SetRect(cooldownText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(0f, 22f));

            Image[] cdOverlays = new Image[3];
            Button jabBtn = CreateStanceButton("Btn_Jab", stanceGroup, font, whiteSprite, new Vector2(-142f, -2f),
                "1", "JAB", "FAST · INTERRUPT", new Color(0.12f, 0.78f, 0.96f), out Image jabBg, out cdOverlays[0]);
            Button hookBtn = CreateStanceButton("Btn_Hook", stanceGroup, font, whiteSprite, new Vector2(0f, -2f),
                "2", "HOOK", "WIDE CROWD ARC", new Color(0.96f, 0.52f, 0.14f), out Image hookBg, out cdOverlays[1]);
            Button upperBtn = CreateStanceButton("Btn_Uppercut", stanceGroup, font, whiteSprite, new Vector2(142f, -2f),
                "3", "UPPERCUT", "GUARD BREAK", new Color(0.96f, 0.78f, 0.14f), out Image upperBg, out cdOverlays[2]);

            // Wire HUDController
            hud = canvasObj.AddComponent<HUDController>();
            SetPrivateField(hud, "playerHealth", playerHealth);
            SetPrivateField(hud, "playerCombat", playerCombat);
            SetPrivateField(hud, "inputReader", inputReader);
            SetPrivateField(hud, "hpFillImage", hpFill);
            SetPrivateField(hud, "hpText", hpText);
            SetPrivateField(hud, "cashText", cashText);
            SetPrivateField(hud, "cashRoot", cashBox);
            SetPrivateField(hud, "upgradeFillImage", upFill);
            SetPrivateField(hud, "upgradeProgressText", upText);
            SetPrivateField(hud, "bossBarRoot", bossBarRoot.gameObject);
            SetPrivateField(hud, "bossFillImage", bossFill);
            SetPrivateField(hud, "bossNameText", bossNameText);
            SetPrivateField(hud, "jabButton", jabBtn);
            SetPrivateField(hud, "hookButton", hookBtn);
            SetPrivateField(hud, "uppercutButton", upperBtn);
            SetPrivateField(hud, "jabBackground", jabBg);
            SetPrivateField(hud, "hookBackground", hookBg);
            SetPrivateField(hud, "uppercutBackground", upperBg);
            SetPrivateField(hud, "cooldownOverlayImages", cdOverlays);
            SetPrivateField(hud, "cooldownTimerText", cooldownText);
            SetPrivateField(hud, "activeStanceLabel", activeStanceLabel);
            SetPrivateField(hud, "bannerText", bannerText);
            SetPrivateField(hud, "hintText", hintText);
            SetPrivateField(hud, "hintPanel", hintPanel.gameObject);
            SetPrivateField(hud, "hurtFlashOverlay", hurtOverlay);
            SendPrivateMethod(hud, "Awake");

            // --- IN-RUN UPGRADE POPUP PANEL (Card 7) ---
            upgradePanel = BuildUpgradeModal(canvasObj.transform, font, whiteSprite);

            // --- WIN / FAIL / RESTART END PANEL (Card 8) ---
            endPanel = BuildEndModal(canvasObj.transform, font);
        }

        private static Button CreateStanceButton(string name, Transform parent, Font font, Sprite whiteSprite,
            Vector2 anchoredPos, string keyNumber, string title, string sub, Color color, out Image bgImage, out Image cooldownOverlay)
        {
            RectTransform rt = CreateRoundedPanel(name, parent, color,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(132f, 104f));
            bgImage = rt.GetComponent<Image>();
            bgImage.sprite = ProceduralUISprites.RoundedButton;
            bgImage.type = Image.Type.Sliced;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImage;

            // Circular Keybind Badge in top-left corner ([1], [2], [3])
            RectTransform badge = CreatePanel("KeyBadge", rt, new Color(0.06f, 0.08f, 0.12f, 0.72f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(26f, 26f));
            Image badgeImg = badge.GetComponent<Image>();
            badgeImg.sprite = ProceduralUISprites.CircleDisc;
            badgeImg.raycastTarget = false;
            Text keyTxt = CreateText("KeyText", badge, font, keyNumber, 14, TextAnchor.MiddleCenter, Color.white);
            StretchFull(keyTxt.rectTransform);
            keyTxt.raycastTarget = false;

            // Main Stance Title
            Text t1 = CreateText("Title", rt, font, title, 18, TextAnchor.MiddleCenter, Color.white);
            SetRect(t1.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), Vector2.zero);
            t1.raycastTarget = false;

            // Bottom Role Pill Banner
            RectTransform subPill = CreateRoundedPanel("RolePill", rt, new Color(0.04f, 0.05f, 0.08f, 0.52f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(116f, 24f));
            subPill.GetComponent<Image>().raycastTarget = false;
            Text t2 = CreateText("Sub", subPill, font, sub, 10, TextAnchor.MiddleCenter, new Color(0.95f, 0.97f, 1f));
            StretchFull(t2.rectTransform);
            t2.raycastTarget = false;

            cooldownOverlay = CreateImage("CooldownOverlay", rt, whiteSprite, new Color(0.02f, 0.03f, 0.05f, 0.72f));
            StretchFull(cooldownOverlay.rectTransform);
            cooldownOverlay.type = Image.Type.Filled;
            cooldownOverlay.fillMethod = Image.FillMethod.Vertical;
            cooldownOverlay.fillOrigin = (int)Image.OriginVertical.Bottom;
            cooldownOverlay.fillAmount = 0f;
            cooldownOverlay.raycastTarget = false;

            return btn;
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

        private static UpgradePanel BuildUpgradeModal(Transform canvasTransform, Font font, Sprite whiteSprite)
        {
            RectTransform modal = CreatePanel("UpgradeModal_Root", canvasTransform, new Color(0.03f, 0.04f, 0.07f, 0.88f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            Text header = CreateText("Header", modal, font, "CHOOSE IN-RUN BOXING PERK!", 32, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f));
            SetRect(header.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(760f, 55f));

            Text sub = CreateText("SubHeader", modal, font, "Click a Card or Press [1] / [2] / [3] to Upgrade & Resume", 18, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 155f), new Vector2(760f, 34f));

            Button[] btns = new Button[3];
            Image[] headers = new Image[3];
            Text[] titles = new Text[3];
            Text[] descs = new Text[3];
            Text[] ranks = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 295f;
                RectTransform card = CreateRoundedPanel("PerkCard_" + i, modal, new Color(0.14f, 0.17f, 0.24f, 1f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -20f), new Vector2(265f, 305f));
                btns[i] = card.gameObject.AddComponent<Button>();
                btns[i].targetGraphic = card.GetComponent<Image>();

                RectTransform topBand = CreateRoundedPanel("TopBand", card, new Color(0.9f, 0.3f, 0.2f, 1f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(-12f, 68f));
                headers[i] = topBand.GetComponent<Image>();
                headers[i].raycastTarget = false;

                titles[i] = CreateText("Title", topBand, font, "PERK", 20, TextAnchor.MiddleCenter, Color.white);
                StretchFull(titles[i].rectTransform);
                titles[i].raycastTarget = false;

                ranks[i] = CreateText("Rank", card, font, "RANK 1", 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
                SetRect(ranks[i].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(0f, 28f));
                ranks[i].raycastTarget = false;

                descs[i] = CreateText("Desc", card, font, "Description", 17, TextAnchor.MiddleCenter, new Color(0.9f, 0.94f, 0.98f));
                SetRect(descs[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(225f, 130f));
                descs[i].raycastTarget = false;
            }

            UpgradePanel panel = modal.gameObject.AddComponent<UpgradePanel>();
            SetPrivateField(panel, "rootPanel", modal.gameObject);
            SetPrivateField(panel, "cardButtons", btns);
            SetPrivateField(panel, "cardHeaders", headers);
            SetPrivateField(panel, "cardTitles", titles);
            SetPrivateField(panel, "cardDescriptions", descs);
            SetPrivateField(panel, "cardLevelLabels", ranks);
            modal.gameObject.SetActive(false);
            return panel;
        }

        private static EndPanel BuildEndModal(Transform canvasTransform, Font font)
        {
            RectTransform modal = CreatePanel("EndRunModal_Root", canvasTransform, new Color(0.03f, 0.04f, 0.07f, 0.92f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            RectTransform box = CreatePanel("DialogBox", modal, new Color(0.12f, 0.14f, 0.19f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 470f));

            RectTransform banner = CreatePanel("HeaderBanner", box, new Color(0.18f, 0.72f, 0.32f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 76f));

            Text title = CreateText("TitleText", banner, font, "VICTORY!", 30, TextAnchor.MiddleCenter, Color.white);
            StretchFull(title.rectTransform);

            Text sub = CreateText("SubtitleText", box, font, "", 16, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));
            SetRect(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 42f));

            Text stats = CreateText("StatsText", box, font, "", 18, TextAnchor.MiddleLeft, Color.white);
            SetRect(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-130f, 5f), new Vector2(250f, 175f));

            Text stars = CreateText("StarsText", box, font, "", 16, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));
            SetRect(stars.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140f, 5f), new Vector2(280f, 175f));

            RectTransform restartRt = CreatePanel("Btn_Restart", box, new Color(0.2f, 0.78f, 0.38f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(280f, 58f));
            Button restartBtn = restartRt.gameObject.AddComponent<Button>();
            restartBtn.targetGraphic = restartRt.GetComponent<Image>();

            Text restartLabel = CreateText("Label", restartRt, font, "RESTART RUN [R]", 22, TextAnchor.MiddleCenter, Color.white);
            StretchFull(restartLabel.rectTransform);

            EndPanel ep = modal.gameObject.AddComponent<EndPanel>();
            SetPrivateField(ep, "rootPanel", modal.gameObject);
            SetPrivateField(ep, "headerBanner", banner.GetComponent<Image>());
            SetPrivateField(ep, "titleText", title);
            SetPrivateField(ep, "subtitleText", sub);
            SetPrivateField(ep, "statsText", stats);
            SetPrivateField(ep, "starsText", stars);
            SetPrivateField(ep, "restartButton", restartBtn);
            SendPrivateMethod(ep, "Awake");
            return ep;
        }

        // ====================================================================
        // HELPER PRIMITIVE & UI UTILITIES
        // ====================================================================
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
            if (r != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                Material m = new Material(sh);
                m.color = c;
                r.sharedMaterial = m;
            }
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

        private static Sprite CreateSolidWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4);
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, anchorMin, anchorMax, pivot, anchoredPos, sizeDelta);
            return rt;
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

        private static Text CreateText(string name, Transform parent, Font font, string content, int size, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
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

        public static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null) return;
            System.Type type = target.GetType();
            while (type != null)
            {
                FieldInfo fi = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null)
                {
                    fi.SetValue(target, value);
                    return;
                }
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
