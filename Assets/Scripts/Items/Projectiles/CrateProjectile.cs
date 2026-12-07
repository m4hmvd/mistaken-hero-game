using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // A thrown crate: hurts the player on hit, breaks when it lands, and can be punched apart in mid-air.
    public sealed class CrateProjectile : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        public float breakDelay = 0.05f;
        public Color debrisColor = new Color(0.62f, 0.38f, 0.2f, 1f);

        // The crate's own parts and whether it is already broken.
        private Rigidbody2D body;
        private Collider2D hitbox;
        private EnemyHealth health;
        private bool broken;

        // Before start: find its parts and listen for being punched.
        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            health = GetComponent<EnemyHealth>();
            if (health) health.Died += HandlePunched;
        }

        // Stop listening when removed.
        private void OnDestroy()
        {
            if (health) health.Died -= HandlePunched;
        }

        // Throws the crate with a speed and a random spin.
        public void Launch(Vector2 velocity)
        {
            if (body)
            {
                body.velocity = velocity;
                body.angularVelocity = Random.Range(-220f, 220f);
            }
        }

        // Punched apart in mid-air.
        private void HandlePunched(EnemyHealth enemy)
        {
            Break(false);
        }

        // Hit something: the player takes damage; landing on a floor breaks it.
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

        // Breaks the crate: effect, no more collisions, hide it, then remove it.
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
