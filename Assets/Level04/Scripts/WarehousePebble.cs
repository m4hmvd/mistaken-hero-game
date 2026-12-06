using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class WarehousePebble : MonoBehaviour
    {
        public void Launch(Vector2 target)
        {
            Vector2 delta = target - (Vector2)transform.position;
            float flightTime = Mathf.Clamp(Mathf.Abs(delta.x) / 5f, 0.45f, 1.1f);
            var body = GetComponent<Rigidbody2D>();
            body.velocity = delta / flightTime - Physics2D.gravity * body.gravityScale * flightTime * 0.5f;
            Destroy(gameObject, 3f);
        }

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
