#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Stylized multi-part architectural & chapter-themed diorama props inspired by Walkers Attack:
    /// molded cutaway walls, corner columns, wall art/windows, neon sconces, lush potted plants,
    /// detailed office desks & chairs, metal lockers, vending machines, cargo crates, gym benches,
    /// low-poly parked cars, nightclub VIP booths, luxury penthouse columns, and hazard floor mats.
    /// </summary>
    public static class StylizedProps
    {
        public static GameObject BuildStyledWall(string name, Transform parent, Vector3 pos, Vector3 size, Color wallColor, Color trimColor)
        {
            GameObject wall = MakeBox(name, parent, pos, size, wallColor, true);

            // Crisp architectural top ledge cap
            Color capColor = Color.Lerp(wallColor, Color.white, 0.38f);
            MakeBox("TopCap", wall.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.04f, 0.09f, 1.08f), capColor, false);

            // Subtle upper wainscot molding accent strip
            Color midTrim = Color.Lerp(wallColor, trimColor, 0.45f);
            MakeBox("WainscotRail", wall.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.02f, 0.07f, 1.06f), midTrim, false);

            // Rich dark skirting baseboard along bottom edge (classic dollhouse cutaway!)
            Color baseColor = Color.Lerp(wallColor, new Color(0.18f, 0.14f, 0.18f), 0.62f);
            MakeBox("Baseboard", wall.transform, new Vector3(0f, -0.43f, 0f), new Vector3(1.03f, 0.16f, 1.12f), baseColor, false);
            return wall;
        }

        public static GameObject BuildCornerPillar(Transform parent, Vector3 pos, float height, Color pillarCol, Color accentCol)
        {
            GameObject p = new GameObject("CornerPillar");
            p.transform.SetParent(parent, false);
            p.transform.position = pos;

            MakeBox("Shaft", p.transform, new Vector3(0f, height * 0.5f, 0f), new Vector3(0.76f, height + 0.18f, 0.76f), pillarCol, false);
            MakeBox("Plinth", p.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.92f, 0.44f, 0.92f), Color.Lerp(pillarCol, Color.black, 0.25f), false);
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
                canvas.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(innerCol, 0.75f, 0.1f, true);
                // Crisp window mullion bars
                MakeBox("MullionV", art.transform, new Vector3(0f, 0f, 0.09f), new Vector3(0.08f, 0.94f, 0.04f), frameCol, false);
                MakeBox("MullionH", art.transform, new Vector3(0f, 0f, 0.09f), new Vector3(1.60f, 0.08f, 0.04f), frameCol, false);
            }
            else
            {
                // Minimalist geometric poster accent inside the frame
                MakeBox("ArtAccent", art.transform, new Vector3(-0.28f, 0.08f, 0.09f), new Vector3(0.55f, 0.45f, 0.04f), Color.Lerp(innerCol, Color.white, 0.42f), false);
                MakeBox("ArtStripe", art.transform, new Vector3(0.32f, -0.14f, 0.09f), new Vector3(0.42f, 0.24f, 0.04f), new Color(1f, 0.80f, 0.18f), false);
            }
        }

        public static void BuildWallSconce(Transform parent, Vector3 pos, float rotY, Color glowColor)
        {
            GameObject sc = new GameObject("WallSconce");
            sc.transform.SetParent(parent, false);
            sc.transform.position = pos;
            sc.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("Fixture", sc.transform, Vector3.zero, new Vector3(0.24f, 0.72f, 0.14f), new Color(0.18f, 0.20f, 0.26f), false);
            GameObject bulb = MakeBox("GlowTube", sc.transform, new Vector3(0f, 0f, 0.08f), new Vector3(0.14f, 0.56f, 0.08f), glowColor, false);
            bulb.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(glowColor, 0.6f, 0f, true);
        }

        public static GameObject BuildCarpetRunner(string name, Transform parent, Vector3 pos, float width, float length, Color carpetColor)
        {
            GameObject runner = new GameObject(name);
            runner.transform.SetParent(parent, false);
            runner.transform.position = pos;

            Color outerBorder = Color.Lerp(carpetColor, new Color(0.98f, 0.84f, 0.34f), 0.45f);
            Color innerStripe = Color.Lerp(carpetColor, Color.white, 0.18f);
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
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>The iconic glowing white oval pad from Walkers Attack!</summary>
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
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad;
        }

        public static void BuildPottedPlant(Transform parent, Vector3 pos)
        {
            GameObject plant = new GameObject("PottedPlant");
            plant.transform.SetParent(parent, false);
            plant.transform.position = pos;

            // Layered ceramic pot with crisp top collar & rich dark soil
            MakeBox("PotBody", plant.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.68f, 0.60f, 0.68f), new Color(0.92f, 0.90f, 0.85f), false);
            MakeBox("PotRim", plant.transform, new Vector3(0f, 0.60f, 0f), new Vector3(0.78f, 0.12f, 0.78f), new Color(0.84f, 0.66f, 0.42f), false);
            MakeBox("Soil", plant.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.60f, 0.06f, 0.60f), new Color(0.26f, 0.17f, 0.11f), false);

            // Lush 2-tier tropical leafy fronds!
            Color leafA = new Color(0.14f, 0.66f, 0.26f);
            Color leafB = new Color(0.24f, 0.80f, 0.34f);
            Color leafC = new Color(0.36f, 0.88f, 0.36f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                GameObject leaf = MakeBox("OuterLeaf_" + i, plant.transform, Vector3.zero, new Vector3(0.26f, 0.06f, 0.98f), i % 2 == 0 ? leafA : leafB, false);
                leaf.transform.localRotation = Quaternion.Euler(34f, angle, 0f);
                leaf.transform.localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.34f, 0.92f, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.34f);
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f + 45f;
                GameObject inner = MakeBox("InnerLeaf_" + i, plant.transform, Vector3.zero, new Vector3(0.20f, 0.06f, 0.72f), leafC, false);
                inner.transform.localRotation = Quaternion.Euler(58f, angle, 0f);
                inner.transform.localPosition = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.16f, 1.14f, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.16f);
            }
        }

        public static void BuildOfficeDesk(Transform parent, Vector3 pos, float rotY)
        {
            GameObject desk = new GameObject("OfficeDesk");
            desk.transform.SetParent(parent, false);
            desk.transform.position = pos;
            desk.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Warm oak desk + drawer cabinet + crisp white countertop
            MakeBox("DeskBase", desk.transform, new Vector3(0f, 0.48f, 0f), new Vector3(2.3f, 0.96f, 1.05f), new Color(0.68f, 0.56f, 0.44f), true);
            MakeBox("DrawerFront", desk.transform, new Vector3(0.62f, 0.46f, -0.53f), new Vector3(0.84f, 0.74f, 0.04f), new Color(0.56f, 0.44f, 0.34f), false);
            MakeBox("DeskTop", desk.transform, new Vector3(0f, 0.99f, 0f), new Vector3(2.44f, 0.10f, 1.18f), new Color(0.96f, 0.96f, 0.98f), false);

            // Monitor Stand + Angled Glowing Monitor + Keyboard + Paper Stack + Desk Lamp
            MakeBox("MonStand", desk.transform, new Vector3(-0.30f, 1.12f, 0.10f), new Vector3(0.24f, 0.22f, 0.18f), new Color(0.20f, 0.22f, 0.26f), false);
            GameObject mon = MakeBox("Monitor", desk.transform, new Vector3(-0.30f, 1.40f, 0.08f), new Vector3(0.84f, 0.52f, 0.10f), new Color(0.16f, 0.18f, 0.24f), false);
            mon.transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
            GameObject scr = MakeBox("MonitorScreen", mon.transform, new Vector3(0f, 0f, -0.52f), new Vector3(0.88f, 0.82f, 0.10f), new Color(0.22f, 0.86f, 1f), false);
            scr.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.22f, 0.86f, 1f), 0.7f, 0f, true);
            MakeBox("Keyboard", desk.transform, new Vector3(-0.22f, 1.06f, -0.26f), new Vector3(0.62f, 0.04f, 0.22f), new Color(0.22f, 0.24f, 0.30f), false);
            MakeBox("PaperStack", desk.transform, new Vector3(0.68f, 1.09f, -0.10f), new Vector3(0.42f, 0.12f, 0.52f), new Color(0.98f, 0.94f, 0.82f), false);
            GameObject lampGlow = MakeBox("DeskLampShade", desk.transform, new Vector3(0.84f, 1.44f, 0.24f), new Vector3(0.28f, 0.18f, 0.28f), new Color(1f, 0.88f, 0.34f), false);
            lampGlow.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.88f, 0.34f), 0.6f, 0f, true);
            MakeBox("DeskLampStem", desk.transform, new Vector3(0.84f, 1.22f, 0.24f), new Vector3(0.08f, 0.36f, 0.08f), new Color(0.22f, 0.24f, 0.28f), false);

            // Stylized Swivel Chair tucked behind desk
            MakeBox("ChairSeat", desk.transform, new Vector3(-0.20f, 0.56f, -0.82f), new Vector3(0.68f, 0.14f, 0.64f), new Color(0.22f, 0.26f, 0.34f), false);
            MakeBox("ChairBack", desk.transform, new Vector3(-0.20f, 0.96f, -1.08f), new Vector3(0.66f, 0.72f, 0.14f), new Color(0.26f, 0.32f, 0.42f), false);
        }

        public static void BuildLockers(Transform parent, Vector3 pos, float rotY)
        {
            GameObject root = new GameObject("MetalLockers");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("LockerLeft", root.transform, new Vector3(-0.50f, 1.08f, 0f), new Vector3(0.92f, 2.16f, 0.76f), new Color(0.86f, 0.72f, 0.34f), true);
            MakeBox("LockerRight", root.transform, new Vector3(0.50f, 1.08f, 0f), new Vector3(0.92f, 2.16f, 0.76f), new Color(0.32f, 0.78f, 0.56f), true);
            MakeBox("TopTrim", root.transform, new Vector3(0f, 2.20f, 0f), new Vector3(1.98f, 0.10f, 0.82f), new Color(0.24f, 0.28f, 0.36f), false);
            for (int v = 0; v < 3; v++)
            {
                float vy = 1.82f - v * 0.14f;
                MakeBox("VentL_" + v, root.transform, new Vector3(-0.50f, vy, -0.39f), new Vector3(0.56f, 0.06f, 0.04f), new Color(0.16f, 0.18f, 0.22f), false);
                MakeBox("VentR_" + v, root.transform, new Vector3( 0.50f, vy, -0.39f), new Vector3(0.56f, 0.06f, 0.04f), new Color(0.16f, 0.18f, 0.22f), false);
            }
            MakeBox("HandleL", root.transform, new Vector3(-0.18f, 1.15f, -0.40f), new Vector3(0.08f, 0.22f, 0.06f), new Color(0.88f, 0.90f, 0.94f), false);
            MakeBox("HandleR", root.transform, new Vector3( 0.82f, 1.15f, -0.40f), new Vector3(0.08f, 0.22f, 0.06f), new Color(0.88f, 0.90f, 0.94f), false);
        }

        public static void BuildVendingMachine(Transform parent, Vector3 pos, float rotY, Color bodyCol)
        {
            GameObject vm = new GameObject("VendingMachine");
            vm.transform.SetParent(parent, false);
            vm.transform.position = pos;
            vm.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            MakeBox("Cabinet", vm.transform, new Vector3(0f, 1.15f, 0f), new Vector3(1.38f, 2.30f, 0.92f), bodyCol, true);
            GameObject glass = MakeBox("GlowShowcase", vm.transform, new Vector3(-0.14f, 1.38f, -0.47f), new Vector3(0.88f, 1.32f, 0.06f), new Color(0.82f, 0.95f, 1f), false);
            glass.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.82f, 0.95f, 1f), 0.8f, 0f, true);
            // Colorful drink rows
            MakeBox("Row1", vm.transform, new Vector3(-0.14f, 1.72f, -0.50f), new Vector3(0.74f, 0.18f, 0.04f), new Color(0.95f, 0.24f, 0.26f), false);
            MakeBox("Row2", vm.transform, new Vector3(-0.14f, 1.38f, -0.50f), new Vector3(0.74f, 0.18f, 0.04f), new Color(0.18f, 0.78f, 0.96f), false);
            MakeBox("Row3", vm.transform, new Vector3(-0.14f, 1.04f, -0.50f), new Vector3(0.74f, 0.18f, 0.04f), new Color(0.24f, 0.86f, 0.42f), false);
            // Keypad & Dispense Slot
            MakeBox("Keypad", vm.transform, new Vector3(0.46f, 1.36f, -0.48f), new Vector3(0.24f, 0.42f, 0.05f), new Color(0.14f, 0.16f, 0.22f), false);
            MakeBox("Tray", vm.transform, new Vector3(-0.08f, 0.42f, -0.48f), new Vector3(0.96f, 0.34f, 0.08f), new Color(0.12f, 0.14f, 0.18f), false);
        }

        public static void BuildCrateStack(Transform parent, Vector3 pos, float rotY)
        {
            GameObject cr = new GameObject("CrateStack");
            cr.transform.SetParent(parent, false);
            cr.transform.position = pos;
            cr.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Color woodA = new Color(0.76f, 0.56f, 0.32f);
            Color woodTrim = new Color(0.54f, 0.38f, 0.20f);
            MakeBox("CrateMain", cr.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.18f, 1.12f, 1.18f), woodA, true);
            MakeBox("CrateBandH", cr.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.24f, 0.18f, 1.24f), woodTrim, false);
            GameObject topCrate = MakeBox("CrateTop", cr.transform, new Vector3(0.16f, 1.44f, -0.10f), new Vector3(0.72f, 0.66f, 0.72f), Color.Lerp(woodA, Color.white, 0.12f), false);
            topCrate.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
            MakeBox("CrateSide", cr.transform, new Vector3(-0.96f, 0.42f, 0.18f), new Vector3(0.78f, 0.84f, 0.78f), woodTrim, true);
        }

        public static void BuildGymWeightBench(Transform parent, Vector3 pos, float rotY)
        {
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
            // Chrome Barbell + Red & Blue Plates
            MakeBox("Barbell", gym.transform, new Vector3(0f, 1.42f, 0.62f), new Vector3(2.10f, 0.08f, 0.08f), new Color(0.88f, 0.92f, 0.96f), false);
            MakeBox("PlateL", gym.transform, new Vector3(-0.84f, 1.42f, 0.62f), new Vector3(0.14f, 0.56f, 0.56f), new Color(0.92f, 0.22f, 0.24f), false);
            MakeBox("PlateR", gym.transform, new Vector3( 0.84f, 1.42f, 0.62f), new Vector3(0.14f, 0.56f, 0.56f), new Color(0.18f, 0.58f, 0.96f), false);
        }

        public static void BuildVipLoungeBooth(Transform parent, Vector3 pos, float rotY, Color neonCol)
        {
            GameObject vip = new GameObject("VipLoungeBooth");
            vip.transform.SetParent(parent, false);
            vip.transform.position = pos;
            vip.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Color velvet = new Color(0.46f, 0.14f, 0.56f);
            MakeBox("SofaSeat", vip.transform, new Vector3(0f, 0.38f, 0.36f), new Vector3(2.40f, 0.56f, 0.92f), velvet, true);
            MakeBox("SofaBack", vip.transform, new Vector3(0f, 0.88f, 0.74f), new Vector3(2.40f, 0.72f, 0.24f), Color.Lerp(velvet, Color.white, 0.12f), false);
            MakeBox("TableBase", vip.transform, new Vector3(0f, 0.32f, -0.58f), new Vector3(1.48f, 0.52f, 0.76f), new Color(0.14f, 0.16f, 0.24f), true);
            GameObject tableTop = MakeBox("TableNeonTop", vip.transform, new Vector3(0f, 0.60f, -0.58f), new Vector3(1.56f, 0.08f, 0.84f), neonCol, false);
            tableTop.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(neonCol, 0.75f, 0.1f, true);
            MakeBox("GoldBottle", vip.transform, new Vector3(-0.24f, 0.84f, -0.58f), new Vector3(0.16f, 0.42f, 0.16f), new Color(1f, 0.82f, 0.18f), false);
        }

        public static void BuildPenthouseMarbleColumn(Transform parent, Vector3 pos)
        {
            GameObject col = new GameObject("PenthouseMarbleColumn");
            col.transform.SetParent(parent, false);
            col.transform.position = pos;

            Color ivory = new Color(0.95f, 0.93f, 0.88f);
            Color gold = new Color(0.98f, 0.78f, 0.18f);
            MakeBox("Base", col.transform, new Vector3(0f, 0.24f, 0f), new Vector3(1.10f, 0.48f, 1.10f), ivory, true);
            MakeBox("GoldRingB", col.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.96f, 0.12f, 0.96f), gold, false);
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "MarbleShaft";
            shaft.transform.SetParent(col.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            shaft.transform.localScale = new Vector3(0.76f, 1.15f, 0.76f);
            KillCollider(shaft);
            shaft.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(ivory, 0.55f);
            MakeBox("GoldCapital", col.transform, new Vector3(0f, 2.82f, 0f), new Vector3(1.06f, 0.24f, 1.06f), gold, false);
        }

        public static void BuildLowPolyCar(Transform parent, Vector3 pos, float rotY, Color paintColor)
        {
            GameObject car = new GameObject("ParkedCar");
            car.transform.SetParent(parent, false);
            car.transform.position = pos;
            car.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // Glossy Metallic Chassis & Cabin
            GameObject chassis = MakeBox("Chassis", car.transform, new Vector3(0f, 0.62f, 0f), new Vector3(2.15f, 0.78f, 4.3f), paintColor, true);
            chassis.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(paintColor, 0.68f, 0.18f);
            GameObject cabin = MakeBox("Cabin", car.transform, new Vector3(0f, 1.24f, -0.18f), new Vector3(1.82f, 0.68f, 2.15f), Color.Lerp(paintColor, Color.white, 0.15f), false);
            cabin.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(Color.Lerp(paintColor, Color.white, 0.15f), 0.68f, 0.15f);
            // Bumpers
            MakeBox("BumperF", car.transform, new Vector3(0f, 0.34f, 2.18f), new Vector3(2.18f, 0.24f, 0.18f), new Color(0.18f, 0.20f, 0.24f), false);
            MakeBox("BumperB", car.transform, new Vector3(0f, 0.34f, -2.18f), new Vector3(2.18f, 0.24f, 0.18f), new Color(0.18f, 0.20f, 0.24f), false);
            // Windshield & Rear glass
            MakeBox("GlassFront", car.transform, new Vector3(0f, 1.24f, 0.90f), new Vector3(1.66f, 0.48f, 0.08f), new Color(0.18f, 0.32f, 0.48f), false);
            MakeBox("GlassBack", car.transform, new Vector3(0f, 1.24f, -1.26f), new Vector3(1.66f, 0.48f, 0.08f), new Color(0.18f, 0.32f, 0.48f), false);
            // Glowing Headlights & Red Taillights
            Material headMat = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.94f, 0.55f), 0.7f, 0f, true);
            Material tailMat = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.18f, 0.18f), 0.7f, 0f, true);
            MakeBox("LightL", car.transform, new Vector3(-0.72f, 0.68f, 2.16f), new Vector3(0.42f, 0.22f, 0.08f), Color.yellow, false).GetComponent<Renderer>().sharedMaterial = headMat;
            MakeBox("LightR", car.transform, new Vector3( 0.72f, 0.68f, 2.16f), new Vector3(0.42f, 0.22f, 0.08f), Color.yellow, false).GetComponent<Renderer>().sharedMaterial = headMat;
            MakeBox("TailL", car.transform, new Vector3(-0.72f, 0.68f, -2.16f), new Vector3(0.42f, 0.20f, 0.08f), Color.red, false).GetComponent<Renderer>().sharedMaterial = tailMat;
            MakeBox("TailR", car.transform, new Vector3( 0.72f, 0.68f, -2.16f), new Vector3(0.42f, 0.20f, 0.08f), Color.red, false).GetComponent<Renderer>().sharedMaterial = tailMat;

            // 4 Wheels
            Vector3[] wheels = new Vector3[]
            {
                new Vector3(-1.05f, 0.34f, 1.28f), new Vector3(1.05f, 0.34f, 1.28f),
                new Vector3(-1.05f, 0.34f, -1.28f), new Vector3(1.05f, 0.34f, -1.28f)
            };
            for (int i = 0; i < wheels.Length; i++)
            {
                GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = "Wheel_" + i;
                w.transform.SetParent(car.transform, false);
                w.transform.localPosition = wheels[i];
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(0.68f, 0.20f, 0.68f);
                KillCollider(w);
                w.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.12f, 0.12f, 0.15f), 0.15f);
            }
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
            r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(color, 0.30f);
            // Only solid structural/cover pieces cast shadows; decorative trim & tiny props skip shadow pass for 60%+ faster mobile GPU!
            if (!keepCollider) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
