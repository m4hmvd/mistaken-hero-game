using EinabMan.UI;
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 6;
    public Image healthBarFill;
    public GameObject healthBarCanvas;
    int currentHealth;
    public Gate gateToOpen;
    [HideInInspector] public bool isDead = false;
    [SerializeField, Min(0f)] private float hurtRecoveryDuration = 0.8f;

    Animator anim;
    EnemyHealthBar healthBar;
    GuardLogic guard;
    private float recoverFromHitAt;

    public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();
        guard = GetComponent<GuardLogic>();
        if (healthBarCanvas) healthBar = healthBarCanvas.GetComponent<EnemyHealthBar>();
        UpdateHealthBar(false);
    }

    public void TakeDamage(int damage, float? stunDuration = null)
    {
        if (damage <= 0 || isDead || IsRecoveringFromHit) return;

        currentHealth -= damage;
        recoverFromHitAt = Time.time + (stunDuration ?? hurtRecoveryDuration);
        if (guard) guard.CancelPendingStrike();
        Debug.Log(name + " HP: " + currentHealth);
        UpdateHealthBar(true);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            anim.SetTrigger("Hurt");
        }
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
        anim.SetTrigger("Die");
        if (healthBar) healthBar.FadeOut();
        else if (healthBarCanvas) healthBarCanvas.SetActive(false);
        if (gateToOpen != null) gateToOpen.Open();
    }
}


