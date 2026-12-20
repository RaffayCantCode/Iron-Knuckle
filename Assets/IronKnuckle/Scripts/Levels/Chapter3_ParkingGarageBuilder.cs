#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 3: Parking Garage (Boss: Bulldozer).
    /// 5-zone concrete garage with parked low-poly cars, armored bouncer ambushes, and 2 keycard side wings.
    /// </summary>
    public sealed class Chapter3_ParkingGarageBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 3;
        protected override bool UseUrbanDecor => true;
        protected override bool UseCarpetRunners => false;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "Garage Entry Ramp", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = false
                },
                new ZoneSpec
                {
                    zoneName = "Parking Bay A", centerX = 4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "SECURITY LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 0, 2, 0 }, new int[] { 2, 1, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "Pillar Chokepoint", centerX = -2.2f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "GENERATOR ROOM",
                    sideWingEnemies = new int[] { 2, 1, 2 }
                },
                new ZoneSpec
                {
                    zoneName = "Parking Bay B", centerX = -4.2f, width = 12.8f, length = 23f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "FREIGHT BAY",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 0 }, new int[] { 2, 1, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "Upper Deck Tollway", centerX = 2.6f, width = 12.4f, length = 23f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "TOLL BOOTH",
                    staticEnemyCount = 2,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "SECURITY BOOTH",
                    sideWingEnemies = new int[] { 0, 2, 1 },
                    doorWaves = new List<int[]> { new int[] { 2, 0, 2 }, new int[] { 1, 2, 2 } }
                }
            };
        }

        protected override RoomPalette GetRoomPalette(int roomIndex)
        {
            if (roomIndex == 99)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.54f, 0.60f, 0.68f), tileB = new Color(0.46f, 0.52f, 0.60f),
                    wallCol = new Color(0.48f, 0.56f, 0.68f), runnerCol = new Color(0.24f, 0.44f, 0.72f),
                    floorTex = "Ch3_Garage_Concrete", wallTex = "Ch2_Gym_Wall"
                };
            }
            return new RoomPalette
            {
                tileA = new Color(0.56f, 0.59f, 0.64f), tileB = new Color(0.48f, 0.51f, 0.56f),
                wallCol = roomIndex % 2 == 0 ? new Color(0.52f, 0.56f, 0.64f) : new Color(0.76f, 0.64f, 0.32f),
                runnerCol = new Color(0.42f, 0.46f, 0.52f),
                floorTex = "Ch3_Garage_Concrete", wallTex = "Ch2_Gym_Wall"
            };
        }

        protected override void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            Color carCol = zoneIdx % 2 == 0 ? new Color(0.20f, 0.48f, 0.96f) : new Color(0.92f, 0.26f, 0.24f);
            StylizedProps.BuildLowPolyCar(staticEnv, new Vector3(coverSideX + 0.45f, 0f, zMid - 0.6f), 0f, carCol);
            StylizedProps.BuildCrateStack(staticEnv, new Vector3(coverSideX, 0f, zEnd - 3.6f), 15f);
        }

        protected override void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            StylizedProps.BuildLowPolyCar(staticEnv, new Vector3(-4.4f, 0f, bossZStart + 3.8f), 18f, new Color(0.20f, 0.48f, 0.96f));
        }
    }
}
