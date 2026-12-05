using EinabMan.Player;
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
    public SpriteRenderer warning;
    Transform player;
    Collider2D playerBody;
    CapsuleCollider2D guardCapsule;
    PlayerHealth playerHealth;
    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    EnemyHealth health;

    float nextAttackTime = 0f;
    float strikeEndTime = 0f;
    float strikeDirection;
    bool strikePending;

    void Start()
    {
        GameObject target = GameObject.FindGameObjectWithTag("Player");
        if (target)
        {
            player = target.transform;
            playerBody = target.GetComponent<Collider2D>();
            playerHealth = target.GetComponent<PlayerHealth>();
        }
        rb = GetComponent<Rigidbody2D>();
        guardCapsule = GetComponent<CapsuleCollider2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<EnemyHealth>();

        if (healthBarCanvas) healthBarCanvas.SetActive(false);
    }

    public void StartFight()
    {
        isActive = true;
    }

    void Update()
    {

        if (!health || health.isDead || health.IsRecoveringFromHit)
        {
            StopMoving();
            return;
        }
        if (!isActive || !player || (playerHealth && playerHealth.IsKnockedOut))
        {
            StopMoving();
            return;
        }


        if (Time.time < strikeEndTime)
        {
            StopMoving();
            UpdateWarning();
            return;
        }
        UpdateWarning();


        float gap = player.position.x - transform.position.x;
        float distance = Mathf.Abs(gap);
        if (healthBarCanvas) healthBarCanvas.SetActive(distance <= chaseRange);

        FacePlayer();

        if (distance > chaseRange)
        {
            StopMoving();
        }
        else if (playerBody ? !CanHitPlayer(Mathf.Sign(gap)) : distance > attackRange)
        {
            WalkTowardPlayer();
        }
        else
        {
            StopMoving();
            if (Time.time >= nextAttackTime)
            {
                Attack(Mathf.Sign(gap));
            }
        }
    }

    void WalkTowardPlayer()
    {
        float direction = Mathf.Sign(player.position.x - transform.position.x);


        bool atLeftEdge = direction < 0 && leftLimit && transform.position.x <= leftLimit.position.x;
        bool atRightEdge = direction > 0 && rightLimit && transform.position.x >= rightLimit.position.x;

        if (atLeftEdge || atRightEdge)
        {
            StopMoving();
            return;
        }

        rb.velocity = new Vector2(direction * moveSpeed, rb.velocity.y);
        if (anim) anim.SetBool("isWalking", true);
    }

    void StopMoving()
    {
        if (rb) rb.velocity = new Vector2(0, rb.velocity.y);
        if (anim) anim.SetBool("isWalking", false);
    }

    void Attack(float direction)
    {
        strikeDirection = direction;
        strikePending = true;
        if (anim) anim.SetTrigger("Strike");
        if (warning) warning.enabled = true;
        nextAttackTime = Time.time + attackCooldown;
        strikeEndTime = Time.time + strikeDuration;
    }

    private void UpdateWarning()
    {
        if (!warning) return;
        if (Time.time >= strikeEndTime)
        {
            warning.enabled = false;
            return;
        }

        float pulse = 0.65f + Mathf.PingPong(Time.time * 4f, 0.35f);
        Color color = warning.color;
        color.a = pulse;
        warning.color = color;
    }

    public void CancelPendingStrike()
    {
        strikePending = false;
        strikeEndTime = 0f;
        if (warning) warning.enabled = false;
        if (anim) anim.ResetTrigger("Strike");
        StopMoving();
    }

    // Called on the impact frame of Brute_Guard_Strike.
    public void DealStrikeDamage()
    {
        if (!strikePending) return;
        strikePending = false;
        if (isActive && health && !health.isDead && !health.IsRecoveringFromHit &&
            playerHealth && CanHitPlayer(strikeDirection))
            playerHealth.TakeDamage(1);
    }

    public void FitKnockedOutCollider()
    {
        if (!health || !health.isDead || !guardCapsule) return;

        // Keep the bottom of the capsule at floor height as the shape changes.
        float bottom = guardCapsule.offset.y - guardCapsule.size.y * 0.5f;
        var size = new Vector2(1.50f, 0.90f);
        guardCapsule.direction = CapsuleDirection2D.Horizontal;
        guardCapsule.size = size;
        guardCapsule.offset = new Vector2(0f, bottom + size.y * 0.5f);

        if (playerBody && playerBody.isActiveAndEnabled)
            Physics2D.IgnoreCollision(guardCapsule, playerBody);
    }

    bool CanHitPlayer(float direction)
    {
        if (!playerBody || !playerBody.enabled || !playerBody.gameObject.activeInHierarchy)
            return false;

        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.75f;
        Vector2 gap = playerBody.ClosestPoint(origin) - origin;
        float forward = gap.x * direction;
        return forward >= 0f && forward <= attackRange && Mathf.Abs(gap.y) <= 0.4f;
    }

    void FacePlayer()
    {
        if (!sr) return;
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
