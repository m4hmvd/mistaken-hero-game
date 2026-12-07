using EinabMan.Player;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Level04
{
    [RequireComponent(typeof(SpriteRenderer))]
    // A magic scorpion summoned by Al-Aqrab: crawls along the floor or flies, hurts the player on touch, then dissolves.
    public sealed class WarehouseScorpion : MonoBehaviour
    {
        // Animation frames and sound (set in the Inspector), plus what the scorpion keeps track of.
        [SerializeField] private Sprite[] groundFrames;
        [SerializeField] private Sprite[] airFrames;
        [SerializeField] private Sprite[] dissolveFrames;
        [SerializeField] private AudioClip dissolveSound;
        private SpriteRenderer visual;
        private float animationStart;
        private PlayerHealth player;
        private float direction, speed, expires;
        private bool airborne;
        // Sends the scorpion toward the player (on the ground or in the air) for up to 4 seconds.
        public void Launch(PlayerHealth target, float facing, bool flying, float travelSpeed)
        {
            player = target;
            direction = facing;
            airborne = flying;
            speed = travelSpeed;
            expires = Time.time + 4f;
            visual = GetComponent<SpriteRenderer>();
            visual.flipX = facing < 0f;
            animationStart = Time.time;
        }

        // Plays the dissolve effect and sound, then removes the scorpion.
        private void Dissolve()
        {
            if (visual)
                WarehouseSpriteEffect.Play(dissolveFrames, transform.position, visual, .22f, visual.flipX);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(dissolveSound);
            Destroy(gameObject);
        }

        // Every frame: animate, move forward, hurt the player on contact, and wobble while crawling.
        private void Update()
        {
            if (!player || Time.time >= expires)
            {
                Dissolve();
                return;
            }
            Sprite[] frames = airborne ? airFrames : groundFrames;
            if (visual && frames != null && frames.Length > 0)
                visual.sprite = frames[(int)((Time.time - animationStart) * 12f) % frames.Length];
            transform.position += Vector3.right * (direction * speed * Time.deltaTime);
            var body = player.GetComponent<Collider2D>();
            if (!player.IsKnockedOut && body.bounds.SqrDistance(transform.position) < 0.14f)
            {
                player.TakeDamage(1);
                Dissolve();
                return;
            }
            if (!airborne)
                transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 18f) * 5f);
        }
    }
}
