using System.Collections;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public GameObject suitPrompt;
        public Transform exitDoor;
        public GameObject exitPrompt;
        public Transform bayram;
        public Gate labGate;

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
        private bool transitioning;
        private bool paused;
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

            if (player)
            {
                player.position = new Vector3(1.9f, 0f, 0f);
                player.localScale = Vector3.one;
            }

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
                abilities.hitDelay = 0.08f;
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
                SetObjective("Jump over the exposed floor cable.");
                hud.HideBoss();
            }

            if (animator && civilianController) animator.runtimeAnimatorController = civilianController;
            if (playerRenderer && civilianSprite) playerRenderer.sprite = civilianSprite;

            if (cameraFollow)
            {
                cameraFollow.SetBounds(new Vector2(8.89f, 2.5f), new Vector2(26.27f, 2.5f));
                cameraFollow.SnapToTarget();
            }

            if (suitPodRenderer) suitPodRenderer.sprite = suitPodClosed;
            if (suitPrompt) suitPrompt.SetActive(false);
            if (exitPrompt) exitPrompt.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);

            if (dummy)
            {
                dummy.Died += HandleDummyDied;
                dummy.Damaged += HandleEnemyDamaged;
            }

            SetHint("A / D MOVE  -  SPACE JUMP");
            if (audioManager) audioManager.PlayMusic(null);
        }

        private void OnDestroy()
        {
            if (dummy)
            {
                dummy.Died -= HandleDummyDied;
                dummy.Damaged -= HandleEnemyDamaged;
            }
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

            if (hud && health && health.CurrentHealth < lastHealth)
            {
                lastHealth = health.CurrentHealth;
            }

            bool nearSuit = suitPod && Vector2.Distance(player.position, suitPod.position) <= SuitRange;
            bool nearExit = exitDoor && Vector2.Distance(player.position, exitDoor.position) <= ExitRange;
            bool nearDummy = dummy && Vector2.Distance(player.position, dummy.transform.position) <= DummyRange;

            if (suitPrompt) suitPrompt.SetActive(!suitWorn && nearSuit);
            if (exitPrompt) exitPrompt.SetActive(suitWorn && nearExit);

            if (!suitWorn && nearSuit && Input.GetKeyDown(KeyCode.E))
            {
                if (!dummyHit)
                {
                    SetHint("TEST THE DUMMY FIRST");
                }
                else
                {
                    WearSuit();
                }
            }

            if (suitWorn && nearExit && Input.GetKeyDown(KeyCode.E))
            {
                StartCoroutine(ExitToMarket());
            }

            if (!jumped && controller && controller.IsGrounded && player.position.x > 5.9f)
            {
                jumped = true;
                SetObjective("Find the dummy and press J to punch it.");
            }

            if (!jumped)
                SetHint("SPACE  -  JUMP OVER THE EXPOSED CABLE");
            else if (!dummyHit && nearDummy)
                SetHint("J  -  PUNCH ME!");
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
                SetObjective("Jump over the exposed floor cable.");
        }

        private void HandleDummyDied(EnemyHealth enemy)
        {
            if (dummyHit) return;
            dummyHit = true;
            SetObjective("Press E beside the display pod to wear the suit.");
            SetHint("THE DUMMY IS DOWN  -  FIND THE SUIT");
            PlaySfx(knockoutClip);
            if (dialogue && bayram)
                dialogue.ShowBark(bayram, "Now the suit, Asfour. The display pod is ready.", new Color(1f, 0.9f, 0.65f));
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
            if (suitPodRenderer && suitPodOpen) suitPodRenderer.sprite = suitPodOpen;
            if (animator && heroController) animator.runtimeAnimatorController = heroController;
            if (playerRenderer && heroSprite) playerRenderer.sprite = heroSprite;
            PlaySfx(suitClip);
            SetObjective("Reach the lab exit and press E to enter the street.");
            SetHint("E  -  EXIT TO MARKET");
            if (dialogue && bayram)
                dialogue.ShowBark(bayram, "The suit fits! Go show them what jujube can do!", new Color(0.85f, 1f, 0.8f));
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
