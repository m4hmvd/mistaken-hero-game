using System.Collections;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    // A rooftop steam vent: hisses, puffs a little, then shoots a tall blast that hurts the player if they stand over it.
    public sealed class RooftopSteamVent : MonoBehaviour
    {
        // The hiss sound (set in the Inspector), the blast size, and what the vent keeps track of.
        [SerializeField] private AudioClip hiss;

        private const float BurstHeight = 2.25f;
        private const float BurstWidth = 0.64f;
        private readonly Vector3 nozzleOffset = new Vector3(0.02f, 0.86f);
        private ParticleSystem steam;
        private AudioSource audioSource;
        private PlayerHealth player;
        private Collider2D playerBody;

        // At start: find the player and build the steam effect, then repeat forever: wait, hiss, small puffs, big dangerous blast.
        private IEnumerator Start()
        {
            player = FindObjectOfType<PlayerHealth>();
            if (player) playerBody = player.GetComponent<Collider2D>();
            SetupSteam();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            while (true)
            {
                yield return new WaitForSeconds(2.35f);
                if (hiss && player)
                {
                    float distance = Vector2.Distance(player.transform.position, transform.position);
                    if (distance < 9f) audioSource.PlayOneShot(hiss, 0.62f * (1f - distance / 9f));
                }
                yield return EmitSteam(0.8f, false);
                yield return EmitSteam(0.85f, true);
            }
        }

        // Builds the steam particle effect (white puffs that fade out).
        private void SetupSteam()
        {
            SpriteRenderer vent = GetComponent<SpriteRenderer>();
            var plume = new GameObject("Steam plume");
            plume.transform.SetParent(transform, false);
            plume.transform.position = transform.position + nozzleOffset;
            steam = plume.AddComponent<ParticleSystem>();
            steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = steam.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;
            var emission = steam.emission;
            emission.enabled = false;
            var colors = steam.colorOverLifetime;
            colors.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.65f, 0.42f), new GradientAlphaKey(0f, 1f) });
            colors.color = new ParticleSystem.MinMaxGradient(fade);
            var renderer = plume.GetComponent<ParticleSystemRenderer>();
            if (!renderer.sharedMaterial) renderer.sharedMaterial = vent.sharedMaterial;
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = -2;
            steam.Play();
        }

        // Releases steam for a while. When dangerous, a growing column hurts the player once if it touches them.
        private IEnumerator EmitSteam(float duration, bool dangerous)
        {
            Vector3 nozzle = transform.position + nozzleOffset;
            float nextPuff = 0f;
            bool hitPlayer = false;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                if (time >= nextPuff)
                {
                    var puff = new ParticleSystem.EmitParams
                    {
                        position = nozzle + Vector3.right * Random.Range(-0.16f, 0.16f),
                        velocity = new Vector3(Random.Range(-0.25f, 0.25f), dangerous ? 4.4f : 1.65f),
                        startLifetime = dangerous ? 0.53f : 0.3f,
                        startSize = dangerous ? Random.Range(0.25f, 0.53f) : Random.Range(0.21f, 0.36f),
                        startColor = new Color(1f, 0.94f, 0.85f, 0.82f),
                        rotation = Random.Range(0f, 180f)
                    };
                    steam.Emit(puff, dangerous ? 3 : 1);
                    nextPuff = time + (dangerous ? 0.043f : 0.11f);
                }

                if (dangerous && !hitPlayer && player && !player.IsKnockedOut && playerBody)
                {
                    float height = Mathf.Min(BurstHeight, time * 4.4f);
                    Vector3 basePoint = nozzle - Vector3.up * 0.25f;
                    var column = new Bounds(basePoint + Vector3.up * (height * 0.5f),
                        new Vector3(BurstWidth, height, 2f));
                    if (height > 0f && column.Intersects(playerBody.bounds))
                    {
                        player.TakeDamage(1);
                        hitPlayer = true;
                    }
                }
                yield return null;
            }
        }
    }
}
