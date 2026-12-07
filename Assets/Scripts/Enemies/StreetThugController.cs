using System.Collections;
using EinabMan.Enemies;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

// Street thug brain: walk toward the player, punch when close, flinch when hit, and disappear when beaten.
public class StreetThugController : MonoBehaviour, IEnemyDamageable
{
    // Settings you can change in the Inspector.
    public float moveSpeed = 1.5f;
    public float detectionRange = 7f;
    public float attackRange = 1.5f;

    public float punchDelay = 0.3f;
    public float reloadTime = 0.8f;
    public float hurtDuration = 0.4f;
    public float knockoutDuration = 1.5f;

    public int health = 2;
    public int damage = 1;

    public Transform player;

    // Names of the animation settings this script changes.
    private static readonly int SpeedAnimation = Animator.StringToHash("Speed Animation");
    private static readonly int PunchAnimation = Animator.StringToHash("Punch Animation");
    private static readonly int HurtAnimation = Animator.StringToHash("Hurt Animation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("Knockout Animation");

    [SerializeField] private EnemyHealthBar healthBar;

    // The thug's own parts and what the script keeps track of.
    private int maxHealth;
    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sr;
    private Animator anim;

    private float move;
    private bool isAttacking;
    private bool isHurt;
    private bool isDead;

    // True once the thug is beaten.
    public bool IsDefeated => isDead;

    // Before start: find the thug's parts and fill the health bar.
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        maxHealth = Mathf.Max(1, health);
        if (!healthBar) healthBar = EnemyHealthBar.AddTo(transform);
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
    }

    // Every frame: decide whether to walk toward the player or punch.
    private void Update()
    {
        move = 0f;
        if (!isDead && !isHurt && player)
        {
            float distance = Vector2.Distance(transform.position, player.position);
            if (distance <= detectionRange)
            {
                if (sr) sr.flipX = player.position.x < transform.position.x;
                if (distance > attackRange)
                    move = Mathf.Sign(player.position.x - transform.position.x) * moveSpeed;
                else if (!isAttacking)
                    StartCoroutine(Attack());
            }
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

    // Sends the walking speed to the animator.
    private void UpdateAnimator()
    {
        if (!anim || !rb)
            return;

        anim.SetFloat(SpeedAnimation, Mathf.Abs(rb.velocity.x));
    }

    // Punch: play the animation, wait for the fist, hurt the player if still close, then wait to reload.
    private IEnumerator Attack()
    {
        isAttacking = true;
        move = 0f;

        if (anim) anim.SetTrigger(PunchAnimation);

        yield return new WaitForSeconds(punchDelay);

        if (!isDead && !isHurt && player &&
            Vector2.Distance(transform.position, player.position) <= attackRange + 0.3f &&
            player.TryGetComponent(out PlayerHealth healthTarget))
            healthTarget.TakeDamage(damage);

        yield return new WaitForSeconds(reloadTime);

        isAttacking = false;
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

    // Knocked out: stop physics, play the animation, then remove the thug.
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
