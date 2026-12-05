using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class BasketThrower : MonoBehaviour
    {
        public Sprite basketSprite;
        public Transform origin;
        public float interval = 2.6f;
        public float speed = -5.2f;
        public bool active;

        private float nextThrowAt;

        private void Start()
        {
            if (!origin) origin = transform;
            nextThrowAt = Time.time + 1.2f;
        }

        private void Update()
        {
            if (!active || !basketSprite || Time.time < nextThrowAt) return;
            nextThrowAt = Time.time + interval;
            Throw();
        }

        private void Throw()
        {
            GameObject basket = new GameObject("Thrown Basket");
            basket.transform.position = origin.position;
            SpriteRenderer renderer = basket.AddComponent<SpriteRenderer>();
            renderer.sprite = basketSprite;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 32;
            BoxCollider2D collider = basket.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.75f, 0.55f);
            BasketProjectile projectile = basket.AddComponent<BasketProjectile>();
            projectile.velocity = new Vector2(speed, 0f);
            Destroy(basket, 2.2f);
        }
    }

    [DisallowMultipleComponent]
    public sealed class BasketProjectile : MonoBehaviour
    {
        public Vector2 velocity;
        public int damage = 1;

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (!health) return;
            PlayerController controller = other.GetComponent<PlayerController>();
            if (controller && controller.IsCrouching) return;
            health.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
