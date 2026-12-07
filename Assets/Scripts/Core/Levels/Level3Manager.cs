using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    // Runs Level 3 (the market): the accusation scene, the chase, the fight, the slip-and-crate puzzle, freeing the shopkeeper and the report to Salma.
    public sealed class Level3Manager : MonoBehaviour
    {
        // Things in the scene this manager needs (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private StreetThugController thug;
        [SerializeField] private HenchmanController henchman;
        [SerializeField] private Transform encounterStart;
        [SerializeField] private Transform firstSlip, secondSlip;
        [SerializeField] private Transform sunCrate, moonCrate, starCrate;
        [SerializeField] private Gate shopShutter;
        [SerializeField] private SpriteRenderer shutterSwitch;
        [SerializeField] private Sprite switchOn;
        [SerializeField] private GameObject shopkeeper;
        [SerializeField] private GrapePickup dossier;
        [SerializeField] private AudioClip shutterSound;
        [SerializeField] private AudioClip pursuitSiren;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private DialogueLine[] accusation, rescue, debrief;
        [SerializeField] private VideoClip accusationVideo, debriefVideo;
        [SerializeField] private SpriteRenderer officer;
        [SerializeField] private Sprite[] officerRunFrames;
        [SerializeField] private GameObject photograph;
        [SerializeField] private Transform salma, officerReportSpot;

        [SerializeField] private Gate exitGate;
        [SerializeField] private Transform exitThreshold;
        [SerializeField] private AudioClip exitGateSound;

        // The steps of the level, in order.
        private enum Stage { Accusation, Pursuit, Fight, FindSlips, FindFuse, OpenShop, ShopOpening, Rescue, Evidence, Report, Debrief, Exit, Complete }

        // What the level remembers while it runs.
        private Stage stage;
        private bool readFirstSlip, readSecondSlip;
        private string prompt;
        private Camera levelCamera;
        private float cameraAspect;
        private Sprite officerIdle;
        private bool warnedAtShop;

        // At start: set up the HUD and camera, listen for events, then play the opening cutscene.
        private IEnumerator Start()
        {
            hud.SetLevel(EinabHud.Stage.WantedHero);
            levelCamera = cameraFollow.GetComponent<Camera>();
            FrameMarket();
            cameraFollow.SnapToTarget();
            dossier.Collected += OnEvidenceCollected;
            officerIdle = officer.sprite;
            dialogue.onDialogueEnd.AddListener(OnDialogueEnd);

            yield return null;
            yield return PlayStoryBeat(Stage.Accusation, accusation, accusationVideo);
        }

        // Keeps the camera inside the market picture (recalculated if the window shape changes).
        private void FrameMarket()
        {
            cameraAspect = levelCamera.aspect;
            Bounds view = background.bounds;
            const float shakeMargin = 0.25f;
            float halfWidth = levelCamera.orthographicSize * cameraAspect + shakeMargin;
            float minX = Mathf.Min(view.min.x + halfWidth, view.center.x);
            float maxX = Mathf.Max(view.max.x - halfWidth, view.center.x);
            const float height = -0.4f;
            cameraFollow.SetBounds(new Vector2(minX, height), new Vector2(maxX, height));
        }

        // Clean up event listeners when the level closes.
        private void OnDestroy()
        {
            if (dossier) dossier.Collected -= OnEvidenceCollected;
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(OnDialogueEnd);
        }

        // Every frame: check the current step and move the level forward when its goal is met.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (!Mathf.Approximately(cameraAspect, levelCamera.aspect)) FrameMarket();
            if (dialogue.IsPlaying) return;
            if (player.IsKnockedOut)
            {
                SetPrompt(null);
                return;
            }

            // Waiting for the shop shutter to finish opening, then the rescue dialogue plays.
            if (stage == Stage.ShopOpening)
            {
                if (shopShutter.IsOpen)
                {
                    shopkeeper.SetActive(true);
                    PlayDialogue(Stage.Rescue, rescue);
                }
                return;
            }

            // Final step: walking through the open exit gate loads Level 4.
            if (stage == Stage.Exit)
            {
                if (exitGate && exitGate.IsOpen && exitThreshold &&
                    player.transform.position.x >= exitThreshold.position.x &&
                    Mathf.Abs(player.transform.position.y - exitThreshold.position.y) <= 1.35f)
                {
                    stage = Stage.Complete;
                    SceneManager.LoadScene("Level04");
                }
                return;
            }

            // The chase: the officer runs after the player until the player reaches the fight area.
            if (stage == Stage.Pursuit)
            {
                UpdatePursuit();
                if (player.transform.position.x >= encounterStart.position.x)
                {
                    officer.sprite = officerIdle;
                    stage = Stage.Fight;
                    hud.SetObjective("Clear the shop entrance", 24);
                }
            }

            // Near the shop, the trapped shopkeeper shouts for help once.
            if (!warnedAtShop && (stage == Stage.Fight || stage == Stage.FindSlips) &&
                Mathf.Abs(player.transform.position.x - shopShutter.transform.position.x) <= 4f)
            {
                warnedAtShop = true;
                dialogue.ShowBark(shopShutter.transform, "Shopkeeper\nHelp! They locked me inside!",
                    new Color(1f, .88f, .67f), 3.2f);
            }

            // Both enemies beaten: start the slip puzzle.
            if (stage == Stage.Fight && (!thug || thug.IsDefeated) && (!henchman || henchman.IsDefeated))
            {
                stage = Stage.FindSlips;
                hud.SetObjective("Read both delivery slips", 26);
            }

            // Show "Press E" prompts and react when the player presses E.
            var target = NearbyTarget(out string action);
            SetPrompt(action);
            if (target && Input.GetKeyDown(KeyCode.E)) Interact(target);
        }

        // Moves the officer after the player and plays his running animation.
        private void UpdatePursuit()
        {
            const float cartApproach = -3.65f;
            Vector3 position = officer.transform.position;
            float target = Mathf.Min(cartApproach, player.transform.position.x - 2.4f);
            if (target > position.x)
            {
                position.x = Mathf.MoveTowards(position.x, target, 3.3f * Time.deltaTime);
                officer.transform.position = position;
                if (officerRunFrames.Length > 0)
                    officer.sprite = officerRunFrames[(int)(Time.time * 10f) % officerRunFrames.Length];
            }
            else
                officer.sprite = officerIdle;
        }

        // Finds the slip, crate, switch or person the player is standing next to, and the prompt text.
        private Transform NearbyTarget(out string action)
        {
            action = null;
            if (stage == Stage.FindSlips || stage == Stage.FindFuse)
            {
                if (IsNearby(firstSlip))
                {
                    action = "Read delivery slip A";
                    return firstSlip;
                }
                if (IsNearby(secondSlip))
                {
                    action = "Read delivery slip B";
                    return secondSlip;
                }
            }

            if (stage == Stage.FindFuse)
            {
                if (IsNearby(sunCrate))
                {
                    action = "Search the Sun crate";
                    return sunCrate;
                }
                if (IsNearby(moonCrate))
                {
                    action = "Search the Moon crate";
                    return moonCrate;
                }
                if (IsNearby(starCrate))
                {
                    action = "Search the Star crate";
                    return starCrate;
                }
            }

            if (stage == Stage.OpenShop && IsNearby(shutterSwitch.transform))
            {
                action = "Fit fuse and open shutter";
                return shutterSwitch.transform;
            }

            if (stage == Stage.Report && IsNearby(salma))
            {
                action = "Show Salma the dossier";
                return salma;
            }

            return null;
        }

        // True when the player is close enough to touch something.
        private bool IsNearby(Transform target)
        {
            Vector2 offset = player.transform.position - target.position;
            return Mathf.Abs(offset.x) <= 1.2f && Mathf.Abs(offset.y) <= 1.35f;
        }

        // What happens when E is pressed on each object. The fuse is in the Star crate (the symbol both slips share).
        private void Interact(Transform target)
        {
            if (target == firstSlip || target == secondSlip)
            {
                readFirstSlip |= target == firstSlip;
                readSecondSlip |= target == secondSlip;
                if (readFirstSlip && readSecondSlip)
                {
                    stage = Stage.FindFuse;
                    hud.SetObjective("A: Sun / Star   B: Moon / Star", 23);
                }
                else
                    hud.SetObjective(target == firstSlip ? "A: Sun / Star. Find B." : "B: Moon / Star. Find A.", 25);
            }
            else if (target == starCrate)
            {
                stage = Stage.OpenShop;
                SetPrompt(null);
                hud.SetObjective("Fit the fuse at the switch", 24);
            }
            else if (target == sunCrate || target == moonCrate)
                hud.SetObjective("Empty. Check both slips.", 24);
            else if (target == shutterSwitch.transform)
                OpenShop();
            else if (target == salma && stage == Stage.Report)
                StartCoroutine(PlayStoryBeat(Stage.Debrief, debrief, debriefVideo));
        }

        // Fits the fuse: flips the switch and opens the shop shutter.
        private void OpenShop()
        {
            if (stage != Stage.OpenShop) return;
            stage = Stage.ShopOpening;
            SetPrompt(null);
            shutterSwitch.sprite = switchOn;
            shopShutter.Open();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shutterSound);
        }

        // Shows or hides the "Press E" prompt (only when the text actually changes).
        private void SetPrompt(string message)
        {
            if (message == prompt) return;
            prompt = message;
            if (message != null) hud.ShowInteraction(message);
            else hud.HideInteraction();
        }

        // Plays a cutscene video; if the video cannot play, the written dialogue is shown instead.
        private IEnumerator PlayStoryBeat(Stage nextStage, DialogueLine[] lines, VideoClip clip)
        {
            stage = nextStage;
            SetPrompt(null);
            bool completed = false;
            yield return CutscenePlayer.Play(this, player, clip, () => completed = true);
            if (completed) OnDialogueEnd();
            else PlayDialogue(nextStage, lines);
        }

        // Starts a written dialogue and freezes the player's attacks while it plays.
        private void PlayDialogue(Stage nextStage, DialogueLine[] lines)
        {
            stage = nextStage;
            SetPrompt(null);
            player.GetComponent<PlayerAbilities>().CancelPendingActions();
            dialogue.lines = lines;
            dialogue.StartDialogue();
        }

        // Runs when a dialogue or cutscene ends: decides what the next step is.
        private void OnDialogueEnd()
        {
            switch (stage)
            {
                case Stage.Accusation:
                    photograph.SetActive(false);
                    player.GetComponent<SpriteRenderer>().flipX = false;
                    stage = Stage.Pursuit;
                    hud.SetObjective("Jump the cart. Head east.", 24);
                    if (AudioManager.Instance) AudioManager.Instance.PlaySFX(pursuitSiren);
                    break;
                case Stage.Rescue:
                    stage = Stage.Evidence;
                    dossier.gameObject.SetActive(true);
                    hud.SetObjective("Collect the shipping dossier", 24);
                    break;
                case Stage.Debrief:
                    stage = Stage.Exit;
                    hud.SetObjective("Leave through the gate", 25);
                    if (exitGate) exitGate.Open();
                    if (AudioManager.Instance) AudioManager.Instance.PlaySFX(exitGateSound);
                    break;
            }
        }

        // Picking up the dossier: Salma and the officer appear so the player can report.
        private void OnEvidenceCollected()
        {
            if (stage != Stage.Evidence) return;
            officer.transform.position = officerReportSpot.position;
            officer.sprite = officerIdle;
            officer.flipX = false;
            salma.gameObject.SetActive(true);
            stage = Stage.Report;
            hud.SetObjective("Show Salma the dossier", 26);
        }
    }
}
