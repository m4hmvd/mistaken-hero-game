using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WarehouseScorpion : MonoBehaviour
    {
        private PlayerHealth player;
        private float direction, speed, expires;
        private bool airborne;
        public void Launch(PlayerHealth target, float facing, bool flying, float travelSpeed)
        {
            player = target;
            direction = facing;
            airborne = flying;
            speed = travelSpeed;
            expires = Time.time + 4f;
            GetComponent<SpriteRenderer>().flipX = facing < 0f;
        }

        private void Update()
        {
            if (!player || Time.time >= expires) { Destroy(gameObject); return; }
            transform.position += Vector3.right * (direction * speed * Time.deltaTime);
            var body = player.GetComponent<Collider2D>();
            if (!player.IsKnockedOut && body.bounds.SqrDistance(transform.position) < 0.14f)
            {
                player.TakeDamage(1);
                Destroy(gameObject);
            }
            if (!airborne)
                transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 18f) * 5f);
        }
    }
}
