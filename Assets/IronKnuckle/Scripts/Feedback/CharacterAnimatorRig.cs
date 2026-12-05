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
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].material.color = tint;
            }
        }

        public void RestoreBaseColors()
        {
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].material.color = baseColors[i];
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

            // Turn KO'd body pale grey like Walkers Attack's defeated figures!
            Color koGrey = new Color(0.76f, 0.78f, 0.82f);
            for (int i = 0; i < flashRenderers.Count; i++)
            {
                if (flashRenderers[i] != null) flashRenderers[i].material.color = koGrey;
            }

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
                // Stylized Eyes facing forward (+Z)
                Color eyeCol = new Color(0.08f, 0.09f, 0.12f);
                MakePart("LeftEye", PrimitiveType.Sphere, headPivot, new Vector3(-0.095f, 0.21f, 0.228f), new Vector3(0.065f, 0.065f, 0.05f), eyeCol, null);
                MakePart("RightEye", PrimitiveType.Sphere, headPivot, new Vector3(0.095f, 0.21f, 0.228f), new Vector3(0.065f, 0.065f, 0.05f), eyeCol, null);
            }
            else if (archetype == CharacterArchetype.StreetThug)
            {
                // Street Beanie Cap (top at 0.35 + 0.17 = 0.52 > 0.47) + Dark Shades
                MakePart("Beanie", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.35f, -0.02f), new Vector3(0.54f, 0.34f, 0.54f), new Color(0.22f, 0.18f, 0.18f), rig);
                MakePart("Shades", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.22f, 0.24f), new Vector3(0.38f, 0.10f, 0.08f), new Color(0.08f, 0.08f, 0.10f), null);
            }
            else if (archetype == CharacterArchetype.FastKnifeThug)
            {
                // Punk Neon Mohawk + Bandana Mask!
                MakePart("Mohawk", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.45f, -0.02f), new Vector3(0.12f, 0.26f, 0.44f), new Color(1f, 0.25f, 0.72f), null);
                MakePart("Bandana", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.12f, 0.19f), new Vector3(0.42f, 0.16f, 0.20f), new Color(0.15f, 0.12f, 0.22f), rig);
            }
            else if (archetype == CharacterArchetype.ArmoredBouncer)
            {
                // Heavy Riot Helmet (top at 0.30 + 0.22 = 0.52 > 0.47) + Glowing Blue Visor + Tactical Vest
                MakePart("Helmet", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.30f, 0f), new Vector3(0.58f, 0.44f, 0.58f), new Color(0.16f, 0.22f, 0.34f), rig);
                MakePart("HelmetVisor", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.42f, 0.14f, 0.10f), new Color(0.25f, 0.88f, 1f), null);
                MakePart("ArmorVest", PrimitiveType.Cube, torso, new Vector3(0f, 0.18f, 0f), new Vector3(0.66f, 0.50f, 0.44f), new Color(0.16f, 0.22f, 0.32f), rig);
            }
            else if (archetype == CharacterArchetype.Boss)
            {
                // Boss Crown/Hair + Gold Aviator Shades + Fur/Gold Collar!
                MakePart("BossHair", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.43f, 0f), new Vector3(0.52f, 0.20f, 0.50f), new Color(0.12f, 0.10f, 0.10f), null);
                MakePart("BossGoldShades", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.22f, 0.25f), new Vector3(0.44f, 0.12f, 0.08f), new Color(1f, 0.84f, 0.16f), null);
                MakePart("BossCollar", PrimitiveType.Cube, torso, new Vector3(0f, 0.42f, -0.02f), new Vector3(0.70f, 0.14f, 0.44f), new Color(1f, 0.82f, 0.18f), null);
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

                // Tier 3 Evolution: Golden Champion Floor Ring
                GameObject aura = MakePart("Evolution_Tier3_ChampionAura", PrimitiveType.Cylinder, vRoot, new Vector3(0f, 0.05f, 0f), new Vector3(1.85f, 0.03f, 1.85f), new Color(1f, 0.85f, 0.16f), null);
                aura.SetActive(false);
                rig.evolutionTier3Aura = aura;

                // Cornerman's Sponge 1-Hit Guard Shield
                GameObject shield = MakePart("CornermanShieldVisual", PrimitiveType.Cylinder, vRoot, new Vector3(0f, 0.95f, 0f), new Vector3(1.55f, 0.07f, 1.55f), new Color(0.25f, 0.95f, 1f), null);
                shield.SetActive(false);
                rig.shieldVisual = shield;
            }
            else
            {
                // Armored Guard Riot Shield in front (for Bouncers & Boss Guard Phase)
                GameObject riotShield = new GameObject("ArmorGuardShield");
                riotShield.transform.SetParent(torso, false);
                riotShield.transform.localPosition = new Vector3(0f, 0.10f, 0.52f);
                MakePart("ShieldPlate", PrimitiveType.Cube, riotShield.transform, Vector3.zero, new Vector3(1.05f, 1.15f, 0.12f), new Color(0.18f, 0.82f, 1f), null);
                MakePart("ShieldFrame", PrimitiveType.Cube, riotShield.transform, new Vector3(0f, 0f, 0.04f), new Vector3(1.12f, 0.22f, 0.10f), new Color(0.88f, 0.95f, 1f), null);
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

            handSocket = new GameObject("HandSocket").transform;
            handSocket.SetParent(armPivot, false);
            handSocket.localPosition = new Vector3(0f, -0.52f, 0.08f);

            Color gloveCol = archetype == CharacterArchetype.PlayerBoxer
                ? Color.cyan
                : (archetype == CharacterArchetype.Boss ? new Color(1f, 0.82f, 0.16f) : new Color(0.24f, 0.22f, 0.22f));
            Vector3 gloveScale = archetype == CharacterArchetype.PlayerBoxer
                ? new Vector3(0.32f, 0.30f, 0.38f)
                : new Vector3(0.24f, 0.24f, 0.26f);

            GameObject glove = MakePart("Glove", PrimitiveType.Sphere, handSocket, Vector3.zero, gloveScale, gloveCol, archetype == CharacterArchetype.PlayerBoxer ? null : rig);
            gloveRend = glove.GetComponent<Renderer>();

            // Fast Knife Thug gets a shiny stylized blade in their right hand!
            if (archetype == CharacterArchetype.FastKnifeThug && !isLeft)
            {
                MakePart("KnifeBlade", PrimitiveType.Cube, handSocket, new Vector3(0f, -0.02f, 0.28f), new Vector3(0.06f, 0.08f, 0.44f), new Color(0.92f, 0.96f, 1f), null);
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
                r.material = new Material(StylizedArtFactory.LitShader);
                r.material.color = col;
                if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", col);
                if (r.material.HasProperty("_Smoothness")) r.material.SetFloat("_Smoothness", 0.28f);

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
