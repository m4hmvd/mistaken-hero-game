using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Enemies
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer), typeof(BoxCollider2D))]
    // Tamer, the final boss: a purple barrier protects him except right after an attack. Attacks: ground slam shockwave, close-range spin, and (at half health) a charge.
    public sealed class TamerBoss : MonoBehaviour
    {
        // Animation frames, effect pictures and sounds (set in the Inspector).
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField] private Sprite[] chargeFrames;
        [SerializeField] private Sprite[] knockoutFrames;
        [SerializeField] private Sprite smashPose;
        [SerializeField] private Sprite spinPose;
        [SerializeField] private Sprite shockwaveSprite;
        [SerializeField] private Sprite spinArc;
        [SerializeField] private AudioClip smashSound;
        [SerializeField] private AudioClip spinSound;
        [SerializeField] private AudioClip warningSound;

        // Fixed timings, ranges and speeds for his attacks.
        private const float Windup = 0.8f;
        private const float Recovery = 1.3f;
        private const float AttackRange = 6f;
        private const float SpinRange = 2.35f;
        private const float WaveSpeed = 9f;
        private const float SecondSlamDelay = 2f;
        private const float ChargeDistance = 4.6f;
        private const float ChargeSpeed = 10f;
        private static readonly Color BarrierTint = new Color(0.88f, 0.58f, 1f, 0.72f);
        private readonly RaycastHit2D[] chargeHits = new RaycastHit2D[12];
        private readonly ContactFilter2D chargeFilter = new ContactFilter2D { useTriggers = false };
        // Tamer's own parts, the player's parts and what the script keeps track of.
        private SpriteRenderer visual;
        private BoxCollider2D body;
        private EnemyHealth health;
        private PlayerHealth player;
        private Collider2D playerBody;
        private AudioSource audioSource;
        private Coroutine attack;
        private float nextAttack;
        private bool spinNext;
        private bool chargeNext = true;
        private SpriteRenderer barrier;
        private float nextBarrierFeedback;
        private bool eggplantStuck;

        // Before start: he is protected and has no hitbox until the fight begins.
        private void Awake()
        {
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<BoxCollider2D>();
            health = GetComponent<EnemyHealth>();
            health.IsInvulnerable = true;
            body.enabled = false;
        }

        // Starts the fight: turn on his hitbox, create the barrier and listen for hits.
        public void Begin(PlayerHealth target, AudioSource sound)
        {
            player = target;
            playerBody = target.GetComponent<Collider2D>();
            audioSource = sound;
            body.enabled = true;
            nextAttack = Time.time + 0.6f;
            if (spinArc)
            {
                barrier = CreateEffect(spinArc, body.bounds.center, false);
                barrier.name = "Tamer Barrier";
                barrier.transform.SetParent(transform, true);
                barrier.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                barrier.transform.localScale = new Vector3(0.98f, 1.4f, 1f);
                barrier.color = BarrierTint;
            }
            health.Damaged += OnDamaged;
            health.DamageBlocked += OnDamageBlocked;
        }

        // Stop listening for hits when removed.
        private void OnDestroy()
        {
            if (!health) return;
            health.Damaged -= OnDamaged;
            health.DamageBlocked -= OnDamageBlocked;
        }

        // Every frame: idle animation, face the player, and pick the next attack when ready.
        private void Update()
        {
            if (health.isDead || attack != null || health.IsRecoveringFromHit) return;

            if (idleFrames.Length > 0)
                visual.sprite = idleFrames[(int)(Time.time * 8f) % idleFrames.Length];

            if (!player || player.IsKnockedOut) return;
            float gap = player.transform.position.x - transform.position.x;
            float direction = gap < 0f ? -1f : 1f;
            visual.flipX = direction < 0f;
            if (Time.time < nextAttack) return;

            // Second half of the fight (half health or less): charges are mixed in.
            bool phaseTwo = health.CurrentHealth * 2 <= health.maxHealth;
            if (phaseTwo && (chargeNext || Mathf.Abs(gap) > AttackRange))
            {
                chargeNext = false;
                attack = StartCoroutine(Charge(direction));
                return;
            }

            // Otherwise alternate between slam and spin (spin only when the player is close).
            if (Mathf.Abs(gap) > AttackRange) return;
            chargeNext = true;
            bool spin = spinNext && Mathf.Abs(gap) <= SpinRange + 0.65f;
            spinNext = !spinNext;
            attack = StartCoroutine(Attack(spin, direction, phaseTwo));
        }

        // One attack: a warning colour, a wait, then the slam or spin. In phase two the slam happens twice.
        private IEnumerator Attack(bool spin, float direction, bool phaseTwo)
        {
            Play(warningSound);
            if (attackFrames.Length > 2) visual.sprite = attackFrames[spin ? 2 : 1];
            visual.color = spin ? new Color(0.83f, 0.65f, 1f) : new Color(1f, 0.72f, 0.6f);
            if (spin && spinArc)
            {
                SpriteRenderer spinWarning = CreateEffect(spinArc, transform.position, false);
                spinWarning.color = new Color(0.84f, 0.62f, 1f, 0.28f);
                Destroy(spinWarning.gameObject, Windup);
            }

            yield return new WaitForSeconds(Windup);

            visual.color = Color.white;
            if (spin)
            {
                visual.sprite = spinPose;
                Play(spinSound);
                StartCoroutine(Spin());
            }
            else
            {
                Slam(direction);
                if (phaseTwo)
                {
                    yield return new WaitForSeconds(SecondSlamDelay - Windup);
                    direction = player.transform.position.x < transform.position.x ? -1f : 1f;
                    visual.flipX = direction < 0f;
                    if (attackFrames.Length > 1) visual.sprite = attackFrames[1];
                    visual.color = new Color(1f, 0.55f, 0.48f);
                    Play(warningSound);
                    yield return new WaitForSeconds(Windup);
                    Slam(direction);
                }
            }

            yield return new WaitForSeconds(0.25f);
            yield return Recover();
        }

        // Slam: smash pose, sound, and a shockwave that travels along the floor.
        private void Slam(float direction)
        {
            visual.color = Color.white;
            visual.sprite = smashPose;
            Play(smashSound);
            StartCoroutine(Shockwave(direction));
        }

        // Charge: kicks up dust as a warning, then rushes forward; stops at walls and hurts the player on contact.
        private IEnumerator Charge(float direction)
        {
            if (attackFrames.Length > 4) visual.sprite = attackFrames[4];
            visual.color = new Color(1f, 0.76f, 0.4f);
            Play(warningSound);
            var dust = new Color(1f, 0.77f, 0.48f);
            for (int i = 1; i <= 4; i++)
            {
                CombatJuice.Debris((Vector2)transform.position + new Vector2(direction * i, 0.15f), dust);
                yield return new WaitForSeconds(Windup / 4f);
            }

            visual.color = Color.white;
            if (attackFrames.Length > 5) visual.sprite = attackFrames[5];
            Play(spinSound);
            Bounds bounds = body.bounds;
            Vector2 offset = bounds.center - transform.position;
            Vector2 size = bounds.size;
            size.y -= 0.16f;
            Vector2 heading = Vector2.right * direction;
            float remaining = ChargeDistance;
            while (remaining > 0.001f && player && !player.IsKnockedOut)
            {
                if (chargeFrames.Length > 0)
                {
                    int frame = (int)((ChargeDistance - remaining) / ChargeDistance * chargeFrames.Length);
                    visual.sprite = chargeFrames[Mathf.Min(frame, chargeFrames.Length - 1)];
                }

                float step = Mathf.Min(remaining, ChargeSpeed * Time.deltaTime);
                if (step > 0f)
                {
                    bool blocked = false;
                    bool hitPlayer = false;
                    Vector2 centre = (Vector2)transform.position + offset;
                    int count = Physics2D.BoxCast(centre, size, 0f, heading, chargeFilter, chargeHits, step);
                    for (int i = 0; i < count; i++)
                    {
                        RaycastHit2D hit = chargeHits[i];
                        if (hit.collider == body || hit.distance > step) continue;
                        step = hit.distance;
                        blocked = true;
                        hitPlayer = hit.collider == playerBody;
                    }

                    transform.position += (Vector3)(heading * (blocked ? Mathf.Max(0f, step - 0.02f) : step));
                    if (hitPlayer) player.TakeDamage(1);
                    if (blocked) break;
                    remaining -= step;
                }
                yield return null;
            }

            // After the charge his eggplant is stuck in the floor, then he recovers.
            eggplantStuck = true;
            CombatJuice.Debris((Vector2)transform.position + new Vector2(direction * 0.64f, 0.12f), dust);
            Play(smashSound);
            yield return Recover();
        }

        // Recovery: the barrier drops so he can be punched, then comes back up.
        private IEnumerator Recover()
        {
            if (attackFrames.Length > 3) visual.sprite = attackFrames[3];
            SetBarrier(false);
            yield return new WaitForSeconds(Recovery);
            eggplantStuck = false;
            SetBarrier(true);
            attack = null;
        }

        // Raises or drops the barrier (dropping it plays a breaking effect).
        private void SetBarrier(bool raised)
        {
            health.IsInvulnerable = raised;
            if (!barrier) return;

            barrier.enabled = raised;
            if (!raised)
            {
                Vector2 centre = barrier.transform.position;
                CombatJuice.Debris(centre + Vector2.left * 0.75f, BarrierTint);
                CombatJuice.Debris(centre + Vector2.right * 0.75f, BarrierTint);
                StartCoroutine(BreakBarrier(centre));
            }
        }

        // The barrier breaking: grows and fades out.
        private IEnumerator BreakBarrier(Vector2 centre)
        {
            SpriteRenderer flash = CreateEffect(spinArc, centre, false);
            flash.name = "Tamer Barrier Break";
            flash.transform.SetParent(transform, true);
            flash.transform.rotation = barrier.transform.rotation;
            Vector3 initialScale = barrier.transform.localScale;
            const float duration = 0.24f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float progress = time / duration;
                flash.transform.localScale = initialScale * (1f + progress * 0.4f);
                Color tint = BarrierTint;
                tint.a = 0.9f * (1f - progress);
                flash.color = tint;
                yield return null;
            }

            Destroy(flash.gameObject);
        }

        // Punching the raised barrier gives sparks and a dull sound so the player knows it is blocked.
        private void OnDamageBlocked()
        {
            if (!barrier || !barrier.enabled || !player || Time.time < nextBarrierFeedback) return;
            nextBarrierFeedback = Time.time + 0.12f;
            float side = Mathf.Sign(player.transform.position.x - transform.position.x);
            CombatJuice.Debris((Vector2)barrier.transform.position + Vector2.right * side * 0.8f, BarrierTint);
            if (audioSource && smashSound) audioSource.PlayOneShot(smashSound, 0.35f);
        }

        // Spin: a circle around him that hurts the player if they are too close.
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

        // Shockwave: slides along the floor and hurts the player once if it passes through them.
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

        // Creates a simple picture in the world for an effect.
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

        // When hit: show a hurt frame; if beaten, stop everything and play the knockout frames.
        private void OnDamaged(EnemyHealth enemy)
        {
            if (enemy.isDead)
            {
                if (attack != null) StopCoroutine(attack);
                attack = null;
                if (barrier) barrier.enabled = false;
                body.enabled = false;
                StartCoroutine(PlayKnockout());
                return;
            }

            if (!eggplantStuck && knockoutFrames.Length > 0) visual.sprite = knockoutFrames[0];
        }

        // Plays the knockout frames once.
        private IEnumerator PlayKnockout()
        {
            foreach (Sprite frame in knockoutFrames)
            {
                visual.sprite = frame;
                yield return new WaitForSeconds(0.1f);
            }
        }

        // Plays a sound effect on Tamer's speaker.
        private void Play(AudioClip clip)
        {
            if (audioSource && clip) audioSource.PlayOneShot(clip);
        }
    }
}
