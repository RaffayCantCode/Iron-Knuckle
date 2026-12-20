#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum LootType { Cash, CornermansSponge }

    /// <summary>
    /// Object-Pooled Magnetic Cash bundle & Cornerman's Sponge heal pickup
    /// (Mechanic Card 6 & Assignment 4 Requirement 7 Object Pooling).
    /// Magnet radius & cash multiplier scale with the player's permanent Shop Cash Magnet upgrade!
    /// </summary>
    public class LootPickup : MonoBehaviour
    {
        private static ObjectPool<LootPickup> cashPool;
        private static Transform cashPoolRoot;
        private static Material sharedCashMaterial;

        [Header("Type & Value")]
        [SerializeField] private LootType lootType = LootType.Cash;
        [SerializeField] private int cashValue = 15;
        [SerializeField, Range(0f, 1f)] private float healPercent = 0.25f;
        [SerializeField] private bool grantOneHitShield = true;

        [Header("Magnet & Motion (Card 6)")]
        [SerializeField] private float magnetRadius = 3.5f;
        [SerializeField] private float magnetSpeed = 14f;
        [SerializeField] private float pickupDistance = 0.65f;
        [SerializeField] private float spinSpeed = 115f;
        [SerializeField] private float bobHeight = 0.14f;

        private Vector3 startPos;
        private float bobOffset;
        private bool magnetized;
        private bool isPooledCash;

        public static void ResetPool()
        {
            cashPool = null;
            cashPoolRoot = null;
        }

        private void Awake()
        {
            startPos = transform.position;
            bobOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        public void ConfigureCash(int amount)
        {
            lootType = LootType.Cash;
            cashValue = amount;
        }

        private void ResetForSpawn(Vector3 pos, int amount)
        {
            transform.position = pos;
            startPos = pos;
            bobOffset = Random.Range(0f, Mathf.PI * 2f);
            magnetized = false;
            lootType = LootType.Cash;
            cashValue = amount;
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || player.IsDead) return;

            // Shop Cash Magnet upgrade increases pickup reach!
            int magnetLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.CashMagnet);
            float effectiveRadius = magnetRadius + magnetLv * 0.6f;

            Vector3 targetPos = player.transform.position + Vector3.up * 0.85f;
            float dist = Vector3.Distance(transform.position, targetPos);

            if (dist <= effectiveRadius)
            {
                magnetized = true;
            }

            if (magnetized)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPos, magnetSpeed * Time.deltaTime);
                if (dist <= pickupDistance)
                {
                    Collect(player);
                }
            }
            else
            {
                float y = startPos.y + Mathf.Sin(Time.time * 3.5f + bobOffset) * bobHeight;
                transform.position = new Vector3(startPos.x, y, startPos.z);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!GameManager.IsPlaying) return;
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player != null && !player.IsDead)
            {
                Collect(player);
            }
        }

        private void Collect(PlayerHealth player)
        {
            if (lootType == LootType.Cash)
            {
                int magnetLv = SaveManager.GetUpgradeLevel(MetaUpgradeType.CashMagnet);
                int finalCash = Mathf.RoundToInt(cashValue * (1f + magnetLv * 0.20f));
                if (GameManager.Instance != null) GameManager.Instance.AddCash(finalCash);
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.0f, "+$" + finalCash, new Color(1f, 0.9f, 0.2f), 1.05f);
                FxSpawner.Burst(transform.position, new Color(1f, 0.85f, 0.15f), 10);
                SfxPlayer.Play(SfxType.CashPickup);
            }
            else
            {
                player.HealPercent(healPercent, grantOneHitShield);
                SfxPlayer.Play(SfxType.HealPickup);
            }

            if (isPooledCash && cashPool != null)
            {
                cashPool.Release(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        /// <summary>Spawns a pooled gold cash bundle (zero GC allocation after prewarm).</summary>
        public static LootPickup SpawnRuntimeCash(Vector3 position, int amount)
        {
            if (cashPoolRoot == null)
            {
                GameObject rootObj = new GameObject("Pool_CashPickups");
                cashPoolRoot = rootObj.transform;
                sharedCashMaterial = new Material(StylizedArtFactory.LitShader);
                sharedCashMaterial.color = new Color(1f, 0.85f, 0.15f);
                cashPool = new ObjectPool<LootPickup>(CreatePooledCash, cashPoolRoot, 24);
            }

            LootPickup pickup = cashPool.Get();
            pickup.ResetForSpawn(position, amount);
            return pickup;
        }

        private static LootPickup CreatePooledCash()
        {
            GameObject coinPrefab = Resources.Load<GameObject>("Models/Props/Prop_Coin3D");
            GameObject go;
            if (coinPrefab != null)
            {
                go = Instantiate(coinPrefab);
                go.name = "CashDrop_Pooled";
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.55f;
                Renderer[] rends = go.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < rends.Length; i++)
                {
                    rends[i].sharedMaterial = sharedCashMaterial;
                    rends[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "CashDrop_Pooled";
                go.transform.localScale = new Vector3(0.45f, 0.22f, 0.28f);
                Collider col = go.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
                Renderer rend = go.GetComponent<Renderer>();
                if (rend != null) rend.sharedMaterial = sharedCashMaterial;
            }

            LootPickup pickup = go.AddComponent<LootPickup>();
            pickup.isPooledCash = true;
            return pickup;
        }
    }
}
