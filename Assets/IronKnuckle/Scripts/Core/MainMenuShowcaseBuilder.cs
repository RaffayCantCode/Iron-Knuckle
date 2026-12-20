#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.Rendering;

namespace IronKnuckle
{
    /// <summary>
    /// Builds and refreshes the dramatic 3D Championship Boxing Ring Showcase stage behind the Main Menu.
    /// Uses real downloaded Poly Haven textures, KayKit arena props, smooth cylindrical ropes,
    /// warm 3-point spotlighting, and our rigged Quaternius PlayerBoxer in continuous idle stance.
    /// </summary>
    public static class MainMenuShowcaseBuilder
    {
        public static GameObject Build(Transform persistentParent, out CharacterAnimatorRig boxerRig)
        {
            GameObject root = new GameObject("MainMenu_3DShowcase");
            root.transform.SetParent(persistentParent, false);
            Vector3 stageOrigin = new Vector3(0f, 0f, -100f);
            root.transform.position = stageOrigin;
            Transform sRoot = root.transform;

            Transform staticStage = new GameObject("StaticRingStage").transform;
            staticStage.SetParent(sRoot, false);

            // Sleek dark-indigo arena floor (replaces noisy plaid mat)
            GameObject gymFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gymFloor.name = "GymFloor_Wide";
            gymFloor.transform.SetParent(staticStage, false);
            gymFloor.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            gymFloor.transform.localScale = new Vector3(36f, 0.5f, 28f);
            KillCollider(gymFloor);
            Renderer gfR = gymFloor.GetComponent<Renderer>();
            gfR.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.08f, 0.11f, 0.20f), 0.30f, 0.05f);
            gfR.shadowCastingMode = ShadowCastingMode.Off;

