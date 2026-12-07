using System.Collections;
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField, Min(1)] private int maxLives = 3;
        [SerializeField] private EinabHud hud;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private AudioClip hurtSound;
        [SerializeField] private AudioClip knockoutSound;

        [SerializeField] private AudioClip respawnSound;
        private const float KnockoutDuration = 0.75f;
        private const float RespawnProtection = 1f;
        private const float HurtRecoveryDuration = 0.25f;
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Knockout = Animator.StringToHash("Base Layer.Knockout");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");

        private Animator animator;
        private Rigidbody2D body;
        private PlayerAbilities abilities;
        private Vector2 checkpoint;
        private float canTakeDamageAt;
        private float recoverFromHitAt;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public int Lives { get; private set; }
        public bool IsKnockedOut => CurrentHealth == 0;
        public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetLives()
        {
            PlayerInventory.Reset();
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            body = GetComponent<Rigidbody2D>();
            abilities = GetComponent<PlayerAbilities>();
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            checkpoint = transform.position;
            maxHealth = Mathf.Max(1, maxHealth);
            maxLives = Mathf.Max(3, maxLives);
            CurrentHealth = maxHealth;
            Lives = maxLives;
        }

        private void Start()
        {
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (hud) hud.SetMaxHealth(maxHealth);
            UpdateHud();
            if (CompareTag("Player")) gameObject.AddComponent<InventoryHud>();
        }

        public void ConfigureMaxHealth(int value)
        {
            maxHealth = Mathf.Max(1, value);
            CurrentHealth = maxHealth;
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (hud) hud.SetMaxHealth(maxHealth);
            UpdateHud();
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsKnockedOut || IsRecoveringFromHit || Time.time < canTakeDamageAt) return;
            if (damage >= CurrentHealth)
            {
                KnockOut(knockoutSound ? knockoutSound : hurtSound);
                return;
            }

            CurrentHealth -= damage;
            if (hurtSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(hurtSound);
            recoverFromHitAt = Time.time + HurtRecoveryDuration;
            if (abilities) abilities.CancelPendingActions();
            if (animator) animator.SetTrigger(Hurt);
            StartCoroutine(SpriteFlicker());
            UpdateHud();
        }

        public void KnockOut(AudioClip sound = null)
        {
            if (IsKnockedOut) return;

            StopAllCoroutines();
            if (spriteRenderer) spriteRenderer.enabled = true;
            CurrentHealth = 0;
            if (sound && AudioManager.Instance) AudioManager.Instance.PlaySFX(sound);
            recoverFromHitAt = Time.time + HurtRecoveryDuration;
            if (abilities) abilities.CancelPendingActions();
            LoseLife();
            if (Lives <= 0) StartCoroutine(GameOver());
            else StartCoroutine(KnockOutAndRespawn());
            UpdateHud();
        }

        public bool TryHeal(int amount)
        {
            if (amount <= 0 || IsKnockedOut || CurrentHealth >= maxHealth) return false;
            CurrentHealth += Mathf.Min(amount, maxHealth - CurrentHealth);
            UpdateHud();
            return true;
        }

        public bool TryRestoreLife()
        {
            return TryHeal(1);
        }

        public void SetCheckpoint(Vector2 position)
        {
            if (!IsKnockedOut) checkpoint = position;
        }

        private IEnumerator KnockOutAndRespawn()
        {
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator)
            {
                animator.ResetTrigger(Hurt);
                animator.Play(Knockout, 0, 0f);
            }

            yield return new WaitForSeconds(KnockoutDuration);
            PlaceAtCheckpoint();
        }

        private IEnumerator GameOver()
        {
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator)
            {
                animator.ResetTrigger(Hurt);
                animator.Play(Knockout, 0, 0f);
            }

            yield return new WaitForSeconds(1.0f);
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level01");
        }

        public void RespawnAtCheckpoint()
        {
            StopAllCoroutines();
            PlaceAtCheckpoint();
        }

        /// <summary>
        /// Falling into the pit costs one heart and respawns at the checkpoint. If that was the
        /// last heart the respawn refills the bar, matching a normal death.
        /// </summary>
        public void FallAndRespawn(int damage)
        {
            if (IsKnockedOut || damage <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            bool died = CurrentHealth == 0;
            if (died) LoseLife();
            if (died && Lives <= 0)
            {
                StartCoroutine(GameOver());
                return;
            }
            if (!died && hurtSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(hurtSound);
            UpdateHud();

            StopAllCoroutines();
            PlaceAtCheckpoint(died);
        }

        private void PlaceAtCheckpoint(bool refillHealth = true)
        {
            if (abilities) abilities.CancelPendingActions();
            transform.position = new Vector3(checkpoint.x, checkpoint.y, transform.position.z);
            if (body)
            {
                body.position = checkpoint;
                body.velocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            if (spriteRenderer) spriteRenderer.enabled = true;
            if (animator) animator.Play(Idle, 0, 0f);
            if (refillHealth) CurrentHealth = maxHealth;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(respawnSound);
            recoverFromHitAt = 0f;
            canTakeDamageAt = Time.time + RespawnProtection;
            UpdateHud();
        }

        private IEnumerator SpriteFlicker()
        {
            if (!spriteRenderer) yield break;

            for (int i = 0; i < 5; i++)
            {
                spriteRenderer.enabled = false;
                yield return new WaitForSeconds(0.08f);
                spriteRenderer.enabled = true;
                yield return new WaitForSeconds(0.08f);
            }
        }

        private void UpdateHud()
        {
            if (!hud) return;
            hud.SetPlayerHealth(CurrentHealth, maxHealth);
            hud.SetPlayerLives(Lives);
        }

        private void LoseLife()
        {
            if (Lives <= 0) return;
            Lives--;
            if (hud) hud.SetPlayerLives(Lives);
        }
    }
}
