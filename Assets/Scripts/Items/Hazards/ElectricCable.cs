using EinabMan.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Items
{
    /// <summary>
    /// Turns the cable sprite into a live hazard: sparks along the cable, an electric zap on
    /// touch, and lethal damage. Also drops a fall zone into the pit so a missed jump respawns
    /// instead of falling forever.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ElectricCable : MonoBehaviour
    {
        // Only for Level 1, and how long between zaps.
        private const string SceneName = "Level01";
        private const float HitCooldown = 0.75f;

        // What the cable keeps track of.
        private AudioSource source;
        private AudioClip zap;
        private ParticleSystem sparks;
        private SpriteRenderer cableRenderer;
        private float nextHit;

        // Runs automatically after every scene loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            EnsureInstalled();
        }

        // In Level 1, finds the cable picture and adds the shock zone and a fall zone under its pit (only once).
        public static void EnsureInstalled()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            if (FindObjectOfType<ElectricCable>()) return;

            SpriteRenderer cable = null;
            foreach (SpriteRenderer candidate in FindObjectsOfType<SpriteRenderer>())
            {
                if (!candidate.sprite || !candidate.sprite.texture) continue;
                if (!candidate.sprite.texture.name.ToLowerInvariant().Contains("cable")) continue;
                cable = candidate;
                break;
            }
            if (!cable) return;

            var hazard = new GameObject("Electric cable hazard");
            hazard.transform.position = cable.transform.position;
            var trigger = hazard.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(3.6f, 0.7f);
            var electric = hazard.AddComponent<ElectricCable>();
            electric.Initialize(cable);

            var fall = new GameObject("Cable pit fall zone");
            fall.transform.position = new Vector3(cable.transform.position.x, -6f, 0f);
            var fallTrigger = fall.AddComponent<BoxCollider2D>();
            fallTrigger.isTrigger = true;
            fallTrigger.size = new Vector2(6f, 1.5f);
            fall.AddComponent<FallZone>();
        }

        // Sets up the zap sound and the sparks.
        public void Initialize(SpriteRenderer cable)
        {
            cableRenderer = cable;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            zap = Resources.Load<AudioClip>("Level1/electric");
            SetupParticles();
        }

        // Builds the spark particle effect along the cable.
        private void SetupParticles()
        {
            var texture = Resources.Load<Texture2D>("Level1/particles");
            var material = new Material(Shader.Find("Sprites/Default"));
            material.mainTexture = texture;

            var go = new GameObject("Electric sparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            sparks = go.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = sparks.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startColor = Color.white;

            var emission = sparks.emission;
            emission.rateOverTime = 7f;

            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 0.18f, 0f);

            var sheet = sparks.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 4;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(
                1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f)));
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7f);

            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (cableRenderer)
            {
                renderer.sortingLayerID = cableRenderer.sortingLayerID;
                renderer.sortingOrder = cableRenderer.sortingOrder + 1;
            }

            sparks.Play();
        }

        // Touching the cable (or standing on it) zaps the player.
        private void OnTriggerEnter2D(Collider2D other) => Hit(other);

        private void OnTriggerStay2D(Collider2D other) => Hit(other);

        // Zap: sound, a burst of sparks, and an instant knockout.
        private void Hit(Collider2D other)
        {
            if (Time.time < nextHit) return;
            if (!other.TryGetComponent(out PlayerHealth player) || player.IsKnockedOut) return;

            nextHit = Time.time + HitCooldown;
            if (zap && source) source.PlayOneShot(zap, 0.9f);
            if (sparks) sparks.Emit(28);
            player.KnockOut();
        }
    }
}
