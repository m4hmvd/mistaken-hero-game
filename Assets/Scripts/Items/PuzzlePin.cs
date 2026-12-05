using System;
using System.Collections;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class PuzzlePin : MonoBehaviour
    {
        public EnemyHealth health;
        public SpriteRenderer sprite;
        public Collider2D hitbox;
        public AudioClip hitClip;

        public event Action Hit;

        private bool triggered;

        private void Awake()
        {
            if (!health) health = GetComponent<EnemyHealth>();
            if (!sprite) sprite = GetComponent<SpriteRenderer>();
            if (!hitbox) hitbox = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            if (health) health.Died += HandleHit;
        }

        private void OnDisable()
        {
            if (health) health.Died -= HandleHit;
        }

        private void HandleHit(EnemyHealth enemy)
        {
            if (triggered) return;
            triggered = true;
            if (hitbox) hitbox.enabled = false;
            if (hitClip && EinabMan.Core.AudioManager.Instance)
                EinabMan.Core.AudioManager.Instance.PlaySFX(hitClip);
            Hit?.Invoke();
            StartCoroutine(Pop());
        }

        private IEnumerator Pop()
        {
            Vector3 start = transform.position;
            Vector3 end = start + new Vector3(0.6f, 1.1f, 0f);
            float elapsed = 0f;
            float duration = 0.45f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = Vector3.Lerp(start, end, t);
                transform.Rotate(0f, 0f, 540f * Time.deltaTime);
                if (sprite)
                {
                    Color color = sprite.color;
                    color.a = 1f - t;
                    sprite.color = color;
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
