using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(EnemyHealth), typeof(Animator))]
    // Al-Aqrab, the Level 4 boss: protected by a magic shield that only a dropped crane crate can break. He casts scorpions on the ground and in the air, and strikes up close.
    public sealed class WarehouseBoss : MonoBehaviour
    {
        // References, effect frames and sounds (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private WarehouseScorpion scorpionPrefab;
        [SerializeField] private Transform shield;
        [SerializeField] private Sprite[] groundCastFrames;
        [SerializeField] private Sprite[] airCastFrames;
        [SerializeField] private Sprite[] flourishFrames;
        private WarehouseSpriteEffect castingEffect;
        [SerializeField] private Sprite[] shieldFrames;
        [SerializeField] private Sprite[] shieldBreakFrames;
        private SpriteRenderer shieldVisual;
        private Coroutine shieldEffect;
        [SerializeField] private AudioClip warningSound;
        [SerializeField] private AudioClip scorpionSound;
        [SerializeField] private AudioClip shieldBreakSound;
        [SerializeField] private AudioClip knockoutSound;
        [SerializeField] private AudioClip airMagicSound;
        [SerializeField] private AudioClip meleeSound;
        [SerializeField] private AudioClip shieldRestoreSound;
        // The boss's own parts and what he keeps track of.
        private EnemyHealth health;
        private Animator animator;
        private SpriteRenderer visual;
        private Collider2D body;
        private bool active;
        private bool vulnerable;
        private float vulnerableUntil;
        private float nextAttack;
        private Coroutine attack;
        private int attackIndex;

        // Quick answers other scripts can ask for (is he fighting, is his shield up).
        public bool IsActive => active && !health.isDead;
        public bool IsShielded => IsActive && !vulnerable;

        // Before start: find his parts and hide the shield until the fight begins.
        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<Collider2D>();
            health.IsInvulnerable = true;
            shieldVisual = shield.GetComponent<SpriteRenderer>();
            shield.gameObject.SetActive(false);
        }

        // At start: let the player walk through him.
        private void Start()
        {
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(body, collider);
        }

        // Listen for defeat while active.
        private void OnEnable() { health.Died += Defeated; }
        private void OnDisable() { health.Died -= Defeated; }

        // Starts the fight with the shield up.
        public void Activate()
        {
            active = true;
            nextAttack = Time.time + 1f;
            SetShield(true);
        }

        // Hit by the crane crate: the shield breaks and he can be punched for a few seconds.
        public void Stagger()
        {
            if (!IsShielded) return;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shieldBreakSound);
            if (attack != null) StopCoroutine(attack);
            attack = null;
            ClearCastingEffect();
            visual.color = Color.white;
            vulnerableUntil = Time.time + 3.6f;
            vulnerable = true;
            SetShield(false);
            animator.Play("Hurt", 0, 0f);
            hud.SetObjective("Shield down! Counterattack now");
        }

        // Every frame: animate the shield, bring it back when the stun ends, and start attacks.
        private void Update()
        {
            if (!IsActive || player.IsKnockedOut) return;
            if (IsShielded && shieldVisual && shieldFrames.Length > 0)
                shieldVisual.sprite = shieldFrames[(int)(Time.time * 10f) % shieldFrames.Length];
            if (vulnerable)
            {
                if (Time.time >= vulnerableUntil)
                {
                    vulnerable = false;
                    SetShield(true);
                    nextAttack = Time.time + 0.65f;
                }
                return;
            }
            if (attack != null || Time.time < nextAttack) return;
            float gap = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(gap) > 11f) return;
            float facing = gap < 0f ? -1f : 1f;
            visual.flipX = facing < 0f;
            attack = StartCoroutine(Attack(facing, Mathf.Abs(gap) < 2.1f));
        }

        // One attack: glow and cast, then a close strike or a scorpion. At low health ("rage") he is faster and sends two.
        private IEnumerator Attack(float facing, bool near)
        {
            bool rage = health.CurrentHealth <= 2;
            bool melee = near && attackIndex % 2 == 0;
            bool air = !melee && attackIndex % 2 != 0;
            attackIndex++;
            visual.color = new Color(1f, 0.68f, 0.45f);
            animator.Play("Attack", 0, 0f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(warningSound);
            float windup = rage ? 0.55f : 0.85f;
            Sprite[] cast = air ? airCastFrames : groundCastFrames;
            castingEffect = WarehouseSpriteEffect.Play(cast,
                transform.position + new Vector3(facing * .72f, air ? 1.55f : .85f, 0f),
                visual, windup, facing < 0f, transform);
            yield return new WaitForSeconds(windup);
            ClearCastingEffect();
            visual.color = Color.white;
            if (melee)
            {
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(meleeSound);
                WarehouseSpriteEffect.Play(flourishFrames,
                    transform.position + new Vector3(facing * .85f, 1f, 0f),
                    visual, .26f, facing < 0f);
                Vector2 gap = player.GetComponent<Collider2D>().bounds.center - body.bounds.center;
                if (gap.x * facing >= 0 && Mathf.Abs(gap.x) < 2.1f && Mathf.Abs(gap.y) < 1.05f)
                    player.TakeDamage(1);
            }
            else
            {
                SpawnScorpion(facing, air, rage);
                if (rage && !air)
                {
                    yield return new WaitForSeconds(0.48f);
                    SpawnScorpion(facing, false, true);
                }
            }
            nextAttack = Time.time + (rage ? 1.15f : 1.8f);
            animator.Play("Idle", 0, 0f);
            attack = null;
        }

        // Summons one scorpion on the ground or in the air.
        private void SpawnScorpion(float facing, bool airborne, bool rage)
        {
            Vector3 origin = transform.position + new Vector3(facing * 0.9f, airborne ? 1.55f : 0.28f, 0);
            Instantiate(scorpionPrefab, origin, Quaternion.identity).Launch(player, facing, airborne, rage ? 5.6f : 4.2f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(airborne ? airMagicSound : scorpionSound);
        }

        // Removes the casting effect.
        private void ClearCastingEffect()
        {
            if (castingEffect) castingEffect.Stop();
            castingEffect = null;
        }

        // Raises or breaks the shield (with sound, art and objective text).
        private void SetShield(bool enabled)
        {
            health.IsInvulnerable = enabled;
            if (shieldEffect != null) StopCoroutine(shieldEffect);
            shieldEffect = null;
            if (enabled)
            {
                shield.gameObject.SetActive(true);
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shieldRestoreSound);
                if (shieldVisual && shieldFrames.Length > 0) shieldVisual.sprite = shieldFrames[0];
                hud.SetObjective("Time the crane release to break the shield");
            }
            else if (shieldVisual && shieldBreakFrames.Length > 0)
                shieldEffect = StartCoroutine(FadeShield());
            else shield.gameObject.SetActive(false);
        }

        // Plays the shield-breaking frames, then hides it.
        private IEnumerator FadeShield()
        {
            foreach (var frame in shieldBreakFrames)
            {
                shieldVisual.sprite = frame;
                yield return new WaitForSeconds(.045f);
            }
            shield.gameObject.SetActive(false);
            shieldEffect = null;
        }

        // Defeated: stop everything, play the knockout sound and hide the shield.
        private void Defeated(EnemyHealth enemy)
        {
            StopAllCoroutines();
            ClearCastingEffect();
            active = false;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(knockoutSound);
            body.enabled = false;
            shield.gameObject.SetActive(false);
            visual.color = Color.white;
        }
    }
}
