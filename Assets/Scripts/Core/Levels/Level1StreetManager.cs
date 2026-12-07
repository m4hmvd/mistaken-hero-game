using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    // Runs the street part of Level 1: climb over the roadblock, beat the thugs, rescue the shopkeeper and leave to Level 2.
    public sealed class Level1StreetManager : MonoBehaviour
    {
        // The steps of this section, in order.
        private enum Stage
        {
            Approach,
            Parkour,
            Fight,
            Rescue,
            Exit
        }

        // Things this manager needs (set in the Inspector), grouped by area.
        [Header("Player")]
        public Transform player;
        public PlayerController controller;
        public PlayerHealth health;
        public PlayerAbilities abilities;
        public Animator animator;
        public SpriteRenderer playerRenderer;

        [Header("UI")]
        public EinabHud hud;
        public DialogueManager dialogue;
        public TMP_Text hintText;
        public GameObject hintPanel;
        public GameObject pausePanel;
        public CanvasGroup transitionPanel;
        public Sprite healthTrack;
        public Sprite healthFill;

        [Header("Street")]
        public CameraFollow cameraFollow;
        public AudioManager audioManager;
        public AudioClip punchClip;
        public AudioClip hitClip;
        public AudioClip knockoutClip;
        public AudioClip checkpointClip;
        public AudioClip victoryClip;
        public AudioClip fallClip;
        public AudioClip meowClip;
        [SerializeField] private AudioClip marketMusic;
        [SerializeField] private Vector2 cameraMinimum;
        [SerializeField] private Vector2 cameraMaximum;
        [SerializeField] private Color cameraBackground;
        [SerializeField] private float cameraSize;
        [SerializeField] private float cameraLead;
        [SerializeField] private float marketWalkSpeed;

        [Header("Checkpoints")]
        public Transform startPoint;
        public Transform parkourPoint;
        public Transform fightPoint;

        [Header("Market cat")]
        public MarketCat cat;

        [Header("Fight")]
        public EnemyHealth[] thugs = new EnemyHealth[0];
        public Transform shopkeeper;
        public Animator shopkeeperAnimator;

        [Header("Level exit")]
        [SerializeField] private Gate exitGate;
        [SerializeField] private AudioClip exitGateSound;

        // How close the player must be to use things, plus what the section remembers while it runs.
        private const float InteractRange = 2.05f;
        private Stage stage = Stage.Approach;
        private int thugsDefeated;
        private GrapePickup[] jujubePickups;
        private int jujubesCollected;
        private bool rescueStarted;
        private bool transitioning;
        private string currentObjective;
        private float MarketX => transform.root.position.x;

        // At start: find missing references, set up the thugs, jujubes and event listeners.
        private void Start()
        {
            if (!player)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found) player = found.transform;
            }
            if (player)
            {
                if (!controller) controller = player.GetComponent<PlayerController>();
                if (!health) health = player.GetComponent<PlayerHealth>();
                if (!abilities) abilities = player.GetComponent<PlayerAbilities>();
                if (!animator) animator = player.GetComponent<Animator>();
                if (!playerRenderer) playerRenderer = player.GetComponent<SpriteRenderer>();
            }

            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (!cameraFollow) cameraFollow = FindObjectOfType<CameraFollow>();
            if (!audioManager) audioManager = AudioManager.Instance;
            if (!knockoutClip) knockoutClip = Resources.Load<AudioClip>("Level1/knockout");

            if (!cat) cat = FindObjectOfType<MarketCat>();

            if (!player) return;
            if (controller && marketWalkSpeed > 0f) controller.moveSpeed = marketWalkSpeed;

            if (health)
            {
                Vector2 start = startPoint ? (Vector2)startPoint.position : (Vector2)player.position;
                health.SetCheckpoint(start);
            }

            if (player && startPoint)
            {
                player.position = startPoint.position;
                Rigidbody2D startBody = player.GetComponent<Rigidbody2D>();
                if (startBody)
                {
                    startBody.position = startPoint.position;
                    startBody.velocity = Vector2.zero;
                }
            }

            if (hud)
            {
                hud.SetMaxHealth(health ? health.MaxHealth : 3);
                if (healthTrack && healthFill) hud.SetHealthBarSprites(healthTrack, healthFill);
                hud.SetPlayerLives(health ? health.Lives : 3);
                hud.SetLevel(EinabHud.Stage.AccidentalHero);
                if (health) hud.SetPlayerHealth(health.CurrentHealth);
                hud.HideBoss();
                hud.HideInteraction();
                HideAdvancedHudSlots();
                Transform heart = hud.transform.Find("Player/Health icon");
                if (heart) heart.gameObject.SetActive(false);
            }

            if (cat && meowClip && !cat.meowClip)
            {
                cat.meowClip = meowClip;
                cat.message = "meow";
            }

            if (shopkeeperAnimator)
                shopkeeperAnimator.Play("Frightened", 0, 0f);

            ConfigureThugs();

            jujubePickups = transform.root.GetComponentsInChildren<GrapePickup>();
            foreach (GrapePickup pickup in jujubePickups)
                pickup.Collected += CountJujube;
            if (hud && jujubePickups.Length > 0) hud.SetJujubeCount(0, jujubePickups.Length);

            if (cameraFollow)
            {
                if (cameraSize > 0f)
                {
                    Camera camera = cameraFollow.GetComponent<Camera>();
                    camera.orthographicSize = cameraSize;
                    camera.backgroundColor = cameraBackground;
                    cameraFollow.SetHorizontalOffset(cameraLead);
                    Vector2 offset = Vector2.right * MarketX;
                    cameraFollow.SetBounds(cameraMinimum + offset, cameraMaximum + offset);
                }
                cameraFollow.SnapToTarget();
            }

            if (audioManager) audioManager.PlayMusic(marketMusic);
            if (pausePanel) pausePanel.SetActive(false);

            SetObjective("Head down the market street");
            SetHint("A / D  MOVE     SPACE  JUMP     J  PUNCH");
        }

        // Freezes the thugs until the fight starts.
        private void ConfigureThugs()
        {
            if (thugs == null) return;
            foreach (EnemyHealth thug in thugs)
            {
                if (!thug) continue;
                AddHealthBar(thug);
                thug.ConfigureHealth(2);
                thug.hurtRecoveryDuration = 0.6f;
                thug.IsInvulnerable = true;
                thug.Died += HandleThugDied;

                GuardLogic guard = thug.GetComponent<GuardLogic>();
                if (guard)
                {
                    guard.isActive = false;
                    guard.moveSpeed = 1.45f;
                    guard.chaseRange = 7.5f;
                    guard.attackRange = 1.25f;
                    guard.attackCooldown = 1.6f;
                    guard.strikeDuration = 0.55f;
                    if (guard.warning) guard.warning.enabled = false;
                }
            }
        }

        // Gives a Level 1 thug the shared street-thug health bar. Its guard brain shows it only during the fight.
        private static void AddHealthBar(EnemyHealth thug)
        {
            if (thug.healthBarCanvas) return;
            EnemyHealthBar bar = EnemyHealthBar.AddTo(thug.transform);
            if (!bar) return;

            thug.healthBarCanvas = bar.gameObject;
            GuardLogic guard = thug.GetComponent<GuardLogic>();
            if (!guard) return;
            guard.healthBarCanvas = bar.gameObject;
            bar.gameObject.SetActive(false);
        }

        // Clean up event listeners when the scene closes.
        private void OnDestroy()
        {
            if (jujubePickups != null)
                foreach (GrapePickup pickup in jujubePickups)
                    if (pickup) pickup.Collected -= CountJujube;
            if (thugs == null) return;
            foreach (EnemyHealth thug in thugs)
                if (thug) thug.Died -= HandleThugDied;
        }

        // Called by jujube pickups: count it.
        private void CountJujube()
        {
            jujubesCollected++;
            if (hud) hud.SetJujubeCount(jujubesCollected, jujubePickups.Length);
        }

        // Hides HUD slots for moves the player has not learned yet.
        private void HideAdvancedHudSlots()
        {
            if (!hud) return;
            foreach (string path in new[]
            {
                "Abilities/Air Dash slot",
                "Abilities/Super Punch slot",
                "Abilities/Air Punch slot"
            })
            {
                Transform slot = hud.transform.Find(path);
                if (slot) slot.gameObject.SetActive(false);
            }
        }

        // Every frame: catch falls and run the current step.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (transitioning) return;

            if (!player || (health && health.IsKnockedOut)) return;

            if (health && player.position.y < -2.6f)
            {
                health.KnockOut(fallClip);
                return;
            }

            if (dialogue && dialogue.IsPlaying) return;

            switch (stage)
            {
                case Stage.Approach:
                    if (player.position.x >= (parkourPoint ? parkourPoint.position.x : MarketX + 11.15f))
                        BeginParkour();
                    break;
                case Stage.Parkour:
                    UpdateParkour();
                    break;
                case Stage.Fight:
                    UpdateFight();
                    break;
                case Stage.Rescue:
                    UpdateRescue();
                    break;
                case Stage.Exit:
                    Vector3 door = exitGate.transform.position;
                    if (exitGate.IsOpen && player.position.x >= door.x &&
                        Mathf.Abs(player.position.y - door.y) < 1.15f)
                        StartCoroutine(FinishLevel());
                    break;
            }
        }

        // Reached the roadblock: start the parkour step and save a checkpoint.
        private void BeginParkour()
        {
            if (stage == Stage.Parkour) return;
            stage = Stage.Parkour;
            SetObjective("Climb over the roadblock");
            SetHint("JUMP BETWEEN THE STONE LEDGES");
            if (health && parkourPoint) health.SetCheckpoint(parkourPoint.position);
            PlaySfx(checkpointClip);
        }

        // Past the roadblock: the fight begins.
        private void UpdateParkour()
        {
            if (player.position.x > MarketX + 33f)
                BeginFight();
        }

        // Wakes up the thugs and saves a checkpoint.
        private void BeginFight()
        {
            if (stage == Stage.Fight) return;
            stage = Stage.Fight;
            SetObjective($"Defeat the thugs (0/{ThugCount})");
            SetHint("J  -  PUNCH");

            if (health && fightPoint) health.SetCheckpoint(fightPoint.position);
            PlaySfx(checkpointClip);

            if (thugs != null)
            {
                foreach (EnemyHealth thug in thugs)
                {
                    if (!thug) continue;
                    thug.IsInvulnerable = false;
                    GuardLogic guard = thug.GetComponent<GuardLogic>();
                    if (guard)
                    {
                        guard.isActive = true;
                        guard.StartFight();
                    }
                }
            }

            if (thugs != null && thugs.Length > 0 && thugs[0] && dialogue)
                dialogue.ShowBark(thugs[0].transform, "Keep walking, hero.", new Color(1f, 0.62f, 0.5f), 2.1f, compact: true);
        }

        // All thugs beaten: go rescue the shopkeeper.
        private void UpdateFight()
        {
            if (thugsDefeated >= ThugCount)
                BeginRescue();
        }

        // Starts the rescue step.
        private void BeginRescue()
        {
            if (stage == Stage.Rescue) return;
            stage = Stage.Rescue;
            SetObjective("Help the shopkeeper");
            SetHint("E  -  HELP THE SHOPKEEPER");

            if (shopkeeperAnimator)
                shopkeeperAnimator.Play("Idle", 0, 0f);
        }

        // Shows the rescue prompt near the shopkeeper and reacts to E.
        private void UpdateRescue()
        {
            if (rescueStarted) return;

            bool near = shopkeeper && Vector2.Distance(player.position, shopkeeper.position) <= InteractRange;
            if (near)
            {
                if (hud) hud.ShowInteraction("Help the shopkeeper");
                if (Input.GetKeyDown(KeyCode.E))
                    StartCoroutine(RescueRoutine());
            }
            else if (hud)
            {
                hud.HideInteraction();
            }
        }

        // Rescue scene: dialogue, then the exit gate opens.
        private IEnumerator RescueRoutine()
        {
            rescueStarted = true;
            if (hud) hud.HideInteraction();
            SetHint(string.Empty);
            if (controller) controller.enabled = false;
            if (abilities) abilities.enabled = false;

            Rigidbody2D body = player ? player.GetComponent<Rigidbody2D>() : null;
            if (body) body.velocity = new Vector2(0f, body.velocity.y);

            if (shopkeeperAnimator)
            {
                shopkeeperAnimator.Play("Idle", 0, 0f);
                shopkeeperAnimator.SetBool("isTalking", true);
            }

            if (dialogue)
            {
                dialogue.lines = new[]
                {
                    new DialogueLine
                    {
                        speaker = "Shopkeeper",
                        speakerTransform = shopkeeper,
                        speakerAnimator = shopkeeperAnimator,
                        bubbleHeight = 2.05f,
                        text = "Thanks. Those thugs left a scorpion mark on my crate. I saw their crew head for the rooftops."
                    },
                    new DialogueLine
                    {
                        speaker = "Einab Man",
                        speakerTransform = player,
                        bubbleHeight = 1.65f,
                        text = "Al-Aqrab. I’ll check the rooftops."
                    }
                };
                dialogue.StartDialogue();
                yield return new WaitUntil(() => !dialogue.IsPlaying);
            }

            if (shopkeeperAnimator)
                shopkeeperAnimator.SetBool("isTalking", false);

            if (controller) controller.enabled = true;
            if (abilities) abilities.enabled = true;

            stage = Stage.Exit;
            SetObjective("Head through the exit");
            exitGate.Open();
            PlaySfx(exitGateSound);
        }

        // Walked through the exit: show the end of the level.
        private IEnumerator FinishLevel()
        {
            transitioning = true;
            if (controller) controller.enabled = false;
            if (abilities) abilities.enabled = false;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body) body.velocity = new Vector2(0f, body.velocity.y);
            SetObjective("Level complete");
            SetHint(string.Empty);
            PlaySfx(victoryClip);

            yield return new WaitForSeconds(Mathf.Max(1.5f, victoryClip ? victoryClip.length : 0f));
            yield return GoToNextLevel();
        }

        // Loads Level 2.
        private IEnumerator GoToNextLevel()
        {
            if (transitionPanel)
            {
                transitionPanel.gameObject.SetActive(true);
                transitionPanel.alpha = 0f;
                float elapsed = 0f;
                while (elapsed < 0.45f)
                {
                    elapsed += Time.deltaTime;
                    transitionPanel.alpha = Mathf.Clamp01(elapsed / 0.45f);
                    yield return null;
                }
            }

            SceneManager.LoadScene("Level02");
        }

        // A thug was beaten: update the counter.
        private void HandleThugDied(EnemyHealth enemy)
        {
            if (!enemy) return;
            thugsDefeated++;

            GuardLogic guard = enemy.GetComponent<GuardLogic>();
            if (guard) guard.enabled = false;
            if (enemy.TryGetComponent(out CapsuleCollider2D capsule))
            {
                Bounds bounds = capsule.bounds;
                RaycastHit2D ground = Physics2D.Raycast(bounds.center, Vector2.down,
                    bounds.extents.y + 0.1f, LayerMask.GetMask("Ground"));
                Vector3 position = enemy.transform.position;
                position.y = ground.collider ? ground.point.y : bounds.min.y;
                enemy.transform.position = position;
                if (enemy.TryGetComponent(out Rigidbody2D body)) body.position = position;
                capsule.enabled = false;
                if (enemy.TryGetComponent(out Animator thugAnimator))
                {
                    thugAnimator.Play("Base Layer.Die", 0, 0f);
                    thugAnimator.Update(0f);
                }
            }
            PlaySfx(knockoutClip ? knockoutClip : hitClip);

            if (thugsDefeated >= ThugCount)
            {
                BeginRescue();
            }
            else
            {
                SetObjective($"Defeat the thugs ({thugsDefeated}/{ThugCount})");
            }
        }

        private int ThugCount => thugs != null && thugs.Length > 0 ? thugs.Length : 2;


        // Changes the objective text (only when it actually changes).
        private void SetObjective(string text)
        {
            if (currentObjective == text) return;
            currentObjective = text;
            if (hud) hud.SetObjective(text);
        }

        // Changes the hint text at the bottom of the screen.
        private void SetHint(string text)
        {
            if (hintText) hintText.text = text;
            if (hintPanel) hintPanel.SetActive(!string.IsNullOrWhiteSpace(text));
        }

        // Plays a sound effect.
        private void PlaySfx(AudioClip clip)
        {
            if (!clip) return;
            if (!audioManager) audioManager = AudioManager.Instance;
            if (audioManager) audioManager.PlaySFX(clip);
        }
    }
}
