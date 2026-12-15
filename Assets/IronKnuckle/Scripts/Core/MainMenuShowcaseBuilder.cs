#pragma warning disable CS0649
using UnityEngine;
using UnityEngine.Rendering;

namespace IronKnuckle
{
    /// <summary>
    /// Builds and refreshes the live 3D Boxing Ring Showcase stage behind the Main Menu.
    /// Static-batches all non-moving ring & gym geometry for smooth performance on older phones.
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

            GameObject gymFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gymFloor.name = "GymFloor_Wide";
            gymFloor.transform.SetParent(staticStage, false);
            gymFloor.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            gymFloor.transform.localScale = new Vector3(32f, 0.5f, 24f);
            KillCollider(gymFloor);
            Renderer gfR = gymFloor.GetComponent<Renderer>();
            gfR.sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(
                new Color(0.22f, 0.25f, 0.34f), new Color(0.18f, 0.20f, 0.28f), 32f, 24f, 2.0f);
            gfR.shadowCastingMode = ShadowCastingMode.Off;

            GameObject ringMat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ringMat.name = "BoxingRing_Canvas";
            ringMat.transform.SetParent(staticStage, false);
            ringMat.transform.localPosition = new Vector3(0f, -0.15f, 0f);
            ringMat.transform.localScale = new Vector3(7.4f, 0.30f, 7.4f);
            KillCollider(ringMat);
            Renderer rmR = ringMat.GetComponent<Renderer>();
            rmR.sharedMaterial = StylizedArtFactory.MakeCheckerFloorMaterial(
                new Color(0.84f, 0.90f, 0.98f), new Color(0.72f, 0.80f, 0.92f), 7.4f, 7.4f, 1.4f);
            rmR.shadowCastingMode = ShadowCastingMode.Off;

            MakeStaticBox("BoxingRing_Apron", staticStage, new Vector3(0f, -0.34f, 0f), new Vector3(7.8f, 0.26f, 7.8f), new Color(0.76f, 0.16f, 0.22f));
            MakeStaticBox("BoxingRing_GoldTrim", staticStage, new Vector3(0f, -0.18f, 0f), new Vector3(7.6f, 0.08f, 7.6f), new Color(0.98f, 0.78f, 0.16f));

            Vector3[] corners = {
                new Vector3(-3.55f, 0f, -3.55f), new Vector3( 3.55f, 0f, -3.55f),
                new Vector3(-3.55f, 0f,  3.55f), new Vector3( 3.55f, 0f,  3.55f)
            };
            Color[] postCols = {
                new Color(0.16f, 0.56f, 0.96f), new Color(0.94f, 0.22f, 0.26f),
                new Color(0.94f, 0.22f, 0.26f), new Color(0.16f, 0.56f, 0.96f)
            };
            for (int c = 0; c < 4; c++)
            {
                MakeStaticBox("RingPost_" + c, staticStage, corners[c] + Vector3.up * 0.88f, new Vector3(0.32f, 1.76f, 0.32f), postCols[c]);
                MakeStaticBox("RingPostCap_" + c, staticStage, corners[c] + Vector3.up * 1.80f, new Vector3(0.38f, 0.12f, 0.38f), new Color(0.98f, 0.82f, 0.20f));
            }

            float[] ropeHeights = { 0.55f, 1.00f, 1.45f };
            Color[] ropeCols = { new Color(0.96f, 0.22f, 0.24f), Color.white, new Color(0.18f, 0.62f, 0.98f) };
            for (int r = 0; r < 3; r++)
            {
                MakeStaticBox("BackRope_" + r, staticStage, new Vector3(0f, ropeHeights[r], 3.55f), new Vector3(7.1f, 0.08f, 0.08f), ropeCols[r]);
                MakeStaticBox("LeftRope_" + r, staticStage, new Vector3(-3.55f, ropeHeights[r], 0f), new Vector3(0.08f, 0.08f, 7.1f), ropeCols[r]);
                MakeStaticBox("RightRope_" + r, staticStage, new Vector3(3.55f, ropeHeights[r], 0f), new Vector3(0.08f, 0.08f, 7.1f), ropeCols[r]);
            }

