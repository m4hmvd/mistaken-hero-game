using EinabMan.UI;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    public sealed class WarehouseCargoPuzzle : MonoBehaviour
    {
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth[] targets;
        [SerializeField] private Sprite poweredSprite;
        [SerializeField] private TextMesh[] labels;
        [SerializeField] private TextMesh status;
        [SerializeField] private Transform scanner;
        [SerializeField] private Transform player;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private AudioClip craneStartSound;
        private int lastCount = -1;
        private bool solved;
        public bool IsSolved => solved;

        private void Awake()
        {
            // Keep the hitbox visible to the shared punch queries and Air Punch casts,
            // but prevent it from blocking the player or acting as a platform.
            foreach (var target in targets)
            {
                target.IsInvulnerable = true;
                var hitbox = target.GetComponent<Collider2D>();
                foreach (var playerCollider in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(hitbox, playerCollider);
            }
            status.text = "NO POWER";
        }

        public void Unlock()
        {
            foreach (var target in targets) target.IsInvulnerable = false;
        }

        public void Tick(bool interact)
        {
            int count = 0;
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i].isDead) continue;
                count++;
                targets[i].GetComponent<SpriteRenderer>().sprite = poweredSprite;
                targets[i].GetComponent<Collider2D>().enabled = false;
                labels[i].text = "ONLINE";
                labels[i].color = new Color(0.4f, 1f, 0.65f);
            }
            if (count != lastCount)
            {
                if (count > Mathf.Max(lastCount, 0) && AudioManager.Instance)
                    AudioManager.Instance.PlaySFX(switchSound);
                lastCount = count;
                hud.SetObjective(count == targets.Length ? "Activate the crane console [E]" :
                    "Restore cargo machinery (" + count + "/" + targets.Length + ")");
                status.text = count == targets.Length ? "CRANE READY" : "POWER " + count + "/" + targets.Length;
            }
            bool near = Vector2.Distance(player.position, scanner.position) < 2f;
            if (near && count == targets.Length)
            {
                hud.ShowInteraction("E - Start crane");
                if (interact)
                {
                    solved = true;
                    if (AudioManager.Instance) AudioManager.Instance.PlaySFX(craneStartSound);
                    status.text = "CRANE ONLINE";
                    status.color = new Color(0.4f, 1f, 0.65f);
                }
            }
            else hud.HideInteraction();
        }
    }
}
