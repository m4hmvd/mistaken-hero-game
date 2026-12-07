using System.Collections;
using System.Collections.Generic;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level1Manager : MonoBehaviour
    {
        private enum LevelStage
        {
            Intro,
            Jump,
            Punch,
            Suit,
            ExitLab,
            Market,
            Checkpoint,
            Thugs,
            Shopkeeper,
            Exit,
            Complete
        }

        [Header("Player")]
        public Transform player;
        public PlayerController controller;
        public PlayerHealth health;
        public PlayerAbilities abilities;
        public Animator playerAnimator;
        public RuntimeAnimatorController civilianController;
        public RuntimeAnimatorController heroController;
        public CameraFollow cameraFollow;

        [Header("HUD and UI")]
        public EinabHud hud;
        public DialogueManager dialogue;
        public GameObject completePanel;
        public TMP_Text completeStats;
        public Button playAgainButton;
        public GameObject pausePanel;
        public CanvasGroup transitionPanel;

        [Header("Portraits")]
        public Sprite asfourPortrait;
        public Sprite bayramPortrait;
        public Sprite einabPortrait;
        public Sprite shopkeeperPortrait;

        [Header("Lab")]
        public Transform trainingDeck;
        public Transform bayram;
        public float deckTop;
        public float deckLeft;
        public float deckRight;
        public EnemyHealth dummy;
        public Transform suitCase;
        public SpriteRenderer suitCaseRenderer;
        public Sprite openSuitCaseSprite;
        public GameObject suitPrompt;
        public Gate labGate;

        [Header("Street")]
        public Transform checkpoint;
        public Transform shopkeeper;
        public GameObject shopkeeperPrompt;
        public EnemyHealth[] thugs = new EnemyHealth[0];
        public Gate exitGate;
        public SpriteRenderer exitArchRenderer;
        public float exitX;
        public Level1Market market;

        [Header("Market")]
        public bool marketMode;
        public int marketVendorsRescued;
        public int marketVendorTotal;
        public float runStartTime;
        public int damageTaken;

        [Header("Audio")]
        public AudioManager audioManager;
        public AudioClip jumpClip;
        public AudioClip punchClip;
        public AudioClip hitClip;
        public AudioClip checkpointClip;
        public AudioClip pickupClip;
        public AudioClip suitClip;
        public AudioClip hurtClip;
        public AudioClip knockoutClip;
        public AudioClip victoryClip;
        public AudioClip marketMusic;

        [Header("Interaction")]
        public float interactRange = 1.6f;

        private LevelStage stage = LevelStage.Intro;
        private readonly HashSet<EnemyHealth> countedThugs = new HashSet<EnemyHealth>();
        private readonly List<GrapePickup> jujubePickups = new List<GrapePickup>();
        private bool dummyBroken;
        private bool suitWorn;
        private int jujubesCollected;
        private int totalJujubes;
        private bool exitUnlocked;
        private bool complete;
        private bool paused;
        private bool transitioning;
        private bool labExitTransitionStarted;
        private int thugsDefeated;
        private int lastHealth;
        private bool wasKnockedOut;

        private int ThugCount => thugs != null && thugs.Length > 0 ? thugs.Length : 2;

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
                if (!playerAnimator) playerAnimator = player.GetComponent<Animator>();
            }

            EinabHud activeHud = FindObjectOfType<EinabHud>();
            if (activeHud) hud = activeHud;
            else if (!hud) hud = FindObjectOfType<EinabHud>(true);
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (!audioManager) audioManager = AudioManager.Instance;
            if (!cameraFollow) cameraFollow = FindObjectOfType<CameraFollow>();
            if (!market) market = FindObjectOfType<Level1Market>();
            if (cameraFollow) cameraFollow.SetMaxX(8.9f);
            runStartTime = Time.time;
            marketMode = false;
            if (!bayram)
            {
                GameObject foundBayram = GameObject.Find("Dr. Bayram");
                if (foundBayram) bayram = foundBayram.transform;
            }

            if (health)
            {
                lastHealth = health.CurrentHealth;
                wasKnockedOut = health.IsKnockedOut;
            }

            if (playerAnimator && civilianController)
                playerAnimator.runtimeAnimatorController = civilianController;

            if (abilities)
            {
                abilities.allowSuperPunch = false;
                abilities.allowAirDash = false;
            }

            if (hud)
            {
                hud.SetLevel(EinabHud.Stage.AccidentalHero);
                hud.SetObjective("Talk to Dr. Bayram");
                FitHudObjective();
            }

            if (playAgainButton)
            {
                foreach (TMP_Text label in playAgainButton.GetComponentsInChildren<TMP_Text>(true))
                    label.raycastTarget = false;

                playAgainButton.onClick.AddListener(RestartLevel);
            }

            if (dummy)
            {
                dummy.Died += HandleDummyDied;
                dummy.Damaged += HandleEnemyDamaged;
            }

            if (thugs != null)
            {
                foreach (EnemyHealth thug in thugs)
                {
                    if (!thug) continue;
                    thug.hurtRecoveryDuration = 0.3f;
                    thug.Died += HandleThugDied;
                    thug.Damaged += HandleEnemyDamaged;
                }
            }

            foreach (GrapePickup pickup in FindObjectsOfType<GrapePickup>(true))
            {
                if (pickup.gameObject.scene != gameObject.scene || !pickup.IsOptionalCollectible) continue;
                jujubePickups.Add(pickup);
                pickup.Collected += CollectJujube;
            }

            totalJujubes = jujubePickups.Count;

            if (suitPrompt) suitPrompt.SetActive(false);
            if (shopkeeperPrompt) shopkeeperPrompt.SetActive(false);
            if (completePanel) completePanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);

            StartCoroutine(IntroSequence());
        }

        private void OnDestroy()
        {
            if (playAgainButton) playAgainButton.onClick.RemoveListener(RestartLevel);

            foreach (GrapePickup pickup in jujubePickups)
                if (pickup) pickup.Collected -= CollectJujube;

            if (dummy)
            {
                dummy.Died -= HandleDummyDied;
                dummy.Damaged -= HandleEnemyDamaged;
            }

            if (thugs == null) return;
            foreach (EnemyHealth thug in thugs)
            {
                if (!thug) continue;
                thug.Died -= HandleThugDied;
                thug.Damaged -= HandleEnemyDamaged;
            }
        }

        private void Update()
        {
            if (complete) return;
            if (transitioning) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }

            if (paused) return;
            if (dialogue && dialogue.IsPlaying) return;
            if (!player) return;
            if (player.position.y < -2.2f)
            {
                StartCoroutine(FallRespawn());
                return;
            }

            UpdateAudio();

            if (suitPrompt) suitPrompt.SetActive(stage == LevelStage.Suit && PlayerNear(suitCase));
            if (shopkeeperPrompt) shopkeeperPrompt.SetActive(stage == LevelStage.Shopkeeper && PlayerNear(shopkeeper));

            switch (stage)
            {
                case LevelStage.Jump:
                    if (controller && controller.IsGrounded &&
                        player.position.y > deckTop - 0.06f &&
                        player.position.x > deckLeft && player.position.x < deckRight)
                    {
                        if (dummyBroken) EnterSuitStage();
                        else EnterPunchStage();
                    }
                    break;

                case LevelStage.Punch:
                    if (dummyBroken) EnterSuitStage();
                    break;

                case LevelStage.Suit:
                    if (dummyBroken && PlayerNear(suitCase) && Input.GetKeyDown(KeyCode.E))
                        WearSuit();
                    break;

                case LevelStage.ExitLab:
                    if (!labExitTransitionStarted && player.position.x > 17.2f)
                    {
                        labExitTransitionStarted = true;
                        StartCoroutine(LabExitTransition());
                    }
                    break;

                case LevelStage.Market:
                    break;

                case LevelStage.Checkpoint:
                    if (checkpoint && player.position.x >= checkpoint.position.x - 0.2f)
                    {
                        stage = LevelStage.Thugs;
                        if (hud) hud.SetObjective($"Defeat thugs {thugsDefeated}/{ThugCount}");
                    }
                    break;

                case LevelStage.Thugs:
                    if (thugsDefeated >= ThugCount) EnterShopkeeperStage();
                    break;

                case LevelStage.Shopkeeper:
                    if (PlayerNear(shopkeeper) && Input.GetKeyDown(KeyCode.E))
                        RescueShopkeeper();
                    break;

                case LevelStage.Exit:
                    if (player.position.x >= exitX) CompleteLevel();
                    break;
            }
        }

        private IEnumerator IntroSequence()
        {
            yield return new WaitForSeconds(0.6f);

            if (dialogue)
            {
                dialogue.lines = new[]
                {
                    new DialogueLine { speaker = "Dr. Bayram", portrait = bayramPortrait, speakerTransform = bayram, bubbleHeight = 1.7f, text = "Asfour! That car came out of nowhere. The jujube formula saved you." },
                    new DialogueLine { speaker = "Asfour", portrait = asfourPortrait, speakerTransform = player, bubbleHeight = 1.5f, text = "Everything looks purple... and I feel strong." },
                    new DialogueLine { speaker = "Dr. Bayram", portrait = bayramPortrait, speakerTransform = bayram, bubbleHeight = 1.7f, text = "Good. Test the deck, then the dummy. Your suit is in the display case." }
                };
                dialogue.StartDialogue();
                yield return new WaitUntil(() => !dialogue.IsPlaying);
            }

            stage = LevelStage.Jump;
            if (hud) hud.SetObjective("Jump on the deck");
        }

        private void EnterPunchStage()
        {
            if (stage == LevelStage.Punch || stage == LevelStage.Suit || suitWorn) return;
            stage = LevelStage.Punch;
            if (hud) hud.SetObjective("Punch the dummy");
            PlaySfx(checkpointClip);
        }

        private void EnterSuitStage()
        {
            if (stage == LevelStage.Suit || suitWorn) return;
            stage = LevelStage.Suit;
            if (hud) hud.SetObjective("Wear the suit (E)");
            PlaySfx(checkpointClip);
        }

        private void EnterShopkeeperStage()
        {
            if (stage == LevelStage.Shopkeeper || stage == LevelStage.Exit) return;
            stage = LevelStage.Shopkeeper;
            if (hud) hud.SetObjective("Help shopkeeper");
            PlaySfx(checkpointClip);
        }

        private void WearSuit()
        {
            if (suitWorn) return;
            suitWorn = true;

            if (suitPrompt) suitPrompt.SetActive(false);
            if (suitCaseRenderer && openSuitCaseSprite)
                suitCaseRenderer.sprite = openSuitCaseSprite;
            if (labGate) labGate.Open();
            if (playerAnimator && heroController)
                playerAnimator.runtimeAnimatorController = heroController;

            PlaySfx(suitClip);
            stage = LevelStage.ExitLab;
            if (hud) hud.SetObjective("Exit the lab");

            StartCoroutine(PlayDialogue(new[]
            {
                new DialogueLine { speaker = "Einab Man", portrait = einabPortrait, speakerTransform = player, bubbleHeight = 1.5f, text = "This suit is awesome! Call me... Einab Man!" },
                new DialogueLine { speaker = "Dr. Bayram", portrait = bayramPortrait, speakerTransform = bayram, bubbleHeight = 1.7f, text = "The shutter is open. Go show the neighborhood what you can do!" }
            }, "Exit the lab"));
        }

        private void RescueShopkeeper()
        {
            if (exitUnlocked) return;
            exitUnlocked = true;

            if (shopkeeperPrompt) shopkeeperPrompt.SetActive(false);
            if (exitGate) exitGate.Open();
            if (exitArchRenderer) exitArchRenderer.color = new Color(0.78f, 1f, 0.78f, 1f);

            PlaySfx(checkpointClip);
            stage = LevelStage.Exit;
            if (hud) hud.SetObjective("Reach the exit");

            StartCoroutine(PlayDialogue(new[]
            {
                new DialogueLine { speaker = "Shopkeeper", portrait = shopkeeperPortrait, speakerTransform = shopkeeper, bubbleHeight = 2f, text = "Thank you for stopping those thugs! I thought they would wreck my shop." },
                new DialogueLine { speaker = "Einab Man", portrait = einabPortrait, speakerTransform = player, bubbleHeight = 1.5f, text = "Just another day for Einab Man! Stay safe, hajj." }
            }, "Reach the exit"));
        }

        private IEnumerator PlayDialogue(DialogueLine[] lines, string objectiveAfter)
        {
            if (dialogue)
            {
                dialogue.lines = lines;
                dialogue.StartDialogue();
                yield return new WaitUntil(() => !dialogue.IsPlaying);
            }

            if (hud && !string.IsNullOrEmpty(objectiveAfter))
                hud.SetObjective(objectiveAfter);
        }

        public void PlayerFell()
        {
            if (transitioning || complete) return;
            StartCoroutine(FallRespawn());
        }

        private IEnumerator LabExitTransition()
        {
            transitioning = true;
            SetPlayerControl(false);
            PlaySfx(suitClip);

            yield return Fade(0f, 1f, 0.25f);

            Vector2 target = new Vector2(19f, -1.585f);
            player.position = new Vector3(target.x, target.y, player.position.z);
            if (health)
            {
                Rigidbody2D body = health.GetComponent<Rigidbody2D>();
                if (body)
                {
                    body.position = target;
                    body.velocity = Vector2.zero;
                }
            }

            if (cameraFollow)
            {
                cameraFollow.SetMaxX(56.5f);
                cameraFollow.SnapToTarget();
            }

            yield return new WaitForSeconds(0.12f);
            yield return Fade(1f, 0f, 0.28f);

            transitioning = false;
            SetPlayerControl(true);
            stage = LevelStage.Market;
            if (audioManager && marketMusic) audioManager.PlayMusic(marketMusic);
            if (market) market.Begin();
            else if (hud) hud.SetObjective("Save the market");
        }

        private IEnumerator FallRespawn()
        {
            transitioning = true;
            SetPlayerControl(false);
            PlaySfx(hurtClip);

            yield return Fade(0f, 1f, 0.15f);
            if (health) health.RespawnAtCheckpoint();
            yield return new WaitForSeconds(0.08f);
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

        private void CompleteLevel()
        {
            if (complete) return;            complete = true;
            stage = LevelStage.Complete;

            if (controller) controller.enabled = false;
            if (abilities) abilities.enabled = false;

            if (health)
            {
                Rigidbody2D body = health.GetComponent<Rigidbody2D>();
                if (body) body.velocity = Vector2.zero;
            }

            if (hud) hud.SetObjective("LEVEL 1 COMPLETE");
            if (completeStats)
            {
                if (marketMode)
                {
                    float elapsed = Mathf.Max(0f, Time.time - runStartTime);
                    string rank = CalculateMarketRank(elapsed);
                    completeStats.fontSize = 30f;
                    completeStats.lineSpacing = 1.05f;
                    completeStats.text =
                        $"Vendors  {marketVendorsRescued} / {marketVendorTotal}\n" +
                        $"Jujubes  {jujubesCollected} / {totalJujubes}\n" +
                        $"Rank  {rank}\n" +
                        $"Time  {FormatTime(elapsed)}";
                }
                else
                {
                    completeStats.text = $"Jujube bunches  {jujubesCollected} / {totalJujubes}\nStreet Thugs  {thugsDefeated} / {ThugCount}";
                }
            }

            if (completePanel) completePanel.SetActive(true);
            PlaySfx(victoryClip);
            Time.timeScale = 0f;
        }

        public void OpenExitAfterMarket(DialogueLine[] lines)
        {
            StartCoroutine(OpenExitAfterMarketRoutine(lines));
        }

        private IEnumerator OpenExitAfterMarketRoutine(DialogueLine[] lines)
        {
            if (dialogue && lines != null && lines.Length > 0)
            {
                foreach (DialogueLine line in lines)
                {
                    if (line.speaker == "Shopkeeper") line.speakerTransform = shopkeeper;
                    else if (line.speaker == "Einab Man") line.speakerTransform = player;
                }

                dialogue.lines = lines;
                dialogue.StartDialogue();
                yield return new WaitUntil(() => !dialogue.IsPlaying);
            }

            exitUnlocked = true;
            if (exitGate) exitGate.Open();
            if (exitArchRenderer) exitArchRenderer.color = new Color(0.78f, 1f, 0.78f, 1f);
            if (hud) hud.SetObjective("Reach the exit");
            stage = LevelStage.Exit;
        }

        private string CalculateMarketRank(float elapsed)
        {
            int points = 0;
            if (marketVendorTotal <= 0 || marketVendorsRescued >= marketVendorTotal) points += 2;
            if (totalJujubes <= 0 || jujubesCollected >= totalJujubes) points += 2;
            if (damageTaken <= 0) points += 2;
            if (elapsed <= 420f) points += 1;
            if (elapsed <= 300f) points += 1;

            if (points >= 7) return "S";
            if (points >= 5) return "A";
            if (points >= 3) return "B";
            return "C";
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }

        private void HandleDummyDied(EnemyHealth enemy)
        {
            if (dummyBroken) return;
            dummyBroken = true;

            if (stage == LevelStage.Punch) EnterSuitStage();
        }

        private void HandleThugDied(EnemyHealth enemy)
        {
            if (!enemy || countedThugs.Contains(enemy)) return;
            countedThugs.Add(enemy);
            thugsDefeated++;

            DisableEnemy(enemy);
            PlaySfx(knockoutClip);

            if (hud) hud.SetObjective($"Defeat thugs {thugsDefeated}/{ThugCount}");
            if (thugsDefeated >= ThugCount) EnterShopkeeperStage();
        }

        private void HandleEnemyDamaged(EnemyHealth enemy)
        {
            if (enemy && !enemy.isDead) PlaySfx(hitClip);
        }

        private void DisableEnemy(EnemyHealth enemy)
        {
            GuardLogic guard = enemy.GetComponent<GuardLogic>();
            if (guard) guard.enabled = false;

            foreach (Collider2D collider in enemy.GetComponents<Collider2D>())
                collider.enabled = false;

            Rigidbody2D body = enemy.GetComponent<Rigidbody2D>();
            if (!body) return;
            body.velocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }

        public void CollectJujube()
        {
            if (totalJujubes <= 0) totalJujubes = 1;
            jujubesCollected = Mathf.Min(jujubesCollected + 1, totalJujubes);
            PlaySfx(pickupClip);

            if (hud)
            {
                hud.ShowInteraction($"Jujube bunches {jujubesCollected} / {totalJujubes}");
                StartCoroutine(HideJujubeToast());
            }
        }

        private IEnumerator HideJujubeToast()
        {
            yield return new WaitForSeconds(1.2f);
            if (hud && (!dialogue || !dialogue.IsPlaying))
                hud.HideInteraction();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PlayerHealth.ResetLives();
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
                SceneManager.LoadScene(active.buildIndex);
            else
                SceneManager.LoadScene(active.name);
        }

        private void TogglePause()
        {
            if (complete) return;

            paused = !paused;
            if (pausePanel) pausePanel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;

            if (controller)
                controller.enabled = !paused && (!dialogue || !dialogue.IsPlaying);

            if (abilities)
                abilities.enabled = !paused;
        }

        private void UpdateAudio()
        {
            if (health)
            {
                if (health.CurrentHealth < lastHealth)
                {
                    damageTaken += lastHealth - health.CurrentHealth;
                    PlaySfx(hurtClip);
                }

                bool knockedOut = health.IsKnockedOut;
                if (knockedOut && !wasKnockedOut) PlaySfx(knockoutClip);

                lastHealth = health.CurrentHealth;
                wasKnockedOut = knockedOut;
            }

            if (controller && controller.enabled && controller.IsGrounded &&
                Input.GetKeyDown(KeyCode.Space))
            {
                PlaySfx(jumpClip);
            }

            if (abilities && abilities.enabled && abilities.CanPunch &&
                Input.GetKeyDown(KeyCode.J))
            {
                PlaySfx(punchClip);
            }
        }

        private void FitHudObjective()
        {
            if (!hud) return;

            foreach (Text text in hud.GetComponentsInChildren<Text>(true))
            {
                if (text.name != "Goal") continue;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 14;
                text.resizeTextMaxSize = 24;
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (!clip) return;

            if (!audioManager) audioManager = AudioManager.Instance;
            if (audioManager) audioManager.PlaySFX(clip);
        }

        private bool PlayerNear(Transform target)
        {
            if (!target || !player) return false;
            return Vector2.Distance(player.position, target.position) <= interactRange;
        }
    }
}



