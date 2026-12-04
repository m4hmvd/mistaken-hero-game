using System.Collections;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class TamerBoss : MonoBehaviour
    {
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] knockoutFrames;
        [SerializeField] private Sprite smashPose;
        [SerializeField] private Sprite spinPose;
        [SerializeField] private Sprite shockwaveSprite;
        [SerializeField] private Sprite spinArc;
        [SerializeField] private AudioClip smashSound;
        [SerializeField] private AudioClip spinSound;
        [SerializeField] private AudioClip warningSound;

        private const float Windup = 0.8f;
        private const float Recovery = 1.3f;
        private const float AttackRange = 6f;
        private const float SpinRange = 2.35f;
        private const float WaveSpeed = 9f;
        private SpriteRenderer visual;
        private BoxCollider2D body;
        private EnemyHealth health;
        private PlayerHealth player;
        private Collider2D playerBody;
        private AudioSource audioSource;
        private Coroutine attack;
        private float nextAttack;
        private bool spinNext;

        private void Awake()
        {
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<BoxCollider2D>();
            health = GetComponent<EnemyHealth>();
            health.IsInvulnerable = true;
            body.enabled = false;
        }

        public void Begin(PlayerHealth target, AudioSource sound)
        {
            player = target;
            playerBody = target.GetComponent<Collider2D>();
            audioSource = sound;
            body.enabled = true;
            nextAttack = Time.time + 0.6f;
            health.Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (health) health.Damaged -= OnDamaged;
        }

        private void Update()
        {
            if (health.isDead || attack != null || health.IsRecoveringFromHit) return;

            if (idleFrames.Length > 0)
                visual.sprite = idleFrames[(int)(Time.time * 8f) % idleFrames.Length];

            if (!player || player.IsKnockedOut) return;
            float gap = player.transform.position.x - transform.position.x;
            visual.flipX = gap < 0f;
            if (Mathf.Abs(gap) > AttackRange || Time.time < nextAttack) return;

            bool spin = spinNext && Mathf.Abs(gap) <= SpinRange + 0.65f;
            spinNext = !spinNext;
            attack = StartCoroutine(Attack(spin, gap < 0f ? -1f : 1f));
        }

        private IEnumerator Attack(bool spin, float direction)
        {
            bool doubleSmash = !spin && health.CurrentHealth * 2 <= health.maxHealth;
            Play(warningSound);
            if (attackFrames.Length > 2) visual.sprite = attackFrames[spin ? 2 : 1];
            visual.color = spin ? new Color(0.83f, 0.65f, 1f) : new Color(1f, 0.72f, 0.6f);
            SpriteRenderer spinWarning = null;
            if (spin && spinArc)
            {
                spinWarning = CreateEffect(spinArc, transform.position, false);
                spinWarning.color = new Color(0.84f, 0.62f, 1f, 0.28f);
                Destroy(spinWarning.gameObject, Windup);
            }

            if (doubleSmash)
            {
                yield return new WaitForSeconds(0.45f);
                Play(warningSound);
                visual.color = new Color(1f, 0.49f, 0.46f);
                yield return new WaitForSeconds(0.6f);
            }
            else yield return new WaitForSeconds(Windup);

            visual.color = Color.white;

            visual.sprite = spin ? spinPose : smashPose;
            Play(spin ? spinSound : smashSound);
            if (spin) StartCoroutine(Spin());
            else StartCoroutine(Shockwave(direction));

            if (doubleSmash)
            {
                yield return new WaitForSeconds(0.18f);
                if (attackFrames.Length > 1) visual.sprite = attackFrames[1];
                visual.color = new Color(1f, 0.49f, 0.46f);
                yield return new WaitForSeconds(0.42f);
                visual.color = Color.white;
                visual.sprite = smashPose;
                Play(smashSound);
                StartCoroutine(Shockwave(direction));
            }

            yield return new WaitForSeconds(0.22f);
            if (attackFrames.Length > 3) visual.sprite = attackFrames[3];
            health.IsInvulnerable = false;
            yield return new WaitForSeconds(Recovery);
            health.IsInvulnerable = true;
            attack = null;
        }

        private IEnumerator Spin()
        {
            SpriteRenderer arc = CreateEffect(spinArc, transform.position, false);
            if (playerBody)
            {
                Vector2 centre = (Vector2)transform.position + Vector2.up;
                if (Vector2.Distance(playerBody.ClosestPoint(centre), centre) <= SpinRange)
                    player.TakeDamage(1);
            }
            yield return new WaitForSeconds(0.25f);
            Destroy(arc.gameObject);
        }

        private IEnumerator Shockwave(float direction)
        {
            Vector3 origin = transform.position + Vector3.right * direction * 0.65f;
            SpriteRenderer wave = CreateEffect(shockwaveSprite, origin, direction < 0f);
            bool hit = false;
            float elapsed = 0f;
            while (elapsed < 1.15f && !health.isDead)
            {
                Vector3 position = wave.transform.position;
                float step = direction * WaveSpeed * Time.deltaTime;
                if (!hit && player && !player.IsKnockedOut && playerBody)
                {
                    Bounds playerBounds = playerBody.bounds;
                    float left = Mathf.Min(position.x, position.x + step) - 0.55f;
                    float right = Mathf.Max(position.x, position.x + step) + 0.55f;
                    if (playerBounds.min.x <= right && playerBounds.max.x >= left &&
                        playerBounds.min.y < origin.y + 0.5f && playerBounds.max.y > origin.y)
                    {
                        hit = true;
                        player.TakeDamage(1);
                    }
                }
                wave.transform.position += Vector3.right * step;
                elapsed += Time.deltaTime;
                yield return null;
            }
            Destroy(wave.gameObject);
        }

        private SpriteRenderer CreateEffect(Sprite sprite, Vector3 position, bool flip)
        {
            var effect = new GameObject(sprite.name);
            effect.transform.position = position;
            var renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.flipX = flip;
            renderer.sortingLayerID = visual.sortingLayerID;
            renderer.sortingOrder = visual.sortingOrder + 1;
            return renderer;
        }

        private void OnDamaged(EnemyHealth enemy)
        {
            if (enemy.isDead)
            {
                if (attack != null) StopCoroutine(attack);
                attack = null;
                body.enabled = false;
                StartCoroutine(PlayKnockout());
                return;
            }

            if (knockoutFrames.Length > 0) visual.sprite = knockoutFrames[0];
        }

        private IEnumerator PlayKnockout()
        {
            foreach (Sprite frame in knockoutFrames)
            {
                visual.sprite = frame;
                yield return new WaitForSeconds(0.1f);
            }
        }

        private void Play(AudioClip clip)
        {
            if (audioSource && clip) audioSource.PlayOneShot(clip);
        }
    }
}
