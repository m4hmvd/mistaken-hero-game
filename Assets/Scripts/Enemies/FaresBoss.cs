using System.Collections;
using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Enemies
{
    [DisallowMultipleComponent]
    // Fares, the Level 6 boss: throws a noodle lasso, pulls the player in, sprays hot sauce, and can only be hurt right after an attack.
    public sealed class FaresBoss : MonoBehaviour
    {
        // Animation frames, effect pictures and sounds (set in the Inspector).
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] lassoFrames;
        [SerializeField] private Sprite[] sauceFrames;
        [SerializeField] private Sprite[] defeatFrames;
        [SerializeField] private Sprite strandSprite;
        [SerializeField] private Sprite loopSprite;
        [SerializeField] private Sprite puddleSprite;
        [SerializeField] private AudioClip lassoWarning;
        [SerializeField] private AudioClip lassoSound;
        [SerializeField] private AudioClip sauceSound;

        // Fares' own parts, the player's parts and the attack timer.
        private EnemyHealth health;
        private SpriteRenderer visual;
        private Collider2D body;
        private PlayerHealth player;
        private Collider2D playerCollider;
        private Rigidbody2D playerBody;
        private Coroutine attack;
        private float nextAttack;

        // Before start: find Fares' parts. He starts protected until his first attack.
        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            visual = GetComponent<SpriteRenderer>();
            body = GetComponent<Collider2D>();
            health.IsInvulnerable = true;
            health.Died += Defeat;
        }

        // Stop listening for defeat when removed.
        private void OnDestroy()
        {
            if (health) health.Died -= Defeat;
        }

        // Starts the fight (called by the level when the player enters the arena).
        public void Begin(PlayerHealth target)
        {
            player = target;
            playerCollider = target.GetComponent<Collider2D>();
            playerBody = target.GetComponent<Rigidbody2D>();
            nextAttack = Time.time + 0.45f;
        }

        // Every frame: play the idle frames, and start an attack when the player is close and the timer allows.
        private void Update()
        {
            if (health.isDead || attack != null) return;
            visual.sprite = idleFrames[(int)(Time.time * 10f) % idleFrames.Length];
            if (!player || player.IsKnockedOut || Time.time < nextAttack) return;
            float distance = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(distance) > 7f) return;
            visual.flipX = distance < 0f;
            attack = StartCoroutine(Attack(visual.flipX ? -1f : 1f));
        }

        // One attack: warning glow, the lasso flies out and back, a caught player gets pulled and hit with sauce, then Fares is open to punches for a moment.
        private IEnumerator Attack(float direction)
        {
            visual.color = new Color(1f, 0.78f, 0.52f);
            Play(lassoWarning);
            yield return ShowFrames(lassoFrames, 0, 2, 0.32f);
            visual.color = Color.white;
            if (!player || player.IsKnockedOut)
            {
                attack = null;
                yield break;
            }

            Play(lassoSound);
            // The lasso: a stretched rope plus a loop at its tip that follows a curved path.
            Vector2 origin = (Vector2)transform.position + new Vector2(0.45f * direction, 1.2f);
            SpriteRenderer rope = strandSprite ? Effect(strandSprite, origin) : null;
            SpriteRenderer loop = loopSprite ? Effect(loopSprite, origin) : null;
            if (loop) loop.flipX = direction < 0f;
            Vector3? sauceTarget = null;
            for (float time = 0f; time < 0.46f; time += Time.deltaTime)
            {
                float progress = time / 0.46f;
                visual.sprite = lassoFrames[progress < 0.5f ? 2 : 3];
                float length = Mathf.Max(0.15f, 5.2f * Mathf.Sin(progress * Mathf.PI));
                float rise = (0.5f - progress) * 0.5f;
                Vector2 tip = origin + new Vector2(direction * length, rise);
                if (rope)
                {
                    Vector2 span = tip - origin;
                    rope.transform.SetPositionAndRotation((origin + tip) * 0.5f,
                        Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg));
                    rope.transform.localScale = new Vector3(span.magnitude / strandSprite.bounds.size.x, 1f, 1f);
                }
                if (loop) loop.transform.position = tip;
                // If the loop touches the player, pull them a little closer and remember where to spray.
                if (!sauceTarget.HasValue && TouchesPlayer(tip, 0.35f))
                {
                    Vector2 position = playerBody.position;
                    float distance = transform.position.x - position.x;
                    float pull = Mathf.Clamp(Mathf.Abs(distance) - 1.25f, 0f, 0.8f);
                    position.x += Mathf.Sign(distance) * pull;
                    playerBody.position = position;
                    sauceTarget = new Vector3(position.x, transform.position.y, transform.position.z);
                }
                yield return null;
            }
            if (rope) Destroy(rope.gameObject);
            if (loop) Destroy(loop.gameObject);

            // Sauce attack on a caught player, then the recovery frames.
            Sprite[] recoveryFrames = lassoFrames;
            if (sauceTarget.HasValue && player && !player.IsKnockedOut)
            {
                visual.flipX = sauceTarget.Value.x < transform.position.x;
                yield return ShowFrames(sauceFrames, 0, 2, 0.14f);
                if (player && !player.IsKnockedOut)
                {
                    Play(sauceSound);
                    StartCoroutine(SaucePuddle(sauceTarget.Value));
                    yield return ShowFrames(sauceFrames, 2, 4, 0.11f);
                    recoveryFrames = sauceFrames;
                }
            }

            // The window where Fares can be punched.
            health.IsInvulnerable = false;
            yield return ShowFrames(recoveryFrames, 4, recoveryFrames.Length, 0.1f);
            yield return new WaitForSeconds(1.45f - (recoveryFrames.Length - 4) * 0.1f);
            health.IsInvulnerable = true;
            attack = null;
        }

        // Shows frames from start to end, one after another.
        private IEnumerator ShowFrames(Sprite[] frames, int start, int end, float secondsPerFrame)
        {
            for (int i = start; i < end; i++)
            {
                visual.sprite = frames[i];
                yield return new WaitForSeconds(secondsPerFrame);
            }
        }

        // A hot sauce puddle that hurts the player once each time they step into it; it vanishes after 3 seconds.
        private IEnumerator SaucePuddle(Vector3 position)
        {
            SpriteRenderer puddle = Effect(puddleSprite, position);
            puddle.transform.localScale = new Vector3(1.7f, 1f, 1f);
            bool touching = false;
            for (float time = 0f; time < 3f && !health.isDead; time += Time.deltaTime)
            {
                bool overPuddle = TouchesPlayer((Vector2)position + Vector2.up * 0.08f, 0.48f);
                if (overPuddle && !touching) player.TakeDamage(1);
                touching = overPuddle;
                yield return null;
            }
            Destroy(puddle.gameObject);
        }

        // True if the player is touching a small circle around a point.
        private bool TouchesPlayer(Vector2 point, float radius)
        {
            return player && playerCollider && !player.IsKnockedOut &&
                (playerCollider.ClosestPoint(point) - point).sqrMagnitude <= radius * radius;
        }

        // Creates a simple picture in the world (rope, loop or puddle).
        private SpriteRenderer Effect(Sprite sprite, Vector3 position)
        {
            var effect = new GameObject(sprite.name);
            effect.transform.SetParent(transform.parent);
            effect.transform.position = position;
            SpriteRenderer effectRenderer = effect.AddComponent<SpriteRenderer>();
            effectRenderer.sprite = sprite;
            effectRenderer.sortingLayerID = visual.sortingLayerID;
            effectRenderer.sortingOrder = visual.sortingOrder + 1;
            return effectRenderer;
        }

        // Defeated: stop attacking, turn off his hitbox and play the defeat frames.
        private void Defeat(EnemyHealth enemy)
        {
            if (attack != null) StopCoroutine(attack);
            body.enabled = false;
            StartCoroutine(PlayDefeat());
        }

        // Plays the defeat frames once.
        private IEnumerator PlayDefeat()
        {
            foreach (Sprite frame in defeatFrames)
            {
                visual.sprite = frame;
                yield return new WaitForSeconds(0.12f);
            }
        }

        // Plays a sound effect.
        private static void Play(AudioClip clip)
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(clip);
        }
    }
}