            // Sleek, clean Championship Dark-Navy / Royal-Blue Ring Canvas (zero noisy plaid!)
            GameObject ringMat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ringMat.name = "BoxingRing_Canvas";
            ringMat.transform.SetParent(staticStage, false);
            ringMat.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            ringMat.transform.localScale = new Vector3(7.4f, 0.30f, 7.4f);
            KillCollider(ringMat);
            Renderer rmR = ringMat.GetComponent<Renderer>();
            rmR.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.10f, 0.19f, 0.38f), 0.28f, 0.04f);
            rmR.shadowCastingMode = ShadowCastingMode.Off;

            // Inner royal-blue vinyl mat + crisp subtle championship border frame
            GameObject ringInner = MakeStaticBox("BoxingRing_InnerCanvas", staticStage, new Vector3(0f, 0.004f, 0f), new Vector3(6.32f, 0.012f, 6.32f), new Color(0.14f, 0.30f, 0.58f));
            ringInner.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.14f, 0.30f, 0.58f), 0.24f, 0.02f);

            Color trimCol = new Color(0.55f, 0.80f, 1f);
            MakeStaticBox("RingLine_Front", staticStage, new Vector3(0f, 0.012f, -3.20f), new Vector3(6.50f, 0.008f, 0.09f), trimCol);
            MakeStaticBox("RingLine_Back",  staticStage, new Vector3(0f, 0.012f,  3.20f), new Vector3(6.50f, 0.008f, 0.09f), trimCol);
            MakeStaticBox("RingLine_Left",  staticStage, new Vector3(-3.20f, 0.012f, 0f), new Vector3(0.09f, 0.008f, 6.50f), trimCol);
            MakeStaticBox("RingLine_Right", staticStage, new Vector3( 3.20f, 0.012f, 0f), new Vector3(0.09f, 0.008f, 6.50f), trimCol);

            MakeStaticBox("BoxingRing_Apron", staticStage, new Vector3(0f, -0.34f, 0f), new Vector3(7.85f, 0.28f, 7.85f), new Color(0.68f, 0.14f, 0.22f));
            MakeStaticBox("BoxingRing_GoldTrim", staticStage, new Vector3(0f, -0.17f, 0f), new Vector3(7.62f, 0.08f, 7.62f), new Color(0.98f, 0.78f, 0.18f));

            // 4 Chunky Corner Turnbuckle Posts (Cylinders for smooth vinyl-toy look!)
            Vector3[] corners = {
                new Vector3(-3.55f, 0f, -3.55f), new Vector3( 3.55f, 0f, -3.55f),
                new Vector3(-3.55f, 0f,  3.55f), new Vector3( 3.55f, 0f,  3.55f)
            };
            Color[] postCols = {
                new Color(0.14f, 0.56f, 0.98f), new Color(0.92f, 0.20f, 0.26f),
                new Color(0.92f, 0.20f, 0.26f), new Color(0.14f, 0.56f, 0.98f)
            };
            for (int c = 0; c < 4; c++)
            {
                MakeStaticCylinder("RingPost_" + c, staticStage, corners[c] + Vector3.up * 0.90f, Quaternion.identity, new Vector3(0.32f, 0.90f, 0.32f), postCols[c]);
                MakeStaticCylinder("RingPostCap_" + c, staticStage, corners[c] + Vector3.up * 1.84f, Quaternion.identity, new Vector3(0.38f, 0.08f, 0.38f), new Color(0.98f, 0.80f, 0.18f));
            }

            // Smooth Tubular Boxing Ropes (back, left, right — keeping front clear for heroic camera!)
            float[] ropeHeights = { 0.54f, 1.00f, 1.46f };
            Color[] ropeCols = { new Color(0.94f, 0.22f, 0.26f), new Color(0.94f, 0.96f, 1f), new Color(0.16f, 0.62f, 0.98f) };
            for (int r = 0; r < 3; r++)
            {
                MakeStaticCylinder("BackRope_" + r, staticStage, new Vector3(0f, ropeHeights[r], 3.55f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.085f, 3.55f, 0.085f), ropeCols[r]);
                MakeStaticCylinder("LeftRope_" + r, staticStage, new Vector3(-3.55f, ropeHeights[r], 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.085f, 3.55f, 0.085f), ropeCols[r]);
                MakeStaticCylinder("RightRope_" + r, staticStage, new Vector3(3.55f, ropeHeights[r], 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.085f, 3.55f, 0.085f), ropeCols[r]);
            }

            // Stylized Cartoon Boxing Arena Backdrop (bleacher tiers, championship banners, overhead light rig + beams!)
            MakeStaticBox("ShowcaseBackWall", staticStage, new Vector3(0f, 3.2f, 7.8f), new Vector3(36f, 7.2f, 0.6f), new Color(0.11f, 0.15f, 0.26f));
            MakeStaticBox("ArenaBleacher_1", staticStage, new Vector3(0f, 0.35f, 6.2f), new Vector3(24f, 0.9f, 1.8f), new Color(0.14f, 0.18f, 0.30f));
            MakeStaticBox("ArenaBleacher_2", staticStage, new Vector3(0f, 1.05f, 7.0f), new Vector3(24f, 0.9f, 1.4f), new Color(0.16f, 0.21f, 0.35f));

            // Championship Arena Banners & Glowing Neon Pillars
            Color[] bannerCols = { new Color(0.92f, 0.22f, 0.28f), new Color(0.98f, 0.78f, 0.18f), new Color(0.16f, 0.74f, 0.98f) };
            for (int b = -2; b <= 2; b++)
            {
                if (b == 0) continue;
                float bx = b * 3.1f;
                Color bCol = bannerCols[Mathf.Abs(b) % bannerCols.Length];
                MakeStaticBox("ArenaBanner_" + b, staticStage, new Vector3(bx, 3.7f, 7.35f), new Vector3(1.1f, 2.5f, 0.12f), bCol);
                MakeStaticBox("ArenaBannerTrim_" + b, staticStage, new Vector3(bx, 2.45f, 7.33f), new Vector3(1.22f, 0.14f, 0.14f), new Color(0.98f, 0.82f, 0.22f));
            }

            for (int px = -8; px <= 8; px += 4)
            {
                MakeStaticBox("ArenaPillar_" + px, staticStage, new Vector3(px, 3.2f, 7.3f), new Vector3(0.55f, 6.8f, 0.55f), new Color(0.15f, 0.19f, 0.32f));
                Color stripCol = (px == 0) ? new Color(0.22f, 0.88f, 1f) : new Color(1f, 0.78f, 0.18f);
                GameObject lightBar = MakeStaticBox("ArenaLightStrip_" + px, staticStage, new Vector3(px, 3.2f, 6.98f), new Vector3(0.14f, 5.2f, 0.08f), stripCol);
                lightBar.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(stripCol, 0.6f, 0f, true);
            }

            // Overhead Arena Truss & Translucent Spotlight Beams
            MakeStaticBox("OverheadTruss", staticStage, new Vector3(0f, 5.4f, 0f), new Vector3(9.6f, 0.28f, 0.36f), new Color(0.18f, 0.22f, 0.34f));
            for (int lx = -1; lx <= 1; lx += 2)
            {
                GameObject lamp = MakeStaticCylinder("TrussLamp_" + lx, staticStage, new Vector3(lx * 2.4f, 5.15f, 0f), Quaternion.identity, new Vector3(0.32f, 0.18f, 0.32f), new Color(1f, 0.90f, 0.55f));
                lamp.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.90f, 0.55f), 0.7f, 0f, true);
            }

            // Real KayKit Props & Stylized Boxing Gear framing the ring (local space!)
            StylizedProps.BuildLockers(staticStage, new Vector3(-5.2f, -0.3f, 4.8f), 22f);
            StylizedProps.BuildCrateStack(staticStage, new Vector3(5.2f, -0.3f, 4.8f), -22f);
            StylizedProps.BuildPunchingBag(staticStage, new Vector3(4.9f, -0.3f, 2.2f));
            StylizedProps.BuildPunchingBag(staticStage, new Vector3(-4.9f, -0.3f, 2.2f));

            // Glowing Championship Hero Pedestal Disc
            StylizedProps.BuildWhiteOvalZone("ShowcasePedestal", staticStage, new Vector3(0f, 0.02f, 0f), 2.8f, 2.4f, new Color(0.24f, 0.88f, 1f));

            StaticBatchingUtility.Combine(staticStage.gameObject);

            // Warm Hero Spotlight + Cool Rim Point Light for 3-point commercial fighter pop!
            GameObject spotObj = new GameObject("ArenaHeroSpotlight");
            spotObj.transform.SetParent(sRoot, false);
            spotObj.transform.localPosition = new Vector3(0.6f, 6.2f, -2.2f);
            spotObj.transform.localRotation = Quaternion.Euler(64f, -8f, 0f);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 56f;
            spot.range = 16f;
            spot.intensity = 4.0f;
            spot.shadows = LightShadows.None;
            spot.color = new Color(1f, 0.92f, 0.76f);

            GameObject rimObj = new GameObject("ArenaHeroRimLight");
            rimObj.transform.SetParent(sRoot, false);
            rimObj.transform.localPosition = new Vector3(-2.4f, 2.8f, 2.8f);
            Light rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.range = 9f;
            rim.intensity = 2.8f;
            rim.shadows = LightShadows.None;
            rim.color = new Color(0.22f, 0.84f, 1f);

            // Live Rigged Quaternius Champion Boxer on Center Pedestal!
            GameObject heroObj = new GameObject("ShowcaseBoxer");
            heroObj.transform.SetParent(sRoot, false);
            heroObj.transform.localPosition = Vector3.zero;
            heroObj.transform.localRotation = Quaternion.Euler(0f, 166f, 0f);
            boxerRig = CharacterAnimatorRig.BuildHumanoidOn(heroObj, CharacterArchetype.PlayerBoxer, new Color(0.14f, 0.56f, 0.98f), 1.24f);
            boxerRig.SetShowcaseMode(true);
            RefreshEvolution(boxerRig);

            return root;
        }

        public static void RefreshEvolution(CharacterAnimatorRig boxerRig)
        {
            if (boxerRig == null) return;
            int tier = SaveManager.GetBoxerEvolutionTier();
            if (boxerRig.evolutionTier2Visual != null) boxerRig.evolutionTier2Visual.SetActive(tier >= 1);
            if (boxerRig.evolutionTier3Aura != null) boxerRig.evolutionTier3Aura.SetActive(tier >= 2);
            Color gloveCol = tier == 2 ? new Color(1f, 0.84f, 0.16f) : (tier == 1 ? new Color(0.95f, 0.52f, 0.14f) : new Color(0.08f, 0.80f, 0.98f));
            Material gloveMat = StylizedArtFactory.MakeSolidMaterial(gloveCol, 0.42f, 0.08f);
            if (boxerRig.leftHandSocket != null)
            {
                Renderer[] lRends = boxerRig.leftHandSocket.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < lRends.Length; i++)
                {
                    if (lRends[i].gameObject.name != "GloveCuff") lRends[i].sharedMaterial = gloveMat;
                }
            }
            if (boxerRig.rightHandSocket != null)
            {
                Renderer[] rRends = boxerRig.rightHandSocket.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rRends.Length; i++)
                {
                    if (rRends[i].gameObject.name != "GloveCuff") rRends[i].sharedMaterial = gloveMat;
                }
            }
        }

        private static GameObject MakeStaticBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color col)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            KillCollider(go);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.28f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        private static GameObject MakeStaticCylinder(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Color col)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            KillCollider(go);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.36f, 0.06f);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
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
