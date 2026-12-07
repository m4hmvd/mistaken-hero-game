using System.Collections;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // Checkpoint feedback: the first time the player touches it, it lights up, glows and throws sparks.
    public sealed class CheckpointEffect : MonoBehaviour
    {
        // Settings you can change in the Inspector.
        public Sprite sparkSprite;
        public AudioClip sound;
        public int sparkCount = 14;
        public Color sparkColor = new Color(1f, 0.82f, 0.24f, 1f);

        [SerializeField] private Animator beaconAnimator;

        // Animation setting name and what the effect keeps track of.
        private static readonly int LightUp = Animator.StringToHash("LightUp");

        private SpriteRenderer source;
        private SpriteRenderer glow;
        private bool playing;
        private bool used;

        // Before start: if there is no beacon animation, make a glowing copy of the picture to pulse instead.
        private void Awake()
        {
            source = GetComponent<SpriteRenderer>();
            if (!source || !source.sprite || beaconAnimator) return;

            GameObject glowObject = new GameObject("Checkpoint Glow");
            glowObject.transform.SetParent(transform, false);
            glowObject.transform.localPosition = Vector3.zero;
            glowObject.transform.localScale = Vector3.one * 1.12f;

            glow = glowObject.AddComponent<SpriteRenderer>();
            glow.sprite = source.sprite;
            glow.sortingLayerName = source.sortingLayerName;
            glow.sortingOrder = source.sortingOrder + 1;
            glow.color = new Color(sparkColor.r, sparkColor.g, sparkColor.b, 0.22f);
            glowObject.SetActive(false);
        }

        // Player touched the checkpoint (first time only): play the effect.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used || playing || !other.CompareTag("Player")) return;
            used = true;
            StartCoroutine(Play());
        }

        // Plays the sound, lights the beacon, throws sparks and pulses the glow.
        private IEnumerator Play()
        {
            playing = true;

            if (sound && AudioManager.Instance)
                AudioManager.Instance.PlaySFX(sound);

            if (beaconAnimator) beaconAnimator.SetTrigger(LightUp);
            if (glow) glow.gameObject.SetActive(true);

            for (int i = 0; i < sparkCount; i++)
                SpawnSpark();

            if (glow)
            {
                const float duration = 0.55f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float pulse = Mathf.Sin(t * Mathf.PI);

                    glow.transform.localScale = Vector3.one * (1.08f + pulse * 0.34f);
                    glow.color = new Color(sparkColor.r, sparkColor.g, sparkColor.b, 0.22f + pulse * 0.5f);
                    yield return null;
                }

                glow.transform.localScale = Vector3.one * 1.12f;
                glow.color = new Color(sparkColor.r, sparkColor.g, sparkColor.b, 0.34f);
            }
            else
            {
                yield return new WaitForSeconds(0.4f);
            }

            playing = false;
        }

        // Creates one spark that flies out and fades.
        private void SpawnSpark()
        {
            GameObject spark = new GameObject("Checkpoint Spark");
            spark.transform.position = transform.position + Vector3.up * 0.55f +
                                       (Vector3)(Random.insideUnitCircle * 0.22f);
            spark.transform.localScale = Vector3.one * Random.Range(0.08f, 0.15f);

            SpriteRenderer renderer = spark.AddComponent<SpriteRenderer>();
            renderer.sprite = sparkSprite ? sparkSprite : source ? source.sprite : null;
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = 6;
            renderer.color = sparkColor;

            CheckpointSpark motion = spark.AddComponent<CheckpointSpark>();
            Vector2 direction = Random.insideUnitCircle.normalized;
            Vector2 velocity = direction * Random.Range(1.8f, 3.8f) + Vector2.up * Random.Range(1.5f, 3.2f);
            motion.Init(velocity, Random.Range(0.55f, 0.9f), sparkColor);
        }
    }
}
