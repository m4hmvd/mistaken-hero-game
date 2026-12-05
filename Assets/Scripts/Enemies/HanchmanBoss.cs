using UnityEngine;
using EinabMan.Player;

[RequireComponent(typeof(Rigidbody2D))]
public class HanchmanBoss : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float stopDistance = 5f;

    [Header("Contact Damage")]
    public int contactDamage = 1;
    public float damageCooldown = 1f;
    private float nextDamageTime;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float groundCheckDistance = 1f;
    public float edgeCheckDistance = 0.8f;
    public float edgeCheckHeight = 0.5f;
    public LayerMask groundLayer;

    [Header("Attack")]
    public GameObject rockPrefab;
    public Transform firePoint;
    public float attackCooldown = 2f;
    public float rockSpeed = 7f;
    public float rockHeight = 3f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;

    private bool isMoving;
    private bool isAttacking;
    private float nextAttackTime;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();

        if (player == null)
        {
            GameObject target =
                GameObject.FindGameObjectWithTag("Player");

            if (target != null)
                player = target.transform;
        }
    }

    void Update()
    {
        if (player == null) return;

        float distance = Mathf.Abs(
            player.position.x - transform.position.x
        );

        float direction = Mathf.Sign(
            player.position.x - transform.position.x
        );

        if (sprite != null && direction != 0)
            sprite.flipX = direction < 0;

        if (distance > stopDistance)
        {
            isAttacking = false;

            Vector2 checkPosition = new Vector2(
                transform.position.x + direction * edgeCheckDistance,
                transform.position.y + edgeCheckHeight
            );

            RaycastHit2D hit = Physics2D.Raycast(
                checkPosition,
                Vector2.down,
                groundCheckDistance + edgeCheckHeight,
                groundLayer
            );

            isMoving = hit.collider != null;

            anim.SetBool("Walk", isMoving);

            return;
        }

        isMoving = false;
        anim.SetBool("Walk", false);

        if (Time.time >= nextAttackTime && !isAttacking)
        {
            StartAttack();
        }
    }

    void FixedUpdate()
    {
        if (!isMoving || isAttacking)
        {
            rb.velocity = new Vector2(0, rb.velocity.y);
            return;
        }

        float direction = Mathf.Sign(
            player.position.x - transform.position.x
        );

        rb.velocity = new Vector2(
            direction * moveSpeed,
            rb.velocity.y
        );
    }

    void StartAttack()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackCooldown;

        anim.SetTrigger("AimFire");

        Invoke(nameof(ThrowRock), 0.5f);
        Invoke(nameof(EndAttack), 0.8f);
    }

    void ThrowRock()
    {
        if (player == null || rockPrefab == null
           || firePoint == null) return;

        Vector2 start = firePoint.position;
        Vector2 target = player.position;

        float distanceX = target.x - start.x;

        Vector2 velocity = new Vector2(
            distanceX * 0.7f,
            rockHeight
        );

        velocity = velocity.normalized * rockSpeed;

        GameObject rock = Instantiate(
            rockPrefab,
            start,
            Quaternion.identity
        );

        Rock projectile = rock.GetComponent<Rock>();

        if (projectile != null)
            projectile.Launch(velocity);
    }

    void EndAttack()
    {
        isAttacking = false;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        if (Time.time < nextDamageTime)
            return;
        PlayerHealth playerHealth =
            collision.gameObject.GetComponent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(contactDamage);
            nextDamageTime = Time.time + damageCooldown;
        }
    }
}
