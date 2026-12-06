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
        [SerializeField] private Transform relay;
        [SerializeField] private TextMesh relayStatus;
        [SerializeField] private Sprite poweredRelay;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private AudioClip relaySound;
        [SerializeField] private WarehouseGuardChallenge challenge;
        private bool[] collected;
        private int count;
        public bool IsPowered { get; private set; }

        private void Awake()
        {
            collected = new bool[guards.Length];
            foreach (var cell in cells) cell.SetActive(false);
            relayStatus.text = "POWER 0/" + guards.Length;
        }

        public void Tick(bool interact)
        {
            if (IsPowered) return;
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
                relayStatus.text = "POWER " + count + "/" + guards.Length;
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
            if (count < guards.Length)
            {
                hud.ShowInteraction("Power cells required");
                return;
            }
            hud.ShowInteraction("E - Install power cells");
            if (!interact) return;
            IsPowered = true;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(relaySound);
            relay.GetComponent<SpriteRenderer>().sprite = poweredRelay;
            relayStatus.text = "POWER ONLINE";
            relayStatus.color = new Color(0.4f, 1f, 0.65f);
            hud.HideInteraction();
        }
    }
}
