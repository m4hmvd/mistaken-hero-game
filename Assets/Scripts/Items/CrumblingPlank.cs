using System.Collections;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public sealed class CrumblingPlank : MonoBehaviour
    {
        private BoxCollider2D platform;
        private SpriteRenderer plank;
        private bool crumbling;

        private void Awake()
        {
            platform = GetComponent<BoxCollider2D>();
            plank = GetComponent<SpriteRenderer>();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (crumbling || !collision.gameObject.TryGetComponent<PlayerHealth>(out _) ||
                collision.collider.bounds.min.y < platform.bounds.max.y - 0.25f) return;
            StartCoroutine(Crumble());
        }

        private IEnumerator Crumble()
        {
            crumbling = true;
            Vector3 start = transform.localPosition;
            Color originalColor = plank.color;
            for (float time = 0f; time < 0.65f; time += Time.deltaTime)
            {
                plank.color = Color.Lerp(originalColor, new Color(1f, 0.53f, 0.33f), time / 0.65f);
                transform.localPosition = start + Vector3.right * (Mathf.Sin(time * 95f) * 0.028f);
                yield return null;
            }

            Bounds clearance = platform.bounds;
            platform.enabled = false;
            for (float time = 0f; time < 0.32f; time += Time.deltaTime)
            {
                transform.localPosition = start + Vector3.down * (16f * time * time);
                var color = plank.color;
                color.a = 1f - time / 0.32f;
                plank.color = color;
                yield return null;
            }
            plank.enabled = false;
            transform.localPosition = start;
            plank.color = originalColor;
            yield return new WaitForSeconds(2.2f);
            yield return new WaitUntil(() => !Physics2D.OverlapBox(clearance.center, clearance.size, 0f));
            plank.enabled = true;
            platform.enabled = true;
            crumbling = false;
        }
    }
}
