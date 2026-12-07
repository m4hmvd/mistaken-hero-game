using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class BouncePad : MonoBehaviour
    {
        public float bounceForce = 8f;
        public AudioClip bounceSound;
        public Transform squashTarget;
        public float squashAmount = 0.18f;

        private AudioSource audioSource;
        private float nextBounceTime;
        private Vector3 baseScale;
        private Coroutine squashRoutine;

        private void Awake()
        {
            Collider2D trigger = GetComponent<Collider2D>();
            if (trigger) trigger.isTrigger = true;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            if (!squashTarget) squashTarget = transform.parent;
            if (squashTarget) baseScale = squashTarget.localScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.time < nextBounceTime) return;

            PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
            if (!health || health.IsKnockedOut) return;

            Rigidbody2D body = health.GetComponent<Rigidbody2D>();
            if (!body) return;

            nextBounceTime = Time.time + 0.2f;
            Vector2 velocity = body.velocity;
            velocity.y = bounceForce;
            body.velocity = velocity;

            if (audioSource && bounceSound) audioSource.PlayOneShot(bounceSound);
            if (squashTarget)
            {
                if (squashRoutine != null) StopCoroutine(squashRoutine);
                squashRoutine = StartCoroutine(Squash());
            }
        }

        private System.Collections.IEnumerator Squash()
        {
            Vector3 from = baseScale;
            Vector3 to = new Vector3(baseScale.x * (1f + squashAmount), baseScale.y * (1f - squashAmount), baseScale.z);

            for (float time = 0f; time < 0.08f; time += Time.deltaTime)
            {
                squashTarget.localScale = Vector3.Lerp(from, to, time / 0.08f);
                yield return null;
            }

            for (float time = 0f; time < 0.16f; time += Time.deltaTime)
            {
                squashTarget.localScale = Vector3.Lerp(to, from, time / 0.16f);
                yield return null;
            }

            squashTarget.localScale = from;
            squashRoutine = null;
        }
    }
}
