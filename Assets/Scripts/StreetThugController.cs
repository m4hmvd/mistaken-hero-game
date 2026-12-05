using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StreetThugController : MonoBehaviour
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

    private static readonly int SpeedAnimation = Animator.StringToHash("SpeedAnimation");
    private static readonly int PunchAnimation = Animator.StringToHash("PunchAnimation");
    private static readonly int HurtAnimation = Animator.StringToHash("HurtAnimation");
    private static readonly int KnockoutAnimation = Animator.StringToHash("KnockoutAnimation");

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

            if (distance > attackRange)
            {
                move = Mathf.Sign(player.position.x - transform.position.x) * moveSpeed;
            }
            else
            {
                move = 0f;

                if (!isAttacking)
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
        move = 0f;

        anim.SetTrigger(PunchAnimation);

        yield return new WaitForSeconds(punchDelay);

        if (!isDead && !isHurt && player)
        {
            float distance = Vector2.Distance(transform.position, player.position);

            if (distance <= attackRange + 0.3f)
            {
                player.SendMessage(
                    "TakeDamage",
                    damage,
                    SendMessageOptions.DontRequireReceiver
                );
            }
        }

        yield return new WaitForSeconds(reloadTime);

        isAttacking = false;
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
            return;

        StopAllCoroutines();

        isAttacking = false;
        health -= amount;

        if (health <= 0)
            StartCoroutine(Die());
        else
            StartCoroutine(Hurt());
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
