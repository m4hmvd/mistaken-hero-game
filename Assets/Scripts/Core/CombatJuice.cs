using System.Collections;
using UnityEngine;

namespace EinabMan.Core
{
    public static class CombatJuice
    {
        private static HitStopRunner hitStop;
        private static Sprite squareSprite;
        private static Sprite starSprite;

        public static void Hit(Vector2 point, bool heavy = false, Color? debris = null, float scale = 1f)
        {
            CameraFollow camera = Object.FindObjectOfType<CameraFollow>();
            if (camera)
                camera.Shake((heavy ? 0.16f : 0.08f) * scale, heavy ? 0.2f : 0.12f);

            if (!hitStop)
            {
                GameObject runner = new GameObject("Combat Hit Stop");
                hitStop = runner.AddComponent<HitStopRunner>();
            }

            hitStop.Request(heavy ? 0.06f : 0.035f);
            ImpactBurst.Spawn(point, heavy, debris ?? new Color(1f, 0.84f, 0.35f, 1f), scale);
        }

        public static void Debris(Vector2 point, Color color)
        {
            ImpactBurst.Spawn(point, false, color, 0.6f);
        }

        public static Sprite SquareSprite()
        {
            if (squareSprite) return squareSprite;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            squareSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            return squareSprite;
        }

        private sealed class HitStopRunner : MonoBehaviour
        {
            private bool running;

            public void Request(float duration)
            {
                if (running || Time.timeScale <= 0.01f) return;
                StartCoroutine(Run(duration));
            }

            private IEnumerator Run(float duration)
            {
                running = true;
                float previous = Time.timeScale;
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(duration);
                Time.timeScale = previous;
                running = false;
            }
        }

        private sealed class ImpactBurst : MonoBehaviour
        {
            private sealed class Particle
            {
                public Transform transform;
                public Vector2 velocity;
                public float size;
            }

            private SpriteRenderer star;
            private Particle[] particles;
            private float elapsed;
            private float lifetime;
            private float scale;

            public static void Spawn(Vector2 point, bool heavy, Color debris, float sizeScale)
            {
                if (!starSprite)
                    starSprite = Resources.Load<Sprite>("Combat/Punch Impact");

                GameObject root = new GameObject("Punch Impact");
                root.transform.position = new Vector3(point.x, point.y, 0f);
                ImpactBurst burst = root.AddComponent<ImpactBurst>();
                burst.Build(heavy, debris, sizeScale);
            }

            private void Build(bool heavy, Color debris, float sizeScale)
            {
                scale = sizeScale;
                lifetime = heavy ? 0.32f : 0.24f;

                star = new GameObject("Star").AddComponent<SpriteRenderer>();
                star.transform.SetParent(transform, false);
                star.sprite = starSprite ? starSprite : SquareSprite();
                star.sortingLayerName = "Player";
                star.sortingOrder = 18;
                star.color = Color.white;
                star.transform.localScale = Vector3.one * 0.9f * scale;

                Color[] colors =
                {
                    new Color(1f, 0.95f, 0.7f, 1f),
                    new Color(1f, 0.84f, 0.35f, 1f),
                    new Color(1f, 0.47f, 0.18f, 1f),
                    debris
                };

                int count = heavy ? 10 : 7;
                particles = new Particle[count];
                for (int i = 0; i < count; i++)
                {
                    GameObject particle = new GameObject("Spark");
                    particle.transform.SetParent(transform, false);
                    SpriteRenderer renderer = particle.AddComponent<SpriteRenderer>();
                    renderer.sprite = SquareSprite();
                    renderer.sortingLayerName = "Player";
                    renderer.sortingOrder = 19;
                    renderer.color = colors[Random.Range(0, colors.Length)];

                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float speed = Random.Range(1.4f, 4.2f) * scale;
                    float size = Random.Range(0.05f, 0.11f) * scale;
                    particle.transform.localScale = Vector3.one * size;
                    particle.transform.localPosition = Random.insideUnitCircle * 0.08f;
                    particles[i] = new Particle
                    {
                        transform = particle.transform,
                        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed + Vector2.up * 0.9f,
                        size = size
                    };
                }
            }

            private void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / lifetime);

                if (star)
                {
                    Color color = star.color;
                    color.a = 1f - t;
                    star.color = color;
                    star.transform.localScale = Vector3.one * (0.9f - 0.6f * t) * scale;
                    star.transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                }

                if (particles != null)
                {
                    foreach (Particle particle in particles)
                    {
                        if (!particle.transform) continue;
                        particle.velocity.y -= 8f * Time.deltaTime;
                        particle.transform.localPosition += (Vector3)(particle.velocity * Time.deltaTime);
                        SpriteRenderer renderer = particle.transform.GetComponent<SpriteRenderer>();
                        if (renderer)
                        {
                            Color color = renderer.color;
                            color.a = 1f - t;
                            renderer.color = color;
                        }
                        particle.transform.localScale = Vector3.one * particle.size * (1f - t * 0.5f);
                    }
                }

                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
