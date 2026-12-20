#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 1: Back Alley & Loan Office (Boss: Knuckles).
    /// Rescued twilight urban alley theme: weathered dusk asphalt floor, warm brick alley walls,
    /// KayKit dumpsters, wooden cargo crate stacks, oil barrels, fire hydrants, streetlamps, and skyline.
    /// </summary>
    public sealed class Chapter1_BackAlleyBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 1;
        protected override bool UseUrbanDecor => true;
        protected override bool UseCarpetRunners => false;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "South Alley Entrance", centerX = 0f, width = 9.0f, length = 20f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = false
                },
                new ZoneSpec
                {
                    zoneName = "Loan Office Courtyard", centerX = 4.2f, width = 12.6f, length = 20f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "LOAN OFFICE",
                    staticEnemyCount = 2,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "BACK ALLEY STASH",
                    sideWingEnemies = new int[] { 0, 2, 0 },
                    doorWaves = new List<int[]> { new int[] { 0, 1, 0 }, new int[] { 0, 1, 2, 0 } }
                }
            };
        }

        protected override RoomPalette GetRoomPalette(int roomIndex)
        {
            if (roomIndex == 99)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.54f, 0.58f, 0.68f),
                    tileB = new Color(0.46f, 0.50f, 0.60f),
                    wallCol = new Color(0.76f, 0.52f, 0.44f),
                    runnerCol = new Color(0.24f, 0.44f, 0.72f),
                    floorTex = "Ch1_Alley_Asphalt",
                    wallTex = "Ch1_Alley_Brick"
                };
            }
            if (roomIndex % 2 == 0)
            {
                return new RoomPalette
                {
                    // Mid-value dusk asphalt (35-50% luminance) + warm alley brick walls!
                    tileA = new Color(0.58f, 0.62f, 0.70f),
                    tileB = new Color(0.50f, 0.54f, 0.62f),
                    wallCol = new Color(0.84f, 0.56f, 0.46f),
                    runnerCol = new Color(0.42f, 0.46f, 0.56f),
                    floorTex = "Ch1_Alley_Asphalt",
                    wallTex = "Ch1_Alley_Brick"
                };
            }
            return new RoomPalette
            {
                tileA = new Color(0.56f, 0.60f, 0.68f),
                tileB = new Color(0.48f, 0.52f, 0.60f),
                wallCol = new Color(0.74f, 0.56f, 0.50f),
                runnerCol = new Color(0.32f, 0.44f, 0.62f),
                floorTex = "Ch1_Alley_Asphalt",
                wallTex = "Ch1_Alley_Brick"
            };
        }

        protected override void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            if (zoneIdx == 0)
            {
                // Authentic Back Alley street props — ZERO office desks or hospital tiles!
                StylizedProps.BuildDumpster(staticEnv, new Vector3(rightX - 1.15f, 0f, zStart + 4.4f), -90f);
                StylizedProps.BuildCrateStack(staticEnv, new Vector3(rightX - 1.35f, 0f, zStart + 10.0f), 14f);
                StylizedProps.BuildBarrelProp(staticEnv, new Vector3(rightX - 0.95f, 0f, zStart + 14.2f), 0f);
                StylizedProps.BuildAlleyTrash(staticEnv, new Vector3(rightX - 1.25f, 0f, zStart + 15.6f), 40f);
                StylizedProps.BuildCrateStack(staticEnv, new Vector3(leftX + 1.30f, 0f, zStart + 4.0f), -18f);
                StylizedProps.BuildStreetlight(staticEnv, new Vector3(rightX - 0.60f, 0f, zStart + 7.2f), -90f);
            }
            else
            {
                StylizedProps.BuildDumpster(staticEnv, new Vector3(coverSideX, 0f, zMid - 4.0f), coverRot);
                StylizedProps.BuildCrateStack(staticEnv, new Vector3(coverSideX, 0f, zMid + 0.8f), 12f);
                StylizedProps.BuildUrbanBench(staticEnv, new Vector3(coverSideX, 0f, zMid + 4.8f), coverRot);
                StylizedProps.BuildHydrant(staticEnv, new Vector3(coverSideX + (placeOnRight ? -0.55f : 0.55f), 0f, zMid - 1.6f), coverRot);
            }
        }

        protected override void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            StylizedProps.BuildDumpster(staticEnv, new Vector3(-4.8f, 0f, bossZStart + 3.2f), 25f);
            StylizedProps.BuildCrateStack(staticEnv, new Vector3(4.6f, 0f, bossZStart + 3.4f), -16f);
            StylizedProps.BuildBarrelProp(staticEnv, new Vector3(-5.0f, 0f, bossZMid + 3.2f));
            StylizedProps.BuildBarrelProp(staticEnv, new Vector3(5.0f, 0f, bossZMid + 3.2f));
        }
    }
}
