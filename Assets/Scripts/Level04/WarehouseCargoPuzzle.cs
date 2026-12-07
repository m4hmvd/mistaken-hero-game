using System.Collections;
using EinabMan.UI;
using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    // Level 4 cargo puzzle: punch the switches to power the machinery (the second one needs an air punch right after an air dash), then start the crane at the console.
    public sealed class WarehouseCargoPuzzle : MonoBehaviour
    {
        // References, art and sounds (set in the Inspector).
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth[] targets;
        [SerializeField] private Sprite poweredSprite;
        [SerializeField] private Sprite turningSprite;
        [SerializeField] private SpriteRenderer cargoConsole;
        [SerializeField] private Sprite consoleReady;
        [SerializeField] private Sprite consoleActivating;
        [SerializeField] private Sprite consoleOnline;
        [SerializeField] private TextMesh[] labels;
        [SerializeField] private TextMesh status;
        [SerializeField] private Transform scanner;
        [SerializeField] private Transform player;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private AudioClip craneStartSound;
        [SerializeField] private AudioClip lockedSound;
        // What the puzzle keeps track of, plus whether it is solved.
        private int lastCount = -1;
        private bool solved;
        private bool activating;
        private bool[] feedbackPlayed;
        private Collider2D[] hitboxes;
        private PlayerAbilities abilities;
        private bool unlocked;
        public bool IsSolved => solved;

        // Before start: protect the switches until unlocked and let the player walk through them.
        private void Awake()
        {
            // The console is an interaction prop, not a platform.
            // Interaction is distance-based and needs no physics collider.
            if (scanner && scanner.TryGetComponent<BoxCollider2D>(out var consoleCollider))
                consoleCollider.enabled = false;

            feedbackPlayed = new bool[targets.Length];
            hitboxes = new Collider2D[targets.Length];
            abilities = player.GetComponent<PlayerAbilities>();
            for (int i = 0; i < targets.Length; i++)
            {
                var target = targets[i];
                target.IsInvulnerable = true;
                var hitbox = target.GetComponent<BoxCollider2D>();
                if (i == 1 && hitbox)
                {
                    // Basic punches inspect the collider object; Air Punch inspects its parent.
                    var child = new GameObject("Air Punch Hitbox");
                    child.transform.SetParent(target.transform, false);
                    var projectileHitbox = child.AddComponent<BoxCollider2D>();
                    projectileHitbox.offset = hitbox.offset;
                    projectileHitbox.size = hitbox.size;
                    projectileHitbox.sharedMaterial = hitbox.sharedMaterial;
                    hitbox.enabled = false;
                    hitbox = projectileHitbox;
                }
                hitboxes[i] = hitbox;
                foreach (var playerCollider in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(hitbox, playerCollider);
            }
            status.text = "NO POWER";
        }

        // Unlocks the puzzle (the first switch can now be punched).
        public void Unlock()
        {
            unlocked = true;
            targets[0].IsInvulnerable = false;
            status.text = "POWER 0/" + targets.Length;
        }

        // Called every frame by the level: update the air-punch hint, count powered switches, and offer "Start crane" when all are on.
        public void Tick(bool interact)
        {
            if (solved || activating) return;
            if (unlocked && !targets[1].isDead)
            {
                bool recentAirDash = abilities && Time.time - abilities.LastAirDashTime < 1.6f;
                targets[1].IsInvulnerable = !recentAirDash;
                labels[1].text = recentAirDash ? "L - AIR PUNCH" : "JUMP + SHIFT + L";
            }
            int count = 0;
            for (int i = 0; i < targets.Length; i++)
            {
                if (!targets[i].isDead) continue;
                count++;
                if (!feedbackPlayed[i])
                {
                    feedbackPlayed[i] = true;
                    StartCoroutine(WarehouseFeedback.MoveLever(targets[i].GetComponent<SpriteRenderer>(), turningSprite, poweredSprite));
                }
                hitboxes[i].enabled = false;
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
                if (count == targets.Length && cargoConsole) cargoConsole.sprite = consoleReady;
            }
            bool near = Vector2.Distance(player.position, scanner.position) < 2f;
            if (near && count == targets.Length)
            {
                hud.ShowInteraction("E - Start crane");
                if (interact)
                {
                    activating = true;
                    hud.HideInteraction();
                    StartCoroutine(ActivateConsole());
                }
            }
            else
            {
                hud.HideInteraction();
                if (near && interact && AudioManager.Instance) AudioManager.Instance.PlaySFX(lockedSound);
            }
        }

        // Crane start-up animation: the console changes picture and the crane comes online.
        private IEnumerator ActivateConsole()
        {
            if (cargoConsole) cargoConsole.sprite = consoleActivating;
            status.text = "STARTING";
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(craneStartSound);
            yield return new WaitForSeconds(.55f);
            if (cargoConsole) cargoConsole.sprite = consoleOnline;
            status.text = "CRANE ONLINE";
            status.color = new Color(0.4f, 1f, 0.65f);
            solved = true;
            activating = false;
        }
    }
}
