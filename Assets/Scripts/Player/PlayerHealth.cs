using System.Collections;
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Player
{
    [DisallowMultipleComponent]
    // The player's hearts and lives: taking damage, being knocked out, respawning at the last checkpoint, and game over.
    public sealed class PlayerHealth : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField] private EinabHud hud;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private AudioClip hurtSound;
        [SerializeField] private AudioClip knockoutSound;

        [SerializeField] private AudioClip respawnSound;
        // Lives are shared across all levels (3 at the start of a new game).
        public const int MaxLives = 3;
        public static int LivesRemaining { get; private set; } = MaxLives;

        // Fixed timings and animation names.
        private const float KnockoutDuration = 0.75f;
        private const float RespawnProtection = 1f;
        private const float HurtRecoveryDuration = 0.25f;
        private static readonly int Hurt = Animator.StringToHash("Hurt");
        private static readonly int Knockout = Animator.StringToHash("Base Layer.Knockout");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");

        // The player's own parts and what the script keeps track of.
        private Animator animator;
        private Rigidbody2D body;
        private PlayerAbilities abilities;
        private Vector2 checkpoint;
        private float canTakeDamageAt;
        private float recoverFromHitAt;

        // Quick answers other scripts can ask for.
        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public int Lives => LivesRemaining;
        public bool IsKnockedOut => CurrentHealth == 0;
        public bool IsRecoveringFromHit => Time.time < recoverFromHitAt;

        // Refills lives and empties the inventory (runs when the game starts and on "New Game").
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetLives()
        {
            LivesRemaining = MaxLives;
            PlayerInventory.Reset();
        }

        // Before start: find the player's parts and fill the hearts.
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

        // At start: show the hearts on the HUD and add the inventory screen to the player.
        private void Start()
        {
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (hud) hud.SetMaxHealth(maxHealth);
            UpdateHud();
            if (CompareTag("Player")) gameObject.AddComponent<InventoryHud>();
        }

        // Lets a level change how many hearts the player has.
        public void ConfigureMaxHealth(int value)
        {
            maxHealth = Mathf.Max(1, value);
            CurrentHealth = maxHealth;
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (hud) hud.SetMaxHealth(maxHealth);
            UpdateHud();
        }

        // Normal damage (ignored while already hurt, knocked out, or just respawned).
        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsKnockedOut || IsRecoveringFromHit || Time.time < canTakeDamageAt) return;

            ApplyDamage(damage);
        }

        // Falling off the map: lose all hearts at once.
        public void Fall()
        {
            if (!IsKnockedOut) ApplyDamage(CurrentHealth);
        }

        // Instantly knocks the player out (optional sound).
        public void KnockOut(AudioClip sound = null)
        {
            if (IsKnockedOut) return;

            CurrentHealth = 0;
            if (sound && AudioManager.Instance) AudioManager.Instance.PlaySFX(sound);
            BeginKnockout();
        }

        // Removes hearts, plays a sound, and either flickers the player or starts the knockout.
        private void ApplyDamage(int damage)
        {
            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            AudioClip damageSound = IsKnockedOut && knockoutSound ? knockoutSound : hurtSound;
            if (damageSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(damageSound);

            if (IsKnockedOut)
            {
                BeginKnockout();
                return;
            }

            recoverFromHitAt = Time.time + HurtRecoveryDuration;
            if (abilities) abilities.CancelPendingActions();
            if (animator) animator.SetTrigger(Hurt);
            StartCoroutine(SpriteFlicker());
            UpdateHud();
        }

        // Knockout: lose a life, then respawn (or game over if no lives are left).
        private void BeginKnockout()
        {
            recoverFromHitAt = Time.time + HurtRecoveryDuration;
            if (abilities) abilities.CancelPendingActions();
            LivesRemaining = Mathf.Max(0, LivesRemaining - 1);
            StopAllCoroutines();
            if (spriteRenderer) spriteRenderer.enabled = true;
            StartCoroutine(KnockOutAndRespawn());
            UpdateHud();
        }

        // Adds hearts (never above the maximum). Returns true if it actually healed.
        public bool TryHeal(int amount)
        {
            if (amount <= 0 || IsKnockedOut || CurrentHealth >= maxHealth) return false;
            CurrentHealth += Mathf.Min(amount, maxHealth - CurrentHealth);
            UpdateHud();
            return true;
        }

        // Old name kept for older scripts: heals one heart.
        public bool TryRestoreLife()
        {
            return TryHeal(1);
        }

        // Saves where the player will come back after a knockout.
        public void SetCheckpoint(Vector2 position)
        {
            if (!IsKnockedOut) checkpoint = position;
        }

        // Plays the knockout animation, waits, then shows game over or respawns.
        private IEnumerator KnockOutAndRespawn()
        {
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            if (animator)
            {
                animator.ResetTrigger(Hurt);
                animator.Play(Knockout, 0, 0f);
            }

            yield return new WaitForSeconds(KnockoutDuration);
            if (LivesRemaining == 0) GameMenus.ShowGameOver();
            else PlaceAtCheckpoint();
        }

        // Moves the player back to the checkpoint right away.
        public void RespawnAtCheckpoint()
        {
            StopAllCoroutines();
            PlaceAtCheckpoint();
        }

        /// <summary>
        /// Falling into the pit costs one heart and respawns at the checkpoint. If that was the
        /// last heart it counts as a knockout and costs a life.
        /// </summary>
        public void FallAndRespawn(int damage)
        {
            if (IsKnockedOut || damage <= 0) return;

            if (damage >= CurrentHealth)
            {
                Fall();
                return;
            }

            CurrentHealth -= damage;
            if (hurtSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(hurtSound);
            StopAllCoroutines();
            PlaceAtCheckpoint(false);
        }

        // Puts the player at the checkpoint, stops all movement, and gives a short moment of safety.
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

        // Makes the player blink after being hit.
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

        // Updates the hearts and lives on the HUD.
        private void UpdateHud()
        {
            if (!hud) return;
            hud.SetPlayerLives(LivesRemaining);
            hud.SetPlayerHealth(CurrentHealth, maxHealth);
        }
    }
}