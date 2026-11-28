#pragma warning disable CS0649
using UnityEngine;

namespace IronKnuckle
{
    public enum LootType { Cash, CornermansSponge }

    /// <summary>
    /// Magnetic cash bundle or Cornerman's Sponge heal pickup (Mechanic Card 6).
    /// Bobs and rotates on the ground, then flies smoothly into the player when
    /// they walk within magnetRadius.
    /// </summary>
    public class LootPickup : MonoBehaviour
    {
        [Header("Type & Value")]
        [SerializeField] private LootType lootType = LootType.Cash;
        [SerializeField] private int cashValue = 15;
        [SerializeField, Range(0f, 1f)] private float healPercent = 0.25f;
        [SerializeField] private bool grantOneHitShield = true;

        [Header("Magnet & Motion (Card 6)")]
        [SerializeField] private float magnetRadius = 3.5f;
        [SerializeField] private float magnetSpeed = 13f;
        [SerializeField] private float pickupDistance = 0.65f;
        [SerializeField] private float spinSpeed = 110f;
        [SerializeField] private float bobHeight = 0.14f;

        private Vector3 startPos;
        private float bobOffset;
        private bool magnetized;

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

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            PlayerHealth player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || player.IsDead) return;

            Vector3 targetPos = player.transform.position + Vector3.up * 0.85f;
            float dist = Vector3.Distance(transform.position, targetPos);

            if (dist <= magnetRadius)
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
                if (GameManager.Instance != null) GameManager.Instance.AddCash(cashValue);
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.0f, "+$" + cashValue, new Color(1f, 0.9f, 0.2f), 1.05f);
                FxSpawner.Burst(transform.position, new Color(1f, 0.85f, 0.15f), 12);
                SfxPlayer.Play(SfxType.CashPickup);
            }
            else
            {
                player.HealPercent(healPercent, grantOneHitShield);
                SfxPlayer.Play(SfxType.HealPickup);
            }

            Destroy(gameObject);
        }

        /// <summary>Fallback runtime builder if a cash prefab isn't assigned.</summary>
        public static LootPickup SpawnRuntimeCash(Vector3 position, int amount)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "CashDrop";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.45f, 0.22f, 0.28f);
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(1f, 0.85f, 0.15f);

            LootPickup pickup = go.AddComponent<LootPickup>();
            pickup.ConfigureCash(amount);
            return pickup;
        }
    }
}
