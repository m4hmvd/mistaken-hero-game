using System.Collections.Generic;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Player
{
    public sealed class AirPunchProjectile : MonoBehaviour
    {
        private const float Speed = 13f;
        private const float Radius = 0.14f;
        private const int Damage = 1;
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        private Rigidbody2D owner;
        private Vector2 direction;
        private AudioClip hitSound;
        private float remaining = 6f;
        private ContactFilter2D filter;

        public void Launch(Rigidbody2D shooter, float facing, AudioClip impact)
        {
            owner = shooter;
            direction = Vector2.right * facing;
            hitSound = impact;
            filter = new ContactFilter2D { useTriggers = false };
            Advance(0.65f);
        }

        private void FixedUpdate()
        {
            Advance(Mathf.Min(remaining, Speed * Time.fixedDeltaTime));
        }

        private void Advance(float step)
        {
            Physics2D.CircleCast(transform.position, Radius, direction, filter, hits, step);
            Collider2D first = null;
            EnemyHealth target = null;
            float nearest = float.PositiveInfinity;

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider.attachedRigidbody == owner || hit.distance >= nearest) continue;
                EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy && enemy.isDead) continue;
                nearest = hit.distance;
                first = hit.collider;
                target = enemy;
            }

            if (first)
            {
                if (target)
                {
                    int health = target.CurrentHealth;
                    target.TakeDamage(Damage);
                    if (target.CurrentHealth < health && hitSound && AudioManager.Instance)
                        AudioManager.Instance.PlaySFX(hitSound);
                }
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(direction * step);
            remaining -= step;
            if (remaining <= 0f) Destroy(gameObject);
        }
    }
}
