using UnityEngine;
public class GuardLogic : MonoBehaviour
{
    public float moveSpeed = 1.5f;
    public float chaseRange = 6f;
    public float attackRange = 1.2f;
    public float attackCooldown = 1.5f;   // seconds between punches
    public float strikeDuration = 0.8f;   // how long the punch animation takes
    public bool spriteFacesRight = true;  // which way his art faces by default
    public GameObject healthBarCanvas;
    Transform player;
    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    EnemyHealth health;

    float nextAttackTime = 0f;
    float strikeEndTime = 0f;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<EnemyHealth>();

        healthBarCanvas.SetActive(false);
    }

    void Update()
    {
        // 1. Dead? Do nothing.
        if (health.isDead)
        {
            StopMoving();
            return;
        }

        // 2. In the middle of a punch? Stand still until it's done.
        if (Time.time < strikeEndTime)
        {
            StopMoving();
            return;
        }

        // 3. How far is Einab Man? (left-right only)
        float distance = Mathf.Abs(player.position.x - transform.position.x);
        healthBarCanvas.SetActive(distance <= chaseRange);

        FacePlayer();

        if (distance > chaseRange)
        {
            StopMoving();                 // too far - ignore him
        }
        else if (distance > attackRange)
        {
            WalkTowardPlayer();           // close - chase!
        }
        else
        {
            StopMoving();                 // very close - punch!
            if (Time.time >= nextAttackTime)
            {
                Attack();
            }
        }
    }

    void WalkTowardPlayer()
    {
        float direction = Mathf.Sign(player.position.x - transform.position.x);
        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);
        anim.SetBool("isWalking", true);
    }

    void StopMoving()
    {
        rb.velocity = new Vector2(0, rb.velocity.y);
        anim.SetBool("isWalking", false);
    }

    void Attack()
    {
        anim.SetTrigger("Strike");
        nextAttackTime = Time.time + attackCooldown;
        strikeEndTime = Time.time + strikeDuration;
    }

    void FacePlayer()
    {
        bool playerIsRight = player.position.x > transform.position.x;
        sr.flipX = spriteFacesRight ? !playerIsRight : playerIsRight;
    }

    // Draws his ranges in the Scene view so you can SEE them
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

}
