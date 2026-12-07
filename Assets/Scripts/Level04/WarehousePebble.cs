using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    // A pebble thrown by a Level 4 henchman: flies in an arc, hurts the player, and breaks on the floor.
    public sealed class WarehousePebble : MonoBehaviour
    {
        // Throws the pebble so it lands on the target (works out the arc); it disappears after 3 seconds.
        public void Launch(Vector2 target)
        {
            Vector2 delta = target - (Vector2)transform.position;
            float flightTime = Mathf.Clamp(Mathf.Abs(delta.x) / 5f, 0.45f, 1.1f);
            var body = GetComponent<Rigidbody2D>();
            body.velocity = delta / flightTime - Physics2D.gravity * body.gravityScale * flightTime * 0.5f;
            Destroy(gameObject, 3f);
        }

        // Hits the player: hurt them and disappear. Hits the floor: disappear.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerHealth>(out var player))
            {
                player.TakeDamage(1);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                Destroy(gameObject);
            }
        }
    }
}
