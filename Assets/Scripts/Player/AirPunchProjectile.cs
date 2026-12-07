using System.Collections.Generic;
using EinabMan.Core;
using EinabMan.Enemies;
using UnityEngine;

namespace EinabMan.Player
{
    // The flying fist shot by the air punch (L). It flies straight and hurts the first enemy it touches.
    public sealed class AirPunchProjectile : MonoBehaviour
    {
        // How fast, how big and how strong the shot is, plus what it remembers while flying.
        private const float Speed = 13f;
        private const float Radius = 0.14f;
        private const int Damage = 1;
        private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        private Rigidbody2D owner;
        private Vector2 direction;
        private AudioClip hitSound;
        private float remaining = 6f;
        private ContactFilter2D filter;

        // Fires the shot in the direction the player faces (it starts a little in front of the player).
        public void Launch(Rigidbody2D shooter, float facing, AudioClip impact)
        {
            owner = shooter;
            direction = Vector2.right * facing;
            hitSound = impact;
            filter = new ContactFilter2D { useTriggers = false };
            Advance(0.65f);
        }

        // Every physics step: move a bit forward.
        private void FixedUpdate()
        {
            Advance(Mathf.Min(remaining, Speed * Time.fixedDeltaTime));
        }

        // Checks for anything in the path; hits the closest enemy, or flies on until its range runs out.
        private void Advance(float step)
        {
            Physics2D.CircleCast(transform.position, Radius, direction, filter, hits, step);
            Collider2D first = null;
            IEnemyDamageable target = null;
            float nearest = float.PositiveInfinity;

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider.attachedRigidbody == owner || hit.distance >= nearest) continue;
                var enemy = hit.collider.GetComponentInParent<IEnemyDamageable>();
                if (enemy != null && enemy.IsDefeated) continue;
                nearest = hit.distance;
                first = hit.collider;
                target = enemy;
            }

            if (first)
            {
                if (target != null && target.TryTakeDamage(Damage) && hitSound && AudioManager.Instance)
                    AudioManager.Instance.PlaySFX(hitSound);
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(direction * step);
            remaining -= step;
            if (remaining <= 0f) Destroy(gameObject);
        }
    }
}
