using System.Collections;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour
    {
        public EnemyHealth health;
        public SpriteRenderer spriteRenderer;
        public Collider2D body;
        public Sprite brokenSprite;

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
            StartCoroutine(BreakApart());
        }

        private IEnumerator BreakApart()
        {
            if (spriteRenderer)
            {
                if (brokenSprite) spriteRenderer.sprite = brokenSprite;
                spriteRenderer.color = Color.white;
            }

            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera) camera.Shake(0.18f, 0.22f);

            Vector3 origin = transform.position + Vector3.up * 0.55f;
            CombatJuice.Debris(origin, new Color(0.82f, 0.70f, 0.48f));
            CombatJuice.Debris(origin + Vector3.right * 0.25f, new Color(0.55f, 0.38f, 0.20f));
            CombatJuice.Hit(origin, false, new Color(0.95f, 0.85f, 0.62f), 0.85f);

            yield return new WaitForSeconds(0.22f);

            float elapsed = 0f;
            const float duration = 0.25f;
            Color startColor = spriteRenderer ? spriteRenderer.color : Color.white;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (spriteRenderer)
                {
                    Color color = startColor;
                    color.a = 1f - Mathf.Clamp01(elapsed / duration);
                    spriteRenderer.color = color;
                }
                yield return null;
            }

            if (spriteRenderer) spriteRenderer.enabled = false;
            gameObject.SetActive(false);
        }
    }
}
