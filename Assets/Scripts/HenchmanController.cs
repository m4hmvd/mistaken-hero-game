using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HenchmanController : MonoBehaviour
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

    private static readonly int SpeedAnimation = Animator.StringToHash("Speed Animation");
    private static readonly int AttackAnimation = Animator.StringToHash("Attack Animation");
    private static readonly int HurtAnimation = Animator.StringToHash("Hurt Animation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("Knockout Animation");

    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sr;
    private Animator anim;

    private float move;
    private bool isAttacking;
    private bool isHurt;
    private bool isDead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
    }

    private void Start()
    {
        if (!player)
        {
            GameObject target = GameObject.FindGameObjectWithTag("Player");

            if (target)
                player = target.transform;
        }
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

            move = Mathf.Sign(player.position.x - transform.position.x) * moveSpeed;

            if (distance <= attackRange && !isAttacking)
            {
                StartCoroutine(Attack());
            }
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

        anim.SetTrigger(AttackAnimation);

        yield return new WaitForSeconds(aimTime);

        if (!isDead && !isHurt && player)
        {
            float distance = Vector2.Distance(transform.position, player.position);

            if (distance <= attackRange + 0.3f)
            {
                player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            }
        }

        yield return new WaitForSeconds(reloadTime);

        isAttacking = false;
    }

    private void FirePebble()
    {
        if (!pebblePrefab || !firePoint || !player)
            return;

        Vector2 direction = (player.position - firePoint.position).normalized;

        GameObject pebble = Instantiate(
            pebblePrefab,
            firePoint.position,
            Quaternion.identity
        );

        Rigidbody2D projectileRb = pebble.GetComponent<Rigidbody2D>();

        if (projectileRb)
        {
            projectileRb.velocity = direction * 6f + Vector2.up * 2f;
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        StopAllCoroutines();

        isAttacking = false;
        health -= damage;

        if (health <= 0)
        {
            StartCoroutine(Die());
        }
        else
        {
            StartCoroutine(Hurt());
        }
    }

    private IEnumerator Hurt()
    {
        isHurt = true;

        if (rb)
            rb.velocity = Vector2.zero;

        if (anim)
            anim.SetTrigger(HurtAnimation);

        yield return new WaitForSeconds(hurtDuration);

        isHurt = false;
    }

    private IEnumerator Die()
    {
        isDead = true;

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
