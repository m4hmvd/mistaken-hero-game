using System;
using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    // Runs Level 5 (the rescue market): break the barrier, beat each stall's guard, free the trapped people, then get the warehouse address.
    public sealed class Level5Manager : MonoBehaviour
    {
        // One market stall: its guard, its shutter, the person trapped inside and the gate that opens afterwards.
        [Serializable]
        private sealed class Stall
        {
            public GuardLogic guard;
            public EnemyHealth guardHealth;
            public SpriteRenderer shutter;
            public Sprite openShutter;
            public SpriteRenderer rescueSwitch;
            public GameObject civilian;
            public DialogueLine[] thanks;
            public Gate onwardGate;
            public string name;
        }

        // The steps of the level, in order.
        private enum Stage
        {
            Briefing, Barrier, Rescues, FindWeight, CarryWeight, RaiseShutter, RescueThanks, Report, Debrief, Address, ExitOpening, Exit, Complete
        }

        // How far and how long the pulley tray moves down.
        private const float PulleyTravel = 0.64f;
        private const float PulleyDuration = 1.05f;

        // Things in the scene this manager needs (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerAbilities abilities;
        [SerializeField] private EinabHud hud;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private EnemyHealth barrier;
        [SerializeField] private Stall[] stalls;
        [SerializeField] private Sprite activeSwitch;
        [SerializeField] private Gate fruitShutter;
        [SerializeField] private Transform counterweight;
        [SerializeField] private Transform weightTray;
        [SerializeField] private Transform traySocket;
        [SerializeField] private Transform pulleyWheel;
        [SerializeField] private LineRenderer pulleyRope;
        [SerializeField] private SpriteRenderer shutterLamp;
        [SerializeField] private Sprite litShutterLamp;
        [SerializeField] private AudioClip weightSound;
        [SerializeField] private Transform reportPoint;
        [SerializeField] private DialogueLine[] debrief;
        [SerializeField] private GrapePickup warehouseAddress;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private Gate exitGate;
        [SerializeField] private SpriteRenderer exitLamp;
        [SerializeField] private Sprite litExitLamp;
        [SerializeField] private AudioClip exitGateSound;
        [SerializeField] private AudioClip shutterSound;
        [SerializeField] private AudioClip addressSound;

        // What the level remembers while it runs.
        private Stage stage;
        private int rescued;
        private SpriteRenderer playerArt;
        private string prompt;

        // Before start: turn off the super punch and freeze every guard until it is their turn.
        private void Awake()
        {
            abilities.allowSuperPunch = false;
            playerArt = player.GetComponent<SpriteRenderer>();
            foreach (Stall stall in stalls)
            {
                stall.guard.isActive = false;
                stall.guardHealth.IsInvulnerable = true;
            }
        }

        // At start: set the HUD and listen for the events that move the level forward.
        private void Start()
        {
            hud.SetLevel(EinabHud.Stage.CityInChaos);
            hud.SetObjective("Talk to Taysir");
            dialogue.onDialogueEnd.AddListener(OnDialogueEnd);
            barrier.Died += OnBarrierBroken;
            stalls[1].guardHealth.Died += OnFruitGuardDefeated;
            warehouseAddress.Collected += OnAddressCollected;
        }

        // Clean up event listeners when the level closes.
        private void OnDestroy()
        {
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(OnDialogueEnd);
            if (barrier) barrier.Died -= OnBarrierBroken;
            if (stalls.Length > 1 && stalls[1].guardHealth)
                stalls[1].guardHealth.Died -= OnFruitGuardDefeated;
            if (warehouseAddress) warehouseAddress.Collected -= OnAddressCollected;
        }

        // Every frame: handle the current step (rescues, carrying the weight, talking to Salma, leaving).
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (dialogue.IsPlaying) return;
            if (player.IsKnockedOut)
            {
                SetPrompt(null);
                return;
            }

            switch (stage)
            {
                case Stage.Rescues:
                    Stall stall = stalls[rescued];
                    if (stall.rescueSwitch && stall.guardHealth.isDead && Interact(stall.rescueSwitch.transform, "Open cafe shutter"))
                        Rescue(stall);
                    break;
                case Stage.FindWeight:
                    if (Interact(counterweight, "Pick up weight", 0.98f, 0.9f)) PickUpWeight();
                    break;
                case Stage.CarryWeight:
                    if (Interact(traySocket, "Load counterweight", 1.55f, 1.4f)) LoadCounterweight();
                    break;
                case Stage.Report:
                    if (Interact(reportPoint, "Talk to Salma"))
                    {
                        stage = Stage.Debrief;
                        SetPrompt(null);
                        dialogue.lines = debrief;
                        dialogue.StartDialogue();
                    }
                    break;
                case Stage.ExitOpening:
                    if (exitGate.IsOpen)
                    {
                        exitLamp.sprite = litExitLamp;
                        stage = Stage.Exit;
                        hud.SetObjective("Walk through the gate", 30);
                    }
                    break;
                case Stage.Exit:
                    Vector3 position = player.transform.position;
                    if (exitPoint && position.x >= exitPoint.position.x &&
                        Mathf.Abs(position.y - exitPoint.position.y) <= 1.35f)
                    {
                        stage = Stage.Complete;
                        SetPrompt(null);
                        SceneManager.LoadScene("Level06");
                    }
                    break;
            }
        }

        // Runs when a dialogue ends: decides what the next step is.
        private void OnDialogueEnd()
        {
            if (stage == Stage.Briefing)
            {
                abilities.allowSuperPunch = true;
                stage = Stage.Barrier;
                hud.SetObjective("Press K at the barrier");
            }
            else if (stage == Stage.RescueThanks)
            {
                if (rescued < stalls.Length)
                {
                    stage = Stage.Rescues;
                    StartGuard();
                }
                else
                {
                    stage = Stage.Report;
                    hud.SetObjective($"Rescued {rescued}/{stalls.Length}. Talk to Salma", 30);
                }
            }
            else if (stage == Stage.Debrief)
            {
                stage = Stage.Address;
                warehouseAddress.gameObject.SetActive(true);
                hud.SetObjective("Collect the address", 30);
            }
        }

        // The barrier was smashed with the super punch: the first guard fight begins.
        private void OnBarrierBroken(EnemyHealth enemy)
        {
            if (stage != Stage.Barrier) return;
            stage = Stage.Rescues;
            StartGuard();
        }

        // The fruit stall guard is beaten: now the player must find the brass weight.
        private void OnFruitGuardDefeated(EnemyHealth enemy)
        {
            if (stage != Stage.Rescues || rescued != 1) return;
            stage = Stage.FindWeight;
            hud.SetObjective("Find the brass weight", 30);
        }

        // The player picks up the weight and starts carrying it.
        private void PickUpWeight()
        {
            stage = Stage.CarryWeight;
            SetPrompt(null);
            hud.SetObjective("Bring it to the tray", 30);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(weightSound);
        }

        // While carrying, the weight follows the player's hand.
        private void LateUpdate()
        {
            if (stage != Stage.CarryWeight) return;
            float side = playerArt && playerArt.flipX ? -0.53f : 0.53f;
            counterweight.position = player.transform.position + new Vector3(side, 0.84f, 0f);
        }

        // Puts the weight on the tray, which opens the fruit shutter.
        private void LoadCounterweight()
        {
            stage = Stage.RaiseShutter;
            SetPrompt(null);
            hud.SetObjective("Raising the shutter", 30);
            counterweight.SetParent(traySocket, false);
            counterweight.localPosition = Vector3.zero;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shutterSound);
            fruitShutter.Open();
            StartCoroutine(LowerTray());
        }

        // Animates the tray sinking and the pulley wheel turning, then frees the fruit seller.
        private IEnumerator LowerTray()
        {
            Vector3 start = weightTray.position;
            Vector3 ropeEnd = pulleyRope.GetPosition(pulleyRope.positionCount - 1);
            Quaternion startAngle = pulleyWheel.localRotation;
            float elapsed = 0f;
            while (elapsed < PulleyDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / PulleyDuration));
                Vector3 travel = Vector3.down * (PulleyTravel * progress);
                weightTray.position = start + travel;
                pulleyRope.SetPosition(pulleyRope.positionCount - 1, ropeEnd + travel);
                pulleyWheel.localRotation = startAngle * Quaternion.Euler(0f, 0f, -120f * progress);
                yield return null;
            }

            yield return new WaitUntil(() => fruitShutter.IsOpen);
            shutterLamp.sprite = litShutterLamp;
            Rescue(stalls[rescued]);
        }

        // Wakes up the next stall's guard and starts that fight.
        private void StartGuard()
        {
            Stall stall = stalls[rescued];
            stall.guardHealth.IsInvulnerable = false;
            stall.guard.StartFight();
            hud.SetObjective($"Rescue {stall.name} ({rescued}/{stalls.Length})", 30);
        }

        // Opens a stall, shows the freed person, opens the next gate and plays their thank-you lines.
        private void Rescue(Stall stall)
        {
            if (stall.rescueSwitch)
            {
                stall.shutter.sprite = stall.openShutter;
                stall.rescueSwitch.sprite = activeSwitch;
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shutterSound);
            }
            if (stall.civilian.TryGetComponent<SpriteRenderer>(out var civilianArt))
                civilianArt.flipX = player.transform.position.x < stall.civilian.transform.position.x;
            stall.civilian.SetActive(true);
            stall.onwardGate.Open();
            SetPrompt(null);

            rescued++;
            stage = Stage.RescueThanks;
            if (stall.thanks == null || stall.thanks.Length == 0)
            {
                OnDialogueEnd();
                return;
            }

            dialogue.lines = stall.thanks;
            dialogue.StartDialogue();
        }

        // Picking up the address opens the exit gate.
        private void OnAddressCollected()
        {
            if (stage != Stage.Address) return;
            stage = Stage.ExitOpening;
            exitGate.Open();
            hud.SetObjective("Opening the warehouse gate", 30);
            if (AudioManager.Instance)
            {
                AudioManager.Instance.PlaySFX(addressSound);
                AudioManager.Instance.PlaySFX(exitGateSound);
            }
        }

        // Shows a "Press E" prompt when the player is close, and returns true when E is pressed.
        private bool Interact(Transform target, string action, float horizontalRange = 1.65f, float verticalRange = 1.35f)
        {
            Vector2 distance = player.transform.position - target.position;
            bool nearby = Mathf.Abs(distance.x) <= horizontalRange && Mathf.Abs(distance.y) <= verticalRange;
            SetPrompt(nearby ? action : null);
            return nearby && Input.GetKeyDown(KeyCode.E);
        }

        // Shows or hides the "Press E" prompt (only when the text actually changes).
        private void SetPrompt(string action)
        {
            if (prompt == action) return;
            prompt = action;
            if (action == null) hud.HideInteraction();
            else hud.ShowInteraction(action);
        }
    }
}
