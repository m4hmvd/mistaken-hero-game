using System.Collections;
using EinabMan.UI;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    public sealed class WarehouseGuardPower : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth[] guards;
        [SerializeField] private GameObject[] cells;
        [SerializeField] private GameObject accessKey;
        [SerializeField] private Transform relay;
        [SerializeField] private TextMesh relayStatus;
        [SerializeField] private Sprite poweredRelay;
        [SerializeField] private Sprite partialRelay;
        [SerializeField] private Sprite energizedRelay;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private AudioClip relaySound;
        [SerializeField] private WarehouseGuardChallenge challenge;
        [SerializeField] private AudioClip keySound;
        [SerializeField] private AudioClip insertSound;
        [SerializeField] private AudioClip lockedSound;
        private bool[] collected;
        private int count;
        private bool installing;
        public bool IsPowered { get; private set; }
        public bool HasAccessKey { get; private set; }

        private void Awake()
        {
            collected = new bool[guards.Length];
            foreach (var cell in cells) cell.SetActive(false);
            if (accessKey) accessKey.SetActive(false);
            relayStatus.text = "CELLS 0/" + guards.Length;
        }

        public void Tick(bool interact)
        {
            if (IsPowered || installing) return;
            for (int i = 0; i < guards.Length; i++)
            {
                if (collected[i] || !guards[i].isDead) continue;
                var cell = cells[i];
                cell.SetActive(true);
                if (Vector2.Distance(player.position, cell.transform.position) > 1.45f) continue;
                collected[i] = true;
                count++;
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(pickupSound);
                cell.SetActive(false);
                relayStatus.text = "CELLS " + count + "/" + guards.Length;
            }
            if (guards[0].isDead && !HasAccessKey && accessKey)
            {
                accessKey.SetActive(true);
                if (Vector2.Distance(player.position, accessKey.transform.position) <= 1.45f)
                {
                    HasAccessKey = true;
                    accessKey.SetActive(false);
                    if (AudioManager.Instance) AudioManager.Instance.PlaySFX(keySound);
                }
                else
                {
                    hud.SetObjective("Collect the warehouse access key");
                    hud.HideInteraction();
                    return;
                }
            }
            if (challenge && !challenge.IsComplete)
            {
                challenge.Tick(interact);
                return;
            }
            hud.SetObjective(count == guards.Length ? "Install cells at the power relay" :
                "Recover guard power cells (" + count + "/" + guards.Length + ")");
            bool near = Vector2.Distance(player.position, relay.position) <= 1.7f;
            if (!near) { hud.HideInteraction(); return; }
            if (count < guards.Length || !HasAccessKey)
            {
                hud.ShowInteraction("Power cells required");
                if (interact && AudioManager.Instance) AudioManager.Instance.PlaySFX(lockedSound);
                return;
            }
            hud.ShowInteraction("E - Install power cells");
            if (!interact) return;
            installing = true;
            hud.HideInteraction();
            StartCoroutine(InstallCells());
        }

        private IEnumerator InstallCells()
        {
            var visual = relay.GetComponent<SpriteRenderer>();
            relayStatus.text = "INSTALLING 1/2";
            visual.sprite = partialRelay;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(insertSound);
            yield return new WaitForSeconds(.25f);
            relayStatus.text = "INSTALLING 2/2";
            visual.sprite = poweredRelay;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(insertSound);
            yield return new WaitForSeconds(.2f);
            visual.sprite = energizedRelay;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(relaySound);
            yield return new WaitForSeconds(.2f);
            visual.sprite = poweredRelay;
            IsPowered = true;
            installing = false;
            relayStatus.text = "POWER ONLINE";
            relayStatus.color = new Color(0.4f, 1f, 0.65f);
            hud.HideInteraction();
        }
    }
}
