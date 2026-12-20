#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 5: Loan Shark Penthouse Finale (Boss: Chairman Kang).
    /// 7-zone luxury ivory-and-gold penthouse with 3 branching keycard wings and elite guard gauntlets.
    /// </summary>
    public sealed class Chapter5_PenthouseBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 5;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "Penthouse Lobby", centerX = 0f, width = 9.4f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = false
                },
                new ZoneSpec
                {
                    zoneName = "Executive Atrium", centerX = 4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "PRIVATE LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 2, 1 } }
                },
                new ZoneSpec
                {
                    zoneName = "Marble Gallery West", centerX = -3.2f, width = 10.0f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "SERVER VAULT",
                    sideWingEnemies = new int[] { 1, 2, 2, 1 }
                },
                new ZoneSpec
                {
                    zoneName = "Security Wing", centerX = -4.2f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "SECURITY WING",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 1, 2 }, new int[] { 1, 2, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "Golden Hallway", centerX = 2.8f, width = 10.0f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "EXECUTIVE OFFICE",
                    sideWingEnemies = new int[] { 2, 2, 1, 2 }
                },
                new ZoneSpec
                {
                    zoneName = "Vault Antechamber", centerX = 3.8f, width = 13.2f, length = 24f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "VAULT BARRACKS",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 3, 2 }, new int[] { 2, 3, 1 } }
                },
                new ZoneSpec
                {
                    zoneName = "Kang's Inner Guardroom", centerX = -2.0f, width = 12.6f, length = 24f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "ELITE QUARTERS",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 3, 1 }, new int[] { 2, 4, 2, 1 } }
                }
            };
        }

        protected override RoomPalette GetRoomPalette(int roomIndex)
        {
            if (roomIndex == 99)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.95f, 0.90f, 0.82f), tileB = new Color(0.84f, 0.78f, 0.68f),
                    wallCol = new Color(0.76f, 0.62f, 0.34f), runnerCol = new Color(0.72f, 0.18f, 0.22f),
                    floorTex = "Ch5_Penthouse_Marble", wallTex = "Ch5_Penthouse_Marble"
                };
            }
            return new RoomPalette
            {
                tileA = new Color(0.72f, 0.62f, 0.50f), tileB = new Color(0.64f, 0.54f, 0.42f),
                wallCol = new Color(0.78f, 0.66f, 0.42f), runnerCol = new Color(0.74f, 0.18f, 0.22f),
                floorTex = "Ch5_Penthouse_Wood", wallTex = "Ch5_Penthouse_Marble"
            };
        }

        protected override void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            StylizedProps.BuildPenthouseMarbleColumn(staticEnv, new Vector3(coverSideX, 0f, zMid - 3.8f));
            StylizedProps.BuildLuxurySofaSet(staticEnv, new Vector3(coverSideX + 0.1f, 0f, zMid + 0.6f), coverRot);
            StylizedProps.BuildPenthouseMarbleColumn(staticEnv, new Vector3(coverSideX, 0f, zMid + 4.8f));
        }

        protected override void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            StylizedProps.BuildPenthouseMarbleColumn(staticEnv, new Vector3(-4.8f, 0f, bossZStart + 3.6f));
            StylizedProps.BuildPenthouseMarbleColumn(staticEnv, new Vector3( 4.8f, 0f, bossZStart + 3.6f));
        }
    }
}
