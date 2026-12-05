using System.Collections;
using EinabMan.Enemies;
using EinabMan.UI;
using UnityEngine;

public class HenchmanController : MonoBehaviour, IEnemyDamageable
{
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

    private const float PebbleSpeed = 9f;

    private static readonly int SpeedAnimation = Animator.StringToHash("Speed Animation");
    private static readonly int AttackAnimation = Animator.StringToHash("Attack Animation");
    private static readonly int HurtAnimation = Animator.StringToHash("Hurt Animation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("Knockout Animation");

    [SerializeField] private EnemyHealthBar healthBar;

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

        if (player) playerBody = player.GetComponent<Collider2D>();
        if (body && playerBody) Physics2D.IgnoreCollision(body, playerBody);
    }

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

    private void FixedUpdate()
    {
        if (!rb || isDead || isHurt)
            return;

        Vector2 velocity = rb.velocity;
        velocity.x = move;
        rb.velocity = velocity;
    }

    private void FacePlayer()
    {
        if (!sr || !player)
            return;

        sr.flipX = player.position.x < transform.position.x;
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
        anim.SetTrigger(AttackAnimation);
        yield return new WaitForSeconds(aimTime);

        if (!isDead && !isHurt && player &&
            Vector2.Distance(transform.position, player.position) <= attackRange + 0.3f)
            FirePebble();

        yield return new WaitForSeconds(reloadTime);
        isAttacking = false;
    }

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
