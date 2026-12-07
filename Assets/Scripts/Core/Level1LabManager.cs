using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level1LabManager : MonoBehaviour
    {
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

        private const float SuitRange = 2.1f;
        private const float ExitRange = 1.8f;
        private const float DummyRange = 1.5f;
        private bool jumped;
        private bool dummyHit;
        private bool suitWorn;
        private bool exitDoorOpened;
        private bool transitioning;
        private bool paused;
        private bool introDone;
        private string currentObjective;
        private int lastHealth;
        private Transform abilitySlots;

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
                if (abilitySlots) abilitySlots.gameObject.SetActive(!dialogue || !dialogue.playOnStart);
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
            if (dialogue && dialogue.playOnStart)
            {
                SetPlayerControl(false);
                dialogue.onDialogueEnd.AddListener(FinishIntro);
            }
            else
            {
                FinishIntro();
            }
            if (audioManager) audioManager.PlayMusic(null);
        }

        private void ApplyLabFixes()
        {
            ConfigureCamera();
            EnsureLeftBoundary();
            EnsureRightBoundary();
            FixExitDoor();
            ConfigureExitPrompt();
        }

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

        private void EnsureRightBoundary()
        {
            GameObject wall = GameObject.Find("Right Boundary");
            if (!wall) return;
            wall.transform.position = new Vector3(35.9f, 2f, 0f);
        }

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

        private void OnDestroy()
        {
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(FinishIntro);
            if (dummy)
            {
                dummy.Died -= HandleDummyDied;
                dummy.Damaged -= HandleEnemyDamaged;
            }
        }

        private void FinishIntro()
        {
            introDone = true;
            SetPlayerControl(true);
            if (abilitySlots) abilitySlots.gameObject.SetActive(true);
            SetObjective("Jump the cable");
        }

        private void Update()
        {
            if (transitioning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }
            if (paused || !player || !introDone || (dialogue && dialogue.IsPlaying)) return;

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
                else if (!labGate || labGate.IsOpen) StartCoroutine(ExitToMarket());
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

        private void HandleEnemyDamaged(EnemyHealth enemy)
        {
            if (enemy && !enemy.isDead) PlaySfx(hitClip);
        }

        private void WearSuit()
        {
            if (suitWorn) return;
            suitWorn = true;
            if (suitPrompt) suitPrompt.SetActive(false);
            if (suitDisplay) suitDisplay.Open();
            else if (suitPodRenderer && suitPodOpen) suitPodRenderer.sprite = suitPodOpen;
            if (controller) controller.SetColliderFeetOffset(0.015f);
            if (animator && heroController) animator.runtimeAnimatorController = heroController;
            if (playerRenderer && heroSprite) playerRenderer.sprite = heroSprite;
            if (abilities) abilities.hitDelay = 0.18f;
            PlaySfx(suitClip);
            SetObjective("Head to the lab exit");
            SetHint("E  -  EXIT TO MARKET");
            if (dialogue && bayram)
                dialogue.ShowBark(bayram, "It fits. The door leads to the market.", new Color(0.85f, 1f, 0.8f));
        }

        private IEnumerator ExitToMarket()
        {
            if (transitioning) yield break;
            transitioning = true;
            SetPlayerControl(false);
            if (labGate) labGate.Open();
            PlaySfx(suitClip);
            yield return Fade(0f, 1f, 0.35f);
            SceneManager.LoadScene("Level01_Market");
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
            SetPlayerControl(!paused && introDone && (!dialogue || !dialogue.IsPlaying));
        }

        private void SetObjective(string text)
        {
            if (currentObjective == text) return;
            currentObjective = text;
            if (hud) hud.SetObjective(text);
        }

        private void SetHint(string text)
        {
            if (hintText) hintText.text = text;
            if (hintPanel) hintPanel.SetActive(!string.IsNullOrWhiteSpace(text));
        }

        private void PlaySfx(AudioClip clip)
        {
            if (!clip) return;
            if (!audioManager) audioManager = AudioManager.Instance;
            if (audioManager) audioManager.PlaySFX(clip);
        }
    }
}
