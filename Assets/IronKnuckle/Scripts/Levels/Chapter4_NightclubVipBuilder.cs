#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Chapter 4: Nightclub VIP Hall (Boss: The Twin Enforcers).
    /// 6-zone neon club layout with VIP booths, 2 keycard wings, and intense mixed bouncer + knife squads.
    /// </summary>
    public sealed class Chapter4_NightclubVipBuilder : LevelBuilderBase
    {
        public override int ChapterNumber => 4;
        protected override bool UseEmissiveWindows => false;

        protected override List<ZoneSpec> GetZones()
        {
            return new List<ZoneSpec>
            {
                new ZoneSpec
                {
                    zoneName = "Neon Club Foyer", centerX = 0f, width = 9.2f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = false, sideWingName = "BOUNCER DEN",
                    sideWingEnemies = new int[] { 1, 2, 1 }
                },
                new ZoneSpec
                {
                    zoneName = "Main Dancefloor", centerX = -4.4f, width = 13.0f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "STAFF LOUNGE",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 1, 0 }, new int[] { 2, 1, 1 } }
                },
                new ZoneSpec
                {
                    zoneName = "Velvet Rope Corridor", centerX = 2.6f, width = 9.6f, length = 22f,
                    hasWaveBuilding = false, staticEnemyCount = 3,
                    hasSideWing = true, sideWingOnRight = true, sideWingName = "VIP CONTROL",
                    sideWingEnemies = new int[] { 2, 1, 2, 1 }
                },
                new ZoneSpec
                {
                    zoneName = "DJ Backstage Yard", centerX = 4.2f, width = 12.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "DJ BACKROOM",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 1, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "VIP Champagne Hall", centerX = -3.4f, width = 12.6f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = false, buildingSign = "BOUNCER HQ",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 2, 1, 2 }, new int[] { 1, 2, 2 } }
                },
                new ZoneSpec
                {
                    zoneName = "Rooftop Lift Approach", centerX = 1.8f, width = 11.8f, length = 22f,
                    hasWaveBuilding = true, buildingOnRight = true, buildingSign = "VIP LIFT",
                    staticEnemyCount = 2,
                    doorWaves = new List<int[]> { new int[] { 1, 2, 1 }, new int[] { 2, 2, 1 } }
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
            return new RoomPalette
            {
                tileA = new Color(0.68f, 0.62f, 0.82f), tileB = new Color(0.58f, 0.52f, 0.74f),
                wallCol = roomIndex % 2 == 0 ? new Color(0.74f, 0.42f, 0.78f) : new Color(0.48f, 0.58f, 0.88f),
                runnerCol = new Color(0.82f, 0.22f, 0.52f)
            };
        }

        protected override void PopulateChapterZoneProps(
            Transform staticEnv, Transform dynamicEnv, LevelDefinitionSO def, int zoneIdx, ZoneSpec zSpec,
            float zStart, float zEnd, float leftX, float rightX, float coverSideX, float coverRot,
            bool placeOnRight, bool leftOpen, bool leftDoor)
        {
            float zMid = (zStart + zEnd) * 0.5f;
            StylizedProps.BuildVipLoungeBooth(staticEnv, new Vector3(coverSideX + 0.2f, 0f, zMid - 2.6f), coverRot, def.accentNeonColor);
            StylizedProps.BuildVipLoungeBooth(staticEnv, new Vector3(coverSideX + 0.2f, 0f, zMid + 3.2f), coverRot, new Color(0.22f, 0.90f, 1f));
        }

        protected override void DecorateBossArena(Transform staticEnv, LevelDefinitionSO def, float bossZStart, float bossZMid, float bossZEnd)
        {
            StylizedProps.BuildVipLoungeBooth(staticEnv, new Vector3(-4.5f, 0f, bossZStart + 3.2f), 90f, def.accentNeonColor);
        }
    }
}
