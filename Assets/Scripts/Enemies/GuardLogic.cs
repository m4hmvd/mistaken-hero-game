using EinabMan.Player;
using UnityEngine;
// Simple melee enemy brain: walk toward the player, stop in range, show a warning, then strike.
public class GuardLogic : MonoBehaviour
{
    // Settings you can change in the Inspector.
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
    // The guard's and the player's parts (looked up at start) and the attack timers.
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

    // At start: find the player and the guard's own parts; hide the health bar.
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

    // Wakes the guard up so he starts fighting.
    public void StartFight()
    {
        isActive = true;
    }

    // Every frame: do nothing while beaten, hurt, asleep or striking; otherwise chase or attack.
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


        // Show the health bar only when the player is near, and turn to face them.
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

    // Walks toward the player, but never past the guard's left/right limits.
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

    // Stands still and stops the walk animation.
    void StopMoving()
    {
        if (rb) rb.velocity = new Vector2(0, rb.velocity.y);
        if (anim) anim.SetBool("isWalking", false);
    }

    // Starts a strike: plays the animation and shows the warning sign. Damage comes later from the animation.
    void Attack(float direction)
    {
        strikeDirection = direction;
        strikePending = true;
        if (anim) anim.SetTrigger("Strike");
        if (warning) warning.enabled = true;
        nextAttackTime = Time.time + attackCooldown;
        strikeEndTime = Time.time + strikeDuration;
    }

    // Makes the warning sign pulse while a strike is coming.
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

    // Cancels a strike that has not landed yet (called when the guard is hit).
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

    // After defeat: flatten the guard's hitbox so the player can walk over him.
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

    // True if the player is right in front of the guard, close enough to be hit.
    bool CanHitPlayer(float direction)
    {
        if (!playerBody || !playerBody.enabled || !playerBody.gameObject.activeInHierarchy)
            return false;

        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.75f;
        Vector2 gap = playerBody.ClosestPoint(origin) - origin;
        float forward = gap.x * direction;
        return forward >= 0f && forward <= attackRange && Mathf.Abs(gap.y) <= 0.4f;
    }

    // Turns the guard's picture to face the player.
    void FacePlayer()
    {
        if (!sr) return;
        bool playerIsRight = player.position.x > transform.position.x;
        sr.flipX = spriteFacesRight ? !playerIsRight : playerIsRight;
    }


    // Draws the chase and attack ranges in the Scene view (editor only).
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

}
