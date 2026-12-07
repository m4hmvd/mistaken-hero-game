using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Level04
{
    // The boss-room crane: a crate swings back and forth above Al-Aqrab. Press E at the console to drop it; a hit breaks his shield.
    public sealed class WarehouseCrane : MonoBehaviour
    {
        // References, art, sounds and swing settings (set in the Inspector).
        [SerializeField] private WarehouseBoss boss;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private Transform cargo;
        [SerializeField] private Transform trolley;
        [SerializeField] private Transform hook;
        [SerializeField] private Transform sling;
        private Vector3 trolleyOffset, hookOffset, slingOffset;
        [SerializeField] private Sprite[] crateBreakFrames;
        [SerializeField] private Transform releaseConsole;
        [SerializeField] private TextMesh status;
        [SerializeField] private Sprite buttonReady;
        [SerializeField] private Sprite buttonPressed;
        [SerializeField] private LineRenderer cable;
        [SerializeField] private float travel = 4.5f;
        [SerializeField] private float period = 4.8f;
        [SerializeField] private AudioClip releaseSound;
        [SerializeField] private AudioClip impactSound;
        [SerializeField] private AudioClip reloadSound;
        // What the crane keeps track of.
        private Vector3 origin;
        private bool busy;
        private float phase;

        // At start: remember where the crate and its hardware hang.
        private void Start()
        {
            origin = cargo.position;
            trolleyOffset = trolley.position - origin;
            hookOffset = hook.position - origin;
            slingOffset = sling.position - origin;
            cable.enabled = false;
            SyncHardware(origin);
        }

        // Moves the trolley, hook and sling together with the crate.
        private void SyncHardware(Vector3 anchor)
        {
            trolley.position = anchor + trolleyOffset;
            hook.position = anchor + hookOffset;
            sling.position = anchor + slingOffset;
        }

        // Called every frame by the level: swing the crate and offer "Release cargo" at the console while his shield is up.
        public void Tick(bool interact)
        {
            if (!boss.IsActive) return;
            if (!busy)
            {
                phase += Time.deltaTime * Mathf.PI * 2f / period;
                cargo.position = origin + Vector3.right * (Mathf.Sin(phase) * travel);
                SyncHardware(cargo.position);
                status.text = boss.IsShielded ? "RELEASE [E]" : "SHIELD DOWN";
            }
            bool near = Vector2.Distance(player.transform.position, releaseConsole.position) < 1.65f;
            if (near && !busy && boss.IsShielded)
            {
                hud.ShowInteraction("E - Release cargo");
                if (interact) StartCoroutine(Release());
            }
            else hud.HideInteraction();
        }

        // Both warehouse cargo encounters use the same original break sequence.
        internal IEnumerator PlayCrateBreak(SpriteRenderer visual)
        {
            if (!visual || crateBreakFrames == null || crateBreakFrames.Length == 0)
            {
                yield return new WaitForSeconds(.2f);
                yield break;
            }
            foreach (var frame in crateBreakFrames)
            {
                if (frame) visual.sprite = frame;
                yield return new WaitForSeconds(.065f);
            }
        }

        // Drops the crate on the boss. A close hit staggers him; then the crate breaks, reloads and swings again.
        private IEnumerator Release()
        {
            busy = true;
            releaseConsole.GetComponent<SpriteRenderer>().sprite = buttonPressed;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(releaseSound);
            sling.gameObject.SetActive(false);
            status.text = "RELEASED";
            Vector3 start = cargo.position;
            Vector3 landing = new Vector3(start.x, boss.transform.position.y + 1.15f, start.z);
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                cargo.position = Vector3.Lerp(start, landing, t / 0.45f);
                yield return null;
            }
            cargo.position = landing;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(impactSound);
            if (boss.IsShielded && Mathf.Abs(start.x - boss.transform.position.x) < 0.95f)
            {
                boss.Stagger();
                status.text = "SHIELD DOWN";
            }
            else status.text = "MISSED - RELOADING";
            var cargoVisual = cargo.GetComponent<SpriteRenderer>();
            Sprite original = cargoVisual.sprite;
            yield return PlayCrateBreak(cargoVisual);
            cargo.gameObject.SetActive(false);
            cargoVisual.sprite = original;
            if (boss.IsActive && AudioManager.Instance) AudioManager.Instance.PlaySFX(reloadSound);
            yield return new WaitForSeconds(1.0f);
            cargo.position = origin;
            SyncHardware(origin);
            sling.gameObject.SetActive(true);
            cargo.gameObject.SetActive(true);
            status.text = "RELEASE [E]";
            releaseConsole.GetComponent<SpriteRenderer>().sprite = buttonReady;
            busy = false;
        }
    }
}
