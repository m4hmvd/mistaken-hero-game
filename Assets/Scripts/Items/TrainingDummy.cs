using System.Collections;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour
    {
        public EnemyHealth health;
        public SpriteRenderer spriteRenderer;
        public Collider2D body;

        private bool broken;

        private void Awake()
        {
            if (!health) health = GetComponent<EnemyHealth>();
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            if (!body) body = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            if (health) health.Died += HandleBroken;
        }

        private void OnDisable()
        {
            if (health) health.Died -= HandleBroken;
        }

        private void HandleBroken(EnemyHealth enemy)
        {
            if (broken) return;
            broken = true;

            if (body) body.enabled = false;
            StartCoroutine(FlyAway());
        }

        private IEnumerator FlyAway()
        {
            Vector3 start = transform.position;
            Vector3 end = start + new Vector3(2.5f, 1.8f, 0f);

            float duration = 0.9f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = Vector3.Lerp(start, end, t);
                transform.Rotate(0f, 0f, 420f * Time.deltaTime);
                yield return null;
            }

            if (spriteRenderer) spriteRenderer.enabled = false;
        }
    }
}
