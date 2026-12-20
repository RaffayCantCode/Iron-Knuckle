#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronKnuckle
{
    /// <summary>
    /// Stylized 3D prop factory backed by REAL downloaded KayKit & Quaternius CC0 prefabs
    /// (Resources/Models/Props/*) plus textured cutaway walls using Poly Haven surface textures.
    /// Keeps simple BoxColliders on cover props only and disables shadow casting on decorative
    /// trim so StaticBatchingUtility + SRP Batcher stay ultra-fast on low-end Android phones.
    /// </summary>
    public static class StylizedProps
    {
        private static readonly Dictionary<string, GameObject> propPrefabCache = new Dictionary<string, GameObject>();

        public static GameObject SpawnPropPrefab(string prefabName, Transform parent, Vector3 pos, float rotY = 0f, float uniformScale = 1f)
        {
            if (!propPrefabCache.TryGetValue(prefabName, out GameObject prefab))
            {
                prefab = Resources.Load<GameObject>("Models/Props/" + prefabName);
                propPrefabCache[prefabName] = prefab;
            }
            if (prefab == null) return null;

            GameObject inst = Object.Instantiate(prefab, parent);
            inst.name = prefabName;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            if (!Mathf.Approximately(uniformScale, 1f))
            {
                inst.transform.localScale = Vector3.one * uniformScale;
            }
            return inst;
        }

        // ====================================================================
        // ARCHITECTURAL WALLS, COLUMNS, RUNNERS & SIGNAGE
        // ====================================================================
        public static GameObject BuildStyledWall(string name, Transform parent, Vector3 pos, Vector3 size, Color wallColor, Color trimColor, string wallTextureName = null)
        {
            GameObject wall = MakeBox(name, parent, pos, size, wallColor, true);

            if (!string.IsNullOrEmpty(wallTextureName))
            {
                float span = Mathf.Max(size.x, size.z);
                Renderer r = wall.GetComponent<Renderer>();
                if (r != null)
                {
                    r.sharedMaterial = StylizedArtFactory.MakeTexturedSurfaceMaterial(wallTextureName, wallColor, span, size.y, 3.2f, 0.22f, 0.60f);
                }
            }

            // Crisp architectural top ledge cap (clear top-down boundary highlight!)
            Color capColor = Color.Lerp(wallColor, Color.white, 0.30f);
            MakeBox("TopCap", wall.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.03f, 0.09f, 1.08f), capColor, false);

            // Subtle upper molding accent strip
            Color midTrim = Color.Lerp(wallColor, trimColor, 0.40f);
            MakeBox("WainscotRail", wall.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.015f, 0.06f, 1.05f), midTrim, false);

            // Rich dark skirting baseboard along bottom edge
            Color baseColor = Color.Lerp(wallColor, new Color(0.14f, 0.15f, 0.20f), 0.68f);
            MakeBox("Baseboard", wall.transform, new Vector3(0f, -0.43f, 0f), new Vector3(1.025f, 0.16f, 1.11f), baseColor, false);
            return wall;
        }

        public static GameObject BuildCornerPillar(Transform parent, Vector3 pos, float height, Color pillarCol, Color accentCol)
        {
            GameObject p = SpawnPropPrefab("Prop_Pillar", parent, pos, 0f, 1f);
            if (p != null)
            {
                MakeBox("CrownAccent", p.transform, new Vector3(0f, height + 0.08f, 0f), new Vector3(0.76f, 0.14f, 0.76f), accentCol, false);
                return p;
            }

            p = new GameObject("CornerPillar");
            p.transform.SetParent(parent, false);
            p.transform.position = pos;
            MakeBox("Shaft", p.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.76f, height + 0.18f, 0.76f), pillarCol, false);
            MakeBox("Crown", p.transform, new Vector3(0f, height + 0.10f, 0f), new Vector3(0.94f, 0.20f, 0.94f), accentCol, false);
            return p;
        }

        public static void BuildWallArtOrWindow(Transform parent, Vector3 pos, float rotY, Color frameCol, Color innerCol, bool emissiveWindow)
        {
            GameObject art = new GameObject(emissiveWindow ? "WallWindow" : "WallFrameArt");
            art.transform.SetParent(parent, false);
            art.transform.position = pos;
            art.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("Frame", art.transform, Vector3.zero, new Vector3(1.85f, 1.18f, 0.10f), frameCol, false);
            GameObject canvas = MakeBox("Canvas", art.transform, new Vector3(0f, 0f, 0.04f), new Vector3(1.58f, 0.92f, 0.08f), innerCol, false);
            if (emissiveWindow)
            {
                canvas.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(innerCol, 0.65f, 0.1f, true);
                MakeBox("MullionV", art.transform, new Vector3(0f, 0f, 0.09f), new Vector3(0.08f, 0.94f, 0.04f), frameCol, false);
                MakeBox("MullionH", art.transform, new Vector3(0f, 0f, 0.09f), new Vector3(1.60f, 0.08f, 0.04f), frameCol, false);
            }
            else
            {
                MakeBox("ArtAccent", art.transform, new Vector3(-0.28f, 0.08f, 0.09f), new Vector3(0.55f, 0.45f, 0.04f), Color.Lerp(innerCol, Color.white, 0.35f), false);
                MakeBox("ArtStripe", art.transform, new Vector3(0.32f, -0.14f, 0.09f), new Vector3(0.42f, 0.24f, 0.04f), new Color(1f, 0.80f, 0.18f), false);
            }
        }

        public static void BuildWallSconce(Transform parent, Vector3 pos, float rotY, Color glowColor)
        {
            GameObject sc = new GameObject("WallSconce");
            sc.transform.SetParent(parent, false);
            sc.transform.position = pos;
            sc.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("Fixture", sc.transform, Vector3.zero, new Vector3(0.24f, 0.72f, 0.14f), new Color(0.16f, 0.18f, 0.24f), false);
            GameObject bulb = MakeBox("GlowTube", sc.transform, new Vector3(0f, 0f, 0.08f), new Vector3(0.14f, 0.56f, 0.08f), glowColor, false);
            bulb.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(glowColor, 0.6f, 0f, true);
        }

        public static GameObject BuildCarpetRunner(string name, Transform parent, Vector3 pos, float width, float length, Color carpetColor)
        {
            GameObject runner = new GameObject(name);
            runner.transform.SetParent(parent, false);
            runner.transform.position = pos;

            Color outerBorder = Color.Lerp(carpetColor, new Color(0.95f, 0.78f, 0.26f), 0.42f);
            Color innerStripe = Color.Lerp(carpetColor, Color.white, 0.14f);
            MakeBox("CarpetBorder", runner.transform, new Vector3(0f, 0.015f, 0f), new Vector3(width + 0.44f, 0.02f, length + 0.34f), outerBorder, false);
            MakeBox("CarpetCenter", runner.transform, new Vector3(0f, 0.024f, 0f), new Vector3(width, 0.02f, length), carpetColor, false);
            MakeBox("CarpetTrimL", runner.transform, new Vector3(-width * 0.42f, 0.032f, 0f), new Vector3(0.12f, 0.014f, length - 0.3f), innerStripe, false);
            MakeBox("CarpetTrimR", runner.transform, new Vector3( width * 0.42f, 0.032f, 0f), new Vector3(0.12f, 0.014f, length - 0.3f), innerStripe, false);
            return runner;
        }

        public static void BuildHazardZoneStripes(Transform parent, Vector3 pos, float width, float depth)
        {
            GameObject mat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mat.name = "HazardZoneStripes";
            mat.transform.SetParent(parent, false);
            mat.transform.position = pos + Vector3.up * 0.022f;
            mat.transform.localScale = new Vector3(width, 0.02f, depth);
            KillCollider(mat);
            Renderer r = mat.GetComponent<Renderer>();
            r.sharedMaterial = StylizedArtFactory.MakeHazardStripeMaterial(width, depth);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static GameObject BuildWhiteOvalZone(string name, Transform parent, Vector3 pos, float sizeX, float sizeZ, Color tint)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos + Vector3.up * 0.046f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(sizeX, sizeZ, 1f);
            KillCollider(quad);

            Renderer r = quad.GetComponent<Renderer>();
            r.sharedMaterial = StylizedArtFactory.MakeWhiteOvalPadMaterial(tint);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return quad;
        }

        // ====================================================================
        // REAL DOWNLOADED 3D ENVIRONMENT PROPS (KayKit CC0 Prefabs)
        // ====================================================================
        public static void BuildDumpster(Transform parent, Vector3 pos, float rotY)
        {
            if (SpawnPropPrefab("Prop_Dumpster", parent, pos, rotY, 1.0f) == null)
            {
                BuildCrateStack(parent, pos, rotY);
            }
        }

        public static void BuildStreetlight(Transform parent, Vector3 pos, float rotY)
        {
            GameObject lamp = SpawnPropPrefab("Prop_Streetlight", parent, pos, rotY, 1.0f);
            if (lamp != null)
            {
                // Subtle warm streetlamp ground glow pool (LDR-safe, zero HDR bloom needed!)
                GameObject pool = BuildWhiteOvalZone("LampGlowPool", parent, pos + Quaternion.Euler(0f, rotY, 0f) * new Vector3(0.6f, 0f, 0f), 2.4f, 2.4f, new Color(1f, 0.84f, 0.44f, 0.22f));
                if (pool != null) pool.transform.position = new Vector3(pool.transform.position.x, 0.028f, pool.transform.position.z);
            }
        }

        public static void BuildHydrant(Transform parent, Vector3 pos, float rotY = 0f)
        {
            SpawnPropPrefab("Prop_Hydrant", parent, pos, rotY, 1.0f);
        }

        public static void BuildAlleyTrash(Transform parent, Vector3 pos, float rotY = 0f)
        {
            SpawnPropPrefab("Prop_Trash", parent, pos, rotY, 1.0f);
        }

        public static void BuildStandingLampOrStreetlight(Transform parent, Vector3 stageOrigin)
        {
            SpawnPropPrefab("Prop_StandingLamp", parent, stageOrigin + new Vector3(-3.8f, -0.25f, 4.4f), 20f, 1.15f);
            SpawnPropPrefab("Prop_StandingLamp", parent, stageOrigin + new Vector3( 3.8f, -0.25f, 4.4f), -20f, 1.15f);
        }

        public static void BuildUrbanBench(Transform parent, Vector3 pos, float rotY)
        {
            SpawnPropPrefab("Prop_Bench", parent, pos, rotY, 1.0f);
        }

        public static void BuildBarrelProp(Transform parent, Vector3 pos, float rotY = 0f)
        {
            SpawnPropPrefab("Prop_Barrel", parent, pos, rotY, 1.0f);
        }

        public static void BuildSkylineBuilding(Transform parent, Vector3 pos, float rotY, int variant)
        {
            string pName = variant % 3 == 0 ? "Prop_BuildingD" : (variant % 3 == 1 ? "Prop_BuildingA" : "Prop_BuildingB");
            SpawnPropPrefab(pName, parent, pos, rotY, 1.15f);
        }

        public static void BuildPottedPlant(Transform parent, Vector3 pos)
        {
            if (SpawnPropPrefab("Prop_Plant", parent, pos, Random.Range(0f, 360f), 1.0f) != null) return;
            MakeBox("FallbackPot", parent, pos + Vector3.up * 0.4f, new Vector3(0.6f, 0.8f, 0.6f), new Color(0.22f, 0.72f, 0.34f), false);
        }

        public static void BuildOfficeDesk(Transform parent, Vector3 pos, float rotY)
        {
            GameObject tbl = SpawnPropPrefab("Prop_TableMedium", parent, pos, rotY, 1.0f);
            if (tbl != null)
            {
                SpawnPropPrefab("Prop_Armchair", parent, pos + Quaternion.Euler(0f, rotY, 0f) * new Vector3(0f, 0f, -1.25f), rotY, 0.75f);
                return;
            }
            MakeBox("FallbackDesk", parent, pos + Vector3.up * 0.5f, new Vector3(2.0f, 1.0f, 1.0f), new Color(0.62f, 0.48f, 0.34f), true);
        }

        public static void BuildLockers(Transform parent, Vector3 pos, float rotY)
        {
            if (SpawnPropPrefab("Prop_Cabinet", parent, pos, rotY, 1.0f) != null) return;
            MakeBox("FallbackLocker", parent, pos + Vector3.up * 1.0f, new Vector3(1.8f, 2.0f, 0.75f), new Color(0.32f, 0.64f, 0.52f), true);
        }

        public static void BuildVendingMachine(Transform parent, Vector3 pos, float rotY, Color bodyCol)
        {
            if (SpawnPropPrefab("Prop_VendingCooler", parent, pos, rotY, 1.0f) != null) return;
            MakeBox("FallbackVending", parent, pos + Vector3.up * 1.1f, new Vector3(1.35f, 2.2f, 0.90f), bodyCol, true);
        }

        public static void BuildCrateStack(Transform parent, Vector3 pos, float rotY)
        {
            if (SpawnPropPrefab("Prop_CrateStack", parent, pos, rotY, 1.0f) != null) return;
            MakeBox("FallbackCrate", parent, pos + Vector3.up * 0.55f, new Vector3(1.2f, 1.1f, 1.2f), new Color(0.72f, 0.52f, 0.30f), true);
        }

        public static void BuildGymWeightBench(Transform parent, Vector3 pos, float rotY)
        {
            // Keep stylized bench + barbell (crisp gym silhouette) augmented with KayKit bench base
            GameObject gym = new GameObject("GymWeightBench");
            gym.transform.SetParent(parent, false);
            gym.transform.position = pos;
            gym.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Color steel = new Color(0.24f, 0.28f, 0.36f);
            Color leather = new Color(0.84f, 0.20f, 0.22f);
            MakeBox("BenchFrame", gym.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.76f, 0.42f, 1.90f), steel, true);
            MakeBox("LeatherPad", gym.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.66f, 0.16f, 1.82f), leather, false);
            MakeBox("RackL", gym.transform, new Vector3(-0.56f, 0.82f, 0.62f), new Vector3(0.14f, 1.50f, 0.14f), steel, false);
            MakeBox("RackR", gym.transform, new Vector3( 0.56f, 0.82f, 0.62f), new Vector3(0.14f, 1.50f, 0.14f), steel, false);
            MakeBox("Barbell", gym.transform, new Vector3(0f, 1.42f, 0.62f), new Vector3(2.10f, 0.08f, 0.08f), new Color(0.88f, 0.92f, 0.96f), false);
            MakeBox("PlateL", gym.transform, new Vector3(-0.84f, 1.42f, 0.62f), new Vector3(0.14f, 0.56f, 0.56f), new Color(0.92f, 0.22f, 0.24f), false);
            MakeBox("PlateR", gym.transform, new Vector3( 0.84f, 1.42f, 0.62f), new Vector3(0.14f, 0.56f, 0.56f), new Color(0.18f, 0.58f, 0.96f), false);
        }

        public static void BuildVipLoungeBooth(Transform parent, Vector3 pos, float rotY, Color neonCol)
        {
            GameObject couch = SpawnPropPrefab("Prop_Couch", parent, pos, rotY, 1.0f);
            if (couch != null)
            {
                Quaternion q = Quaternion.Euler(0f, rotY, 0f);
                SpawnPropPrefab("Prop_LowTable", parent, pos + q * new Vector3(0f, 0f, 1.25f), rotY, 0.85f);
                SpawnPropPrefab("Prop_StandingLamp", parent, pos + q * new Vector3(1.55f, 0f, -0.15f), rotY, 0.92f);
                GameObject neonStrip = MakeBox("VipNeonStrip", couch.transform, new Vector3(0f, 0.06f, 0.82f), new Vector3(2.2f, 0.08f, 0.10f), neonCol, false);
                neonStrip.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(neonCol, 0.75f, 0.1f, true);
                return;
            }
            MakeBox("FallbackSofa", parent, pos + Vector3.up * 0.45f, new Vector3(2.3f, 0.9f, 1.1f), new Color(0.42f, 0.16f, 0.54f), true);
        }

        public static void BuildBarCounterWithStools(Transform parent, Vector3 pos, float rotY)
        {
            Quaternion q = Quaternion.Euler(0f, rotY, 0f);
            SpawnPropPrefab("Prop_BarCounter", parent, pos, rotY, 1.0f);
            SpawnPropPrefab("Prop_BarStool", parent, pos + q * new Vector3(-0.55f, 0f, 0.95f), rotY, 1.0f);
            SpawnPropPrefab("Prop_BarStool", parent, pos + q * new Vector3( 0.55f, 0f, 0.95f), rotY, 1.0f);
        }

        public static void BuildLuxurySofaSet(Transform parent, Vector3 pos, float rotY)
        {
            Quaternion q = Quaternion.Euler(0f, rotY, 0f);
            SpawnPropPrefab("Prop_Rug", parent, pos + q * new Vector3(0f, 0f, 0.6f), rotY, 1.05f);
            SpawnPropPrefab("Prop_Couch", parent, pos, rotY, 1.0f);
            SpawnPropPrefab("Prop_RoundTable", parent, pos + q * new Vector3(0f, 0f, 1.45f), rotY, 0.85f);
            SpawnPropPrefab("Prop_StandingLamp", parent, pos + q * new Vector3(-1.55f, 0f, 0f), rotY, 1.0f);
        }

        public static void BuildPenthouseMarbleColumn(Transform parent, Vector3 pos)
        {
            GameObject col = SpawnPropPrefab("Prop_Pillar", parent, pos, 0f, 1.12f);
            if (col != null)
            {
                Color gold = new Color(0.96f, 0.78f, 0.22f);
                MakeBox("GoldBase", col.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.95f, 0.30f, 0.95f), gold, true);
                MakeBox("GoldCapital", col.transform, new Vector3(0f, 2.90f, 0f), new Vector3(0.96f, 0.22f, 0.96f), gold, false);
                return;
            }
            MakeBox("FallbackCol", parent, pos + Vector3.up * 1.4f, new Vector3(0.9f, 2.8f, 0.9f), new Color(0.94f, 0.92f, 0.86f), true);
        }

        public static void BuildLowPolyCar(Transform parent, Vector3 pos, float rotY, Color paintColor)
        {
            // Rotate between real KayKit Sedan, Taxi & Police cartoon cars for visual variety!
            string carPrefab = paintColor.r > 0.65f ? "Prop_CarTaxi" : (paintColor.b > 0.75f ? "Prop_CarPolice" : "Prop_CarSedan");
            if (SpawnPropPrefab(carPrefab, parent, pos, rotY, 1.0f) != null) return;
            MakeBox("FallbackCar", parent, pos + Vector3.up * 0.7f, new Vector3(2.0f, 1.4f, 4.0f), paintColor, true);
        }

        public static void BuildPunchingBag(Transform parent, Vector3 pos)
        {
            GameObject bag = new GameObject("PunchingBag");
            bag.transform.SetParent(parent, false);
            bag.transform.position = pos;

            MakeBox("Stand", bag.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.24f, 1.1f), new Color(0.2f, 0.22f, 0.26f), true);
            MakeBox("Pole", bag.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.16f, 0.85f, 0.16f), new Color(0.75f, 0.78f, 0.82f), false);
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "RedLeatherBag";
            cyl.transform.SetParent(bag.transform, false);
            cyl.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            cyl.transform.localScale = new Vector3(0.74f, 0.92f, 0.74f);
            KillCollider(cyl);
            cyl.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.86f, 0.18f, 0.18f), 0.48f);
            MakeBox("BagStripe", bag.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.78f, 0.18f, 0.78f), new Color(0.98f, 0.82f, 0.18f), false);
        }

        public static void BuildBoxingRingCornerPosts(Transform parent, Vector3 centerPos, float halfSize)
        {
            Color[] postCols = new Color[]
            {
                new Color(0.92f, 0.22f, 0.22f), new Color(0.20f, 0.56f, 0.96f),
                new Color(0.95f, 0.95f, 0.98f), new Color(0.95f, 0.95f, 0.98f)
            };
            Vector3[] corners = new Vector3[]
            {
                centerPos + new Vector3(-halfSize, 0f, -halfSize),
                centerPos + new Vector3(halfSize, 0f, -halfSize),
                centerPos + new Vector3(-halfSize, 0f, halfSize),
                centerPos + new Vector3(halfSize, 0f, halfSize)
            };
            for (int i = 0; i < 4; i++)
            {
                MakeBox("RingPost_" + i, parent, corners[i] + Vector3.up * 0.95f, new Vector3(0.38f, 1.9f, 0.38f), postCols[i], true);
                MakeBox("RingCap_" + i, parent, corners[i] + Vector3.up * 1.95f, new Vector3(0.46f, 0.14f, 0.46f), new Color(1f, 0.82f, 0.18f), false);
            }
        }

        public static void BuildExitFloorSign(Transform parent, Vector3 pos)
        {
            GameObject sign = new GameObject("YellowExitSign");
            sign.transform.SetParent(parent, false);
            sign.transform.position = pos;

            GameObject board = MakeBox("AFrame", sign.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 1.1f, 0.22f), new Color(0.98f, 0.80f, 0.14f), false);
            board.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            MakeBox("Stripe", board.transform, new Vector3(0f, 0.15f, -0.52f), new Vector3(0.80f, 0.18f, 0.08f), new Color(0.14f, 0.15f, 0.20f), false);
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider) KillCollider(go);
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(color, 0.28f);
            if (!keepCollider) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void KillCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
        }
    }
}
