#pragma warning disable CS0649
using System.Collections.Generic;
using UnityEngine;

namespace IronKnuckle
{
    /// <summary>
    /// Explosive Oil Barrel hazard (Level 3 Parking Garage & later levels).
    /// When an enemy knocked back by an Uppercut slams into it, it detonates for heavy AoE
    /// damage and shatters nearby enemy guards!
    /// </summary>
    public class ExplosiveBarrel : MonoBehaviour
    {
        [SerializeField] private float explosionRadius = 4.4f;
        [SerializeField] private float explosionDamage = 55f;
        [SerializeField] private float minImpactSpeed = 3.0f;

        private bool exploded;

        private void OnCollisionEnter(Collision collision)
        {
            if (exploded || !GameManager.IsPlaying) return;
            EnemyController enemy = collision.gameObject.GetComponent<EnemyController>();
            if (enemy != null && enemy.State == EnemyState.Knockback && collision.relativeVelocity.magnitude >= minImpactSpeed)
            {
                Detonate();
            }
        }

        public void Detonate()
        {
            if (exploded) return;
            exploded = true;

            Vector3 pos = transform.position;
            FxSpawner.Burst(pos + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.1f), 36);
            FxSpawner.Burst(pos + Vector3.up * 1.1f, new Color(1f, 0.9f, 0.2f), 22);
            FloatingText.Spawn(pos + Vector3.up * 2.2f, "BOOM! -55", new Color(1f, 0.55f, 0.1f), 1.45f);
            CameraFollow.Shake(0.42f, 0.35f);
            SfxPlayer.Play(SfxType.Explosion);

            IReadOnlyList<EnemyController> all = EnemyController.ActiveEnemies;
            List<EnemyController> toHit = new List<EnemyController>();
            for (int i = 0; i < all.Count; i++)
            {
                EnemyController e = all[i];
                if (e != null && !e.IsDead && Vector3.Distance(pos, e.transform.position) <= explosionRadius)
                {
                    toHit.Add(e);
                }
            }

            for (int i = 0; i < toHit.Count; i++)
            {
                Vector3 dir = toHit[i].transform.position - pos;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                HitInfo boomHit = new HitInfo
                {
                    damage = explosionDamage,
                    direction = dir.normalized,
                    knockbackSpeed = 7f,
                    knockbackDuration = 0.25f,
                    breaksArmor = true,
                    interruptsWindUp = true,
                    stance = BoxingStance.Uppercut
                };
                toHit[i].ReceiveHit(boomHit);
            }

            gameObject.SetActive(false);
        }
    }
}
