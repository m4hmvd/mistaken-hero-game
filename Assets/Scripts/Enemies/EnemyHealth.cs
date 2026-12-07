using System;
using EinabMan.Enemies;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.UI;

// Health for enemies (and breakable things like the dummy and barriers): taking hits, flashing white, the health bar and the defeat pose.
public class EnemyHealth : MonoBehaviour, IEnemyDamageable
{
    // Settings you can change in the Inspector.
    public int maxHealth = 6;
    public Image healthBarFill;
    public GameObject healthBarCanvas;
    [SerializeField] private bool requiresSuperPunch;
    int currentHealth;
    public Gate gateToOpen;
    [HideInInspector] public bool isDead = false;
    [Min(0f)] public float hurtRecoveryDuration = 0.8f;
    public bool hideOnDeath;
    [SerializeField, Min(0f)] private float deathPoseDelay = 0.45f;

    // The enemy's own parts and what the script keeps track of.
    Animator anim;
    Rigidbody2D body;
    EnemyHealthBar healthBar;
    GuardLogic guard;
    SpriteRenderer[] spriteRenderers;
    Color[] spriteColors;
    Coroutine hitFlash;
    private float recoverFromHitAt;

    // Quick answers other scripts can ask for.
    public int CurrentHealth => currentHealth;
    bool IEnemyDamageable.IsDefeated => isDead;

    // Used by punches: hurts the enemy and tells whether the hit counted.
    bool IEnemyDamageable.TryTakeDamage(int damage, float? stunDuration, bool isSuperPunch)
    {
        int before = currentHealth;
        TakeDamage(damage, stunDuration, isSuperPunch);
        return currentHealth < before;
    }
    public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;
    public bool IsInvulnerable { get; set; }

    // Lets a level set a different amount of health.
    public void ConfigureHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        currentHealth = maxHealth;
        UpdateHealthBar(false);
    }
    // Events other scripts can listen to: hit blocked, hit taken, defeated.
    public event Action DamageBlocked;
    public event Action<EnemyHealth> Damaged;
    public event Action<EnemyHealth> Died;

    // At start: fill health, find the enemy's parts and remember its normal colours.
    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();
        body = GetComponent<Rigidbody2D>();
        guard = GetComponent<GuardLogic>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        spriteColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            spriteColors[i] = spriteRenderers[i].color;
        if (healthBarCanvas) healthBar = healthBarCanvas.GetComponent<EnemyHealthBar>();
        UpdateHealthBar(false);
    }

    // Takes damage. Some enemies only take super punches; invulnerable ones just report a blocked hit.
    public void TakeDamage(int damage, float? stunDuration = null, bool isSuperPunch = false)
    {
        if (requiresSuperPunch && !isSuperPunch) return;
        if (damage <= 0 || isDead) return;
        if (IsInvulnerable)
        {
            DamageBlocked?.Invoke();
            return;
        }
        if (IsRecoveringFromHit) return;

        currentHealth -= damage;
        recoverFromHitAt = Time.time + (stunDuration ?? hurtRecoveryDuration);
        if (guard) guard.CancelPendingStrike();
        UpdateHealthBar(true);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (anim) anim.SetTrigger("Hurt");
            if (hitFlash != null) StopCoroutine(hitFlash);
            hitFlash = StartCoroutine(FlashHit());
        }

        Damaged?.Invoke(this);
    }

    // Flashes the enemy white for a moment when hit.
    private System.Collections.IEnumerator FlashHit()
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i]) spriteRenderers[i].color = Color.white;

        yield return new WaitForSeconds(0.07f);

        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i]) spriteRenderers[i].color = spriteColors[i];

        hitFlash = null;
    }

    // Updates the health bar above the enemy.
    void UpdateHealthBar(bool showHit)
    {
        float fraction = Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        // A bar may be attached by code after Start, so look it up when it is first needed.
        if (!healthBar && healthBarCanvas) healthBar = healthBarCanvas.GetComponent<EnemyHealthBar>();
        if (healthBar) healthBar.SetHealth(fraction, showHit);
        else if (healthBarFill) healthBarFill.fillAmount = fraction;
    }

    // Defeated: stop moving, play the defeat animation, hide the bar, open a gate if one is linked, and tell listeners.
    void Die()
    {
        isDead = true;
        if (anim) anim.SetTrigger("Die");
        if (body)
        {
            body.velocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }
        StartCoroutine(FreezeDeathPose());
        if (healthBar) healthBar.FadeOut();
        else if (healthBarCanvas) healthBarCanvas.SetActive(false);
        if (gateToOpen != null) gateToOpen.Open();
        Died?.Invoke(this);
    }

    // Holds the last frame of the defeat animation, turns off its hitbox, and (if set) fades the enemy away.
    private System.Collections.IEnumerator FreezeDeathPose()
    {
        yield return new WaitForSeconds(deathPoseDelay);

        if (anim)
        {
            int dieState = Animator.StringToHash("Die");
            if (anim.HasState(0, dieState))
            {
                anim.Play(dieState, 0, 1f);
                anim.Update(0f);
            }
            anim.enabled = false;
        }

        foreach (Collider2D collider in GetComponents<Collider2D>())
            collider.enabled = false;

        if (!hideOnDeath) yield break;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        Color[] colors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            colors[i] = renderers[i].color;

        const float fadeDuration = 0.35f;
        for (float time = 0f; time < fadeDuration; time += Time.deltaTime)
        {
            float alpha = 1f - Mathf.Clamp01(time / fadeDuration);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i]) continue;
                Color color = colors[i];
                color.a = colors[i].a * alpha;
                renderers[i].color = color;
            }
            yield return null;
        }

        foreach (SpriteRenderer renderer in renderers)
            if (renderer) renderer.enabled = false;
        gameObject.SetActive(false);
    }
}


