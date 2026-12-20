#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 2: Underground Gym (Boss: Twin Blades).
    /// 5-zone gym gauntlet with 2 branching keycard wings, sparring wave doors, and a full boxing ring boss arena.
    /// </summary>
    public sealed class Chapter2_UndergroundGymBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 2;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "Gym Reception Hall", centerX = 0f, width = 9.0f, length = 21f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = false
                },
                new ZoneSpec
                {
                    zoneName = "Locker Courtyard", centerX = -4.2f, width = 12.6f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "LOCKER ROOM",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 1, 0 }, new int[] { 1, 1, 0 } }
                },
                new ZoneSpec
                {
                    zoneName = "Heavy Bag Corridor", centerX = 2.6f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "COACH VAULT",
                    sideWingEnemies = new int[] { 1, 2, 0 }
                },
                new ZoneSpec
                {
                    zoneName = "Sparring Floor", centerX = -3.4f, width = 12.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "SPARRING DOOR",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 0, 2 }, new int[] { 1, 1, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "Coach's Back Hall", centerX = 2.4f, width = 11.4f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "COACH OFFICE",
                    staticEnemyCount = 2,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "LOCKER ANNEX",
                    sideWingEnemies = new int[] { 0, 1, 2 },
                    doorWaves = new List<int[]> { new int[] { 0, 1, 1 }, new int[] { 2, 1, 1 } }
                }
            };
        }

        protected override RoomPalette GetRoomPalette(int roomIndex)
        {
            if (roomIndex == 99)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.56f, 0.64f, 0.76f), tileB = new Color(0.48f, 0.56f, 0.68f),
                    wallCol = new Color(0.52f, 0.62f, 0.74f), runnerCol = new Color(0.24f, 0.44f, 0.72f),
                    floorTex = "Ch2_Ring_Canvas", wallTex = "Ch2_Gym_Wall"
                };
            }
            if (roomIndex % 2 == 0)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.48f, 0.56f, 0.64f), tileB = new Color(0.42f, 0.50f, 0.58f),
                    wallCol = new Color(0.72f, 0.46f, 0.38f), runnerCol = new Color(0.76f, 0.24f, 0.22f),
                    floorTex = "Ch2_Gym_RubberMat", wallTex = "Ch2_Gym_Wall"
                };
            }
            return new RoomPalette
            {
                tileA = new Color(0.50f, 0.58f, 0.66f), tileB = new Color(0.44f, 0.52f, 0.60f),
                wallCol = new Color(0.52f, 0.62f, 0.74f), runnerCol = new Color(0.84f, 0.40f, 0.16f),
                floorTex = "Ch2_Gym_RubberMat", wallTex = "Ch2_Gym_Wall"
            };
        }

        protected override void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            StylizedProps.BuildGymWeightBench(staticEnv, new Vector3(coverSideX, 0f, zMid - 3.4f), 0f);
            StylizedProps.BuildLockers(staticEnv, new Vector3(coverSideX + (placeOnRight ? 0.40f : -0.40f), 0f, zMid + 1.4f), coverRot);
            StylizedProps.BuildPunchingBag(staticEnv, new Vector3(coverSideX + (placeOnRight ? -0.35f : 0.35f), 0f, zMid + 4.6f));
            if (!leftOpen && !leftDoor && placeOnRight)
            {
                StylizedProps.BuildVendingMachine(staticEnv, new Vector3(leftX + 0.95f, 0f, zStart + 4.2f), -90f, new Color(0.20f, 0.68f, 0.92f));
            }
        }

        protected override void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            StylizedProps.BuildBoxingRingCornerPosts(staticEnv, new Vector3(0f, 0f, bossZMid + 0.5f), 4.4f);
        }
    }
}
