using System.Collections;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 5;
        [SerializeField] private EinabHud hud;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private AudioClip hurtSound;
        [SerializeField] private AudioClip knockoutSound;

        [SerializeField] private AudioClip respawnSound;
        private const int StartingLives = 3;
        private const float KnockoutDuration = 0.7f;
        private const float RespawnProtection = 0.75f;
        private const float HurtRecoveryDuration = 0.4f;
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Knockout = Animator.StringToHash("Base Layer.Knockout");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static int livesRemaining = StartingLives;

        private Animator animator;
        private Rigidbody2D body;
        private PlayerAbilities abilities;
        private Vector2 checkpoint;
        private float canTakeDamageAt;
        private float recoverFromHitAt;

        public int CurrentHealth { get; private set; }
        public bool IsKnockedOut => CurrentHealth == 0;
        public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetLives()
        {
            livesRemaining = StartingLives;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            body = GetComponent<Rigidbody2D>();
            abilities = GetComponent<PlayerAbilities>();
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            checkpoint = transform.position;
            maxHealth = Mathf.Max(1, maxHealth);
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            if (!hud) hud = FindObjectOfType<EinabHud>();
            UpdateHud();
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsKnockedOut || IsRecoveringFromHit || Time.time < canTakeDamageAt) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            AudioClip damageSound = IsKnockedOut && knockoutSound ? knockoutSound : hurtSound;
            if (damageSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(damageSound);
            recoverFromHitAt = Time.time + HurtRecoveryDuration;
            if (abilities) abilities.CancelPendingActions();
            if (IsKnockedOut)
            {
                livesRemaining--;
                StartCoroutine(KnockOutAndRetry());
            }
            else
            {
                if (animator) animator.SetTrigger(Hurt);
                StartCoroutine(SpriteFlicker());
            }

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
            if (IsKnockedOut || livesRemaining >= StartingLives) return false;

            livesRemaining++;
            UpdateHud();
            return true;
        }

        public void SetCheckpoint(Vector2 position)
        {
            if (!IsKnockedOut) checkpoint = position;
        }

        private IEnumerator KnockOutAndRetry()
        {
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator)
            {
                animator.ResetTrigger(Hurt);
                animator.Play(Knockout, 0, 0f);
            }

            yield return new WaitForSeconds(KnockoutDuration);

            if (livesRemaining == 0)
            {
                ResetLives();
                SceneManager.LoadScene(0);
                yield break;
            }

            PlaceAtCheckpoint();
        }

        public void RespawnAtCheckpoint()
        {
            StopAllCoroutines();
            PlaceAtCheckpoint();
        }

        private void PlaceAtCheckpoint()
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
            CurrentHealth = maxHealth;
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
            hud.SetPlayerLives(livesRemaining);
        }
    }
}
