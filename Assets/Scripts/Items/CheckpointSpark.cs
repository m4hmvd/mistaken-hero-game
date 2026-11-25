using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class CheckpointSpark : MonoBehaviour
    {
        private Vector2 velocity;
        private float life;
        private float maxLife;
        private Color color;
        private SpriteRenderer spriteRenderer;

        public void Init(Vector2 startVelocity, float duration, Color startColor)
        {
            velocity = startVelocity;
            life = duration;
            maxLife = Mathf.Max(0.01f, duration);
            color = startColor;
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            velocity.y -= 5.5f * Time.deltaTime;
            transform.position += (Vector3)(velocity * Time.deltaTime);

            if (!spriteRenderer) return;
            Color faded = color;
            faded.a = Mathf.Clamp01(life / maxLife);
            spriteRenderer.color = faded;
        }
    }
}
