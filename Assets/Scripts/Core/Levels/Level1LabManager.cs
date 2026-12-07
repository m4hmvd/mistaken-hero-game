using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    // Runs the lab part of Level 1: jump the cable, punch the dummy, wear the suit, then leave through the door to the street.
    public sealed class Level1LabManager : MonoBehaviour
    {
        // Things this manager needs (set in the Inspector), grouped by area.
        [Header("Player")]
        public Transform player;
        public PlayerController controller;
        public PlayerHealth health;
        public PlayerAbilities abilities;
        public Animator animator;
        public SpriteRenderer playerRenderer;
        public RuntimeAnimatorController civilianController;
        public RuntimeAnimatorController heroController;
        public Sprite civilianSprite;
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

        [Header("Lab")]
        public EnemyHealth dummy;
        public Transform suitPod;
        public SpriteRenderer suitPodRenderer;
        public Sprite suitPodClosed;
        public Sprite suitPodOpen;
        public SuitDisplay suitDisplay;
        public GameObject suitPrompt;
        public Transform exitDoor;
        public GameObject exitPrompt;
        public Transform bayram;
        public Gate labGate;
        public Transform exitButton;

        [Header("Camera and audio")]
        public CameraFollow cameraFollow;
        public AudioManager audioManager;
        public AudioClip jumpClip;
        public AudioClip punchClip;
        public AudioClip hitClip;
        public AudioClip suitClip;
        public AudioClip hurtClip;
        public AudioClip knockoutClip;
        public AudioClip fallClip;
        [SerializeField] private AudioClip labMusic;
        [SerializeField] private Level1StreetManager market;

        // How close the player must be to use things, plus what the level remembers while it runs.
        private const float SuitRange = 2.1f;
        private const float ExitRange = 1.8f;
        private const float DummyRange = 1.5f;
        private bool jumped;
        private bool dummyHit;
        private bool suitWorn;
        private bool exitDoorOpened;
        private bool transitioning;
        private bool introDone;
        private string currentObjective;
        private int lastHealth;
        private Transform abilitySlots;

        // Before start: keep the game running at normal speed.
        private void Awake()
        {
            // Leave the market visible for scene editing. Its gameplay starts at the lab exit.
            if (market) market.transform.root.gameObject.SetActive(false);
        }

        // At start: find missing references, set up the HUD and the civilian look, and play the intro dialogue.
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
            }
            if (!hud) hud = FindObjectOfType<EinabHud>();
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (!cameraFollow) cameraFollow = FindObjectOfType<CameraFollow>();

            // Opening videos (Resources/Level1) play before the level. The intro dialogue waits until they finish.
            VideoClip firstVideo = Resources.Load<VideoClip>("Level1/Intro Video 1");
            VideoClip secondVideo = Resources.Load<VideoClip>("Level1/Intro Video 2");
            bool playOpening = health && (firstVideo || secondVideo);
            bool introDialogue = dialogue && dialogue.playOnStart;
            if (playOpening && dialogue) dialogue.playOnStart = false;
            if (!audioManager) audioManager = AudioManager.Instance;
            if (!bayram)
            {
                GameObject found = GameObject.Find("Dr. Bayram");
                if (found) bayram = found.transform;
            }

            if (health)
            {
                health.SetCheckpoint(player ? (Vector2)player.position : Vector2.zero);
                lastHealth = health.CurrentHealth;
            }

            if (hud)
            {
                hud.SetMaxHealth(health ? health.MaxHealth : 3);
                if (healthTrack && healthFill) hud.SetHealthBarSprites(healthTrack, healthFill);
                hud.SetPlayerLives(health ? health.Lives : 3);
                hud.SetLevel(EinabHud.Stage.AccidentalHero);
                SetObjective("Listen to Dr. Bayram");
                hud.HideBoss();
                HideAdvancedHudSlots();
                abilitySlots = hud.transform.Find("Abilities");
                if (abilitySlots) abilitySlots.gameObject.SetActive(!introDialogue && !playOpening);
                Transform heart = hud.transform.Find("Player/Health icon");
                if (heart) heart.gameObject.SetActive(false);
            }

            if (animator && civilianController) animator.runtimeAnimatorController = civilianController;
            if (playerRenderer && civilianSprite) playerRenderer.sprite = civilianSprite;

            ApplyLabFixes();
            ElectricCable.EnsureInstalled();

            if (suitPodRenderer) suitPodRenderer.sprite = suitPodClosed;
            if (suitPrompt) suitPrompt.SetActive(false);
            if (exitPrompt) exitPrompt.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);

            if (dummy)
            {
                dummy.Died += HandleDummyDied;
                dummy.Damaged += HandleEnemyDamaged;
            }

            SetHint(string.Empty);
            if (introDialogue)
            {
                SetPlayerControl(false);
                dialogue.onDialogueEnd.AddListener(FinishIntro);
            }
            else if (!playOpening)
            {
                FinishIntro();
            }

            if (playOpening)
            {
                SetPlayerControl(false);
                StartCoroutine(PlayOpening(firstVideo, secondVideo, introDialogue));
            }
            else if (audioManager) audioManager.PlayMusic(labMusic);
        }

        // Opening: video 1, then 3 seconds of black with "Later in Laboratory", then video 2, then the lab fades in.
        // A black cover stays up the whole time so the lab is never seen between the videos.
        private IEnumerator PlayOpening(VideoClip firstVideo, VideoClip secondVideo, bool thenDialogue)
        {
            var coverObject = new GameObject("Opening Cover", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            Canvas canvas = coverObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950; // above the HUD and dialogue, below the pause menu and the videos
            CanvasScaler scaler = coverObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            Image cover = coverObject.GetComponent<Image>();
            cover.color = Color.black;

            // The caption in the middle of the black screen.
            var captionObject = new GameObject("Opening Caption", typeof(RectTransform), typeof(Text));
            var captionRect = (RectTransform)captionObject.transform;
            captionRect.SetParent(coverObject.transform, false);
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
            Text caption = captionObject.GetComponent<Text>();
            caption.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            caption.fontSize = 64;
            caption.fontStyle = FontStyle.Bold;
            caption.alignment = TextAnchor.MiddleCenter;
            caption.color = new Color(1f, 0.9f, 0.68f);
            caption.raycastTarget = false;

            if (firstVideo) yield return CutscenePlayer.Play(this, health, firstVideo);

            caption.text = "Later in Laboratory";
            yield return new WaitForSecondsRealtime(3f);
            caption.text = string.Empty;

            if (secondVideo) yield return CutscenePlayer.Play(this, health, secondVideo);

            // Now the level starts: music on, fade the black cover away, then the intro dialogue.
            if (audioManager) audioManager.PlayMusic(labMusic);
            const float fadeTime = 0.5f;
            for (float time = 0f; time < fadeTime; time += Time.unscaledDeltaTime)
            {
                cover.color = new Color(0f, 0f, 0f, 1f - time / fadeTime);
                yield return null;
            }
            Destroy(coverObject);

            if (thenDialogue && dialogue) dialogue.StartDialogue();
            else FinishIntro();
        }

        // Small fixes for the lab scene (camera and invisible walls).
        private void ApplyLabFixes()
        {
            ConfigureCamera();
            EnsureLeftBoundary();
            EnsureRightBoundary();
            FixExitDoor();
            ConfigureExitPrompt();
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

        // Sets up the "Press E" prompt at the exit door.
        private void ConfigureExitPrompt()
        {
            if (!exitPrompt && exitDoor)
            {
                Transform prompt = exitDoor.Find("Lab Exit Prompt");
                if (prompt) exitPrompt = prompt.gameObject;
            }
            if (!exitPrompt) return;

            exitPrompt.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            exitPrompt.transform.localScale = Vector3.one * 0.65f;
            SpriteRenderer renderer = exitPrompt.GetComponent<SpriteRenderer>();
            if (renderer)
            {
                renderer.sortingLayerName = "Ground";
                renderer.sortingOrder = 38;
            }
            exitPrompt.SetActive(false);
        }

        // Keeps the camera inside the lab.
        private void ConfigureCamera()
        {
            Camera camera = cameraFollow ? cameraFollow.GetComponent<Camera>() : Camera.main;
            if (!camera) return;
            camera.orthographicSize = 3.8f;
            float halfWidth = camera.orthographicSize * camera.aspect;
            const float labWidth = 35.75f;
            float middle = labWidth * 0.5f;
            float minX = Mathf.Min(halfWidth, middle);
            float maxX = Mathf.Max(labWidth - halfWidth, middle);
            if (cameraFollow)
            {
                cameraFollow.SetBounds(new Vector2(minX, 2.85f), new Vector2(maxX, 2.85f));
                cameraFollow.SnapToTarget();
            }
        }

        // Adds an invisible wall on the left so the player cannot walk out of the lab.
        private void EnsureLeftBoundary()
        {
            GameObject wall = GameObject.Find("Left Boundary");
            if (!wall)
            {
                wall = new GameObject("Player Safety Wall");
                wall.layer = LayerMask.NameToLayer("Ground");
                BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.5f, 9f);
            }
            wall.transform.position = new Vector3(0.1f, 2f, 0f);
        }

        // Puts the lab's invisible right wall just behind the exit door, so the player can never go past the door.
        // There is exactly enough room to step through the open door (which starts the walk to the market).
        private void EnsureRightBoundary()
        {
            GameObject wall = GameObject.Find("Right Boundary");
            if (!wall) return;
            if (!exitDoor)
            {
                wall.transform.position = new Vector3(35.9f, 2f, 0f);
                return;
            }

            // How far the player's body reaches to the right of their position.
            Collider2D body = player ? player.GetComponent<Collider2D>() : null;
            float playerReach = body ? body.bounds.max.x - player.position.x : 0.6f;

            // The player leaves the lab once they pass this point (same number as in Update).
            float walkThroughX = exitDoor.position.x + 0.15f;
            float wallLeftEdge = walkThroughX + playerReach + 0.1f;

            BoxCollider2D box = wall.GetComponent<BoxCollider2D>();
            if (box)
            {
                box.size = new Vector2(box.size.x, 20f); // too tall to jump over
                wallLeftEdge += box.size.x * 0.5f - box.offset.x;
            }
            wall.transform.position = new Vector3(wallLeftEdge, 2f, 0f);
        }

        // Makes sure the exit door starts closed.
        private void FixExitDoor()
        {
            GameObject oldWall = GameObject.Find("Lab Exit Wall");
            if (oldWall) oldWall.SetActive(false);

            GameObject shutter = exitDoor ? exitDoor.gameObject : GameObject.Find("Lab Sliding Shutter");
            if (shutter && !shutter.GetComponent<Collider2D>())
            {
                BoxCollider2D blocker = shutter.AddComponent<BoxCollider2D>();
                blocker.size = new Vector2(0.4f, 3.2f);
                blocker.offset = new Vector2(0f, 1.6f);
            }
            if (!labGate && shutter) labGate = shutter.GetComponent<Gate>();
        }

        // Opens the exit door.
        private void OpenExitDoor()
        {
            if (exitDoorOpened) return;
            exitDoorOpened = true;
            if (exitButton)
            {
                LabDoorButton button = exitButton.GetComponent<LabDoorButton>();
                if (button) button.Press();
            }
            if (labGate) labGate.Open();
            if (exitPrompt) exitPrompt.SetActive(false);
            SetObjective("Walk through the door");
        }

        // Clean up event listeners when the scene closes.
        private void OnDestroy()
        {
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(FinishIntro);
            if (dummy)
            {
                dummy.Died -= HandleDummyDied;
                dummy.Damaged -= HandleEnemyDamaged;
            }
        }

        // Intro dialogue finished: give the player control.
        private void FinishIntro()
        {
            introDone = true;
            SetPlayerControl(true);
            if (abilitySlots) abilitySlots.gameObject.SetActive(true);
            SetObjective("Jump the cable");
        }

        // Every frame: catch falls, show the right hint and prompt, and react to E presses.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (transitioning) return;
            if (!player || !introDone || (dialogue && dialogue.IsPlaying)) return;

            if (health && health.IsKnockedOut) return;

            if (player.position.y < -1.5f)
            {
                StartCoroutine(RespawnRoutine());
                return;
            }

            if (hud && health && health.CurrentHealth < lastHealth)
            {
                lastHealth = health.CurrentHealth;
            }

            bool nearSuit = suitPod && Vector2.Distance(player.position, suitPod.position) <= SuitRange;
            bool nearExit = exitDoor && Vector2.Distance(player.position, exitDoor.position) <= ExitRange;
            bool nearDummy = dummy && Vector2.Distance(player.position, dummy.transform.position) <= DummyRange;

            if (suitPrompt) suitPrompt.SetActive(dummyHit && !suitWorn && nearSuit);
            if (exitPrompt) exitPrompt.SetActive(suitWorn && !exitDoorOpened && nearExit);

            if (dummyHit && !suitWorn && nearSuit && Input.GetKeyDown(KeyCode.E))
                WearSuit();
            else if (suitWorn && nearExit && Input.GetKeyDown(KeyCode.E))
            {
                if (!exitDoorOpened) OpenExitDoor();
            }

            if (exitDoorOpened)
            {
                float walkThroughX = exitDoor ? exitDoor.position.x + 0.15f : 33f;
                if (player.position.x > walkThroughX) StartCoroutine(ExitToMarket());
            }

            if (!jumped && controller && controller.IsGrounded && player.position.x > 20.2f)
            {
                jumped = true;
                SetObjective("Punch the dummy with J");
            }

            if (!jumped)
                SetHint("SPACE  -  JUMP OVER THE EXPOSED CABLE");
            else if (!dummyHit && nearDummy)
                SetHint("J  -  PUNCH THE DUMMY");
            else if (!dummyHit)
                SetHint("FIND THE DUMMY AND PRESS J");
            else if (!suitWorn && nearSuit)
                SetHint("E  -  WEAR THE PROTOTYPE SUIT");
            else if (!suitWorn)
                SetHint("FIND THE PROTOTYPE SUIT DISPLAY");
            else if (nearExit)
                SetHint("E  -  EXIT TO MARKET");
            else
                SetHint("REACH THE LAB EXIT");

            if (!jumped)
                SetObjective("Jump the cable");
        }

        // The dummy was broken: the suit becomes available.
        private void HandleDummyDied(EnemyHealth enemy)
        {
            if (dummyHit) return;
            dummyHit = true;
            SetObjective("Put on the suit");
            SetHint("THE DUMMY IS DOWN  -  FIND THE SUIT");
            PlaySfx(knockoutClip);
            if (dialogue && bayram)
                dialogue.ShowBark(bayram, "Good hit. Try the suit in the display pod.", new Color(1f, 0.9f, 0.65f));
        }

        // The dummy was hit (used for the objective).
        private void HandleEnemyDamaged(EnemyHealth enemy)
        {
            if (enemy && !enemy.isDead) PlaySfx(hitClip);
        }

        // Puts on the hero suit: changes the player's look and controls.
        private void WearSuit()
        {
            if (suitWorn) return;
            suitWorn = true;
            if (suitPrompt) suitPrompt.SetActive(false);
            if (suitDisplay) suitDisplay.Open();
            else if (suitPodRenderer && suitPodOpen) suitPodRenderer.sprite = suitPodOpen;
            if (controller)
            {
                if (controller.CrouchKey == KeyCode.None) controller.CrouchKey = KeyCode.LeftControl;
                controller.SetColliderFeetOffset(0.015f);
            }
            if (animator && heroController) animator.runtimeAnimatorController = heroController;
            if (playerRenderer && heroSprite) playerRenderer.sprite = heroSprite;
            if (abilities) abilities.hitDelay = 0.18f;
            PlaySfx(suitClip);
            SetObjective("Head to the lab exit");
            SetHint("E  -  EXIT TO MARKET");
            if (dialogue && bayram)
                dialogue.ShowBark(bayram, "It fits. The door leads to the market.", new Color(0.85f, 1f, 0.8f));
        }

        // Walks the player out of the lab and hands over to the street section.
        private IEnumerator ExitToMarket()
        {
            if (transitioning || !market) yield break;
            transitioning = true;
            SetPlayerControl(false);
            PlaySfx(suitClip);
            yield return Fade(0f, 1f, 0.35f);

            market.transform.root.gameObject.SetActive(true);
            yield return null;
            yield return Fade(1f, 0f, 0.25f);
            SetPlayerControl(true);
            enabled = false;
        }

        // After falling: fade, move the player back to the checkpoint, fade in.
        private IEnumerator RespawnRoutine()
        {
            if (transitioning) yield break;
            transitioning = true;
            SetPlayerControl(false);
            PlaySfx(fallClip);
            yield return Fade(0f, 1f, 0.18f);
            health.Fall();
            yield return new WaitWhile(() => health.IsKnockedOut);
            yield return new WaitForSeconds(0.05f);
            yield return Fade(1f, 0f, 0.25f);
            transitioning = false;
            SetPlayerControl(true);
        }

        // Turns the player's movement and attacks on or off together.
        private void SetPlayerControl(bool value)
        {
            if (controller) controller.enabled = value;
            if (abilities) abilities.enabled = value;
        }

        // Fades the screen cover between two see-through amounts.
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
