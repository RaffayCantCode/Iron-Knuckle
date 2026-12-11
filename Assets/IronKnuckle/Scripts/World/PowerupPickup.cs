#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum PowerupType
    {
        RageFury,       // 8s of 2x Punch Damage + 1.45x Attack Speed!
        SpeedOverdrive, // 8s of 1.45x Movement Speed + rapid footwork sparks!
        ShockwaveNova,  // Instant 360-degree Electric Blast staggering & damaging all nearby thugs!
        MedkitShield    // Restores +45% HP + grants 1-Hit Guard Shield!
    }

    /// <summary>
    /// Collectible 3D world Powerup pickups placed across chapters & dropped by elite enemies.
    /// Keeps long chapters exciting with burst damage, speed surges, AoE blasts, and shields!
    /// </summary>
    public class PowerupPickup : MonoBehaviour
    {
        private PowerupType powerupType;
        private Transform visual;
        private float startY;
        private bool collected;

        public void Configure(PowerupType type, Transform vis)
        {
            powerupType = type;
            visual = vis;
            startY = visual != null ? visual.localPosition.y : 0.85f;
        }

        private void Update()
        {
            if (collected || !GameManager.IsPlaying) return;

            if (visual != null)
            {
                visual.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                Vector3 p = visual.localPosition;
                p.y = startY + Mathf.Sin(Time.time * 4.5f) * 0.16f;
                visual.localPosition = p;
            }

            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.PlayerHealth : null;
            if (player != null)
            {
                Vector3 diff = player.transform.position - transform.position;
                diff.y = 0f;
                if (diff.sqrMagnitude <= 2.1f * 2.1f)
                {
                    Collect(player);
                }
            }
        }

        private void Collect(PlayerHealth player)
        {
            collected = true;
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            PlayerMovement move = player.GetComponent<PlayerMovement>();

            switch (powerupType)
            {
                case PowerupType.RageFury:
                    if (combat != null) combat.ActivateRageFury(8.0f);
                    FxSpawner.Burst(transform.position + Vector3.up * 0.9f, new Color(1f, 0.24f, 0.16f), 32);
                    FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "RAGE FURY 2x!", new Color(1f, 0.30f, 0.18f), 1.45f);
                    if (GameManager.Instance != null && GameManager.Instance.Hud != null)
                        GameManager.Instance.Hud.ShowBanner("RAGE FURY!\n2x DAMAGE & FAST PUNCHES (8s)!", new Color(1f, 0.34f, 0.20f), 2.2f);
                    break;

                case PowerupType.SpeedOverdrive:
                    if (move != null) move.ActivateSpeedBoost(8.0f, 1.45f);
                    FxSpawner.Burst(transform.position + Vector3.up * 0.9f, new Color(0.20f, 0.88f, 1f), 30);
                    FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "SPEED OVERDRIVE!", new Color(0.24f, 0.92f, 1f), 1.38f);
                    if (GameManager.Instance != null && GameManager.Instance.Hud != null)
                        GameManager.Instance.Hud.ShowBanner("SPEED OVERDRIVE!\nTURBO FOOTWORK (8s)!", new Color(0.24f, 0.92f, 1f), 2.0f);
                    break;

                case PowerupType.ShockwaveNova:
                    if (combat != null) combat.TriggerShockwaveNova(7.5f, 55f * combat.DamageMultiplier);
                    FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "SHOCKWAVE BLAST!", new Color(1f, 0.86f, 0.18f), 1.50f);
                    if (GameManager.Instance != null && GameManager.Instance.Hud != null)
                        GameManager.Instance.Hud.ShowBanner("SHOCKWAVE BLAST!\nENEMIES STUNNED!", new Color(1f, 0.86f, 0.18f), 2.0f);
                    break;

                case PowerupType.MedkitShield:
                    player.Heal(player.MaxHealth * 0.45f);
                    player.GrantShield();
                    FxSpawner.Burst(transform.position + Vector3.up * 0.9f, new Color(0.22f, 0.96f, 0.48f), 28);
                    FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "+HEAL & SHIELD!", new Color(0.24f, 1f, 0.52f), 1.35f);
                    break;
            }

            SfxPlayer.Play(SfxType.UpgradeChosen);
            CameraFollow.Shake(0.20f, 0.24f);
            gameObject.SetActive(false);
        }

        /// <summary>Spawns a clean, bright 3D floating powerup collectible with soft ground shadow and crisp label (no cluttered floor rings).</summary>
        public static PowerupPickup SpawnInWorld(Transform parent, Vector3 pos, PowerupType type)
        {
            Color col;
            string label;
            switch (type)
            {
                case PowerupType.RageFury:
                    col = new Color(1f, 0.22f, 0.16f); label = "RAGE 2x"; break;
                case PowerupType.SpeedOverdrive:
                    col = new Color(0.18f, 0.88f, 1f); label = "SPEED+"; break;
                case PowerupType.ShockwaveNova:
                    col = new Color(1f, 0.82f, 0.16f); label = "SHOCKWAVE"; break;
                default:
                    col = new Color(0.20f, 0.94f, 0.48f); label = "HEAL+SHIELD"; break;
            }

            GameObject root = new GameObject($"Powerup_{type}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Subtle soft ground shadow (clean & uncluttered — no confusing colored floor circle!)
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "PickupShadow";
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.one * 1.15f;
            Object.Destroy(shadow.GetComponent<Collider>());
            Renderer shR = shadow.GetComponent<Renderer>();
            shR.sharedMaterial = StylizedArtFactory.MakeContactShadowMaterial();
            shR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject vis = new GameObject("VisualCore");
            vis.transform.SetParent(root.transform, false);
            vis.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            // Stylized glowing collectible icon core + sleek angled accent frame
            GameObject core = GameObject.CreatePrimitive(type == PowerupType.MedkitShield ? PrimitiveType.Cube : PrimitiveType.Sphere);
            core.transform.SetParent(vis.transform, false);
            core.transform.localScale = type == PowerupType.MedkitShield ? new Vector3(0.68f, 0.68f, 0.68f) : new Vector3(0.72f, 0.72f, 0.72f);
            core.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            Object.Destroy(core.GetComponent<Collider>());
            core.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(col, 0.75f, 0.25f, true);

            // Sleek white cross / energy bars instead of a bulky solid disc
            GameObject barA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barA.transform.SetParent(vis.transform, false);
            barA.transform.localScale = new Vector3(0.96f, 0.14f, 0.14f);
            barA.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            Object.Destroy(barA.GetComponent<Collider>());
            barA.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(Color.white, 0.7f, 0f, true);

            GameObject barB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barB.transform.SetParent(vis.transform, false);
            barB.transform.localScale = new Vector3(0.14f, 0.96f, 0.14f);
            barB.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            Object.Destroy(barB.GetComponent<Collider>());
            barB.GetComponent<Renderer>().sharedMaterial = StylizedArtFactory.MakeSolidMaterial(Color.white, 0.7f, 0f, true);

            // Crisp floating label above pickup
            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(root.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 1.92f, 0f);
            txtObj.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.font = UILabel.GameFont;
            tm.text = label;
            tm.fontSize = 54;
            tm.characterSize = 0.052f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = col;
            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;

            PowerupPickup p = root.AddComponent<PowerupPickup>();
            p.Configure(type, vis.transform);
            return p;
        }
    }
}
