using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Level04
{
    public sealed class WarehouseCrane : MonoBehaviour
    {
        [SerializeField] private WarehouseBoss boss;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private Transform cargo;
        [SerializeField] private Transform releaseConsole;
        [SerializeField] private TextMesh status;
        [SerializeField] private LineRenderer cable;
        [SerializeField] private float travel = 4.5f;
        [SerializeField] private float period = 4.8f;
        [SerializeField] private AudioClip releaseSound;
        [SerializeField] private AudioClip impactSound;
        private Vector3 origin;
        private bool busy;
        private float phase;

        private void Start() { origin = cargo.position; }

        public void Tick(bool interact)
        {
            if (!boss.IsActive) return;
            if (!busy)
            {
                phase += Time.deltaTime * Mathf.PI * 2f / period;
                cargo.position = origin + Vector3.right * (Mathf.Sin(phase) * travel);
                cable.enabled = true;
                cable.SetPosition(0, cargo.position + Vector3.up * 1.9f);
                cable.SetPosition(1, cargo.position + Vector3.up * 1.3f);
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

        private IEnumerator Release()
        {
            busy = true;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(releaseSound);
            cable.enabled = false;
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
            cargo.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.4f);
            cargo.position = origin;
            cargo.gameObject.SetActive(true);
            status.text = "RELEASE [E]";
            busy = false;
        }
    }
}
