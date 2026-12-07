using System.Collections;
using UnityEngine;

namespace EinabMan.Core
{
    // "Juice" = the little effects that make punches feel strong: a tiny freeze-frame plus a burst of sparks.
    public static class CombatJuice
    {
        // Shared helpers created once and reused.
        private static HitStopRunner hitStop;
        private static Sprite squareSprite;
        private static Sprite starSprite;

        // Call this when a punch lands: freezes the game for a split second and spawns sparks at the hit point.
        public static void Hit(Vector2 point, bool heavy = false, Color? debris = null, float scale = 1f)
        {
            if (!hitStop)
            {
                GameObject runner = new GameObject("Combat Hit Stop");
                hitStop = runner.AddComponent<HitStopRunner>();
            }

            hitStop.Request(heavy ? 0.06f : 0.035f);
            ImpactBurst.Spawn(point, heavy, debris ?? new Color(0.78f, 0.08f, 0.14f, 1f), scale);
        }

        // Small burst of coloured bits (for example wood chips) without the freeze-frame.
        public static void Debris(Vector2 point, Color color)
        {
            ImpactBurst.Spawn(point, false, color, 0.6f);
        }

        // Makes (once) a plain 1x1 white square picture that other effects can tint any colour.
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

        // Hidden helper object that pauses time for a moment, then restores it.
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

        // One spark explosion: a spinning star in the middle plus small flying squares.
        private sealed class ImpactBurst : MonoBehaviour
        {
            // Data for one flying square.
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

            // Creates a new spark explosion at a point in the world.
            public static void Spawn(Vector2 point, bool heavy, Color debris, float sizeScale)
            {
                if (!starSprite)
                    starSprite = Resources.Load<Sprite>("Combat/Punch Impact");

                GameObject root = new GameObject("Punch Impact");
                root.transform.position = new Vector3(point.x, point.y, 0f);
                ImpactBurst burst = root.AddComponent<ImpactBurst>();
                burst.Build(heavy, debris, sizeScale);
            }

            // Builds the star and the flying squares with random directions, speeds and colours.
            private void Build(bool heavy, Color debris, float sizeScale)
            {
                scale = sizeScale;
                lifetime = heavy ? 0.32f : 0.24f;

                star = new GameObject("Star").AddComponent<SpriteRenderer>();
                star.transform.SetParent(transform, false);
                star.sprite = starSprite ? starSprite : SquareSprite();
                star.sortingLayerName = "Player";
                star.sortingOrder = 18;
                star.color = new Color(0.78f, 0.08f, 0.14f, 1f);
                star.transform.localScale = Vector3.one * 0.9f * scale;

                Color[] colors =
                {
                    new Color(0.95f, 0.22f, 0.24f, 1f),
                    new Color(0.78f, 0.08f, 0.14f, 1f),
                    new Color(0.48f, 0.02f, 0.07f, 1f),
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

            // Every frame: fade everything out, let the squares fall with gravity, then delete the effect.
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
