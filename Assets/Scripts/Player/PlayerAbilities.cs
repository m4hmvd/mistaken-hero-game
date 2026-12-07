using System.Collections;
using System.Collections.Generic;
using EinabMan.Enemies;
using EinabMan.Core;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

// The player's attacks and special moves: punch (J), super punch (K), air dash (Shift) and air punch (L).
public class PlayerAbilities : MonoBehaviour
{
    // How long the super punch stuns an enemy.
    private const float SuperPunchStunDuration = 1f;

    // Settings you can change in the Inspector for each move.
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
    [Min(0f)] public float dashCooldown = 1.5f;

    // Some levels switch moves on or off.
    [Header("Level Unlocks")]
    public bool allowSuperPunch = true;
    public bool allowAirDash = true;
    public bool allowAirPunch = true;
    public bool blockPunch;

    public string playerMovementScript = "PlayerController";

    // Sounds and the air punch picture.
    [SerializeField] private AudioClip punchSound;
    [SerializeField] private AudioClip superPunchSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip airPunchSound;
    [SerializeField] private AudioClip dashSound;

    [Header("Air Punch (L)")]
    [SerializeField] private Sprite airPunchSprite;
    [SerializeField, Min(0.1f)] private float airPunchCooldown = 3f;
    private static readonly int AirPunchState = Animator.StringToHash("Base Layer.AirPunch");
    // Timers and state that the script keeps track of.
    private EinabHud hud;
    private float nextAirPunchTime;
    private float airPunchEndsAt;
    private bool airPunchPending;

    // Quick yes/no answers other scripts can ask for.
    public bool CanPunch => Time.time >= nextPunchTime;
    public bool IsAirPunching => Time.time < airPunchEndsAt;
    public bool IsDashing => isDashing;
    public float LastAirDashTime { get; private set; } = float.NegativeInfinity;
    private bool CanAirDash => allowAirDash && !isDashing && Time.time >= nextDashTime;

    // The player's own parts (looked up once at start).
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

    // At start: find the player's parts and the HUD.
    void Start()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        movement = GetComponent(playerMovementScript) as MonoBehaviour;
        health = GetComponent<PlayerHealth>();
        hud = FindObjectOfType<EinabHud>();
    }

    // Every frame: read the attack keys and start the matching move (only one move at a time).
    void Update()
    {
        if (GameMenus.BlocksGameplay) return;
        if (health && (health.IsKnockedOut || health.IsRecoveringFromHit)) return;

        // Frozen by dialogue or the gate transition? No moves allowed.
        if (movement != null && !movement.enabled && !isDashing) return;
        if (IsAirPunching) return;

        if (allowAirPunch && airPunchSprite && !isDashing && Input.GetKeyDown(KeyCode.L) && Time.time >= nextAirPunchTime)
        {
            airPunchPending = true;
            airPunchEndsAt = Time.time + 0.5f;
            nextAirPunchTime = Time.time + airPunchCooldown;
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
        if (CanAirDash && Input.GetKeyDown(KeyCode.LeftShift))
        {
            StartCoroutine(Dash());
        }
    }

    // After everything moves: update the cooldown circles on the HUD.
    private void LateUpdate()
    {
        if (!hud) return;
        if (allowAirDash) hud.SetDashCooldown(nextDashTime - Time.time);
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

    // The point in front of the player where punches land.
    Vector2 AttackPoint()
    {
        return (Vector2)transform.position + new Vector2(attackOffset.x * FacingDirection(), attackOffset.y);
    }

    // Where the punch spark effect appears.
    Vector2 HandPoint()
    {
        return (Vector2)transform.position + new Vector2(handOffset.x * FacingDirection(), handOffset.y);
    }

    // Waits for the fist to reach out, then damages every enemy in the punch circle (once each).
    IEnumerator DoHit(int damage, bool isSuperPunch = false)
    {
        yield return new WaitForSeconds(hitDelay);

        Collider2D[] hits = Physics2D.OverlapCircleAll(AttackPoint(), attackRadius);
        float? stunDuration = isSuperPunch ? SuperPunchStunDuration : (float?)null;

        bool landed = false;
        var targets = new HashSet<IEnemyDamageable>();
        foreach (Collider2D hit in hits)
        {
            var enemy = hit.GetComponentInParent<IEnemyDamageable>();
            if (enemy != null && targets.Add(enemy))
                landed |= enemy.TryTakeDamage(damage, stunDuration, isSuperPunch);
        }
        if (landed)
        {
            PlaySound(hitSound);
            CombatJuice.Hit(HandPoint(), isSuperPunch, null, isSuperPunch ? 1.1f : 0.75f);
        }
    }

    // Plays a sound effect.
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
        PlaySound(airPunchSound ? airPunchSound : superPunchSound);
    }

    // Air dash: fly forward fast without falling, then return to normal.
    IEnumerator Dash()
    {
        var controller = movement as PlayerController;
        if (controller && !controller.IsGrounded) LastAirDashTime = Time.time;
        isDashing = true;
        nextDashTime = Time.time + dashCooldown;
        anim.SetTrigger("Dash");
        PlaySound(dashSound);

        if (movement != null) movement.enabled = false;   // stop PlayerController fighting the dash
        preDashGravity = rb.gravityScale;
        rb.gravityScale = 0f;                              // fly straight, don't fall
        rb.velocity = new Vector2(FacingDirection() * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        FinishDash();
    }

    // Lets the dash be used again right away (bounce pads call this). Returns true if it was on cooldown.
    public bool TryRechargeAirDash()
    {
        if (!allowAirDash || nextDashTime <= Time.time) return false;

        nextDashTime = 0f;
        return true;
    }

    // Cancels any move in progress (used before cutscenes, dialogue and climbing).
    public void CancelPendingActions()
    {
        airPunchPending = false;
        airPunchEndsAt = 0f;
        LastAirDashTime = float.NegativeInfinity;
        StopAllCoroutines();
        if (isDashing) FinishDash();
        if (!anim) return;
        ResetTriggerIfPresent("Punch");
        ResetTriggerIfPresent("SuperPunch");
        ResetTriggerIfPresent("Dash");
    }

    // Clears an animation trigger only if the animator actually has it.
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

    // Ends the dash: restore gravity and normal movement.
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