            StylizedProps.BuildStyledWall("ShowcaseBackWall", staticStage, stageOrigin + new Vector3(0f, 2.4f, 6.4f),
                new Vector3(32f, 5.4f, 0.6f), new Color(0.18f, 0.23f, 0.34f), new Color(0.96f, 0.76f, 0.18f));
            for (int px = -9; px <= 9; px += 6)
            {
                MakeStaticBox("ArenaPillar_" + px, staticStage, new Vector3(px, 2.4f, 6.0f), new Vector3(0.55f, 5.2f, 0.55f), new Color(0.28f, 0.34f, 0.48f));
                GameObject lightBar = MakeStaticBox("ArenaLightStrip_" + px, staticStage, new Vector3(px, 2.4f, 5.70f), new Vector3(0.16f, 4.4f, 0.08f), new Color(1f, 0.78f, 0.18f));
                lightBar.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(1f, 0.78f, 0.18f), 0.5f, 0f, true);
            }

            StylizedProps.BuildPottedPlant(staticStage, stageOrigin + new Vector3(-5.8f, -0.3f, 4.6f));
            StylizedProps.BuildPottedPlant(staticStage, stageOrigin + new Vector3(5.8f, -0.3f, 4.6f));
            StylizedProps.BuildLockers(staticStage, stageOrigin + new Vector3(-5.2f, -0.3f, 5.1f), 15f);
            StylizedProps.BuildPunchingBag(staticStage, stageOrigin + new Vector3(5.2f, -0.3f, 4.2f));
            StylizedProps.BuildPunchingBag(staticStage, stageOrigin + new Vector3(-6.8f, -0.3f, 2.4f));
            StylizedProps.BuildWhiteOvalZone("ShowcasePedestal", staticStage, stageOrigin + new Vector3(0f, 0.01f, 0f), 3.1f, 2.6f, new Color(0.26f, 0.90f, 1f));

            StaticBatchingUtility.Combine(staticStage.gameObject);

            GameObject spotObj = new GameObject("ArenaHeroSpotlight");
            spotObj.transform.SetParent(sRoot, false);
            spotObj.transform.localPosition = new Vector3(0f, 6.8f, -1.5f);
            spotObj.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 62f;
            spot.range = 16f;
            spot.intensity = 3.2f;
            spot.shadows = LightShadows.None;
            spot.color = new Color(1f, 0.94f, 0.80f);

            GameObject heroObj = new GameObject("ShowcaseBoxer");
            heroObj.transform.SetParent(sRoot, false);
            heroObj.transform.localPosition = Vector3.zero;
            heroObj.transform.localRotation = Quaternion.Euler(0f, 168f, 0f);
            boxerRig = CharacterAnimatorRig.BuildHumanoidOn(heroObj, CharacterArchetype.PlayerBoxer, new Color(0.14f, 0.60f, 0.98f), 1.38f);
            RefreshEvolution(boxerRig);

            return root;
        }

        public static void RefreshEvolution(CharacterAnimatorRig boxerRig)
        {
            if (boxerRig == null) return;
            int tier = SaveManager.GetBoxerEvolutionTier();
            if (boxerRig.evolutionTier2Visual != null) boxerRig.evolutionTier2Visual.SetActive(tier >= 1);
            if (boxerRig.evolutionTier3Aura != null) boxerRig.evolutionTier3Aura.SetActive(tier >= 2);
            Color gloveCol = tier == 2 ? new Color(1f, 0.84f, 0.16f) : (tier == 1 ? new Color(0.95f, 0.52f, 0.14f) : new Color(0.16f, 0.88f, 1f));
            Material gloveMat = StylizedArtFactory.MakeSolidMaterial(gloveCol, 0.35f);
            if (boxerRig.leftGloveRenderer != null) boxerRig.leftGloveRenderer.sharedMaterial = gloveMat;
            if (boxerRig.rightGloveRenderer != null) boxerRig.rightGloveRenderer.sharedMaterial = gloveMat;
            if (boxerRig.headbandRenderer != null) boxerRig.headbandRenderer.sharedMaterial = gloveMat;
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
