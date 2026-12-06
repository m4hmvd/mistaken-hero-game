using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(EnemyHealth), typeof(Animator))]
    public sealed class WarehouseBoss : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private WarehouseScorpion scorpionPrefab;
        [SerializeField] private Transform shield;
        [SerializeField] private AudioClip warningSound;
        [SerializeField] private AudioClip scorpionSound;
        [SerializeField] private AudioClip shieldBreakSound;
        [SerializeField] private AudioClip knockoutSound;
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

        public bool IsActive => active && !health.isDead;
        public bool IsShielded => IsActive && !vulnerable;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            animator = GetComponent<Animator>();
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<Collider2D>();
            health.IsInvulnerable = true;
            shield.gameObject.SetActive(false);
        }

        private void Start()
        {
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(body, collider);
        }

        private void OnEnable() { health.Died += Defeated; }
        private void OnDisable() { health.Died -= Defeated; }

        public void Activate()
        {
            active = true;
            nextAttack = Time.time + 1f;
            SetShield(true);
        }

        public void Stagger()
        {
            if (!IsShielded) return;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shieldBreakSound);
            if (attack != null) StopCoroutine(attack);
            attack = null;
            visual.color = Color.white;
            vulnerableUntil = Time.time + 3.6f;
            vulnerable = true;
            SetShield(false);
            animator.Play("Hurt", 0, 0f);
            hud.SetObjective("Shield down! Counterattack now");
        }

        private void Update()
        {
            if (!IsActive || player.IsKnockedOut) return;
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

        private IEnumerator Attack(float facing, bool near)
        {
            bool rage = health.CurrentHealth <= 2;
            bool melee = near && attackIndex % 2 == 0;
            bool air = !melee && attackIndex % 2 != 0;
            attackIndex++;
            visual.color = new Color(1f, 0.68f, 0.45f);
            animator.Play("Attack", 0, 0f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(warningSound);
            yield return new WaitForSeconds(rage ? 0.55f : 0.85f);
            visual.color = Color.white;
            if (melee)
            {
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

        private void SpawnScorpion(float facing, bool airborne, bool rage)
        {
            Vector3 origin = transform.position + new Vector3(facing * 0.9f, airborne ? 1.55f : 0.28f, 0);
            Instantiate(scorpionPrefab, origin, Quaternion.identity).Launch(player, facing, airborne, rage ? 5.6f : 4.2f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(scorpionSound);
        }

        private void SetShield(bool enabled)
        {
            health.IsInvulnerable = enabled;
            shield.gameObject.SetActive(enabled);
            if (enabled) hud.SetObjective("Time the crane release to break the shield");
        }

        private void Defeated(EnemyHealth enemy)
        {
            StopAllCoroutines();
            active = false;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(knockoutSound);
            body.enabled = false;
            shield.gameObject.SetActive(false);
            visual.color = Color.white;
        }
    }
}
