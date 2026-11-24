using UnityEngine;
public class GuardLogic : MonoBehaviour
{
    public float moveSpeed = 1.5f;
    public float chaseRange = 6f;
    public float attackRange = 1.2f;
    public float attackCooldown = 1.5f;
    public float strikeDuration = 0.8f;
    public bool isActive = false;   // guard does nothing until the talk is over
    public Transform leftLimit;
    public Transform rightLimit;
    public bool spriteFacesRight = true;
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

    public void StartFight()
    {
        isActive = true;
    }

    void Update()
    {

        if (health.isDead)
        {
            StopMoving();
            return;
        }
        if (!isActive)
        {
            StopMoving();
            return;
        }


        if (Time.time < strikeEndTime)
        {
            StopMoving();
            return;
        }


        float distance = Mathf.Abs(player.position.x - transform.position.x);
        healthBarCanvas.SetActive(distance <= chaseRange);

        FacePlayer();

        if (distance > chaseRange)
        {
            StopMoving();
        }
        else if (distance > attackRange)
        {
            WalkTowardPlayer();
        }
        else
        {
            StopMoving();
            if (Time.time >= nextAttackTime)
            {
                Attack();
            }
        }
    }

    void WalkTowardPlayer()
    {
        float direction = Mathf.Sign(player.position.x - transform.position.x);


        bool atLeftEdge = direction < 0 && transform.position.x <= leftLimit.position.x;
        bool atRightEdge = direction > 0 && transform.position.x >= rightLimit.position.x;

        if (atLeftEdge || atRightEdge)
        {
            StopMoving();
            return;
        }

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


    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

}
