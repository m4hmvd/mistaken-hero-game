using System;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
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
    private float recoverFromHitAt;

    public int CurrentHealth => currentHealth;
    public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;
    public bool IsInvulnerable { get; set; }
    public event Action<EnemyHealth> Damaged;
    public event Action<EnemyHealth> Died;

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();
        guard = GetComponent<GuardLogic>();
        if (healthBarCanvas) healthBar = healthBarCanvas.GetComponent<EnemyHealthBar>();
        UpdateHealthBar(false);
    }

    public void TakeDamage(int damage, float? stunDuration = null, bool isSuperPunch = false)
    {
        if (requiresSuperPunch && !isSuperPunch) return;
        if (damage <= 0 || isDead || IsInvulnerable || IsRecoveringFromHit) return;

        currentHealth -= damage;
        recoverFromHitAt = Time.time + (stunDuration ?? hurtRecoveryDuration);
        if (guard) guard.CancelPendingStrike();
        Debug.Log(name + " HP: " + currentHealth);
        UpdateHealthBar(true);

        if (currentHealth <= 0)
        {
            Die();
        }
        else if (anim)
        {
            anim.SetTrigger("Hurt");
        }

        Damaged?.Invoke(this);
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


