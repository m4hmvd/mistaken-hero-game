using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using EinabMan.UI;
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
    public Vector2 handOffset = new Vector2(0.55f, 0.85f); // where the jujube burst appears
    public float attackRadius = 0.6f;                     // how big the hit area is
    public float hitDelay = 0.1f;                         // wait for the fist to land

    [Header("Air Dash (Shift)")]
    public float dashSpeed = 14f;
    public float dashDuration = 0.18f;
    public float dashCooldown = 0.8f;

    [Header("Level Unlocks")]
    public bool allowSuperPunch = true;
    public bool allowAirDash = true;
    public bool allowAirPunch = true;
    public bool blockPunch;

    public string playerMovementScript = "PlayerController";

    [SerializeField] private AudioClip punchSound;
    [SerializeField] private AudioClip superPunchSound;
    [SerializeField] private AudioClip hitSound;

    [Header("Air Punch (L)")]
    [SerializeField] private Sprite airPunchSprite;
    [SerializeField, Min(0.1f)] private float airPunchCooldown = 3f;
    private static readonly int AirPunchState = Animator.StringToHash("Base Layer.AirPunch");
    private EinabHud hud;
    private float nextAirPunchTime;
    private float airPunchEndsAt;
    private bool airPunchPending;

    public bool CanPunch => Time.time >= nextPunchTime;
    public bool IsAirPunching => Time.time < airPunchEndsAt;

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
        hud = FindObjectOfType<EinabHud>();
    }

    void Update()
    {
        if (health && (health.IsKnockedOut || health.IsRecoveringFromHit)) return;

        // Frozen by dialogue or the gate transition? No moves allowed.
        if (movement != null && !movement.enabled && !isDashing) return;
        if (IsAirPunching) return;

        if (allowAirPunch && airPunchSprite && !isDashing && Input.GetKeyDown(KeyCode.L) && Time.time >= nextAirPunchTime)
        {
            airPunchPending = true;
            airPunchEndsAt = Time.time + 0.5f;
            nextAirPunchTime = Time.time + airPunchCooldown;
            rb.velocity = new Vector2(0f, rb.velocity.y);
            anim.Play(AirPunchState, 0, 0f);
            return;
        }

        // J = Basic Punch
        if (!blockPunch && Input.GetKeyDown(KeyCode.J) && Time.time >= nextPunchTime)
        {
            nextPunchTime = Time.time + punchCooldown;
            anim.SetTrigger("Punch");
            PlaySound(punchSound);
            StartCoroutine(DoHit(punchDamage));
        }

        // K = Super Punch
        if (allowSuperPunch && Input.GetKeyDown(KeyCode.K) && Time.time >= nextSuperTime)
        {
            nextSuperTime = Time.time + superPunchCooldown;
            anim.SetTrigger("SuperPunch");
            PlaySound(superPunchSound);
            StartCoroutine(DoHit(superPunchDamage, isSuperPunch: true));
        }

        // Shift = Air Dash
        if (allowAirDash && Input.GetKeyDown(KeyCode.LeftShift) && Time.time >= nextDashTime && !isDashing)
        {
            StartCoroutine(Dash());
        }
    }

    private void LateUpdate()
    {
        if (!hud) return;
        if (allowSuperPunch) hud.SetSuperPunchCooldown(nextSuperTime - Time.time);
        if (allowAirPunch && airPunchSprite) hud.SetAirPunchCooldown(nextAirPunchTime - Time.time);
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

    Vector2 HandPoint()
    {
        return (Vector2)transform.position + new Vector2(handOffset.x * FacingDirection(), handOffset.y);
    }

    IEnumerator DoHit(int damage, bool isSuperPunch = false)
    {
        yield return new WaitForSeconds(hitDelay);

        Collider2D[] hits = Physics2D.OverlapCircleAll(AttackPoint(), attackRadius);
        float? stunDuration = isSuperPunch ? SuperPunchStunDuration : (float?)null;

        bool landed = false;
        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponent<EnemyHealth>();
            if (enemy != null)
            {
                int previousHealth = enemy.CurrentHealth;
                enemy.TakeDamage(damage, stunDuration, isSuperPunch);
                landed |= enemy.CurrentHealth < previousHealth;
            }
        }
        if (landed)
        {
            PlaySound(hitSound);
            CombatJuice.Hit(HandPoint(), isSuperPunch, null, isSuperPunch ? 1.1f : 0.75f);
        }
    }

    private static void PlaySound(AudioClip clip)
    {
        if (clip && AudioManager.Instance) AudioManager.Instance.PlaySFX(clip);
    }

    // Animation event on the frame where the fist extends.
    public void ReleaseAirPunch()
    {
        if (!isActiveAndEnabled || !airPunchPending) return;
        airPunchPending = false;
        float direction = FacingDirection();
        var shot = new GameObject("Air Punch");
        shot.transform.position = transform.position + Vector3.up * 1.05f;
        SpriteRenderer visual = shot.AddComponent<SpriteRenderer>();
        visual.sprite = airPunchSprite;
        visual.flipX = direction < 0f;
        visual.sortingLayerID = sr.sortingLayerID;
        visual.sortingOrder = sr.sortingOrder + 1;
        shot.AddComponent<AirPunchProjectile>().Launch(rb, direction, hitSound);
        PlaySound(superPunchSound);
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

    public bool TryRechargeAirDash()
    {
        if (!allowAirDash || nextDashTime <= Time.time) return false;

        nextDashTime = 0f;
        return true;
    }

    public void CancelPendingActions()
    {
        airPunchPending = false;
        airPunchEndsAt = 0f;
        StopAllCoroutines();
        if (isDashing) FinishDash();
        if (!anim) return;
        ResetTriggerIfPresent("Punch");
        ResetTriggerIfPresent("SuperPunch");
        ResetTriggerIfPresent("Dash");
    }

    private void ResetTriggerIfPresent(string trigger)
    {
        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.name == trigger && parameter.type == AnimatorControllerParameterType.Trigger)
            {
                anim.ResetTrigger(trigger);
                return;
            }
        }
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
