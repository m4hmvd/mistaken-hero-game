using System.Collections;
using EinabMan.Enemies;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

public class StreetThugController : MonoBehaviour, IEnemyDamageable
{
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

    private static readonly int SpeedAnimation = Animator.StringToHash("Speed Animation");
    private static readonly int PunchAnimation = Animator.StringToHash("Punch Animation");
    private static readonly int HurtAnimation = Animator.StringToHash("Hurt Animation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("Knockout Animation");

    [SerializeField] private EnemyHealthBar healthBar;

    private int maxHealth;
    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sr;
    private Animator anim;

    private float move;
    private bool isAttacking;
    private bool isHurt;
    private bool isDead;

    public bool IsDefeated => isDead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        maxHealth = Mathf.Max(1, health);
        if (healthBar) healthBar.SetHealth(1f, false);
    }

    private void Start()
    {
        if (!player)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");

            if (target)
                player = target.transform;
        }

        if (body && player && player.TryGetComponent(out Collider2D playerBody))
            Physics2D.IgnoreCollision(body, playerBody);
    }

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

    private void FixedUpdate()
    {
        if (!rb || isDead || isHurt)
            return;

        Vector2 velocity = rb.velocity;
        velocity.x = move;
        rb.velocity = velocity;
    }

    private void UpdateAnimator()
    {
        if (!anim || !rb)
            return;

        anim.SetFloat(SpeedAnimation, Mathf.Abs(rb.velocity.x));
    }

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

    public void TakeDamage(int damage) => TryTakeDamage(damage);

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
