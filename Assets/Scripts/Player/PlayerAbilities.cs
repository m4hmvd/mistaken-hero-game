using System.Collections;
using EinabMan.Player;
using UnityEngine;

public class PlayerAbilities : MonoBehaviour
{
    private const float SuperPunchStunDuration = 1f;

    [Header("Basic Punch (J)")]
    public int punchDamage = 1;
    public float punchCooldown = 0.4f;

    [Header("Super Punch (K)")]
    public int superPunchDamage = 3;
    public float superPunchCooldown = 3f;

    [Header("Punch Hitbox")]
    public Vector2 attackOffset = new Vector2(0.8f, 0f);  // how far in front of him
    public float attackRadius = 0.6f;                     // how big the hit area is
    public float hitDelay = 0.1f;                         // wait for the fist to land

    [Header("Air Dash (Shift)")]
    public float dashSpeed = 14f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 0.8f;

    [Header("Level Unlocks")]
    public bool allowSuperPunch = true;
    public bool allowAirDash = true;

    public string playerMovementScript = "PlayerController";

    public bool CanPunch => Time.time >= nextPunchTime;

    Animator anim;
    Rigidbody2D rb;
    SpriteRenderer sr;
    MonoBehaviour movement;
    PlayerHealth health;

    float nextPunchTime = 0f;
    float nextSuperTime = 0f;
    float nextDashTime = 0f;
    bool isDashing = false;
    float preDashGravity;

    void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        movement = GetComponent(playerMovementScript) as MonoBehaviour;
        health = GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (health && (health.IsKnockedOut || health.IsRecoveringFromHit)) return;

        // Frozen by dialogue or the gate transition? No moves allowed.
        if (movement != null && !movement.enabled && !isDashing) return;

        // J = Basic Punch
        if (Input.GetKeyDown(KeyCode.J) && Time.time >= nextPunchTime)
        {
            nextPunchTime = Time.time + punchCooldown;
            anim.SetTrigger("Punch");
            StartCoroutine(DoHit(punchDamage));
        }

        // K = Super Punch
        if (allowSuperPunch && Input.GetKeyDown(KeyCode.K) && Time.time >= nextSuperTime)
        {
            nextSuperTime = Time.time + superPunchCooldown;
            anim.SetTrigger("SuperPunch");
            StartCoroutine(DoHit(superPunchDamage, SuperPunchStunDuration));
        }

        // Shift = Air Dash
        if (allowAirDash && Input.GetKeyDown(KeyCode.LeftShift) && Time.time >= nextDashTime && !isDashing)
        {
            StartCoroutine(Dash());
        }
    }

    // Which way is he facing? 1 = right, -1 = left
    float FacingDirection()
    {
        float dir = Mathf.Sign(transform.localScale.x);
        if (sr != null && sr.flipX) dir = -dir;
        return dir;
    }

    Vector2 AttackPoint()
    {
        return (Vector2)transform.position + new Vector2(attackOffset.x * FacingDirection(), attackOffset.y);
    }

    IEnumerator DoHit(int damage, float? stunDuration = null)
    {
        yield return new WaitForSeconds(hitDelay);

        Collider2D[] hits = Physics2D.OverlapCircleAll(AttackPoint(), attackRadius);

        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage, stunDuration);
            }
        }
    }

    IEnumerator Dash()
    {
        isDashing = true;
        nextDashTime = Time.time + dashCooldown;
        anim.SetTrigger("Dash");

        if (movement != null) movement.enabled = false;   // stop PlayerController fighting the dash
        preDashGravity = rb.gravityScale;
        rb.gravityScale = 0f;                              // fly straight, don't fall
        rb.velocity = new Vector2(FacingDirection() * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        FinishDash();
    }

    public void CancelPendingActions()
    {
        StopAllCoroutines();
        if (isDashing) FinishDash();
        if (!anim) return;
        anim.ResetTrigger("Punch");
        anim.ResetTrigger("SuperPunch");
        anim.ResetTrigger("Dash");
    }

    void FinishDash()
    {
        rb.gravityScale = preDashGravity;
        rb.velocity = Vector2.zero;
        if (movement != null) movement.enabled = true;
        isDashing = false;
    }

    // Shows the punch area as a red circle in the Scene view
    void OnDrawGizmosSelected()
    {
        SpriteRenderer s = GetComponent<SpriteRenderer>();
        float dir = Mathf.Sign(transform.localScale.x);
        if (s != null && s.flipX) dir = -dir;
        Vector2 point = (Vector2)transform.position + new Vector2(attackOffset.x * dir, attackOffset.y);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point, attackRadius);
    }
}
