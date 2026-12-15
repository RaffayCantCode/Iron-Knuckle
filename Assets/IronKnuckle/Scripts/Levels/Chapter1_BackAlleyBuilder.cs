#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 1: Back Alley & Loan Office (Boss: Knuckles).
    /// Compact tactical introduction featuring a branching Security Office side wing and Loan Office wave courtyard.
    /// </summary>
    public sealed class Chapter1_BackAlleyBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 1;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "South Alley Entrance", centerX = 0f, width = 9.0f, length = 20f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "SECURITY OFFICE",
                    sideWingEnemies = new int[] { 0, 2, 0 }
                },
                new ZoneSpec
                {
                    zoneName = "Loan Office Courtyard", centerX = 4.2f, width = 12.6f, length = 20f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "LOAN OFFICE",
                    staticEnemyCount = 2,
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
                    tileA = new Color(0.72f, 0.84f, 0.96f), tileB = new Color(0.62f, 0.76f, 0.90f),
                    wallCol = new Color(0.58f, 0.72f, 0.88f), runnerCol = new Color(0.24f, 0.44f, 0.72f)
                };
            }
            if (roomIndex % 2 == 0)
            {
                return new RoomPalette
                {
                    tileA = new Color(0.92f, 0.76f, 0.68f), tileB = new Color(0.87f, 0.70f, 0.62f),
                    wallCol = new Color(0.95f, 0.85f, 0.56f), runnerCol = new Color(0.76f, 0.50f, 0.48f)
                };
            }
            return new RoomPalette
            {
                tileA = new Color(0.84f, 0.86f, 0.89f), tileB = new Color(0.75f, 0.77f, 0.81f),
                wallCol = new Color(0.76f, 0.80f, 0.86f), runnerCol = new Color(0.26f, 0.54f, 0.82f)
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
                StylizedProps.BuildVendingMachine(staticEnv, new Vector3(rightX - 0.95f, 0f, zStart + 4.2f), 90f, new Color(0.86f, 0.22f, 0.24f));
                StylizedProps.BuildOfficeDesk(staticEnv, new Vector3(rightX - 1.65f, 0f, zStart + 9.2f), -90f);
                StylizedProps.BuildLockers(staticEnv, new Vector3(rightX - 1.05f, 0f, zStart + 14.5f), -90f);
                StylizedProps.BuildCrateStack(staticEnv, new Vector3(leftX + 1.25f, 0f, zStart + 4.2f), 12f);
            }
            else
            {
                StylizedProps.BuildOfficeDesk(staticEnv, new Vector3(coverSideX, 0f, zMid - 3.6f), coverRot);
                StylizedProps.BuildVendingMachine(staticEnv, new Vector3(coverSideX - 0.45f, 0f, zMid + 0.6f), -coverRot, new Color(0.18f, 0.56f, 0.92f));
                StylizedProps.BuildLockers(staticEnv, new Vector3(coverSideX - 0.35f, 0f, zMid + 4.6f), coverRot);
            }
        }
    }
}
