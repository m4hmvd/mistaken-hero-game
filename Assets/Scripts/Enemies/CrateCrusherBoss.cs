using System;
using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Enemies
{
    [DisallowMultipleComponent]
    public sealed class CrateCrusherBoss : MonoBehaviour
    {
        [Header("References")]
        public EnemyHealth health;
        public Animator animator;
        public Rigidbody2D body;
        public SpriteRenderer sprite;
        public Transform player;
        public Transform arenaLeft;
        public Transform arenaRight;
        public GameObject cart;
        public GameObject crate;
        public Transform crateAnchor;

        [Header("Movement")]
        public float moveSpeed = 1.35f;
        public float chaseRange = 12f;
        public float attackRange = 2.35f;
        public float arenaMinX = 46.4f;
        public float arenaMaxX = 54.3f;

        [Header("Cart Charge")]
        public float chargeWindup = 0.8f;
        public float chargeSpeed = 7.4f;
        public float chargeDuration = 0.55f;
        public float chargeStun = 1.15f;
        public float cartDamageRange = 1.0f;

        [Header("Crate Slam")]
        public float slamWindup = 0.72f;
        public float slamRecovery = 0.9f;
        public float slamRadius = 1.35f;
        public float slamTelegraphWidth = 2.7f;

        [Header("Timing")]
        public float attackCooldown = 1.55f;
        public int damage = 1;

        public event Action<CrateCrusherBoss> Defeated;

        private bool active;
        private bool busy;
        private bool dead;
        private bool facingRight = true;
        private int attackIndex;
        private float nextAttackTime;
        private float nextContactDamageTime;
        private Vector3 crateHome;
        private SpriteRenderer chargeWarning;
        private SpriteRenderer slamWarning;
        private PlayerHealth playerHealth;
        private string currentState;

        public bool IsActive => active;
        public bool IsDefeated => dead;

        private void Awake()
        {
            if (!health) health = GetComponent<EnemyHealth>();
            if (!animator) animator = GetComponent<Animator>();
            if (!body) body = GetComponent<Rigidbody2D>();
            if (!sprite) sprite = GetComponent<SpriteRenderer>();
            if (!player)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found) player = found.transform;
            }
            if (player) playerHealth = player.GetComponent<PlayerHealth>();
            if (crate)
            {
                crateHome = crate.transform.localPosition;
                crate.SetActive(false);
            }
            if (cart) cart.SetActive(false);
            chargeWarning = CreateWarning("Charge Warning", new Color(1f, 0.32f, 0.12f, 0.34f));
            slamWarning = CreateWarning("Slam Warning", new Color(1f, 0.32f, 0.12f, 0.4f));
        }

        private void OnEnable()
        {
            if (health)
            {
                health.Died += HandleDied;
                health.Damaged += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            if (health)
            {
                health.Died -= HandleDied;
                health.Damaged -= HandleDamaged;
            }
        }

        private void HandleDamaged(EnemyHealth enemy)
        {
            currentState = null;
        }

        public void BeginFight()
        {
            if (active || dead) return;
            active = true;
            nextAttackTime = Time.time + 0.8f;
            if (health) health.IsInvulnerable = false;
            if (body) body.velocity = Vector2.zero;
            Play("Idle");
        }

        private void Update()
        {
            if (!active || dead || !player) return;

            if (health && (health.isDead || health.IsRecoveringFromHit))
            {
                if (busy) StopAttack();
                return;
            }

            if (playerHealth && playerHealth.IsKnockedOut)
            {
                if (!busy) Play("Idle");
                return;
            }

            FacePlayer();
            float distance = Mathf.Abs(player.position.x - transform.position.x);

            if (busy)
            {
                KeepInsideArena();
                return;
            }

            if (Time.time < nextAttackTime)
            {
                if (distance > attackRange)
                    WalkTowardPlayer();
                else
                    StopMoving();
                return;
            }

            if (distance <= attackRange + 0.6f)
            {
                StartCoroutine(attackIndex++ % 2 == 0 ? CartCharge() : CrateSlam());
            }
            else if (distance <= chaseRange)
            {
                WalkTowardPlayer();
            }
            else
            {
                StopMoving();
            }
        }

        private void FacePlayer()
        {
            if (!sprite || !player) return;
            bool playerIsRight = player.position.x > transform.position.x;
            if (playerIsRight != facingRight)
            {
                facingRight = playerIsRight;
                sprite.flipX = !playerIsRight;
            }
        }

        private void WalkTowardPlayer()
        {
            float direction = Mathf.Sign(player.position.x - transform.position.x);
            if (Mathf.Abs(direction) < 0.01f) return;
            Move(direction * moveSpeed);
            Play("Walk");
            KeepInsideArena();
        }

        private void StopMoving()
        {
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator) Play("Idle");
        }

        private void Move(float velocityX)
        {
            transform.position += Vector3.right * velocityX * Time.deltaTime;
            if (body) body.position = new Vector2(transform.position.x, body.position.y);
        }

        private void KeepInsideArena()
        {
            float x = Mathf.Clamp(transform.position.x, arenaMinX, arenaMaxX);
            if (Mathf.Abs(x - transform.position.x) > 0.001f)
            {
                transform.position = new Vector3(x, transform.position.y, transform.position.z);
                if (body) body.position = new Vector2(x, body.position.y);
                if (body) body.velocity = new Vector2(0f, body.velocity.y);
            }
        }

        private IEnumerator CartCharge()
        {
            if (busy) yield break;
            busy = true;
            if (health) health.IsInvulnerable = true;
            StopMoving();
            Play("Charge");

            float direction = player.position.x >= transform.position.x ? 1f : -1f;
            ShowChargeWarning(direction);
            yield return WaitOrCancel(chargeWindup);
            if (dead || !active || (health && health.IsRecoveringFromHit)) { busy = false; yield break; }
            if (chargeWarning) chargeWarning.enabled = false;

            if (cart) cart.SetActive(true);
            float endsAt = Time.time + chargeDuration;
            while (Time.time < endsAt)
            {
                if (health && health.IsRecoveringFromHit) break;
                float nextX = transform.position.x + direction * chargeSpeed * Time.deltaTime;
                if (nextX <= arenaMinX || nextX >= arenaMaxX)
                {
                    transform.position = new Vector3(Mathf.Clamp(nextX, arenaMinX, arenaMaxX), transform.position.y, transform.position.z);
                    break;
                }
                transform.position = new Vector3(nextX, transform.position.y, transform.position.z);
                if (body) body.position = new Vector2(nextX, body.position.y);
                TryCartDamage();
                yield return null;
            }

            if (cart) cart.SetActive(false);
            if (health) health.IsInvulnerable = false;
            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera) camera.Shake(0.22f, 0.22f);
            CombatJuice.Debris(transform.position + Vector3.up * 0.4f, new Color(0.64f, 0.48f, 0.3f));
            Play("Idle");

            yield return WaitOrCancel(chargeStun);
            busy = false;
            nextAttackTime = Time.time + attackCooldown;
        }

        private IEnumerator CrateSlam()
        {
            if (busy) yield break;
            busy = true;
            if (health) health.IsInvulnerable = true;
            StopMoving();
            Play("Slam");

            float direction = player.position.x >= transform.position.x ? 1f : -1f;
            ShowSlamWarning(direction);
            if (crate)
            {
                crate.SetActive(true);
                crate.transform.localPosition = crateHome + Vector3.up * 1.2f;
                crate.transform.localScale = Vector3.one * 1.15f;
            }

            yield return WaitOrCancel(slamWindup);
            if (dead || !active || (health && health.IsRecoveringFromHit)) { busy = false; yield break; }
            if (slamWarning) slamWarning.enabled = false;

            if (crate)
            {
                crate.transform.localPosition = crateHome;
                crate.transform.localScale = Vector3.one;
            }

            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera) camera.Shake(0.34f, 0.3f);
            CombatJuice.Hit(transform.position + Vector3.right * direction * 1.1f + Vector3.down * 0.9f,
                false, new Color(0.9f, 0.7f, 0.4f), 1.2f);

            if (playerHealth && !playerHealth.IsKnockedOut)
            {
                float horizontal = Mathf.Abs(player.position.x - transform.position.x);
                bool onGround = player.position.y < transform.position.y + 1.1f;
                if (horizontal <= slamRadius && onGround)
                    playerHealth.TakeDamage(damage);
            }

            if (health) health.IsInvulnerable = false;
            yield return WaitOrCancel(0.35f);
            if (crate) crate.SetActive(false);
            Play("Idle");
            yield return WaitOrCancel(slamRecovery);
            busy = false;
            nextAttackTime = Time.time + attackCooldown;
        }

        private void TryCartDamage()
        {
            if (!playerHealth || playerHealth.IsKnockedOut) return;
            if (Time.time < nextContactDamageTime) return;
            float horizontal = Mathf.Abs(player.position.x - transform.position.x);
            bool onGround = player.position.y < transform.position.y + 1.15f;
            if (horizontal <= cartDamageRange && onGround)
            {
                playerHealth.TakeDamage(damage);
                nextContactDamageTime = Time.time + 0.6f;
            }
        }

        private IEnumerator WaitOrCancel(float duration)
        {
            float endsAt = Time.time + duration;
            while (Time.time < endsAt)
            {
                if (dead || !active) yield break;
                if (health && health.IsRecoveringFromHit) yield break;
                yield return null;
            }
        }

        private void StopAttack()
        {
            StopAllCoroutines();
            busy = false;
            if (health) health.IsInvulnerable = false;
            nextAttackTime = Time.time + attackCooldown;
            if (cart) cart.SetActive(false);
            if (crate) crate.SetActive(false);
            if (chargeWarning) chargeWarning.enabled = false;
            if (slamWarning) slamWarning.enabled = false;
            Play("Idle");
        }

        private void ShowChargeWarning(float direction)
        {
            if (!chargeWarning) return;
            float width = Mathf.Abs(arenaMaxX - arenaMinX);
            chargeWarning.transform.position = new Vector3(
                direction > 0f ? transform.position.x + width * 0.5f : transform.position.x - width * 0.5f,
                transform.position.y + 0.15f, 0f);
            chargeWarning.transform.localScale = new Vector3(width, 0.35f, 1f);
            chargeWarning.enabled = true;
            StartCoroutine(PulseWarning(chargeWarning, chargeWindup));
        }

        private void ShowSlamWarning(float direction)
        {
            if (!slamWarning) return;
            slamWarning.transform.position = new Vector3(
                transform.position.x + direction * slamTelegraphWidth * 0.45f,
                transform.position.y + 0.08f, 0f);
            slamWarning.transform.localScale = new Vector3(slamTelegraphWidth, 0.28f, 1f);
            slamWarning.enabled = true;
            StartCoroutine(PulseWarning(slamWarning, slamWindup));
        }

        private IEnumerator PulseWarning(SpriteRenderer warning, float duration)
        {
            float endsAt = Time.time + duration;
            while (Time.time < endsAt && warning)
            {
                float alpha = 0.22f + Mathf.PingPong(Time.time * 2.4f, 0.28f);
                Color color = warning.color;
                color.a = alpha;
                warning.color = color;
                yield return null;
            }
            if (warning) warning.enabled = false;
        }

        private SpriteRenderer CreateWarning(string name, Color color)
        {
            GameObject warning = new GameObject(name);
            warning.transform.SetParent(transform, false);
            SpriteRenderer renderer = warning.AddComponent<SpriteRenderer>();
            renderer.sprite = CombatJuice.SquareSprite();
            renderer.color = color;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 30;
            renderer.enabled = false;
            return renderer;
        }

        private void Play(string state)
        {
            if (!animator || string.IsNullOrEmpty(state)) return;
            if (currentState == state) return;
            currentState = state;
            animator.Play(state, 0, 0f);
        }

        private void HandleDied(EnemyHealth enemy)
        {
            if (dead) return;
            dead = true;
            active = false;
            if (health) health.IsInvulnerable = false;
            StopAllCoroutines();
            if (cart) cart.SetActive(false);
            if (crate) crate.SetActive(false);
            if (chargeWarning) chargeWarning.enabled = false;
            if (slamWarning) slamWarning.enabled = false;
            if (body)
            {
                body.velocity = Vector2.zero;
                body.bodyType = RigidbodyType2D.Kinematic;
            }
            foreach (Collider2D collider in GetComponents<Collider2D>())
                collider.enabled = false;
            Defeated?.Invoke(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.5f);
            Gizmos.DrawLine(new Vector3(arenaMinX, transform.position.y, 0f), new Vector3(arenaMaxX, transform.position.y, 0f));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, slamRadius);
        }
    }
}
