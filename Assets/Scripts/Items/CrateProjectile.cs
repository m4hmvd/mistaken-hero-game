using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class CrateProjectile : MonoBehaviour
    {
        public float breakDelay = 0.05f;
        public Color debrisColor = new Color(0.62f, 0.38f, 0.2f, 1f);

        private Rigidbody2D body;
        private Collider2D hitbox;
        private EnemyHealth health;
        private bool broken;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            health = GetComponent<EnemyHealth>();
            if (health) health.Died += HandlePunched;
        }

        private void OnDestroy()
        {
            if (health) health.Died -= HandlePunched;
        }

        public void Launch(Vector2 velocity)
        {
            if (body)
            {
                body.velocity = velocity;
                body.angularVelocity = Random.Range(-220f, 220f);
            }
        }

        private void HandlePunched(EnemyHealth enemy)
        {
            Break(false);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (broken) return;

            if (collision.collider.CompareTag("Player"))
            {
                PlayerHealth player = collision.collider.GetComponent<PlayerHealth>();
                if (player) player.TakeDamage(1);
                Break(true);
                return;
            }

            if (collision.contactCount == 0) return;
            if (collision.GetContact(0).normal.y > 0.45f)
                Break(true);
        }

        public void Break(bool withDebris)
        {
            if (broken) return;
            broken = true;

            if (withDebris) CombatJuice.Debris(transform.position, debrisColor);
            else CombatJuice.Hit(transform.position, false, debrisColor, 0.7f);

            if (hitbox) hitbox.enabled = false;
            if (body)
            {
                body.velocity = Vector2.zero;
                body.simulated = false;
            }

            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>())
                renderer.enabled = false;

            Destroy(gameObject, breakDelay);
        }
    }
}
