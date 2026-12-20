#pragma warning disable CS0649
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronKnuckle
{
    /// <summary>
    /// Modular abstract base class for all 5 Chapter level builders.
    /// Separates StaticEnvironment (combined via StaticBatchingUtility for ultra-low draw calls on old phones)
    /// from DynamicEnvironment (gates, fog curtains, barrels, wave doors, checkpoints, exit gate),
    /// and delegates chapter-specific layouts, palettes, and props to dedicated Chapter1..5 scripts.
    /// </summary>
    public abstract class LevelBuilderBase
    {
        public struct ZoneSpec
        {
            public string zoneName;
            public float centerX;
            public float width;
            public float length;
            public bool hasWaveBuilding;
            public bool buildingOnRight;
            public string buildingSign;
            public int staticEnemyCount;
            public List<int[]> doorWaves;
            public bool hasSideWing;
            public bool sideWingOnRight;
            public string sideWingName;
            public int[] sideWingEnemies;
        }

        public struct RoomPalette
        {
            public Color tileA;
            public Color tileB;
            public Color wallCol;
            public Color runnerCol;
            public string floorTex;
            public string wallTex;
        }

        public struct BuildContext
        {
            public PlayerStatsSO playerStats;
            public EnemyDataSO basicThugData;
            public EnemyDataSO fastKnifeThugData;
            public EnemyDataSO armoredBouncerData;
            public BossDataSO bossKnucklesData;
        }

        protected BuildContext Ctx;

        public abstract int ChapterNumber { get; }
        protected abstract List<ZoneSpec> GetZones();
        protected abstract RoomPalette GetRoomPalette(int roomIndex);
        protected virtual bool UseEmissiveWindows => true;
        protected virtual bool UseUrbanDecor => false;
        protected virtual bool UseCarpetRunners => true;

        protected abstract void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor);

        protected virtual void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            if (UseUrbanDecor)
            {
                StylizedProps.BuildDumpster(staticEnv, new Vector3(-4.6f, 0f, bossZStart + 2.6f), 22f);
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(5.2f, 0f, bossZStart + 3.0f), -90f);
            }
            else
            {
                StylizedProps.BuildOfficeDesk(staticEnv, new Vector3(-4.4f, 0f, bossZStart + 2.4f), 20f);
            }
        }

        public ExitGate Build(Transform root, LevelDefinitionSO def, BuildContext context)
        {
            Ctx = context;

            Transform staticEnv = new GameObject("StaticEnvironment").transform;
            staticEnv.SetParent(root, false);
            Transform dynamicEnv = new GameObject("DynamicEnvironment").transform;
            dynamicEnv.SetParent(root, false);
            Transform entities = new GameObject("Enemies_And_Loot").transform;
            entities.SetParent(root, false);

            List<ZoneSpec> zones = GetZones();
            const float wallH = 2.7f;
            float currentZ = -4.0f;

            // Corner props framing starting corridor (urban hydrants/lamps in alleys, plants indoors!)
            if (UseUrbanDecor)
            {
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(-3.8f, 0f, -2.8f), 90f);
                StylizedProps.BuildHydrant(staticEnv, new Vector3(3.6f, 0f, -2.5f), -90f);
                StylizedProps.BuildAlleyTrash(staticEnv, new Vector3(-3.1f, 0f, -2.0f), 20f);
            }
            else
            {
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(-3.4f, 0f, -2.6f));
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(3.4f, 0f, -2.6f));
            }

            // South Closing Cutaway Wall
            RoomPalette startPal = GetRoomPalette(0);
            StylizedProps.BuildStyledWall("Wall_SouthStartCap", staticEnv, new Vector3(0f, wallH * 0.5f, currentZ),
                new Vector3(zones[0].width + 0.8f, wallH, 0.55f), startPal.wallCol, def.trimColor, startPal.wallTex);

            RoomZoneGate prevGate = null;

            for (int r = 0; r < zones.Count; r++)
            {
                ZoneSpec zSpec = zones[r];
                float zStart = currentZ;
                float zEnd = zStart + zSpec.length;
                float zMid = (zStart + zEnd) * 0.5f;
                float leftX = zSpec.centerX - zSpec.width * 0.5f;
                float rightX = zSpec.centerX + zSpec.width * 0.5f;

                RoomPalette pal = GetRoomPalette(r);

                // Textured Mid-Value Floor (real Poly Haven 1K albedo + normal map; no shadow casting!)
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = $"Floor_Z{r + 1}_{zSpec.zoneName}";
                floor.transform.SetParent(staticEnv, false);
                floor.transform.position = new Vector3(zSpec.centerX, -0.25f, zMid);
                floor.transform.localScale = new Vector3(zSpec.width, 0.5f, zSpec.length);
                Renderer floorR = floor.GetComponent<Renderer>();
                floorR.sharedMaterial = !string.IsNullOrEmpty(pal.floorTex)
                    ? StylizedArtFactory.MakeTexturedSurfaceMaterial(pal.floorTex, pal.tileA, zSpec.width, zSpec.length, 4.2f, 0.24f)
                    : StylizedArtFactory.MakeCheckerFloorMaterial(pal.tileA, pal.tileB, zSpec.width, zSpec.length, 2.0f);
                floorR.shadowCastingMode = ShadowCastingMode.Off;

                if (UseCarpetRunners && !zSpec.hasWaveBuilding)
                {
                    StylizedProps.BuildCarpetRunner($"Carpet_Z{r + 1}", staticEnv, new Vector3(zSpec.centerX, 0f, zMid),
                        zSpec.width * 0.36f, zSpec.length - 3.0f, pal.runnerCol);
                }

                // Cutaway Baseboarded Side Walls (with 4.6m archway if branching Side-Wing exists)
                float doorGap = 4.6f;
                float sideSegLen = Mathf.Max(1.0f, (zSpec.length - doorGap) * 0.5f);
                if (zSpec.hasSideWing && !zSpec.sideWingOnRight)
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West_South", staticEnv, new Vector3(leftX - 0.25f, wallH * 0.5f, zStart + sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), pal.wallCol, def.trimColor, pal.wallTex);
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West_North", staticEnv, new Vector3(leftX - 0.25f, wallH * 0.5f, zEnd - sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), pal.wallCol, def.trimColor, pal.wallTex);
                }
                else
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_West", staticEnv, new Vector3(leftX - 0.25f, wallH * 0.5f, zMid),
                        new Vector3(0.55f, wallH, zSpec.length + 0.3f), pal.wallCol, def.trimColor, pal.wallTex);
                }

                if (zSpec.hasSideWing && zSpec.sideWingOnRight)
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East_South", staticEnv, new Vector3(rightX + 0.25f, wallH * 0.5f, zStart + sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), pal.wallCol, def.trimColor, pal.wallTex);
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East_North", staticEnv, new Vector3(rightX + 0.25f, wallH * 0.5f, zEnd - sideSegLen * 0.5f),
                        new Vector3(0.55f, wallH, sideSegLen + 0.15f), pal.wallCol, def.trimColor, pal.wallTex);
                }
                else
                {
                    StylizedProps.BuildStyledWall($"Wall_Z{r + 1}_East", staticEnv, new Vector3(rightX + 0.25f, wallH * 0.5f, zMid),
                        new Vector3(0.55f, wallH, zSpec.length + 0.3f), pal.wallCol, def.trimColor, pal.wallTex);
                }

                // S-bend floor bridge & shoulder walls
                float nextCenterX = (r < zones.Count - 1) ? zones[r + 1].centerX : 0f;
                float nextWidth = (r < zones.Count - 1) ? zones[r + 1].width : 12.8f;
                float nextLeftX = nextCenterX - nextWidth * 0.5f;
                float nextRightX = nextCenterX + nextWidth * 0.5f;

                float unionLeft = Mathf.Min(leftX, nextLeftX);
                float unionRight = Mathf.Max(rightX, nextRightX);
                GameObject bendFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bendFloor.name = $"BendFloor_Z{r + 1}";
                bendFloor.transform.SetParent(staticEnv, false);
                bendFloor.transform.position = new Vector3((unionLeft + unionRight) * 0.5f, -0.245f, zEnd);
                bendFloor.transform.localScale = new Vector3(unionRight - unionLeft, 0.5f, 4.2f);
                Renderer bendR = bendFloor.GetComponent<Renderer>();
                bendR.sharedMaterial = !string.IsNullOrEmpty(pal.floorTex)
                    ? StylizedArtFactory.MakeTexturedSurfaceMaterial(pal.floorTex, pal.tileA, unionRight - unionLeft, 4.2f, 4.2f, 0.24f)
                    : StylizedArtFactory.MakeCheckerFloorMaterial(pal.tileA, pal.tileB, unionRight - unionLeft, 4.2f, 2.0f);
                bendR.shadowCastingMode = ShadowCastingMode.Off;

                if (Mathf.Abs(leftX - nextLeftX) > 0.2f)
                {
                    float segMin = Mathf.Min(leftX, nextLeftX) - 0.25f;
                    float segMax = Mathf.Max(leftX, nextLeftX) + 0.25f;
                    StylizedProps.BuildStyledWall($"ShoulderWall_Left_Z{r + 1}", staticEnv, new Vector3((segMin + segMax) * 0.5f, wallH * 0.5f, zEnd),
                        new Vector3(segMax - segMin, wallH, 0.55f), pal.wallCol, def.trimColor, pal.wallTex);
                }
                if (Mathf.Abs(rightX - nextRightX) > 0.2f)
                {
                    float segMin = Mathf.Min(rightX, nextRightX) - 0.25f;
                    float segMax = Mathf.Max(rightX, nextRightX) + 0.25f;
                    StylizedProps.BuildStyledWall($"ShoulderWall_Right_Z{r + 1}", staticEnv, new Vector3((segMin + segMax) * 0.5f, wallH * 0.5f, zEnd),
                        new Vector3(segMax - segMin, wallH, 0.55f), pal.wallCol, def.trimColor, pal.wallTex);
                }

                float overlapLeft = Mathf.Max(leftX, nextLeftX);
                float overlapRight = Mathf.Min(rightX, nextRightX);
                float gateWidth = Mathf.Max(4.2f, overlapRight - overlapLeft);
                float gateCenterX = (overlapLeft + overlapRight) * 0.5f;

                CheckpointPad cpPad = null;
                if (def.levelNumber >= 2 && r >= 1)
                {
                    float prevLeft = zones[r - 1].centerX - zones[r - 1].width * 0.5f;
                    float prevRight = zones[r - 1].centerX + zones[r - 1].width * 0.5f;
                    float entryX = (Mathf.Max(leftX, prevLeft) + Mathf.Min(rightX, prevRight)) * 0.5f;
                    cpPad = BuildCheckpointPad(dynamicEnv, new Vector3(entryX, 0.03f, zStart + 2.6f), false);
                }

                GameObject fogShroud = null;
                if (r > 0)
                {
                    fogShroud = BuildFogShroud(dynamicEnv, $"FogShroud_Z{r + 1}", new Vector3(zSpec.centerX, 2.55f, zMid),
                        new Vector3(zSpec.width + 1.2f, 0.25f, zSpec.length + 1.0f));
                }

                string unlockMsg = (r == zones.Count - 1) ? "BOSS ARENA UNLOCKED!" : $"{zones[r + 1].zoneName.ToUpper()} UNLOCKED!";
                RoomZoneGate gate = BuildRoomZoneGate(dynamicEnv, $"RoomGate_{r + 1}", new Vector3(gateCenterX, 0f, zEnd),
                    gateWidth, new Color(0.95f, 0.26f, 0.24f), unlockMsg, 5 + def.levelNumber * 2, null, null);

                if (prevGate != null)
                {
                    Level1Bootstrap.SetPrivateField(prevGate, "fogShroudRoot", fogShroud);
                    Level1Bootstrap.SetPrivateField(prevGate, "linkedCheckpoint", cpPad);
                }
                prevGate = gate;

                BuildSharedZoneArchitecture(staticEnv, dynamicEnv, def, r, zSpec, zStart, zEnd, pal.wallCol);

                if (zSpec.hasWaveBuilding)
                    BuildCrimeBuildingWithWaveDoor(staticEnv, dynamicEnv, entities, def, zSpec, zStart, zEnd, gate);

                if (zSpec.hasSideWing)
                    BuildBranchingSideWing(staticEnv, dynamicEnv, entities, def, r, zSpec, zMid, leftX, rightX, wallH, gate);

                PopulateZoneStaticEnemiesAndLoot(entities, def, r, zSpec, zStart, zEnd, gate);

                currentZ = zEnd;
            }

            // BOSS ARENA
            float bossWidth = 12.8f;
            float bossLength = 18.5f;
            float bossZStart = currentZ;
            float bossZEnd = bossZStart + bossLength;
            float bossZMid = (bossZStart + bossZEnd) * 0.5f;

            RoomPalette bPal = GetRoomPalette(99);

            GameObject bossFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bossFloor.name = "Floor_BossArena";
            bossFloor.transform.SetParent(staticEnv, false);
            bossFloor.transform.position = new Vector3(0f, -0.25f, bossZMid);
            bossFloor.transform.localScale = new Vector3(bossWidth, 0.5f, bossLength);
            Renderer bfR = bossFloor.GetComponent<Renderer>();
            bfR.sharedMaterial = !string.IsNullOrEmpty(bPal.floorTex)
                ? StylizedArtFactory.MakeTexturedSurfaceMaterial(bPal.floorTex, bPal.tileA, bossWidth, bossLength, 4.2f, 0.26f)
                : StylizedArtFactory.MakeCheckerFloorMaterial(bPal.tileA, bPal.tileB, bossWidth, bossLength, 2.0f);
            bfR.shadowCastingMode = ShadowCastingMode.Off;

            StylizedProps.BuildStyledWall("Wall_Boss_West", staticEnv, new Vector3(-bossWidth * 0.5f - 0.25f, wallH * 0.5f, bossZMid),
                new Vector3(0.55f, wallH, bossLength + 0.4f), bPal.wallCol, def.trimColor, bPal.wallTex);
            StylizedProps.BuildStyledWall("Wall_Boss_East", staticEnv, new Vector3(bossWidth * 0.5f + 0.25f, wallH * 0.5f, bossZMid),
                new Vector3(0.55f, wallH, bossLength + 0.4f), bPal.wallCol, def.trimColor, bPal.wallTex);
            StylizedProps.BuildStyledWall("Wall_Boss_NorthLeft", staticEnv, new Vector3(-4.7f, wallH * 0.5f, bossZEnd + 0.25f),
                new Vector3(3.6f, wallH, 0.55f), bPal.wallCol, def.trimColor, bPal.wallTex);
            StylizedProps.BuildStyledWall("Wall_Boss_NorthRight", staticEnv, new Vector3(4.7f, wallH * 0.5f, bossZEnd + 0.25f),
                new Vector3(3.6f, wallH, 0.55f), bPal.wallCol, def.trimColor, bPal.wallTex);

            if (UseUrbanDecor)
            {
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(-5.6f, 0f, bossZEnd - 1.8f), 90f);
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(5.6f, 0f, bossZEnd - 1.8f), -90f);
            }
            else
            {
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(-5.2f, 0f, bossZEnd - 1.5f));
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(5.2f, 0f, bossZEnd - 1.5f));
            }
            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(-bossWidth * 0.5f - 0.1f, 0f, bossZEnd + 0.1f), wallH, bPal.wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(bossWidth * 0.5f + 0.1f, 0f, bossZEnd + 0.1f), wallH, bPal.wallCol, def.accentNeonColor);
            StylizedProps.BuildWallSconce(staticEnv, new Vector3(-bossWidth * 0.5f + 0.08f, 1.85f, bossZMid), 90f, def.accentNeonColor);
            StylizedProps.BuildWallSconce(staticEnv, new Vector3(bossWidth * 0.5f - 0.08f, 1.85f, bossZMid), -90f, def.accentNeonColor);
            StylizedProps.BuildWallArtOrWindow(staticEnv, new Vector3(-bossWidth * 0.5f + 0.08f, 1.75f, bossZMid - 4.2f), 90f, new Color(0.20f, 0.24f, 0.34f), new Color(0.75f, 0.90f, 1f), true);
            StylizedProps.BuildWallArtOrWindow(staticEnv, new Vector3(bossWidth * 0.5f - 0.08f, 1.75f, bossZMid - 4.2f), -90f, new Color(0.20f, 0.24f, 0.34f), new Color(0.75f, 0.90f, 1f), true);
            StylizedProps.BuildExitFloorSign(staticEnv, new Vector3(3.6f, 0f, bossZEnd - 2.2f));
            DecorateBossArena(staticEnv, def, bossZStart, bossZMid, bossZEnd);

            BuildChapterExteriorBackdrop(staticEnv, def, -6.0f, bossZEnd + 10.0f);

            if (def.levelNumber >= 2)
            {
                BuildExplosiveBarrel(dynamicEnv, new Vector3(-4.3f, 0f, bossZMid + 0.5f));
                BuildExplosiveBarrel(dynamicEnv, new Vector3(4.3f, 0f, bossZMid + 0.5f));
            }

            CheckpointPad bossCp = BuildCheckpointPad(dynamicEnv, new Vector3(0f, 0.03f, bossZStart + 2.5f), false);
            GameObject bossFog = BuildFogShroud(dynamicEnv, "FogShroud_BossArena", new Vector3(0f, 2.55f, bossZMid),
                new Vector3(bossWidth + 1.0f, 0.25f, bossLength + 0.6f));

            if (prevGate != null)
            {
                Level1Bootstrap.SetPrivateField(prevGate, "fogShroudRoot", bossFog);
                Level1Bootstrap.SetPrivateField(prevGate, "linkedCheckpoint", bossCp);
                prevGate.RequireAllPriorEnemiesCleared();
            }

            SpawnCornermansSponge(entities, new Vector3(-2.6f, 0.55f, bossZStart + 2.8f));
            PowerupType bossPowerup = (def.levelNumber % 2 == 1) ? PowerupType.RageFury : PowerupType.ShockwaveNova;
            PowerupPickup.SpawnInWorld(entities, new Vector3(2.8f, 0f, bossZStart + 3.2f), bossPowerup);

            // Pure 1v1 Solo Boss Showdowns across Chapters 1-5 (zero extra minions alongside the Boss!)
            EnemyController[] backups = new EnemyController[0];

            BossDataSO chapterBossData = Object.Instantiate(Ctx.bossKnucklesData);
            chapterBossData.displayName = def.bossName;
            // Longer, funner 1v1 boxing showdowns (~2.8x Boss HP while keeping attack damage fair & unchanged!)
            chapterBossData.maxHealth = Ctx.bossKnucklesData.maxHealth * def.enemyHpMultiplier * 2.8f;
            chapterBossData.wakeRadius = 8.2f;
            chapterBossData.cashDropCount = 2 + def.levelNumber;
            chapterBossData.cashValue = 5 + def.levelNumber * 2;
            chapterBossData.bodyColor = Color.Lerp(new Color(0.86f, 0.18f, 0.22f), def.accentNeonColor, 0.22f);

            CharacterArchetype bossArch = def.levelNumber == 5 ? CharacterArchetype.MafiaBoss : CharacterArchetype.Boss;
            EnemyController boss = SpawnEnemy(entities, $"Boss_{def.bossName}", chapterBossData,
                new Vector3(0f, 0f, bossZMid + 1.8f), true, 1.48f, 1.0f, def.enemyDamageMultiplier, false, bossArch);
            Level1Bootstrap.SetPrivateField(boss, "bossBackupEnemies", backups);

            ExitGate exitGate = BuildExitGate(dynamicEnv, new Vector3(0f, 0f, bossZEnd + 0.1f), def.bossName);

            // LOW-END ANDROID GPU OPTIMIZATION: disable shadow casting on floors, carpets, decals, and decorative props!
            Renderer[] staticRends = staticEnv.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < staticRends.Length; i++)
            {
                Renderer rdr = staticRends[i];
                if (rdr == null) continue;
                string n = rdr.gameObject.name;
                bool isTallStructure = n.StartsWith("Wall_") || n.StartsWith("ShoulderWall_") || n.StartsWith("CornerPillar");
                if (!isTallStructure)
                {
                    rdr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // CRITICAL OLD-PHONE GPU OPTIMIZATION: Static-batch all non-moving architecture & props into minimal draw calls!
            StaticBatchingUtility.Combine(staticEnv.gameObject);

            return exitGate;
        }

        private void BuildSharedZoneArchitecture(Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def,
            int zoneIdx, ZoneSpec zSpec, float zStart, float zEnd, Color wallCol)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            float leftX = zSpec.centerX - zSpec.width * 0.5f;
            float rightX = zSpec.centerX + zSpec.width * 0.5f;
            const float wallH = 2.7f;

            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(leftX - 0.15f, 0f, zStart + 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(rightX + 0.15f, 0f, zStart + 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(leftX - 0.15f, 0f, zEnd - 0.15f), wallH, wallCol, def.accentNeonColor);
            StylizedProps.BuildCornerPillar(staticEnv, new Vector3(rightX + 0.15f, 0f, zEnd - 0.15f), wallH, wallCol, def.accentNeonColor);

            bool leftOpen = zSpec.hasSideWing && !zSpec.sideWingOnRight;
            bool rightOpen = zSpec.hasSideWing && zSpec.sideWingOnRight;
            bool leftDoor = zSpec.hasWaveBuilding && !zSpec.buildingOnRight;
            bool rightDoor = zSpec.hasWaveBuilding && zSpec.buildingOnRight;

            Color windowTint = def.levelNumber <= 2 ? new Color(0.74f, 0.90f, 1f) : def.accentNeonColor;
            if (!leftOpen && !leftDoor)
            {
                StylizedProps.BuildWallSconce(staticEnv, new Vector3(leftX + 0.06f, 2.05f, zStart + 5.6f), 90f, def.accentNeonColor);
                StylizedProps.BuildWallArtOrWindow(staticEnv, new Vector3(leftX + 0.06f, 1.72f, zMid), 90f, new Color(0.22f, 0.24f, 0.30f), windowTint, UseEmissiveWindows);
                StylizedProps.BuildWallSconce(staticEnv, new Vector3(leftX + 0.06f, 2.05f, zEnd - 3.6f), 90f, def.accentNeonColor);
            }
            if (!rightOpen && !rightDoor)
            {
                StylizedProps.BuildWallSconce(staticEnv, new Vector3(rightX - 0.06f, 2.05f, zStart + 5.6f), -90f, def.accentNeonColor);
                StylizedProps.BuildWallArtOrWindow(staticEnv, new Vector3(rightX - 0.06f, 1.72f, zMid), -90f, new Color(0.22f, 0.24f, 0.30f), windowTint, UseEmissiveWindows);
                StylizedProps.BuildWallSconce(staticEnv, new Vector3(rightX - 0.06f, 2.05f, zEnd - 3.6f), -90f, def.accentNeonColor);
            }

            if (UseUrbanDecor)
            {
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(leftX + 0.7f, 0f, zEnd - 1.6f), 90f);
                StylizedProps.BuildAlleyTrash(staticEnv, new Vector3(rightX - 0.9f, 0f, zEnd - 1.4f), 45f);
            }
            else
            {
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(leftX + 1.0f, 0f, zEnd - 1.4f));
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(rightX - 1.0f, 0f, zEnd - 1.4f));
            }

            // Never place zone cover props on the same wall as a side-wing archway!
            bool placeOnRight = rightOpen ? false : (leftOpen ? true : (zSpec.hasWaveBuilding && !zSpec.buildingOnRight));
            float coverSideX = placeOnRight ? (rightX - 1.55f) : (leftX + 1.55f);
            float coverRot = placeOnRight ? -90f : 90f;

            PopulateChapterZoneProps(staticEnv, dynamicEnv, def, zoneIdx, zSpec, zStart, zEnd, leftX, rightX, coverSideX, coverRot, placeOnRight, leftOpen, leftDoor);

            if (def.levelNumber >= 3 || zSpec.hasWaveBuilding)
            {
                float barrelX = zSpec.centerX + (zSpec.buildingOnRight ? -1.8f : 1.8f);
                BuildExplosiveBarrel(dynamicEnv, new Vector3(barrelX, 0f, zMid + 1.2f));
                if (def.levelNumber >= 3)
                {
                    BuildExplosiveBarrel(dynamicEnv, new Vector3(zSpec.centerX - (barrelX - zSpec.centerX), 0f, zMid - 3.2f));
                }
            }
        }

        private void BuildChapterExteriorBackdrop(Transform staticEnv, LevelDefinitionSO def, float zMin, float zMax)
        {
            float totalLen = (zMax - zMin) + 28f;
            float zMid = (zMin + zMax) * 0.5f;

            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "CityExteriorDeck";
            deck.transform.SetParent(staticEnv, false);
            deck.transform.position = new Vector3(0f, -1.65f, zMid);
            deck.transform.localScale = new Vector3(84f, 0.5f, totalLen);
            DestroyCollider(deck);
            Color deckCol = Color.Lerp(new Color(0.18f, 0.20f, 0.28f), def.accentNeonColor, 0.08f);
            Renderer deckR = deck.GetComponent<Renderer>();
            deckR.sharedMaterial = StylizedArtFactory.MakeTexturedSurfaceMaterial("Ch1_Alley_Asphalt", deckCol, 84f, totalLen, 7.5f, 0.16f);
            deckR.receiveShadows = false;
            deckR.shadowCastingMode = ShadowCastingMode.Off;

            int variant = 0;
            for (float z = zMin; z <= zMax; z += 18f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float bx = side * (22.0f + ((Mathf.Abs(Mathf.RoundToInt(z)) % 3) * 2.0f));
                    StylizedProps.BuildSkylineBuilding(staticEnv, new Vector3(bx, -1.4f, z), side < 0 ? 90f : -90f, variant++);
                }
            }
        }

        private void BuildCrimeBuildingWithWaveDoor(Transform staticEnv, Transform dynamicEnv, Transform entities, LevelDefinitionSO def,
            ZoneSpec zSpec, float zStart, float zEnd, RoomZoneGate roomGate)
        {
            float zMid = (zStart + zEnd) * 0.5f + 0.8f;
            float sideSign = zSpec.buildingOnRight ? 1f : -1f;
            float wallEdgeX = zSpec.centerX + sideSign * (zSpec.width * 0.5f);

            GameObject bldg = new GameObject($"Building_{zSpec.buildingSign}");
            bldg.transform.SetParent(staticEnv, false);
            bldg.transform.position = new Vector3(wallEdgeX + sideSign * 2.1f, 0f, zMid);

            Color facadeCol = new Color(0.84f, 0.78f, 0.72f);
            Color roofCol = new Color(0.32f, 0.36f, 0.44f);

            MakeBox("BuildingMass_Upper", bldg.transform, new Vector3(sideSign * 0.6f, 3.6f, 0f), new Vector3(4.6f, 4.2f, 9.2f), facadeCol);
            MakeBox("RoofLedge", bldg.transform, new Vector3(sideSign * 0.4f, 5.8f, 0f), new Vector3(5.0f, 0.38f, 9.6f), roofCol, false);

            Color winGlow = new Color(1f, 0.88f, 0.42f);
            for (int w = -1; w <= 1; w++)
            {
                GameObject win = MakeBox($"Window_{w}", bldg.transform, new Vector3(-sideSign * 1.72f, 4.1f, w * 2.5f),
                    new Vector3(0.14f, 1.15f, 1.45f), winGlow, false);
                DestroyCollider(win);
            }

            float doorFaceX = wallEdgeX - sideSign * 0.45f;
            StylizedProps.BuildHazardZoneStripes(staticEnv, new Vector3(doorFaceX - sideSign * 1.35f, 0f, zMid), 2.3f, 3.8f);

            Transform doorFrame = new GameObject("WaveDoorFrame").transform;
            doorFrame.SetParent(dynamicEnv, false);
            doorFrame.position = new Vector3(doorFaceX, 0f, zMid);

            MakeBox("FrameLeft", doorFrame, new Vector3(0f, 1.4f, -1.65f), new Vector3(0.6f, 2.8f, 0.45f), roofCol);
            MakeBox("FrameRight", doorFrame, new Vector3(0f, 1.4f, 1.65f), new Vector3(0.6f, 2.8f, 0.45f), roofCol);
            MakeBox("FrameHeader", doorFrame, new Vector3(0f, 2.95f, 0f), new Vector3(0.75f, 0.5f, 3.8f), roofCol);

            GameObject darkInside = MakeBox("DoorInteriorDark", doorFrame, new Vector3(sideSign * 0.45f, 1.35f, 0f),
                new Vector3(0.4f, 2.7f, 2.85f), new Color(0.06f, 0.06f, 0.10f), false);
            DestroyCollider(darkInside);

            GameObject doorSlab = MakeBox("SlidingDoorSlab", doorFrame, new Vector3(0.05f * -sideSign, 1.35f, 0f),
                new Vector3(0.22f, 2.65f, 2.8f), new Color(0.95f, 0.72f, 0.16f));
            DestroyCollider(doorSlab);

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "AlarmBeacon";
            beacon.transform.SetParent(doorFrame, false);
            beacon.transform.localPosition = new Vector3(-sideSign * 0.35f, 3.35f, 0f);
            beacon.transform.localScale = Vector3.one * 0.48f;
            DestroyCollider(beacon);
            SetColor(beacon, new Color(1f, 0.2f, 0.2f), false);

            BuildCrispWorldSignboard(doorFrame, "WaveDoorSign", new Vector3(-sideSign * 0.45f, 4.05f, 0f),
                Quaternion.Euler(42f, 0f, 0f), zSpec.buildingSign, new Color(1f, 0.90f, 0.24f), new Color(1f, 0.72f, 0.14f), 3.6f, 0.85f);

            GameObject trigObj = new GameObject($"WaveTrigger_{zSpec.buildingSign}");
            trigObj.transform.SetParent(dynamicEnv, false);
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

        private void BuildBranchingSideWing(Transform staticEnv, Transform dynamicEnv, Transform entities, LevelDefinitionSO def, int zoneIdx,
            ZoneSpec zSpec, float zMid, float leftX, float rightX, float wallH, RoomZoneGate mainGate)
        {
            float sideSign = zSpec.sideWingOnRight ? 1f : -1f;
            float wingW = 11.4f;
            float wingL = 11.0f;
            float doorEdgeX = zSpec.sideWingOnRight ? rightX : leftX;
            float wingCenterX = doorEdgeX + sideSign * (wingW * 0.5f + 0.25f);

            RoomPalette wingPal = GetRoomPalette(zoneIdx);
            Color wFloorTint = Color.Lerp(wingPal.tileA, new Color(0.55f, 0.65f, 0.78f), 0.25f);
            Color wWall = Color.Lerp(wingPal.wallCol, new Color(0.45f, 0.56f, 0.72f), 0.28f);

            GameObject wFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wFloor.name = $"Floor_SideWing_Z{zoneIdx + 1}_{zSpec.sideWingName}";
            wFloor.transform.SetParent(staticEnv, false);
            wFloor.transform.position = new Vector3(wingCenterX, -0.25f, zMid);
            wFloor.transform.localScale = new Vector3(wingW, 0.5f, wingL);
            Renderer wfR = wFloor.GetComponent<Renderer>();
            wfR.sharedMaterial = !string.IsNullOrEmpty(wingPal.floorTex)
                ? StylizedArtFactory.MakeTexturedSurfaceMaterial(wingPal.floorTex, wFloorTint, wingW, wingL, 4.0f, 0.24f)
                : StylizedArtFactory.MakeCheckerFloorMaterial(wFloorTint, Color.Lerp(wFloorTint, Color.black, 0.14f), wingW, wingL, 2.0f);
            wfR.shadowCastingMode = ShadowCastingMode.Off;

            GameObject bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridge.name = $"Threshold_SideWing_Z{zoneIdx + 1}";
            bridge.transform.SetParent(staticEnv, false);
            bridge.transform.position = new Vector3(doorEdgeX + sideSign * 0.15f, -0.245f, zMid);
            bridge.transform.localScale = new Vector3(2.2f, 0.5f, 4.6f);
            Renderer brR = bridge.GetComponent<Renderer>();
            brR.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.44f, 0.48f, 0.56f), 0.22f);
            brR.shadowCastingMode = ShadowCastingMode.Off;

            float farX = wingCenterX + sideSign * (wingW * 0.5f + 0.25f);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_Far", staticEnv, new Vector3(farX, wallH * 0.5f, zMid),
                new Vector3(0.55f, wallH, wingL + 0.5f), wWall, def.trimColor, wingPal.wallTex);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_North", staticEnv, new Vector3(wingCenterX, wallH * 0.5f, zMid + wingL * 0.5f + 0.25f),
                new Vector3(wingW + 0.6f, wallH, 0.55f), wWall, def.trimColor, wingPal.wallTex);
            StylizedProps.BuildStyledWall($"Wall_Wing{zoneIdx + 1}_South", staticEnv, new Vector3(wingCenterX, wallH * 0.5f, zMid - wingL * 0.5f - 0.25f),
                new Vector3(wingW + 0.6f, wallH, 0.55f), wWall, def.trimColor, wingPal.wallTex);

            Color frameDark = new Color(0.18f, 0.22f, 0.30f);
            MakeBox($"ArchPillar_S_{zoneIdx}", staticEnv, new Vector3(doorEdgeX + sideSign * 0.25f, wallH * 0.5f, zMid - 2.35f),
                new Vector3(0.75f, wallH + 0.2f, 0.45f), frameDark);
            MakeBox($"ArchPillar_N_{zoneIdx}", staticEnv, new Vector3(doorEdgeX + sideSign * 0.25f, wallH * 0.5f, zMid + 2.35f),
                new Vector3(0.75f, wallH + 0.2f, 0.45f), frameDark);

            // Clear glowing golden directional strip at the side-wing doorway so players always spot the keycard room!
            GameObject wingGuideStrip = MakeBox($"SideWingGuideStrip_Z{zoneIdx + 1}", staticEnv,
                new Vector3(doorEdgeX - sideSign * 0.65f, 0.025f, zMid), new Vector3(1.5f, 0.05f, 2.2f), new Color(1f, 0.84f, 0.16f), false);
            DestroyCollider(wingGuideStrip);
            wingGuideStrip.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.16f), 0.7f, 0.2f, true);
            wingGuideStrip.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            if (UseUrbanDecor)
            {
                StylizedProps.BuildDumpster(staticEnv, new Vector3(wingCenterX + sideSign * 2.2f, 0f, zMid + 3.8f), zSpec.sideWingOnRight ? -90f : 90f);
                StylizedProps.BuildCrateStack(staticEnv, new Vector3(wingCenterX + sideSign * 1.2f, 0f, zMid - 4.0f), 12f);
                StylizedProps.BuildBarrelProp(staticEnv, new Vector3(wingCenterX - sideSign * 3.6f, 0f, zMid + 3.9f));
                StylizedProps.BuildAlleyTrash(staticEnv, new Vector3(wingCenterX - sideSign * 3.6f, 0f, zMid - 3.9f), 30f);
            }
            else
            {
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(wingCenterX - sideSign * 3.8f, 0f, zMid + 4.1f));
                StylizedProps.BuildPottedPlant(staticEnv, new Vector3(wingCenterX - sideSign * 3.8f, 0f, zMid - 4.1f));
                StylizedProps.BuildOfficeDesk(staticEnv, new Vector3(wingCenterX + sideSign * 2.2f, 0f, zMid + 3.6f), zSpec.sideWingOnRight ? -90f : 90f);
                StylizedProps.BuildLockers(staticEnv, new Vector3(wingCenterX + sideSign * 1.2f, 0f, zMid - 4.2f), 0f);
            }
            BuildExplosiveBarrel(dynamicEnv, new Vector3(wingCenterX, 0f, zMid - 2.0f));

            SpawnCornermansSponge(entities, new Vector3(wingCenterX + sideSign * 3.5f, 0.55f, zMid - 3.6f));
            PowerupType wingPowerup = (zoneIdx % 2 == 0) ? PowerupType.ShockwaveNova : PowerupType.RageFury;
            PowerupPickup.SpawnInWorld(entities, new Vector3(wingCenterX + sideSign * 3.2f, 0f, zMid + 3.1f), wingPowerup);

            float deepZOffset = (zoneIdx % 2 == 0) ? 2.6f : -2.6f;
            int[] guardCodes = (zSpec.sideWingEnemies != null && zSpec.sideWingEnemies.Length > 0) ? zSpec.sideWingEnemies : new int[] { 0, 0 };
            for (int g = 0; g < guardCodes.Length; g++)
            {
                // Position guards between the archway and the deep keycard pedestal so players fight to earn it
                float gx = wingCenterX + sideSign * (g % 2 == 0 ? 0.4f : 2.3f);
                float gz = zMid + ((g - (guardCodes.Length - 1) * 0.5f) * 2.1f) + deepZOffset * 0.35f;
                SpawnEnemyByCode(entities, $"WingGuard_Z{zoneIdx + 1}_{g + 1}", guardCodes[g], new Vector3(gx, 0f, gz), def);
            }

            Vector3 keyPos = new Vector3(wingCenterX + sideSign * 4.1f, 0f, zMid + deepZOffset);
            GameObject keyPed = MakeBox($"KeycardPedestal_Z{zoneIdx + 1}", staticEnv, keyPos + new Vector3(0f, 0.14f, 0f), new Vector3(1.10f, 0.28f, 1.10f), new Color(0.18f, 0.22f, 0.32f), false);
            DestroyCollider(keyPed);
            GameObject keyRim = MakeBox("PedestalGoldTop", keyPed.transform, new Vector3(0f, 0.54f, 0f), new Vector3(1.06f, 0.16f, 1.06f), new Color(1f, 0.84f, 0.16f), false);
            DestroyCollider(keyRim);
            keyRim.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.16f), 0.7f, 0.3f, true);

            GameObject keyObj = new GameObject($"GoldenKeycard_Z{zoneIdx + 1}");
            keyObj.transform.SetParent(entities, false);
            keyObj.transform.position = keyPos;
            SphereCollider trig = keyObj.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.6f;

            GameObject cardVis = new GameObject("KeycardVisual");
            cardVis.transform.SetParent(keyObj.transform, false);
            cardVis.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            cardVis.transform.localRotation = Quaternion.Euler(14f, 0f, 10f);
            GameObject cardBody = MakeBox("CardPlate", cardVis.transform, Vector3.zero, new Vector3(1.15f, 0.72f, 0.12f), new Color(1f, 0.84f, 0.14f), false);
            DestroyCollider(cardBody);
            cardBody.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.84f, 0.14f), 0.65f, 0.45f, true);
            GameObject stripe = MakeBox("MagStripe", cardVis.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.17f, 0.16f, 0.14f), new Color(0.12f, 0.14f, 0.20f), false);
            DestroyCollider(stripe);
            GameObject chip = MakeBox("Chip", cardVis.transform, new Vector3(-0.28f, -0.10f, 0f), new Vector3(0.24f, 0.20f, 0.15f), new Color(0.22f, 0.92f, 1f), false);
            DestroyCollider(chip);

            KeycardPickup pickup = keyObj.AddComponent<KeycardPickup>();
            pickup.Configure(mainGate, zSpec.sideWingName, cardVis.transform);

            // Sleek Keycard Reader mounted on the locked gate — NO duplicate overhead billboard text!
            // Walking up to the gate displays ONE crisp "LOCKED — KEYCARD NEEDED" prompt.
            if (mainGate != null)
            {
                GameObject reader = MakeBox("KeycardReaderBox", mainGate.transform, new Vector3(1.85f, 1.45f, -0.35f), new Vector3(0.42f, 0.58f, 0.24f), new Color(0.16f, 0.20f, 0.28f), false);
                DestroyCollider(reader);
                GameObject led = MakeBox("KeycardStatusLED", reader.transform, new Vector3(0f, 0.22f, -0.46f), new Vector3(0.62f, 0.26f, 0.25f), new Color(1f, 0.18f, 0.22f), false);
                DestroyCollider(led);
                mainGate.ConfigureKeycardRequirement(led.GetComponent<Renderer>(), zSpec.sideWingOnRight ? "RIGHT" : "LEFT");
            }
        }

        private void PopulateZoneStaticEnemiesAndLoot(Transform entities, LevelDefinitionSO def, int zoneIdx,
            ZoneSpec zSpec, float zStart, float zEnd, RoomZoneGate gate)
        {
            for (int i = 0; i < zSpec.staticEnemyCount; i++)
            {
                float minZ = zoneIdx == 0 ? (zStart + 7.5f) : (zStart + 4.5f);
                float maxZ = zEnd - 3.2f;
                float zPos = Mathf.Lerp(minZ, maxZ, (i + 0.5f) / Mathf.Max(1, zSpec.staticEnemyCount));
                float xPos = zSpec.centerX + ((i % 2 == 0) ? -1.6f : 1.6f);
                int code = 0;
                if (def.levelNumber >= 2 && i % 2 == 1) code = 1;
                if (def.levelNumber >= 3 && i == zSpec.staticEnemyCount - 1) code = 2;

                EnemyController ec = SpawnEnemyByCode(entities, $"Z{zoneIdx + 1}_Lookout_{i + 1}", code, new Vector3(xPos, 0f, zPos), def);
                if (gate != null) gate.RegisterEnemy(ec);
            }

            LootPickup.SpawnRuntimeCash(new Vector3(zSpec.centerX, 0.45f, zoneIdx == 0 ? 7.5f : zStart + 4.2f), 6 + def.levelNumber * 2);

            float pX = zSpec.centerX + ((zoneIdx % 2 == 0) ? 2.1f : -2.1f);
            float pZ = zoneIdx == 0 ? 11.2f : Mathf.Lerp(zStart, zEnd, 0.52f);
            PowerupType[] cycle = new PowerupType[] { PowerupType.RageFury, PowerupType.SpeedOverdrive, PowerupType.ShockwaveNova, PowerupType.MedkitShield };
            if (zoneIdx == 0 || zoneIdx % 2 == 0 || zSpec.hasWaveBuilding)
            {
                PowerupType chosen = cycle[(zoneIdx + def.levelNumber - 1) % cycle.Length];
                PowerupPickup.SpawnInWorld(entities, new Vector3(pX, 0f, pZ), chosen);
            }

            if (zoneIdx > 0 && zoneIdx % 2 == 1)
            {
                SpawnCornermansSponge(entities, new Vector3(zSpec.centerX - 2.2f, 0.55f, (zStart + zEnd) * 0.5f - 2.5f));
            }
        }

        protected EnemyController SpawnEnemyByCode(Transform parent, string name, int code, Vector3 pos, LevelDefinitionSO def)
        {
            EnemyDataSO d = code == 2 ? Ctx.armoredBouncerData : (code == 1 || code == 4 ? Ctx.fastKnifeThugData : Ctx.basicThugData);
            CharacterArchetype arch = code == 2 ? CharacterArchetype.ArmoredBouncer
                : (code == 1 ? CharacterArchetype.FastKnifeThug
                    : (code == 3 ? CharacterArchetype.SuitBodyguard
                        : (code == 4 ? CharacterArchetype.BloodhoundRival : CharacterArchetype.StreetThug)));
            float scale = code == 2 ? 1.15f : (code == 4 ? 1.10f : (code == 3 ? 1.08f : (code == 1 ? 0.96f : 1.02f)));
            float hpMult = def.enemyHpMultiplier * (code == 4 ? 1.35f : (code == 3 ? 1.15f : 1.0f));
            return SpawnEnemy(parent, name, d, pos, false, scale, hpMult, def.enemyDamageMultiplier, code == 1, arch);
        }

        protected EnemyController SpawnEnemy(Transform parent, string name, EnemyDataSO data, Vector3 pos, bool isBoss, float scale,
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

            Color outfitCol = archetype == CharacterArchetype.StreetThug
                ? new Color(0.92f, 0.44f, 0.16f)
                : (archetype == CharacterArchetype.FastKnifeThug
                    ? new Color(0.84f, 0.22f, 0.62f)
                    : (archetype == CharacterArchetype.ArmoredBouncer
                        ? new Color(0.24f, 0.36f, 0.62f)
                        : (archetype == CharacterArchetype.SuitBodyguard
                            ? new Color(0.14f, 0.16f, 0.22f)
                            : (archetype == CharacterArchetype.BloodhoundRival
                                ? new Color(0.62f, 0.12f, 0.16f)
                                : (archetype == CharacterArchetype.MafiaBoss
                                    ? new Color(0.94f, 0.94f, 0.96f)
                                    : data.bodyColor)))));

            CharacterAnimatorRig rig = CharacterAnimatorRig.BuildHumanoidOn(enemyObj, archetype, outfitCol, scale);

            // Crisp hollow amber/yellow-orange (#FFB300) warning ring mesh (NEVER a solid red disc!)
            GameObject ring = new GameObject("TelegraphDangerRing");
            ring.transform.SetParent(enemyObj.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            ring.transform.localScale = new Vector3(2.2f, 1f, 2.2f);
            MeshFilter ringMf = ring.AddComponent<MeshFilter>();
            ringMf.sharedMesh = GetSharedHollowWarningRingMesh();
            MeshRenderer ringRend = ring.AddComponent<MeshRenderer>();
            ringRend.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.70f, 0.0f), 0.1f, 0f, true);
            ringRend.shadowCastingMode = ShadowCastingMode.Off;
            ringRend.receiveShadows = false;

            GameObject zzz = BuildCrispWorldLabel(enemyObj.transform, new Vector3(0f, 2.35f * scale, 0f), "Zzz", new Color(0.35f, 0.85f, 1f), 4.2f);

            GameObject hpRoot = new GameObject("FloatingHpBar");
            hpRoot.transform.SetParent(enemyObj.transform, false);
            hpRoot.transform.localPosition = new Vector3(0f, 2.15f * scale, 0f);
            GameObject hpBg = MakeBox("HpBg", hpRoot.transform, Vector3.zero, new Vector3(1.15f * scale, 0.14f, 0.05f), new Color(0.14f, 0.14f, 0.18f), false);
            DestroyCollider(hpBg);

            GameObject hpFillPivot = new GameObject("HpFillWrapper");
            hpFillPivot.transform.SetParent(hpRoot.transform, false);
            hpFillPivot.transform.localScale = new Vector3(1.08f * scale, 0.10f, 0.07f);
            GameObject hpFill = MakeBox("HpFill", hpFillPivot.transform, Vector3.zero, Vector3.one, isBoss ? new Color(1f, 0.22f, 0.20f) : new Color(0.96f, 0.30f, 0.22f), false);
            DestroyCollider(hpFill);

            // Overhead Shield Bar stacked cleanly above HP bar (visible while armored/shielded)
            GameObject shieldBar = MakeBox("ShieldBar", hpRoot.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.10f * scale, 0.08f, 0.07f), new Color(0.20f, 0.90f, 1f), true);
            DestroyCollider(shieldBar);

            EnemyController ec = enemyObj.AddComponent<EnemyController>();
            Level1Bootstrap.SetPrivateField(ec, "data", data);
            Level1Bootstrap.SetPrivateField(ec, "isBoss", isBoss);
            Level1Bootstrap.SetPrivateField(ec, "visualRoot", rig.visualRoot);
            Level1Bootstrap.SetPrivateField(ec, "animatorRig", rig);
            Level1Bootstrap.SetPrivateField(ec, "armorShieldVisual", rig.armorShieldVisual);
            Level1Bootstrap.SetPrivateField(ec, "shieldBarRoot", shieldBar);
            Level1Bootstrap.SetPrivateField(ec, "telegraphRing", ring.transform);
            Level1Bootstrap.SetPrivateField(ec, "telegraphRingRenderer", ringRend);
            Level1Bootstrap.SetPrivateField(ec, "sleepIndicator", zzz);
            Level1Bootstrap.SetPrivateField(ec, "hpBarFill", hpFill.transform);
            Level1Bootstrap.SetPrivateField(ec, "hpBarRoot", hpRoot);

            Level1Bootstrap.SendPrivateMethod(ec, "Awake");
            ec.ApplyDifficultyScaling(hpMult, dmgMult, fastDash);
            return ec;
        }

        protected static RoomZoneGate BuildRoomZoneGate(Transform parent, string name, Vector3 pos, float width,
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

        protected static GameObject BuildFogShroud(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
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
                    i % 2 == 0 ? fogA : fogB, false);
                DestroyCollider(slat);
                Renderer r = slat.GetComponent<Renderer>();
                if (r != null) r.receiveShadows = false;
            }

            GameObject edge = MakeBox("FogLeadEdge", fogRoot.transform,
                new Vector3(0f, 0.04f, -scale.z * 0.5f + 0.15f),
                new Vector3(scale.x, scale.y + 0.08f, 0.24f),
                new Color(1f, 0.78f, 0.18f), false);
            DestroyCollider(edge);
            Renderer edgeR = edge.GetComponent<Renderer>();
            if (edgeR != null)
            {
                edgeR.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.78f, 0.18f), 0.5f, 0f, true);
                edgeR.receiveShadows = false;
            }
            return fogRoot;
        }

        private static Mesh sharedHollowWarningRingMesh;

        protected static Mesh GetSharedHollowWarningRingMesh()
        {
            if (sharedHollowWarningRingMesh != null) return sharedHollowWarningRingMesh;
            const int segs = 32;
            const float innerR = 0.78f;
            const float outerR = 1.00f;
            Mesh m = new Mesh { name = "HollowAmberWarningRing" };
            Vector3[] verts = new Vector3[segs * 2];
            Vector3[] norms = new Vector3[segs * 2];
            int[] tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2]     = new Vector3(c * innerR, 0f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
                norms[i * 2]     = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;

                int next = (i + 1) % segs;
                int t = i * 6;
                tris[t]     = i * 2;
                tris[t + 1] = next * 2 + 1;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2;
                tris[t + 5] = next * 2 + 1;
            }
            m.vertices = verts;
            m.normals = norms;
            m.triangles = tris;
            m.RecalculateBounds();
            sharedHollowWarningRingMesh = m;
            return sharedHollowWarningRingMesh;
        }

        protected static CheckpointPad BuildCheckpointPad(Transform parent, Vector3 pos, bool startReady)
        {
            GameObject cpRoot = new GameObject("CheckpointPad");
            cpRoot.transform.SetParent(parent, false);
            cpRoot.transform.position = pos;

            GameObject frame = MakeBox("PadFrame", cpRoot.transform, new Vector3(0f, 0.02f, 0f), new Vector3(2.8f, 0.04f, 1.45f), new Color(0.12f, 0.16f, 0.24f), false);
            DestroyCollider(frame);
            GameObject strip = MakeBox("PadGlow", cpRoot.transform, new Vector3(0f, 0.045f, 0f), new Vector3(2.55f, 0.03f, 1.20f), new Color(0.22f, 0.84f, 1f), false);
            DestroyCollider(strip);

            GameObject lblObj = BuildCrispWorldLabel(cpRoot.transform, new Vector3(0f, 0.10f, 0f), "CHECKPOINT", Color.white, 3.6f);
            lblObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            SphereCollider trig = cpRoot.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.45f;

            CheckpointPad cp = cpRoot.AddComponent<CheckpointPad>();
            cp.Configure(strip.GetComponent<Renderer>(), startReady, lblObj);
            return cp;
        }

        protected static void BuildExplosiveBarrel(Transform parent, Vector3 pos)
        {
            GameObject root = new GameObject("ExplosiveOilBarrel");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            GameObject model = StylizedProps.SpawnPropPrefab("Prop_BarrelExplosive", root.transform, pos, 0f, 1.0f);
            if (model != null)
            {
                // Crisp crimson/amber danger ring + bright red tint so players immediately spot explosive barrels!
                Renderer[] rs = model.GetComponentsInChildren<Renderer>();
                Material dangerMat = StylizedArtFactory.MakeSolidMaterial(new Color(0.92f, 0.18f, 0.16f), 0.38f, 0.08f, false);
                for (int i = 0; i < rs.Length; i++) rs[i].sharedMaterial = dangerMat;

                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                band.name = "HazardBand";
                band.transform.SetParent(root.transform, false);
                band.transform.localPosition = new Vector3(0f, 0.62f, 0f);
                band.transform.localScale = new Vector3(0.98f, 0.14f, 0.98f);
                DestroyCollider(band);
                SetColor(band, new Color(1f, 0.84f, 0.14f), false);
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                fallback.transform.SetParent(root.transform, false);
                fallback.transform.localPosition = Vector3.up * 0.62f;
                fallback.transform.localScale = new Vector3(0.90f, 0.62f, 0.90f);
                DestroyCollider(fallback);
                SetColor(fallback, new Color(0.92f, 0.18f, 0.16f), true);
            }

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.62f, 0f);
            col.radius = 0.52f;
            col.height = 1.24f;

            root.AddComponent<ExplosiveBarrel>();
        }

        protected static ExitGate BuildExitGate(Transform parent, Vector3 pos, string bossName)
        {
            GameObject gateRoot = new GameObject("ExitGate_NorthGoal");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;

            MakeBox("GatePillar_Left", gateRoot.transform, new Vector3(-3.0f, 1.5f, 0f), new Vector3(0.65f, 3f, 0.8f), new Color(0.28f, 0.30f, 0.36f));
            MakeBox("GatePillar_Right", gateRoot.transform, new Vector3(3.0f, 1.5f, 0f), new Vector3(0.65f, 3f, 0.8f), new Color(0.28f, 0.30f, 0.36f));

            GameObject strip = MakeBox("GateFloorStrip", gateRoot.transform, new Vector3(0f, 0.03f, -0.5f), new Vector3(5.6f, 0.05f, 1.0f), new Color(0.92f, 0.22f, 0.22f), false);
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
            Level1Bootstrap.SetPrivateField(gate, "gateBarVisual", barsRoot);
            Level1Bootstrap.SetPrivateField(gate, "gateRenderers", rends);
            Level1Bootstrap.SetPrivateField(gate, "blockingCollider", blockCol);

            BuildCrispWorldSignboard(gateRoot.transform, "ExitGateSign", new Vector3(0f, 3.15f, -0.35f),
                Quaternion.Euler(50f, 0f, 0f), $"EXIT\nBEAT {bossName.ToUpper()}", new Color(1f, 0.92f, 0.30f), new Color(0.20f, 0.92f, 0.48f), 5.2f, 1.25f);
            return gate;
        }

        protected static void SpawnCornermansSponge(Transform parent, Vector3 pos)
        {
            GameObject sponge = new GameObject("CornermansSponge_HealPickup");
            sponge.transform.SetParent(parent, false);
            sponge.transform.position = pos;

            GameObject hBar = MakeBox("CrossH", sponge.transform, Vector3.zero, new Vector3(0.85f, 0.28f, 0.28f), new Color(0.18f, 0.85f, 1f), false);
            GameObject vBar = MakeBox("CrossV", sponge.transform, Vector3.zero, new Vector3(0.28f, 0.28f, 0.85f), new Color(0.18f, 0.85f, 1f), false);
            DestroyCollider(hBar);
            DestroyCollider(vBar);

            SphereCollider sc = sponge.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.75f;

            LootPickup lp = sponge.AddComponent<LootPickup>();
            Level1Bootstrap.SetPrivateField(lp, "lootType", LootType.CornermansSponge);
            Level1Bootstrap.SetPrivateField(lp, "healPercent", 0.25f);
            Level1Bootstrap.SetPrivateField(lp, "grantOneHitShield", true);

            BuildCrispWorldLabel(sponge.transform, new Vector3(0f, 0.78f, 0f), "HEAL + SHIELD", new Color(0.2f, 0.92f, 1f), 3.1f);
        }

        protected static void BuildCrispWorldSignboard(Transform parent, string name, Vector3 localPos, Quaternion localRot,
            string text, Color textColor, Color borderColor, float width, float height)
        {
            GameObject board = new GameObject(name);
            board.transform.SetParent(parent, false);
            board.transform.localPosition = localPos;
            board.transform.localRotation = localRot;

            GameObject rim = MakeBox("SignRim", board.transform, Vector3.zero, new Vector3(width + 0.16f, height + 0.16f, 0.06f), borderColor, false);
            DestroyCollider(rim);
            GameObject back = MakeBox("SignBack", board.transform, new Vector3(0f, 0f, -0.02f), new Vector3(width, height, 0.06f), new Color(0.05f, 0.08f, 0.15f), false);
            DestroyCollider(back);

            GameObject txtObj = new GameObject("SignText");
            txtObj.transform.SetParent(board.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.07f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            if (UILabel.DisplayTmpFont != null) tmp.font = UILabel.DisplayTmpFont;
            if (UILabel.DisplayOutlineMaterial != null) tmp.fontSharedMaterial = UILabel.DisplayOutlineMaterial;
            tmp.text = text;
            tmp.fontSize = 4.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.richText = false;
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
        }

        protected static GameObject BuildCrispWorldLabel(Transform parent, Vector3 localPos, string text, Color color, float fontSize)
        {
            GameObject go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            if (UILabel.DisplayTmpFont != null) tmp.font = UILabel.DisplayTmpFont;
            if (UILabel.DisplayOutlineMaterial != null) tmp.fontSharedMaterial = UILabel.DisplayOutlineMaterial;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.richText = false;
            tmp.color = color;
            tmp.sortingOrder = 40;
            return go;
        }

        protected static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool castShadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            SetColor(go, color, castShadows);
            return go;
        }

        protected static void SetColor(GameObject go, Color c, bool castShadows = true)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(c, 0.28f);
                if (!castShadows) r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        protected static void DestroyCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
        }
    }
}
