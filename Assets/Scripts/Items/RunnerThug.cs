using System;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class RunnerThug : MonoBehaviour
    {
        public float runSpeed = 4.1f;
        public float stopX = 54.4f;
        public GameObject carriedLoot;

        public event Action<RunnerThug> Arrived;

        private Rigidbody2D body;
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private GuardLogic guard;
        private EnemyHealth health;
        private bool active;
        private bool arrived;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            guard = GetComponent<GuardLogic>();
            health = GetComponent<EnemyHealth>();
            if (health) health.Died += HandleDied;
            if (guard) guard.isActive = false;
        }

        private void OnDestroy()
        {
            if (health) health.Died -= HandleDied;
        }

        public void Activate()
        {
            active = true;
            arrived = false;
            if (guard) guard.isActive = false;
            if (spriteRenderer) spriteRenderer.flipX = false;
        }

        private void Update()
        {
            if (!active || arrived) return;
            if (health && health.isDead) return;

            if (transform.position.x >= stopX)
            {
                Arrive();
                return;
            }

            if (body)
                body.velocity = new Vector2(runSpeed, body.velocity.y);

            if (animator) animator.SetBool("isWalking", true);
        }

        private void Arrive()
        {
            if (arrived) return;
            arrived = true;
            active = false;

            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator) animator.SetBool("isWalking", false);
            if (guard)
            {
                guard.isActive = true;
                guard.StartFight();
            }

            Arrived?.Invoke(this);
        }

        private void HandleDied(EnemyHealth enemy)
        {
            active = false;
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator) animator.SetBool("isWalking", false);
            if (carriedLoot)
            {
                carriedLoot.transform.SetParent(null, true);
                carriedLoot.transform.position -= Vector3.up * 0.9f;
            }
        }
    }
}
