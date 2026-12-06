using System;
using EinabMan.Enemies;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour, IEnemyDamageable
{
    public int maxHealth = 6;
    public Image healthBarFill;
    public GameObject healthBarCanvas;
    [SerializeField] private bool requiresSuperPunch;
    int currentHealth;
    public Gate gateToOpen;
    [HideInInspector] public bool isDead = false;
    [Min(0f)] public float hurtRecoveryDuration = 0.8f;

    Animator anim;
    EnemyHealthBar healthBar;
    GuardLogic guard;
    SpriteRenderer[] spriteRenderers;
    Color[] spriteColors;
    Coroutine hitFlash;
    private float recoverFromHitAt;

    public int CurrentHealth => currentHealth;
    bool IEnemyDamageable.IsDefeated => isDead;

    bool IEnemyDamageable.TryTakeDamage(int damage, float? stunDuration, bool isSuperPunch)
    {
        int before = currentHealth;
        TakeDamage(damage, stunDuration, isSuperPunch);
        return currentHealth < before;
    }
    public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;
    public bool IsInvulnerable { get; set; }

    public void ConfigureHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        currentHealth = maxHealth;
        UpdateHealthBar(false);
    }
    public event Action DamageBlocked;
    public event Action<EnemyHealth> Damaged;
    public event Action<EnemyHealth> Died;

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();
        guard = GetComponent<GuardLogic>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        spriteColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            spriteColors[i] = spriteRenderers[i].color;
        if (healthBarCanvas) healthBar = healthBarCanvas.GetComponent<EnemyHealthBar>();
        UpdateHealthBar(false);
    }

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

    private System.Collections.IEnumerator FlashHit()
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i]) spriteRenderers[i].color = Color.white;

        yield return new WaitForSeconds(0.07f);

        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i]) spriteRenderers[i].color = spriteColors[i];

        hitFlash = null;
    }

    void UpdateHealthBar(bool showHit)
    {
        float fraction = Mathf.Clamp01((float)currentHealth / Mathf.Max(1, maxHealth));
        if (healthBar) healthBar.SetHealth(fraction, showHit);
        else if (healthBarFill) healthBarFill.fillAmount = fraction;
    }

    void Die()
    {
        isDead = true;
        if (anim) anim.SetTrigger("Die");
        if (healthBar) healthBar.FadeOut();
        else if (healthBarCanvas) healthBarCanvas.SetActive(false);
        if (gateToOpen != null) gateToOpen.Open();
        Died?.Invoke(this);
    }
}


