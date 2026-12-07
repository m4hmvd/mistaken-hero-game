using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(EnemyHealth), typeof(Animator), typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    // Level 4 enemy brain for henchmen (throw pebbles) and the Al-Aqrab boss (close strike; can only be hurt right after attacking).
    public sealed class WarehouseEnemy : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        [SerializeField] private bool isBoss;
        [SerializeField] private float attackRange = 7f;
        [SerializeField] private float windup = 0.65f;
        [SerializeField] private float recovery = 1.2f;
        [SerializeField] private WarehousePebble pebblePrefab;

        [SerializeField] private AudioClip releaseSound;
        [SerializeField] private AudioClip knockoutSound;
        // The enemy's parts, the player's parts and the attack state.
        private EnemyHealth health;
        private Animator animator;
        private SpriteRenderer visual;
        private BoxCollider2D body;
        private PlayerHealth player;
        private Collider2D playerBody;
        private Coroutine attack;
        private bool active;

        // Before start: find its parts. The boss waits (and is protected) until activated.
        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<BoxCollider2D>();
            active = !isBoss;
            health.IsInvulnerable = isBoss;
        }

        // At start: find the player and let them walk through this enemy.
        private void Start()
        {
            player = FindObjectOfType<PlayerHealth>();
            if (player)
            {
                playerBody = player.GetComponent<Collider2D>();
                // Enemies remain attackable, but cannot support or block the player.
                foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(body, collider);
            }
        }

        // Listen for defeat while active.
        private void OnEnable() { health.Died += OnDefeated; }
        private void OnDisable() { health.Died -= OnDefeated; }

        // Wakes the enemy up (used for the boss).
        public void Activate() { active = true; }

        // Every frame: when the player is in range, face them and start an attack.
        private void Update()
        {
            if (!active || health.isDead || !player || player.IsKnockedOut || attack != null) return;
            if (health.IsRecoveringFromHit) return;

            Vector2 gap = playerBody ? (Vector2)playerBody.bounds.center - (Vector2)body.bounds.center
                                     : (Vector2)(player.transform.position - transform.position);
            if (Mathf.Abs(gap.x) > attackRange || Mathf.Abs(gap.y) > 2.3f) return;

            float direction = gap.x < 0f ? -1f : 1f;
            visual.flipX = direction < 0f;
            attack = StartCoroutine(Attack(direction));
        }

        // Attack: wind up, then the boss strikes or a henchman throws a pebble; then recover.
        private IEnumerator Attack(float direction)
        {
            animator.Play("Attack", 0, 0f);
            yield return new WaitForSeconds(windup);

            if (!health.isDead && !health.IsRecoveringFromHit && player && !player.IsKnockedOut)
            {
                if (isBoss)
                {
                    Vector2 gap = (Vector2)playerBody.bounds.center - (Vector2)body.bounds.center;
                    if (gap.x * direction >= 0f && Mathf.Abs(gap.x) <= attackRange &&
                        Mathf.Abs(gap.y) <= 1.1f)
                        player.TakeDamage(1);
                }
                else if (pebblePrefab)
                {
                    Vector2 origin = (Vector2)transform.position + new Vector2(direction * 0.65f, 1.25f);
                    Instantiate(pebblePrefab, origin, Quaternion.identity).Launch(playerBody.bounds.center);
                    if (AudioManager.Instance) AudioManager.Instance.PlaySFX(releaseSound);
                }
            }

            // The boss is open to punches during his recovery.
            if (isBoss) health.IsInvulnerable = false;
            yield return new WaitForSeconds(recovery);
            if (!health.isDead)
            {
                if (isBoss) health.IsInvulnerable = true;
                if (!health.IsRecoveringFromHit) animator.Play("Idle", 0, 0f);
            }
            attack = null;
        }

        // Defeated: knockout sound, stop attacking, turn off the hitbox.
        private void OnDefeated(EnemyHealth enemy)
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(knockoutSound);
            StopAllCoroutines();
            attack = null;
            body.enabled = false;
        }
    }
}
