#pragma warning disable CS0649
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    public enum CharacterArchetype
    {
        PlayerBoxer,
        StreetThug,
        FastKnifeThug,
        ArmoredBouncer,
        Boss
    }

    /// <summary>
    /// Builds and animates a proper stylized 3D articulated humanoid character (inspired by
    /// Walkers Attack's clean expressive figures) with Head, Torso, Jacket/Shorts, Pivoted
    /// Left & Right Arms + Gloves/Weapon, Pivoted Legs + Shoes, and Ground Contact Shadow.
    /// Drives smooth running stride, idle bounce, Jab/Hook/Uppercut punch arcs, enemy wind-up
    /// raise-arm pose, hit flash across all renderers, and KO tumble-back knockdown!
    /// </summary>
    public class CharacterAnimatorRig : MonoBehaviour
    {
        public Transform visualRoot;
        public Transform torsoPivot;
        public Transform headPivot;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform leftHandSocket;
        public Transform rightHandSocket;

        public Renderer headbandRenderer;
        public Renderer leftGloveRenderer;
        public Renderer rightGloveRenderer;
        public GameObject armorShieldVisual;
        public GameObject evolutionTier2Visual;
        public GameObject evolutionTier3Aura;
        public GameObject shieldVisual;
        public Transform bossAuraRing;
        public Transform shieldOrbitPivot;

        private static Mesh sharedThinRingMesh;
        private static MaterialPropertyBlock flashPropBlock;
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorPropId = Shader.PropertyToID("_Color");

        private readonly List<Renderer> flashRenderers = new List<Renderer>();
        private readonly List<Color> baseColors = new List<Color>();
        private float walkCycle;
        private float punchOverrideTimer;
        private BoxingStance activePunchStance;
        private bool activePunchLeft;
        private bool isWindingUp;
        private float windUpProgress;
        private bool isKnockedOut;

        private Rigidbody trackedRb;

        private void Awake()
        {
            trackedRb = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (isKnockedOut || torsoPivot == null) return;

            if (bossAuraRing != null)
            {
                bossAuraRing.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.2f) * 0.06f;
                bossAuraRing.localScale = new Vector3(1.18f * pulse, 1f, 1.18f * pulse);
            }

            if (shieldOrbitPivot != null && shieldVisual != null && shieldVisual.activeSelf)
            {
                shieldOrbitPivot.Rotate(0f, 105f * Time.deltaTime, 0f, Space.Self);
                shieldOrbitPivot.localPosition = new Vector3(0f, 1.02f + Mathf.Sin(Time.time * 4.8f) * 0.07f, 0f);
            }

            float speed = 0f;
            if (trackedRb != null)
            {
                Vector3 v = trackedRb.linearVelocity;
                v.y = 0f;
                speed = v.magnitude;
            }

            bool moving = speed > 0.25f;
            if (moving)
            {
                walkCycle += Time.deltaTime * (speed * 2.4f);
                float stride = Mathf.Sin(walkCycle);
                float bounce = Mathf.Abs(Mathf.Cos(walkCycle)) * 0.08f;

                torsoPivot.localPosition = new Vector3(0f, 0.88f + bounce, 0f);
                torsoPivot.localRotation = Quaternion.Euler(7f, stride * 6f, 0f);

                if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Euler(stride * 38f, 0f, 0f);
                if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(-stride * 38f, 0f, 0f);

                if (punchOverrideTimer <= 0f && !isWindingUp)
                {
                    if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-32f - stride * 24f, 0f, -8f);
                    if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-32f + stride * 24f, 0f, 8f);
                }
            }
            else
            {
                // Boxing guard idle bounce!
                float idleT = Time.time * 3.8f;
                float bob = Mathf.Sin(idleT) * 0.035f;
                torsoPivot.localPosition = new Vector3(0f, 0.88f + bob, 0f);
                torsoPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(idleT * 0.5f) * 5f, 0f);

                if (leftLegPivot != null) leftLegPivot.localRotation = Quaternion.Lerp(leftLegPivot.localRotation, Quaternion.Euler(-6f, 0f, -4f), Time.deltaTime * 10f);
                if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Lerp(rightLegPivot.localRotation, Quaternion.Euler(6f, 0f, 4f), Time.deltaTime * 10f);

                if (punchOverrideTimer <= 0f && !isWindingUp)
                {
                    // Guard up boxing stance!
                    float guardBob = Mathf.Sin(idleT) * 5f;
                    if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Lerp(leftArmPivot.localRotation, Quaternion.Euler(-64f + guardBob, 14f, -10f), Time.deltaTime * 12f);
                    if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Lerp(rightArmPivot.localRotation, Quaternion.Euler(-68f - guardBob, -14f, 10f), Time.deltaTime * 12f);
                }
            }

            if (isWindingUp)
            {
                // Expressive enemy wind-up: lean back and raise punching arm high!
                float pull = Mathf.Lerp(0f, 1f, windUpProgress);
                torsoPivot.localRotation = Quaternion.Euler(-16f * pull, -26f * pull, 0f);
                if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-145f * pull, -20f, 22f);
                if (leftArmPivot != null) leftArmPivot.localRotation = Quaternion.Euler(-35f, 15f, -18f);
            }
            else if (punchOverrideTimer > 0f)
            {
                punchOverrideTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(punchOverrideTimer / 0.18f);
                float snap = Mathf.Sin(t * Mathf.PI);

                Transform punchArm = activePunchLeft ? leftArmPivot : rightArmPivot;
                float side = activePunchLeft ? -1f : 1f;

                if (activePunchStance == BoxingStance.Hook)
                {
                    torsoPivot.localRotation = Quaternion.Euler(8f * snap, -side * 42f * snap, 0f);
                    if (punchArm != null) punchArm.localRotation = Quaternion.Euler(-85f, side * Mathf.Lerp(55f, -55f, t), side * 35f);
                }
                else if (activePunchStance == BoxingStance.Uppercut)
                {
                    torsoPivot.localPosition = new Vector3(0f, 0.88f + 0.22f * snap, 0.14f * snap);
                    torsoPivot.localRotation = Quaternion.Euler(-14f * snap, -28f * snap, 0f);
                    if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-20f, -155f, snap), -12f, 10f);
                }
                else
                {
                    torsoPivot.localRotation = Quaternion.Euler(10f * snap, -side * 22f * snap, 0f);
                    if (punchArm != null) punchArm.localRotation = Quaternion.Euler(-95f * snap - 30f * (1f - snap), 0f, 0f);
                }
            }
        }

        public void TriggerPunch(BoxingStance stance, bool useLeft)
        {
            activePunchStance = stance;
            activePunchLeft = useLeft;
            punchOverrideTimer = 0.18f;
        }

        public void SetWindUpState(bool active, float progress)
        {
            isWindingUp = active;
            windUpProgress = progress;
        }

        public void FlashTint(Color tint)
        {
            if (flashPropBlock == null) flashPropBlock = new MaterialPropertyBlock();
            flashPropBlock.SetColor(BaseColorPropId, tint);
            flashPropBlock.SetColor(ColorPropId, tint);
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].SetPropertyBlock(flashPropBlock);
            }
        }

        public void RestoreBaseColors()
        {
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].SetPropertyBlock(null);
            }
        }

        /// <summary>
        /// Detaches the visual rig on KO so the defeated thug flies back, tumbles onto their back,
        /// turns pale grey (just like Walkers Attack's KO'd enemies!), and fades cleanly.
        /// </summary>
        public void SpawnKnockoutTumble(Vector3 knockDir)
        {
            if (visualRoot == null) return;
            isKnockedOut = true;

            GameObject corpse = new GameObject("KO_Corpse");
            corpse.transform.position = transform.position;
            corpse.transform.rotation = transform.rotation;
            visualRoot.SetParent(corpse.transform, true);

            // Turn KO'd body pale grey via MaterialPropertyBlock (zero material allocation!)
            FlashTint(new Color(0.76f, 0.78f, 0.82f));

            KnockoutCorpseFX fx = corpse.AddComponent<KnockoutCorpseFX>();
            fx.Launch(knockDir);
        }

        // ====================================================================
        // PROCEDURAL STYLIZED HUMANOID FACTORY
        // ====================================================================
        public static CharacterAnimatorRig BuildHumanoidOn(GameObject host, CharacterArchetype archetype, Color primaryColor, float scale = 1f)
        {
            CharacterAnimatorRig rig = host.AddComponent<CharacterAnimatorRig>();

            Transform vRoot = new GameObject("VisualRoot").transform;
            vRoot.SetParent(host.transform, false);
            vRoot.localScale = Vector3.one * scale;
            rig.visualRoot = vRoot;

            // Soft Circular Ground Contact Shadow
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "ContactShadow";
            shadow.transform.SetParent(vRoot, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.one * 1.35f;
            KillCollider(shadow);
            Renderer shR = shadow.GetComponent<Renderer>();
            shR.sharedMaterial = StylizedArtFactory.MakeContactShadowMaterial();
            shR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Palette by Archetype
            Color skinColor = archetype == CharacterArchetype.PlayerBoxer
                ? new Color(0.98f, 0.84f, 0.72f)
                : (archetype == CharacterArchetype.Boss ? new Color(0.95f, 0.78f, 0.66f) : new Color(0.92f, 0.78f, 0.68f));
            Color shirtColor = primaryColor;
            Color pantsColor = archetype == CharacterArchetype.PlayerBoxer
                ? new Color(0.14f, 0.24f, 0.42f)
                : new Color(0.18f, 0.20f, 0.24f);
            Color shoeColor = new Color(0.12f, 0.12f, 0.15f);

            // --- TORSO PIVOT ---
            Transform torso = new GameObject("TorsoPivot").transform;
            torso.SetParent(vRoot, false);
            torso.localPosition = new Vector3(0f, 0.88f, 0f);
            rig.torsoPivot = torso;

            // Torso / Jacket Body
            GameObject chest = MakePart("Chest", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f, 0f), new Vector3(0.56f, 0.60f, 0.34f), shirtColor, rig);
            // Waist / Belt (strictly wider than Chest on X/Z so zero coplanar faces)
            Color beltCol = archetype == CharacterArchetype.Boss ? new Color(1f, 0.82f, 0.15f) : new Color(0.10f, 0.11f, 0.14f);
            MakePart("Belt", PrimitiveType.Cube, torso, new Vector3(0f, -0.14f, 0f), new Vector3(0.60f, 0.14f, 0.38f), beltCol, rig);
            // Clean Neck connecting Torso to Head
            MakePart("Neck", PrimitiveType.Cylinder, torso, new Vector3(0f, 0.50f, 0f), new Vector3(0.18f, 0.08f, 0.18f), skinColor, rig);

            // --- HEAD PIVOT ---
            Transform headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torso, false);
            headPivot.localPosition = new Vector3(0f, 0.55f, 0f);
            rig.headPivot = headPivot;

            // Expressive Rounded Stylized Head (clean radius 0.25 -> top at y=0.47)
            MakePart("Head", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.22f, 0f), new Vector3(0.50f, 0.50f, 0.50f), skinColor, rig);

            // Archetype Headgear & Identity (strict clearance above y=0.47 so ZERO Z-fighting!)
            if (archetype == CharacterArchetype.PlayerBoxer)
            {
                // Sleek Hair sitting cleanly above crown (top at 0.34 + 0.17 = 0.51 > 0.47)
                MakePart("HairCap", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.34f, -0.02f), new Vector3(0.53f, 0.34f, 0.53f), new Color(0.12f, 0.13f, 0.17f), null);
                // Concentric Stance-Colored Boxer Headband (zero offset clipping)
                GameObject band = MakePart("StanceHeadband", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.30f, 0f), new Vector3(0.54f, 0.045f, 0.54f), Color.cyan, null);
                rig.headbandRenderer = band.GetComponent<Renderer>();
                // Stylized Eyes + Determined Eyebrows facing forward (+Z)
                Color eyeCol = new Color(0.08f, 0.09f, 0.12f);
                MakePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.095f, 0.20f, 0.230f), new Vector3(0.068f, 0.068f, 0.05f), eyeCol, null);
                MakePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.095f, 0.20f, 0.230f), new Vector3(0.068f, 0.068f, 0.05f), eyeCol, null);
                MakePart("BeltBuckle", PrimitiveType.Cube, torso, new Vector3(0f, -0.14f, 0.20f), new Vector3(0.18f, 0.12f, 0.05f), new Color(1f, 0.84f, 0.18f), null);
            }
            else if (archetype == CharacterArchetype.StreetThug)
            {
                // Expressive Street Fighter Thug: cuffed knit beanie, scowling eyebrows/eyes, sleeveless leather vest, silver buckle!
                MakePart("BeanieCrown", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.35f, -0.02f), new Vector3(0.54f, 0.34f, 0.54f), new Color(0.20f, 0.16f, 0.18f), rig);
                MakePart("BeanieCuff", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.30f, -0.01f), new Vector3(0.56f, 0.055f, 0.56f), new Color(0.32f, 0.22f, 0.20f), rig);
                // Angry eyebrows + glowing determined eyes
                Color browCol = new Color(0.10f, 0.08f, 0.10f);
                GameObject lb = MakePart("LeftBrow", PrimitiveType.Cube, headPivot, new Vector3(-0.095f, 0.255f, 0.242f), new Vector3(0.13f, 0.035f, 0.04f), browCol, null);
                lb.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
                GameObject rb = MakePart("RightBrow", PrimitiveType.Cube, headPivot, new Vector3(0.095f, 0.255f, 0.242f), new Vector3(0.13f, 0.035f, 0.04f), browCol, null);
                rb.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
                MakePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.095f, 0.205f, 0.238f), new Vector3(0.062f, 0.055f, 0.045f), new Color(0.98f, 0.94f, 0.86f), null);
                MakePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.095f, 0.205f, 0.238f), new Vector3(0.062f, 0.055f, 0.045f), new Color(0.98f, 0.94f, 0.86f), null);
                // Open dark leather street vest panels (strictly outside chest so zero Z-fighting!)
                Color vestCol = new Color(0.14f, 0.14f, 0.18f);
                MakePart("VestLeft", PrimitiveType.Cube, torso, new Vector3(-0.185f, 0.18f, 0.01f), new Vector3(0.22f, 0.56f, 0.39f), vestCol, rig);
                MakePart("VestRight", PrimitiveType.Cube, torso, new Vector3(0.185f, 0.18f, 0.01f), new Vector3(0.22f, 0.56f, 0.39f), vestCol, rig);
                MakePart("BeltBuckle", PrimitiveType.Cube, torso, new Vector3(0f, -0.14f, 0.205f), new Vector3(0.16f, 0.11f, 0.05f), new Color(0.84f, 0.86f, 0.90f), null);
            }
            else if (archetype == CharacterArchetype.FastKnifeThug)
            {
                // Cyber-Punk Knife Assassin: 3-spike neon mohawk, glowing eyes, ninja bandana mask, crimson scarf, diagonal chest strap!
                Color neonPink = new Color(1f, 0.18f, 0.68f);
                GameObject s1 = MakePart("MohawkFront", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.48f, 0.11f), new Vector3(0.10f, 0.24f, 0.14f), neonPink, null);
                s1.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                MakePart("MohawkMid", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.52f, -0.02f), new Vector3(0.11f, 0.28f, 0.15f), neonPink, null);
                GameObject s3 = MakePart("MohawkBack", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.45f, -0.15f), new Vector3(0.10f, 0.24f, 0.14f), neonPink, null);
                s3.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                // Face bandana + fierce glowing cyber eyes
                MakePart("Bandana", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.12f, 0.19f), new Vector3(0.44f, 0.17f, 0.21f), new Color(0.13f, 0.10f, 0.20f), rig);
                MakePart("CyberEyeL", PrimitiveType.Cube, headPivot, new Vector3(-0.095f, 0.23f, 0.242f), new Vector3(0.09f, 0.042f, 0.045f), new Color(1f, 0.88f, 0.18f), null);
                MakePart("CyberEyeR", PrimitiveType.Cube, headPivot, new Vector3(0.095f, 0.23f, 0.242f), new Vector3(0.09f, 0.042f, 0.045f), new Color(1f, 0.88f, 0.18f), null);
                // Flowing Crimson Scarf Collar + Sleek Cross-Strap
                MakePart("CrimsonScarf", PrimitiveType.Cylinder, torso, new Vector3(0f, 0.45f, 0f), new Vector3(0.46f, 0.075f, 0.40f), new Color(0.92f, 0.14f, 0.26f), null);
                GameObject scarfTail = MakePart("ScarfTail", PrimitiveType.Cube, torso, new Vector3(0.12f, 0.26f, -0.22f), new Vector3(0.14f, 0.42f, 0.06f), new Color(0.92f, 0.14f, 0.26f), null);
                scarfTail.transform.localRotation = Quaternion.Euler(14f, 0f, -12f);
                GameObject strap = MakePart("TacticalStrap", PrimitiveType.Cube, torso, new Vector3(0f, 0.16f, 0.195f), new Vector3(0.11f, 0.64f, 0.04f), new Color(0.14f, 0.12f, 0.20f), null);
                strap.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
            }
            else if (archetype == CharacterArchetype.ArmoredBouncer)
            {
                // Heavy Riot Enforcer: Reinforced Helmet + Steel Crest + Glowing Cyan Visor + Dual Shoulder Pauldrons + Hazard Chest Plate!
                Color armorNavy = new Color(0.14f, 0.20f, 0.32f);
                Color steelTrim = new Color(0.76f, 0.84f, 0.94f);
                MakePart("Helmet", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.31f, 0f), new Vector3(0.60f, 0.46f, 0.60f), armorNavy, rig);
                MakePart("HelmetCrest", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.51f, 0f), new Vector3(0.12f, 0.12f, 0.52f), steelTrim, null);
                GameObject visor = MakePart("HelmetVisor", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.22f, 0.26f), new Vector3(0.44f, 0.14f, 0.10f), new Color(0.22f, 0.92f, 1f), null);
                visor.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.22f, 0.92f, 1f), 0.7f, 0.1f, true);
                // Heavy Ballistic Vest + Yellow Hazard Chest Trim + Dual Metallic Pauldrons
                MakePart("ArmorVest", PrimitiveType.Cube, torso, new Vector3(0f, 0.18f, 0f), new Vector3(0.68f, 0.52f, 0.46f), armorNavy, rig);
                MakePart("HazardPlate", PrimitiveType.Cube, torso, new Vector3(0f, 0.24f, 0.245f), new Vector3(0.46f, 0.14f, 0.04f), new Color(1f, 0.78f, 0.14f), null);
                MakePart("BouncerPauldronL", PrimitiveType.Sphere, torso, new Vector3(-0.44f, 0.40f, 0f), new Vector3(0.32f, 0.26f, 0.36f), steelTrim, null);
                MakePart("BouncerPauldronR", PrimitiveType.Sphere, torso, new Vector3(0.44f, 0.40f, 0f), new Vector3(0.32f, 0.26f, 0.36f), steelTrim, null);
            }
            else if (archetype == CharacterArchetype.Boss)
            {
                // Turf Kingpin Boss: Spiked Crown-Hair, Glowing Gold Aviators, Gold Collar & Medallion Chain, Spiked Iron Pauldrons, Crimson Ground Aura!
                Color bossGold = new Color(1f, 0.82f, 0.16f);
                Color ironDark = new Color(0.14f, 0.13f, 0.16f);
                MakePart("BossHair", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.43f, -0.01f), new Vector3(0.54f, 0.20f, 0.52f), ironDark, null);
                // 3 Golden Crown Spikes on Boss head
                MakePart("CrownSpikeL", PrimitiveType.Cube, headPivot, new Vector3(-0.16f, 0.56f, 0.12f), new Vector3(0.09f, 0.18f, 0.09f), bossGold, null);
                MakePart("CrownSpikeM", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.60f, 0.14f), new Vector3(0.11f, 0.24f, 0.11f), bossGold, null);
                MakePart("CrownSpikeR", PrimitiveType.Cube, headPivot, new Vector3(0.16f, 0.56f, 0.12f), new Vector3(0.09f, 0.18f, 0.09f), bossGold, null);
                GameObject shades = MakePart("BossGoldShades", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.22f, 0.255f), new Vector3(0.46f, 0.12f, 0.08f), bossGold, null);
                shades.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(bossGold, 0.8f, 0.4f, true);
                // Royal Gold Collar + Hanging Medallion Chain + Dual Spiked Shoulder Pauldrons!
                MakePart("BossCollar", PrimitiveType.Cube, torso, new Vector3(0f, 0.43f, -0.02f), new Vector3(0.74f, 0.15f, 0.46f), bossGold, null);
                MakePart("BossChainMedallion", PrimitiveType.Cylinder, torso, new Vector3(0f, 0.20f, 0.205f), new Vector3(0.22f, 0.04f, 0.22f), bossGold, null).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                MakePart("BossPauldronL", PrimitiveType.Sphere, torso, new Vector3(-0.46f, 0.42f, 0f), new Vector3(0.36f, 0.28f, 0.38f), ironDark, null);
                MakePart("BossPauldronR", PrimitiveType.Sphere, torso, new Vector3(0.46f, 0.42f, 0f), new Vector3(0.36f, 0.28f, 0.38f), ironDark, null);
                MakePart("BossSpikeL", PrimitiveType.Cube, torso, new Vector3(-0.56f, 0.55f, 0f), new Vector3(0.10f, 0.22f, 0.10f), bossGold, null).transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                MakePart("BossSpikeR", PrimitiveType.Cube, torso, new Vector3(0.56f, 0.55f, 0f), new Vector3(0.10f, 0.22f, 0.10f), bossGold, null).transform.localRotation = Quaternion.Euler(0f, 0f, -28f);

                // Sleek Thin Hollow Crimson Boss Ground Ring (never a solid flat circle!)
                GameObject bossAura = MakeThinHollowRing("BossCrimsonAura", vRoot, new Vector3(0f, 0.05f, 0f), 1.18f, new Color(1f, 0.22f, 0.18f));
                rig.bossAuraRing = bossAura.transform;
            }

            // --- LEFT & RIGHT ARM PIVOTS ---
            rig.leftArmPivot = BuildArm("LeftArm", torso, -0.38f, skinColor, shirtColor, archetype, true, rig, out rig.leftHandSocket, out rig.leftGloveRenderer);
            rig.rightArmPivot = BuildArm("RightArm", torso, 0.38f, skinColor, shirtColor, archetype, false, rig, out rig.rightHandSocket, out rig.rightGloveRenderer);

            // --- LEFT & RIGHT LEG PIVOTS ---
            rig.leftLegPivot = BuildLeg("LeftLeg", vRoot, -0.16f, pantsColor, shoeColor, rig);
            rig.rightLegPivot = BuildLeg("RightLeg", vRoot, 0.16f, pantsColor, shoeColor, rig);

            // --- ARCHETYPE EXTRAS (SHIELD, EVOLUTION, AURA) ---
            if (archetype == CharacterArchetype.PlayerBoxer)
            {
                // Tier 2 Evolution: Sleek Rounded Metallic Shoulder Pauldrons + Gold Chest Emblem (zero coplanar chest clipping!)
                GameObject pads = new GameObject("Evolution_Tier2_IronPads");
                pads.transform.SetParent(torso, false);
                Color steelCol = new Color(0.84f, 0.88f, 0.94f);
                MakePart("LeftPauldron", PrimitiveType.Sphere, pads.transform, new Vector3(-0.39f, 0.39f, 0f), new Vector3(0.28f, 0.22f, 0.32f), steelCol, null);
                MakePart("RightPauldron", PrimitiveType.Sphere, pads.transform, new Vector3(0.39f, 0.39f, 0f), new Vector3(0.28f, 0.22f, 0.32f), steelCol, null);
                MakePart("ChestEmblem", PrimitiveType.Cube, pads.transform, new Vector3(0f, 0.24f, 0.19f), new Vector3(0.22f, 0.12f, 0.04f), new Color(1f, 0.82f, 0.18f), null);
                pads.SetActive(false);
                rig.evolutionTier2Visual = pads;

                // Tier 3 Evolution: Sleek Thin Hollow Golden Champion Halo Ring
                GameObject aura = MakeThinHollowRing("Evolution_Tier3_ChampionAura", vRoot, new Vector3(0f, 0.05f, 0f), 0.98f, new Color(1f, 0.85f, 0.16f));
                aura.SetActive(false);
                rig.evolutionTier3Aura = aura;

                // Proper 3D Orbital Energy Aegis Guard Shield (3 hovering cyan-and-gold shield bucklers + slim halo!)
                GameObject shieldRoot = new GameObject("CornermanShieldVisual");
                shieldRoot.transform.SetParent(vRoot, false);
                shieldRoot.transform.localPosition = Vector3.zero;

                MakeThinHollowRing("ShieldBaseHalo", shieldRoot.transform, new Vector3(0f, 0.10f, 0f), 0.90f, new Color(0.22f, 0.92f, 1f));

                Transform orbitPivot = new GameObject("ShieldOrbitPivot").transform;
                orbitPivot.SetParent(shieldRoot.transform, false);
                orbitPivot.localPosition = new Vector3(0f, 1.02f, 0f);
                rig.shieldOrbitPivot = orbitPivot;

                Color frameNavy = new Color(0.10f, 0.26f, 0.48f);
                Color coreCyan  = new Color(0.24f, 0.94f, 1f);
                Color nodeGold  = new Color(1f, 0.84f, 0.20f);
                Material glowCyanMat = StylizedArtFactory.MakeSolidMaterial(coreCyan, 0.8f, 0.1f, true);
                Material glowGoldMat = StylizedArtFactory.MakeSolidMaterial(nodeGold, 0.7f, 0.3f, true);

                for (int s = 0; s < 3; s++)
                {
                    float ang = s * 120f;
                    float rad = ang * Mathf.Deg2Rad;
                    GameObject buckler = new GameObject("AegisBuckler_" + s);
                    buckler.transform.SetParent(orbitPivot, false);
                    buckler.transform.localPosition = new Vector3(Mathf.Sin(rad) * 0.86f, 0f, Mathf.Cos(rad) * 0.86f);
                    buckler.transform.localRotation = Quaternion.Euler(0f, ang, 0f);

                    // Layered hexagonal-feel armored energy shield plate (outer frame + glowing core + diamond crest!)
                    MakePart("OuterFrame", PrimitiveType.Cube, buckler.transform, Vector3.zero, new Vector3(0.46f, 0.62f, 0.06f), frameNavy, null);
                    GameObject core = MakePart("EnergyCore", PrimitiveType.Cube, buckler.transform, new Vector3(0f, 0f, 0.025f), new Vector3(0.36f, 0.50f, 0.05f), coreCyan, null);
                    core.GetComponent<Renderer>().sharedMaterial = glowCyanMat;
                    GameObject topTip = MakePart("TopCrest", PrimitiveType.Cube, buckler.transform, new Vector3(0f, 0.34f, 0.02f), new Vector3(0.22f, 0.12f, 0.07f), nodeGold, null);
                    topTip.GetComponent<Renderer>().sharedMaterial = glowGoldMat;
                    GameObject botTip = MakePart("BotCrest", PrimitiveType.Cube, buckler.transform, new Vector3(0f, -0.34f, 0.02f), new Vector3(0.22f, 0.12f, 0.07f), nodeGold, null);
                    botTip.GetComponent<Renderer>().sharedMaterial = glowGoldMat;
                }

                shieldRoot.SetActive(false);
                rig.shieldVisual = shieldRoot;
            }
            else
            {
                // Heavy Energy-Framed Riot Shield in front (for Armored Bouncers & Boss Guard Phase)
                GameObject riotShield = new GameObject("ArmorGuardShield");
                riotShield.transform.SetParent(torso, false);
                riotShield.transform.localPosition = new Vector3(0f, 0.12f, 0.54f);
                Color shieldCore = new Color(0.12f, 0.22f, 0.38f);
                Color shieldNeon = new Color(0.20f, 0.90f, 1f);
                MakePart("ShieldPlate", PrimitiveType.Cube, riotShield.transform, Vector3.zero, new Vector3(1.06f, 1.18f, 0.11f), shieldCore, null);
                // Bright glowing cyan riot energy rails + tactical visor viewport!
                Material neonMat = StylizedArtFactory.MakeSolidMaterial(shieldNeon, 0.7f, 0.15f, true);
                GameObject topRail = MakePart("ShieldTopRail", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, 0.56f, 0.03f), new Vector3(1.14f, 0.10f, 0.12f), shieldNeon, null);
                topRail.GetComponent<Renderer>().sharedMaterial = neonMat;
                GameObject botRail = MakePart("ShieldBotRail", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, -0.56f, 0.03f), new Vector3(1.14f, 0.10f, 0.12f), shieldNeon, null);
                botRail.GetComponent<Renderer>().sharedMaterial = neonMat;
                GameObject viewport = MakePart("ShieldViewport", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, 0.22f, 0.05f), new Vector3(0.74f, 0.22f, 0.08f), shieldNeon, null);
                viewport.GetComponent<Renderer>().sharedMaterial = neonMat;
                MakePart("ShieldCenterEmblem", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, -0.14f, 0.05f), new Vector3(0.32f, 0.32f, 0.08f), new Color(1f, 0.80f, 0.16f), null);
                rig.armorShieldVisual = riotShield;
            }

            return rig;
        }

        private static Transform BuildArm(string name, Transform torso, float xOffset, Color skinColor, Color sleeveColor,
            CharacterArchetype archetype, bool isLeft, CharacterAnimatorRig rig, out Transform handSocket, out Renderer gloveRend)
        {
            Transform armPivot = new GameObject(name + "Pivot").transform;
            armPivot.SetParent(torso, false);
            armPivot.localPosition = new Vector3(xOffset, 0.36f, 0f);

            // Rounded Shoulder Cap (prevents gaps during big hooks & uppercuts)
            MakePart("ShoulderCap", PrimitiveType.Sphere, armPivot, new Vector3(0f, -0.01f, 0f), new Vector3(0.22f, 0.22f, 0.22f), sleeveColor, rig);
            // Sleeve / Upper Arm
            MakePart("UpperArm", PrimitiveType.Cube, armPivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.19f, 0.26f, 0.19f), sleeveColor, rig);
            // Forearm
            MakePart("Forearm", PrimitiveType.Cube, armPivot, new Vector3(0f, -0.36f, 0.04f), new Vector3(0.16f, 0.24f, 0.16f), skinColor, rig);

            // Wrist Tape Cuffs on Player Boxer & Street Thugs!
            if (archetype == CharacterArchetype.PlayerBoxer || archetype == CharacterArchetype.StreetThug)
            {
                Color wrapCol = archetype == CharacterArchetype.PlayerBoxer
                    ? new Color(0.95f, 0.96f, 0.98f)
                    : new Color(0.86f, 0.82f, 0.72f);
                MakePart("WristTape", PrimitiveType.Cylinder, armPivot, new Vector3(0f, -0.44f, 0.06f), new Vector3(0.20f, 0.06f, 0.20f), wrapCol, null);
            }

            handSocket = new GameObject("HandSocket").transform;
            handSocket.SetParent(armPivot, false);
            handSocket.localPosition = new Vector3(0f, -0.52f, 0.08f);

            Color gloveCol = archetype == CharacterArchetype.PlayerBoxer
                ? Color.cyan
                : (archetype == CharacterArchetype.Boss ? new Color(1f, 0.82f, 0.16f)
                    : (archetype == CharacterArchetype.ArmoredBouncer ? new Color(0.16f, 0.22f, 0.34f) : new Color(0.22f, 0.20f, 0.22f)));
            Vector3 gloveScale = archetype == CharacterArchetype.PlayerBoxer
                ? new Vector3(0.32f, 0.30f, 0.38f)
                : (archetype == CharacterArchetype.Boss ? new Vector3(0.36f, 0.34f, 0.42f) : new Vector3(0.26f, 0.25f, 0.28f));

            GameObject glove = MakePart("Glove", PrimitiveType.Sphere, handSocket, Vector3.zero, gloveScale, gloveCol, archetype == CharacterArchetype.PlayerBoxer ? null : rig);
            gloveRend = glove.GetComponent<Renderer>();

            // Boss gets heavy metallic knuckle spikes on both Power Gauntlets!
            if (archetype == CharacterArchetype.Boss)
            {
                MakePart("KnuckleStudL", PrimitiveType.Cube, handSocket, new Vector3(-0.08f, 0f, 0.22f), new Vector3(0.06f, 0.08f, 0.10f), new Color(0.92f, 0.94f, 0.98f), null);
                MakePart("KnuckleStudR", PrimitiveType.Cube, handSocket, new Vector3(0.08f, 0f, 0.22f), new Vector3(0.06f, 0.08f, 0.10f), new Color(0.92f, 0.94f, 0.98f), null);
            }

            // Fast Knife Thug gets a proper detailed Combat Blade (handle + gold crossguard + gleaming blade)!
            if (archetype == CharacterArchetype.FastKnifeThug && !isLeft)
            {
                MakePart("KnifeGuard", PrimitiveType.Cube, handSocket, new Vector3(0f, -0.02f, 0.14f), new Vector3(0.18f, 0.06f, 0.06f), new Color(1f, 0.80f, 0.18f), null);
                GameObject blade = MakePart("KnifeBlade", PrimitiveType.Cube, handSocket, new Vector3(0f, -0.02f, 0.36f), new Vector3(0.06f, 0.10f, 0.44f), new Color(0.92f, 0.96f, 1f), null);
                blade.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(new Color(0.92f, 0.97f, 1f), 0.85f, 0.55f, true);
            }

            return armPivot;
        }

        private static Transform BuildLeg(string name, Transform vRoot, float xOffset, Color pantsColor, Color shoeColor, CharacterAnimatorRig rig)
        {
            Transform legPivot = new GameObject(name + "Pivot").transform;
            legPivot.SetParent(vRoot, false);
            legPivot.localPosition = new Vector3(xOffset, 0.70f, 0f);

            MakePart("Leg", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.30f, 0f), new Vector3(0.22f, 0.58f, 0.24f), pantsColor, rig);
            MakePart("Shoe", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.62f, 0.06f), new Vector3(0.24f, 0.14f, 0.34f), shoeColor, null);
            return legPivot;
        }

        private static GameObject MakeThinHollowRing(string name, Transform parent, Vector3 localPos, float radius, Color col)
        {
            if (sharedThinRingMesh == null)
            {
                const int segs = 32;
                const float inner = 0.86f;
                const float outer = 1.00f;
                Mesh m = new Mesh { name = "ThinHollowHaloRing" };
                Vector3[] v = new Vector3[segs * 2];
                int[] tris = new int[segs * 6];
                for (int i = 0; i < segs; i++)
                {
                    float a = (i / (float)segs) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    v[i * 2] = new Vector3(c * inner, 0f, s * inner);
                    v[i * 2 + 1] = new Vector3(c * outer, 0f, s * outer);
                    int next = (i + 1) % segs;
                    int t = i * 6;
                    tris[t]     = i * 2;
                    tris[t + 1] = next * 2 + 1;
                    tris[t + 2] = i * 2 + 1;
                    tris[t + 3] = i * 2;
                    tris[t + 4] = next * 2;
                    tris[t + 5] = next * 2 + 1;
                }
                m.vertices = v;
                m.triangles = tris;
                m.RecalculateNormals();
                sharedThinRingMesh = m;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(radius, 1f, radius);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = sharedThinRingMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.6f, 0f, true);
            return go;
        }

        private static GameObject MakePart(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color col, CharacterAnimatorRig registerFlash, PrimitiveType? overrideType = null)
        {
            GameObject go = GameObject.CreatePrimitive(overrideType ?? type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            KillCollider(go);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                // Share cached palette materials for Android SRP Batcher efficiency!
                r.sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.34f);

                if (registerFlash != null)
                {
                    registerFlash.flashRenderers.Add(r);
                    registerFlash.baseColors.Add(col);
                }
            }
            return go;
        }

        private static void KillCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
    }

    /// <summary>Tumbles a knocked-out enemy onto their back (Walkers Attack KO feel) and cleans up.</summary>
    public class KnockoutCorpseFX : MonoBehaviour
    {
        private Vector3 vel;
        private Vector3 startPos;
        private float elapsed;

        public void Launch(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            vel = dir.normalized * 5.2f;
            startPos = transform.position;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float tumbleT = Mathf.Clamp01(elapsed / 0.34f);

            if (tumbleT < 1f)
            {
                float arcY = Mathf.Sin(tumbleT * Mathf.PI) * 0.75f;
                Vector3 horiz = vel * Time.deltaTime * (1f - tumbleT * 0.6f);
                startPos += horiz;
                transform.position = new Vector3(startPos.x, 0.15f * tumbleT + arcY, startPos.z);
                transform.localRotation = Quaternion.Euler(-88f * tumbleT, transform.localEulerAngles.y, 0f);
            }
            else if (elapsed > 1.0f)
            {
                float shrinkT = Mathf.Clamp01((elapsed - 1.0f) / 0.35f);
                transform.localScale = Vector3.one * (1f - shrinkT);
                if (shrinkT >= 1f) Destroy(gameObject);
            }
        }
    }
}
