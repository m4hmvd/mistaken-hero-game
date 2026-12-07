using System.Collections.Generic;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class MovingPlatform : MonoBehaviour
    {
        public Vector2 travel = new Vector2(3.6f, 0f);
        public float speed = 1.2f;
        public float pause = 0.35f;

        private Vector3 start;
        private Vector3 end;
        private float progress;
        private int direction = 1;
        private float waitUntil;
        private readonly HashSet<Transform> riders = new HashSet<Transform>();

        private void Awake()
        {
            start = transform.position;
            end = start + (Vector3)travel;
        }

        private void FixedUpdate()
        {
            if (Time.time < waitUntil) return;

            float distance = Mathf.Max(0.01f, travel.magnitude);
            progress += direction * (speed / distance) * Time.fixedDeltaTime;
            if (progress >= 1f)
            {
                progress = 1f;
                direction = -1;
                waitUntil = Time.time + pause;
            }
            else if (progress <= 0f)
            {
                progress = 0f;
                direction = 1;
                waitUntil = Time.time + pause;
            }

            Vector3 next = Vector3.Lerp(start, end, progress);
            Vector3 delta = next - transform.position;
            transform.position = next;

            foreach (Transform rider in riders)
            {
                if (!rider) continue;
                Rigidbody2D body = rider.GetComponent<Rigidbody2D>();
                if (body) body.position += (Vector2)delta;
                else rider.position += delta;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            PlayerHealth health = collision.collider.GetComponentInParent<PlayerHealth>();
            if (health) riders.Add(health.transform);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            PlayerHealth health = collision.collider.GetComponentInParent<PlayerHealth>();
            if (health) riders.Remove(health.transform);
        }

        private void OnDisable()
        {
            riders.Clear();
        }
    }
}
