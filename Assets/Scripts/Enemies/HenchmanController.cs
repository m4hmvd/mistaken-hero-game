using System.Collections;
using EinabMan.Enemies;
using EinabMan.UI;
using UnityEngine;

// Scorpion henchman brain: walk toward the player, then stop and throw pebbles from a distance.
public class HenchmanController : MonoBehaviour, IEnemyDamageable
{
    // Settings you can change in the Inspector.
    public float moveSpeed = 1.5f;
    public float detectionRange = 7f;
    public float attackRange = 4f;

    public float aimTime = 0.4f;
    public float reloadTime = 1.2f;
    public float hurtDuration = 0.4f;
    public float knockoutDuration = 1.5f;

    public int health = 2;
    public int damage = 1;

    public Transform firePoint;
    public GameObject pebblePrefab;
    public Transform player;

    // How fast thrown pebbles fly.
    private const float PebbleSpeed = 9f;

    // Names of the animation settings this script changes.
    private static readonly int SpeedAnimation = Animator.StringToHash("Speed Animation");
    private static readonly int AttackAnimation = Animator.StringToHash("Attack Animation");
    private static readonly int HurtAnimation = Animator.StringToHash("Hurt Animation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("Knockout Animation");

    [SerializeField] private EnemyHealthBar healthBar;

    // The henchman's own parts and what the script keeps track of.
    private int maxHealth;
    private Rigidbody2D rb;
    private Collider2D body;
    private Collider2D playerBody;
    private SpriteRenderer sr;
    private Animator anim;

    private float move;
    private bool isAttacking;
    private bool isHurt;
    private bool isDead;

    // True once the henchman is beaten.
    public bool IsDefeated => isDead;

    // Before start: find the henchman's parts and fill the health bar.
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        maxHealth = Mathf.Max(1, health);
        if (healthBar) healthBar.SetHealth(1f, false);
    }

    // At start: find the player if not set.
    private void Start()
    {
        if (!player)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");

            if (target)
                player = target.transform;
        }

        if (player) playerBody = player.GetComponent<Collider2D>();
    }

    // Every frame: walk closer, or start a throw when in range.
    private void Update()
    {
        if (isDead || isHurt || !player)
        {
            move = 0f;
            UpdateAnimator();
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);

        if (distance <= detectionRange)
        {
            FacePlayer();

            if (isAttacking)
                move = 0f;
            else if (distance <= attackRange)
                StartCoroutine(Attack());
            else
                move = Mathf.Sign(player.position.x - transform.position.x) * moveSpeed;
        }
        else
        {
            move = 0f;
        }

        UpdateAnimator();
    }

    // Every physics step: apply the walking speed.
    private void FixedUpdate()
    {
        if (!rb || isDead || isHurt)
            return;

        Vector2 velocity = rb.velocity;
        velocity.x = move;
        rb.velocity = velocity;
    }

    // Turns the henchman's picture to face the player.
    private void FacePlayer()
    {
        if (!sr || !player)
            return;

        sr.flipX = player.position.x < transform.position.x;
    }

    // Sends the walking speed to the animator.
    private void UpdateAnimator()
    {
        if (!anim || !rb)
            return;

        anim.SetFloat(SpeedAnimation, Mathf.Abs(rb.velocity.x));
    }

    // Throw: aim, release a pebble if the player is still in range, then wait to reload.
    private IEnumerator Attack()
    {
        isAttacking = true;
        move = 0f;
        anim.SetTrigger(AttackAnimation);
        yield return new WaitForSeconds(aimTime);

        if (!isDead && !isHurt && player &&
            Vector2.Distance(transform.position, player.position) <= attackRange + 0.3f)
            FirePebble();

        yield return new WaitForSeconds(reloadTime);
        isAttacking = false;
    }

    // Creates a pebble at the hand (on the side facing the player) and launches it at the player.
    private void FirePebble()
    {
        if (!pebblePrefab || !firePoint || !pebblePrefab.TryGetComponent<Rock>(out var prefab))
            return;

        Vector2 aim = playerBody ? playerBody.bounds.center : player.position;
        float facing = aim.x < transform.position.x ? -1f : 1f;
        Vector2 origin = firePoint.position;
        origin.x = transform.position.x + facing * Mathf.Abs(origin.x - transform.position.x);

        Rock pebble = Instantiate(prefab, origin, Quaternion.identity);
        if (sr && pebble.TryGetComponent<SpriteRenderer>(out var renderer))
            renderer.sortingLayerID = sr.sortingLayerID;
        pebble.damage = damage;
        pebble.LaunchTowards(aim, PebbleSpeed);
    }

    // Simple damage call kept for older scripts.
    public void TakeDamage(int damage) => TryTakeDamage(damage);

    // Takes a hit: lose health, then flinch or go down. Returns true if the hit counted.
    public bool TryTakeDamage(int damage, float? stunDuration = null, bool isSuperPunch = false)
    {
        if (damage <= 0 || isDead || isHurt) return false;

        StopAllCoroutines();
        isAttacking = false;
        health = Mathf.Max(0, health - damage);
        if (healthBar) healthBar.SetHealth((float)health / maxHealth, true);

        if (health == 0) StartCoroutine(Die());
        else StartCoroutine(Hurt(stunDuration ?? hurtDuration));
        return true;
    }

    // Flinch: stand still for a moment.
    private IEnumerator Hurt(float duration)
    {
        isHurt = true;

        if (rb)
            rb.velocity = Vector2.zero;

        if (anim)
            anim.SetTrigger(HurtAnimation);

        yield return new WaitForSeconds(duration);

        isHurt = false;
    }

    // Knocked out: stop physics, play the animation, then remove the henchman.
    private IEnumerator Die()
    {
        isDead = true;
        if (healthBar) healthBar.FadeOut();

        if (rb)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = false;
        }

        if (body)
            body.enabled = false;

        if (anim)
            anim.SetTrigger(KnockoutAnimation);

        yield return new WaitForSeconds(knockoutDuration);

        Destroy(gameObject);
    }
}
