using System.Collections;
using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level1MarketManager : MonoBehaviour
    {
        [Header("Player")]
        public Transform player;
        public PlayerController controller;
        public PlayerHealth health;
        public PlayerAbilities abilities;
        public Animator animator;
        public SpriteRenderer playerRenderer;
        public RuntimeAnimatorController heroController;
        public Sprite heroSprite;

        [Header("UI")]
        public EinabHud hud;
        public DialogueManager dialogue;
        public TMP_Text hintText;
        public GameObject hintPanel;
        public GameObject pausePanel;
        public CanvasGroup transitionPanel;
        public Sprite healthTrack;
        public Sprite healthFill;
        public Sprite omSabahPortrait;
        public Sprite asfourPortrait;

        [Header("Street")]
        public CameraFollow cameraFollow;
        public AudioManager audioManager;
        public AudioClip marketMusic;
        public AudioClip punchClip;
        public AudioClip hitClip;
        public AudioClip checkpointClip;
        public AudioClip gateClip;
        public AudioClip victoryClip;
        public AudioClip fallClip;

        [Header("Om Sabah")]
        public Transform omSabah;
        public Animator omSabahAnimator;
        public GameObject omSabahPrompt;

        [Header("Blue Thug")]
        public EnemyHealth thug;
        public GuardLogic thugGuard;
        public SpriteRenderer thugRenderer;
        public GameObject thugWarning;

        [Header("Crate and crouch")]
        public CarryCrate crate;
        public BasketThrower basketThrower;

        [Header("Puzzle")]
        public PuzzlePin pin;
        public EnemyHealth pinHealth;
        public GameObject pinPrompt;
        public Transform lever;
        public SpriteRenderer leverRenderer;
        public Sprite leverUp;
        public Sprite leverDown;
        public GameObject leverPrompt;
        public Gate innerGate;

        [Header("Mini-boss")]
        public EnemyHealth bossHealth;
        public CrateCrusherBoss boss;
        public MiniBossHealthBar bossBar;

        [Header("Finish")]
        public Transform cart;
        public GameObject cartPrompt;
        public Transform parcel;
        public GameObject parcelPrompt;
        public Gate finalGate;
        public GameObject finalPrompt;
        public Transform bossCheckpoint;

        private const float OmRange = 2.0f;
        private const float CrateRange = 1.8f;
        private const float PinRange = 1.5f;
        private const float LeverRange = 1.6f;
        private const float CartRange = 2.1f;
        private const float ParcelRange = 1.7f;
        private const float FinalRange = 2.1f;

        private bool thugDefeated;
        private bool omTalked;
        private bool cratePlaced;
        private bool pinHit;
        private bool leverPulled;
        private bool bossStarted;
        private bool bossDefeated;
        private bool cartRecovered;
        private bool clueRead;
        private bool transitioning;
        private bool paused;
        private bool omBarkShown;
        private string currentObjective;
        private int lastHealth;

        private void Start()
        {
            Time.timeScale = 1f;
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
                player.position = new Vector3(1.09f, 0f, 0f);
                player.localScale = Vector3.one;
            }
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (!cameraFollow) cameraFollow = FindObjectOfType<CameraFollow>();
            if (!audioManager) audioManager = AudioManager.Instance;

            if (controller)
            {
                controller.moveSpeed = 5f;
                controller.jumpHeight = 8.5f;
                controller.blockJump = false;
                controller.CrouchKey = KeyCode.S;
            }

            if (abilities)
            {
                abilities.allowSuperPunch = false;
                abilities.allowAirDash = false;
                abilities.blockPunch = false;
                abilities.attackOffset = new Vector2(0.72f, 0f);
                abilities.attackRadius = 0.62f;
                abilities.hitDelay = 0.04f;
            }

            if (health)
            {
                health.ConfigureMaxHealth(3);
                health.SetCheckpoint(player ? (Vector2)player.position : Vector2.zero);
                lastHealth = health.CurrentHealth;
            }

            if (hud)
            {
                hud.SetMaxHealth(3);
                if (healthTrack && healthFill) hud.SetHealthBarSprites(healthTrack, healthFill);
                hud.SetLevel(EinabHud.Stage.AccidentalHero);
                SetObjective("Defeat the Blue Thug near Om Sabah.");
                hud.HideBoss();
            }
            if (cart) cart.gameObject.SetActive(false);
            if (parcel) parcel.gameObject.SetActive(false);

            if (animator && heroController) animator.runtimeAnimatorController = heroController;
            if (playerRenderer && heroSprite) playerRenderer.sprite = heroSprite;

            if (cameraFollow)
            {
                cameraFollow.SetBounds(new Vector2(8.89f, 2.5f), new Vector2(40.33f, 2.5f));
                cameraFollow.SnapToTarget();
            }

            if (omSabahPrompt) omSabahPrompt.SetActive(false);
            if (pinPrompt) pinPrompt.SetActive(false);
            if (leverPrompt) leverPrompt.SetActive(false);
            if (cartPrompt) cartPrompt.SetActive(false);
            if (parcelPrompt) parcelPrompt.SetActive(false);
            if (finalPrompt) finalPrompt.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
            if (basketThrower) basketThrower.active = false;
            if (leverRenderer) leverRenderer.sprite = leverUp;

            if (thug)
            {
                thug.ConfigureHealth(2);
                thug.IsInvulnerable = false;
                thug.Died += HandleThugDied;
                thug.Damaged += HandleThugDamaged;
            }
            if (thugGuard)
            {
                thugGuard.isActive = true;
                thugGuard.warning = thugWarning ? thugWarning.GetComponent<SpriteRenderer>() : null;
            }

            if (pinHealth)
            {
                pinHealth.ConfigureHealth(1);
                pinHealth.IsInvulnerable = false;
                pinHealth.Died += HandlePinDied;
            }
            if (pin) pin.Hit += HandlePinHit;

            if (bossHealth)
            {
                bossHealth.ConfigureHealth(4);
                bossHealth.IsInvulnerable = true;
                bossHealth.Died += HandleBossDied;
                bossHealth.Damaged += HandleBossDamaged;
            }
            if (bossBar) bossBar.Hide();

            if (crate)
            {
                crate.canPickUp = false;
                crate.enabled = true;
                crate.Placed += HandleCratePlaced;
            }

            SetHint("FIND THE BLUE THUG NEAR OM SABAH");
            if (audioManager && marketMusic) audioManager.PlayMusic(marketMusic);
            StartCoroutine(IntroBark());
        }

        private IEnumerator IntroBark()
        {
            yield return new WaitForSeconds(0.5f);
            if (dialogue && omSabah && !thugDefeated)
                dialogue.ShowBark(omSabah, "Help! This thug is robbing my stall!", new Color(1f, 0.9f, 0.72f));
        }


        private void OnDestroy()
        {
            if (thug)
            {
                thug.Died -= HandleThugDied;
                thug.Damaged -= HandleThugDamaged;
            }
            if (pinHealth) pinHealth.Died -= HandlePinDied;
            if (pin) pin.Hit -= HandlePinHit;
            if (bossHealth)
            {
                bossHealth.Died -= HandleBossDied;
                bossHealth.Damaged -= HandleBossDamaged;
            }
            if (crate) crate.Placed -= HandleCratePlaced;
        }

        private void Update()
        {
            if (transitioning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }
            if (paused) return;
            if (!player) return;

            if (player.position.y < -3.2f)
            {
                StartCoroutine(RespawnRoutine());
                return;
            }

            if (health && health.CurrentHealth < lastHealth) lastHealth = health.CurrentHealth;

            if (!thugDefeated)
            {
                SetObjective("Defeat the Blue Thug near Om Sabah.");
                bool nearThug = thug && Vector2.Distance(player.position, thug.transform.position) <= 4.2f;
                SetHint(nearThug ? "J  -  WAIT FOR THE THUG TO RECOVER, THEN PUNCH" : "FIND THE BLUE THUG NEAR OM SABAH");
                if (thug && thug.isDead) HandleThugDied(thug);
                return;
            }

            if (!omTalked)
            {
                SetObjective("Press E to talk to Om Sabah.");
                bool near = omSabah && Vector2.Distance(player.position, omSabah.position) <= OmRange;
                if (omSabahPrompt) omSabahPrompt.SetActive(near);
                SetHint(near ? "E  -  TALK TO OM SABAH" : "FIND OM SABAH AT HER STALL");
                if (near && Input.GetKeyDown(KeyCode.E))
                    StartCoroutine(OmSabahDialogue());
                return;
            }

            if (!cratePlaced)
            {
                if (omSabahPrompt) omSabahPrompt.SetActive(false);
                SetObjective("Carry the crate to the marked step and place it.");
                if (crate)
                {
                    crate.canPickUp = true;
                    if (crate.IsPlaced)
                    {
                        cratePlaced = true;
                    }
                    else if (!crate.IsCarried && crate.transform.position.y < 0.2f &&
                             crate.transform.position.x >= crate.placementMinX &&
                             crate.transform.position.x <= crate.placementMaxX)
                    {
                        cratePlaced = true;
                        crate.canPickUp = false;
                    }

                    if (!cratePlaced)
                    {
                        bool near = Vector2.Distance(player.position, crate.transform.position) <= CrateRange;
                        SetHint(crate.IsCarried
                            ? (player.position.x >= crate.placementMinX && player.position.x <= crate.placementMaxX
                                ? "E  -  PLACE CRATE AT THE MARKER"
                                : "E  -  DROP THE CRATE")
                            : (near ? "E  -  PICK UP THE WOODEN CRATE" : "CARRY THE CRATE TO THE MARKED STEP"));
                    }
                }
                if (cratePlaced) SetObjective("Open the inner souk gate.");
                return;
            }

            if (!pinHit)
            {
                if (player.position.x < 23.55f)
                {
                    SetObjective("Use the crate to climb the awnings and cross the street gap.");
                    SetHint(player.position.x < 17.1f
                        ? "JUMP ON THE CRATE, THEN ONTO THE AWNING"
                        : "JUMP ACROSS THE AWNINGS OVER THE PIT");
                    if (basketThrower) basketThrower.active = false;
                    return;
                }
                SetObjective("Crouch through the awning, then jump to the raised pin.");
                bool inPassage = player.position.x > 24.0f && player.position.x < 28.35f;
                bool nearPin = pin && Vector2.Distance(player.position, pin.transform.position) <= PinRange;
                if (pinPrompt) pinPrompt.SetActive(!inPassage && nearPin);
                if (inPassage)
                {
                    SetHint(controller && controller.IsCrouching
                        ? "KEEP HOLDING S  -  WATCH FOR THE BASKET"
                        : "HOLD S  -  CROUCH UNDER THE LOW AWNING");
                }
                else if (nearPin)
                {
                    SetHint("J  -  PUNCH THE RED LOCKING PIN");
                }
                else
                {
                    SetHint("JUMP ONTO THE RAISED STEP AND PUNCH THE PIN");
                }

                if (basketThrower)
                    basketThrower.active = player.position.x > 24.4f && player.position.x < 30.2f;
                return;
            }

            if (!leverPulled)
            {
                SetObjective("Press E at the lever to open the inner gate.");
                bool onStep = controller && controller.IsGrounded && player.position.y > 0.35f;
                bool near = lever && Vector2.Distance(player.position, lever.position) <= LeverRange;
                if (leverPrompt) leverPrompt.SetActive(onStep && near);
                SetHint(onStep && near ? "E  -  PULL THE LEVER" : "JUMP ONTO THE STEP AND PULL THE LEVER");
                if (onStep && near && Input.GetKeyDown(KeyCode.E))
                    PullLever();
                return;
            }

            if (!bossStarted)
            {
                SetObjective("Enter the old souk arena.");
                SetHint("WALK INTO THE OLD SOUK ARENA");
                if (player.position.x > 34.25f) StartBoss();
                return;
            }

            if (!bossDefeated)
            {
                SetObjective("Defeat the Crate Crusher. Punch during recovery.");
                SetHint("J  -  PUNCH DURING THE MINI-BOSS RECOVERY");
                return;
            }

            if (!cartRecovered)
            {
                SetObjective("Press E beside the cart to return it to Om Sabah.");
                bool near = cart && Vector2.Distance(player.position, cart.position) <= CartRange;
                if (cartPrompt) cartPrompt.SetActive(near);
                SetHint(near ? "E  -  RETURN OM SABAH'S CART" : "RECOVER OM SABAH'S CART");
                if (near && Input.GetKeyDown(KeyCode.E)) RecoverCart();
                return;
            }

            if (!clueRead)
            {
                SetObjective("Inspect the Scorpion-marked parcel with E.");
                bool near = parcel && Vector2.Distance(player.position, parcel.position) <= ParcelRange;
                if (parcelPrompt) parcelPrompt.SetActive(near);
                SetHint(near ? "E  -  INSPECT THE SCORPION PARCEL" : "FIND THE SCORPION-MARKED PARCEL");
                if (near && Input.GetKeyDown(KeyCode.E)) ReadClue();
                return;
            }

            SetObjective("Press E at the final gate to enter Level 2.");
            bool nearGate = finalGate && Vector2.Distance(player.position, finalGate.transform.position) <= FinalRange;
            if (finalPrompt) finalPrompt.SetActive(nearGate);
            SetHint(nearGate ? "E  -  ENTER LEVEL 2" : "REACH THE FINAL GATE");
            if (nearGate && Input.GetKeyDown(KeyCode.E)) FinishLevel();
        }

        private void HandleThugDamaged(EnemyHealth enemy)
        {
            if (!enemy || enemy.isDead) return;
            if (punchClip && AudioManager.Instance) AudioManager.Instance.PlaySFX(punchClip);
        }

        private void HandleThugDied(EnemyHealth enemy)
        {
            if (thugDefeated) return;
            thugDefeated = true;
            PlaySfx(hitClip);
            if (thugGuard)
            {
                thugGuard.enabled = false;
                if (thugGuard.warning) thugGuard.warning.enabled = false;
            }
            if (thug)
            {
                foreach (Collider2D col in thug.GetComponents<Collider2D>()) col.enabled = false;
                Rigidbody2D body = thug.GetComponent<Rigidbody2D>();
                if (body) body.bodyType = RigidbodyType2D.Kinematic;
            }
            if (omSabah && dialogue && !omBarkShown)
            {
                omBarkShown = true;
                dialogue.ShowBark(omSabah, "You showed him! Please, come here!", new Color(1f, 0.9f, 0.7f));
            }
            SetObjective("Press E to talk to Om Sabah.");
            SetHint("E  -  TALK TO OM SABAH");
        }

        private IEnumerator OmSabahDialogue()
        {
            if (omSabahPrompt) omSabahPrompt.SetActive(false);
            if (dialogue)
            {
                dialogue.lines = new[]
                {
                    new DialogueLine { speaker = "Om Sabah", portrait = omSabahPortrait, speakerTransform = omSabah, speakerAnimator = omSabahAnimator, bubbleHeight = 1.9f, text = "They took my jujube cart. Please bring it back! The Crate Crusher keeps it near the old souk." },
                    new DialogueLine { speaker = "Asfour", portrait = asfourPortrait, speakerTransform = player, bubbleHeight = 1.6f, text = "I'll get your cart back. First, I need to get past that gate." }
                };
                dialogue.StartDialogue();
                yield return new WaitUntil(() => !dialogue.IsPlaying);
            }
            omTalked = true;
            if (crate) crate.canPickUp = true;
            SetObjective("Carry the crate to the marked step and place it.");
            SetHint("E  -  PICK UP THE WOODEN CRATE");
        }

        private void HandleCratePlaced()
        {
            if (cratePlaced) return;
            cratePlaced = true;
            PlaySfx(checkpointClip);
            SetObjective("Open the inner souk gate.");
            SetHint("HOLD S  -  CROUCH UNDER THE LOW AWNING");
        }

        private void HandlePinDied(EnemyHealth enemy)
        {
            if (pinHit) return;
            pinHit = true;
            if (pinPrompt) pinPrompt.SetActive(false);
            if (basketThrower) basketThrower.active = false;
            PlaySfx(hitClip);
            SetObjective("Press E at the lever to open the inner gate.");
            SetHint("E  -  PULL THE LEVER");
        }

        private void HandlePinHit()
        {
            if (pinHit) return;
            pinHit = true;
            if (pinPrompt) pinPrompt.SetActive(false);
            if (basketThrower) basketThrower.active = false;
            PlaySfx(hitClip);
            SetObjective("Press E at the lever to open the inner gate.");
            SetHint("E  -  PULL THE LEVER");
        }

        private void PullLever()
        {
            if (leverPulled) return;
            leverPulled = true;
            if (leverRenderer) leverRenderer.sprite = leverDown;
            if (leverPrompt) leverPrompt.SetActive(false);
            if (innerGate) innerGate.Open();
            PlaySfx(gateClip);
            if (health && bossCheckpoint) health.SetCheckpoint(bossCheckpoint.position);
            SetObjective("Enter the old souk arena.");
            SetHint("WALK INTO THE OLD SOUK ARENA");
        }

        private void StartBoss()
        {
            if (bossStarted) return;
            bossStarted = true;
            if (bossHealth) bossHealth.IsInvulnerable = false;
            if (boss) boss.BeginFight();
            if (bossBar) bossBar.Show();
            PlaySfx(gateClip);
            SetObjective("Defeat the Crate Crusher. Punch during recovery.");
            SetHint("J  -  PUNCH DURING THE MINI-BOSS RECOVERY");
            if (dialogue && boss)
                dialogue.ShowBark(boss.transform, "You want this market? Come and take it!", new Color(1f, 0.55f, 0.45f));
            if (cameraFollow) cameraFollow.Shake(0.2f, 0.3f);
        }

        private void HandleBossDamaged(EnemyHealth enemy)
        {
            if (bossBar) bossBar.Show();
        }

        private void HandleBossDied(EnemyHealth enemy)
        {
            if (bossDefeated) return;
            bossDefeated = true;
            if (bossBar) bossBar.Hide();
            PlaySfx(victoryClip);
            if (cameraFollow) cameraFollow.Shake(0.3f, 0.45f);
            SetObjective("Press E beside the cart to return it to Om Sabah.");
            SetHint("RECOVER OM SABAH'S CART");
            if (cart && !cart.gameObject.activeSelf) cart.gameObject.SetActive(true);
        }

        private void RecoverCart()
        {
            if (cartRecovered) return;
            cartRecovered = true;
            if (cartPrompt) cartPrompt.SetActive(false);
            if (cart)
            {
                StartCoroutine(CartReturn());
            }
            PlaySfx(checkpointClip);
            if (parcel) parcel.gameObject.SetActive(true);
            SetObjective("Inspect the Scorpion-marked parcel with E.");
            SetHint("FIND THE SCORPION-MARKED PARCEL");
            if (dialogue && player)
                dialogue.ShowBark(player, "Cart secured. Now what is this parcel?", new Color(0.86f, 1f, 0.82f));
        }

        private IEnumerator CartReturn()
        {
            Vector3 start = cart.position;
            float elapsed = 0f;
            while (elapsed < 0.55f)
            {
                elapsed += Time.deltaTime;
                cart.position = start + Vector3.up * Mathf.Sin(Mathf.Clamp01(elapsed / 0.55f) * Mathf.PI) * 0.12f;
                yield return null;
            }
            cart.gameObject.SetActive(false);
        }

        private void ReadClue()
        {
            if (clueRead) return;
            clueRead = true;
            if (parcelPrompt) parcelPrompt.SetActive(false);
            PlaySfx(hitClip);
            SetObjective("Press E at the final gate to enter Level 2.");
            SetHint("E  -  ENTER LEVEL 2");
            if (dialogue && player)
                dialogue.ShowBark(player, "A Scorpion-marked parcel... this leads to the rooftops. Level 2 is close.", new Color(1f, 0.88f, 0.62f));
        }

        private void FinishLevel()
        {
            if (transitioning) return;
            transitioning = true;
            SetPlayerControl(false);
            if (finalGate) finalGate.Open();
            PlaySfx(gateClip);
            StartCoroutine(FinishRoutine());
        }

        private IEnumerator FinishRoutine()
        {
            yield return Fade(0f, 1f, 0.5f);
            SceneManager.LoadScene("Level02");
        }

        private IEnumerator RespawnRoutine()
        {
            if (transitioning) yield break;
            transitioning = true;
            SetPlayerControl(false);
            PlaySfx(fallClip);
            yield return Fade(0f, 1f, 0.18f);
            if (health) health.RespawnAtCheckpoint();
            yield return new WaitForSeconds(0.05f);
            yield return Fade(1f, 0f, 0.25f);
            transitioning = false;
            SetPlayerControl(true);
        }

        private void SetPlayerControl(bool value)
        {
            if (controller) controller.enabled = value;
            if (abilities) abilities.enabled = value;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (!transitionPanel) yield break;
            transitionPanel.gameObject.SetActive(true);
            transitionPanel.alpha = from;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transitionPanel.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            transitionPanel.alpha = to;
            if (to <= 0.001f) transitionPanel.gameObject.SetActive(false);
        }

        private void TogglePause()
        {
            paused = !paused;
            if (pausePanel) pausePanel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;
            if (controller) controller.enabled = !paused;
            if (abilities) abilities.enabled = !paused;
        }

        private void SetObjective(string text)
        {
            if (currentObjective == text) return;
            currentObjective = text;
            if (hud) hud.SetObjective(text);
        }

        private void SetHint(string text)
        {
            if (hintPanel) hintPanel.SetActive(!string.IsNullOrWhiteSpace(text));
            if (hintText) hintText.text = text;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (!clip) return;
            if (!audioManager) audioManager = AudioManager.Instance;
            if (audioManager) audioManager.PlaySFX(clip);
        }
    }
}
