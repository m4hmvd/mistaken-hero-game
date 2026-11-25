using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level6Warehouse : MonoBehaviour
    {
        [SerializeField] private Gate loadingGate;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer warehouseBackground;
        [SerializeField] private Transform arrival;
        [SerializeField] private Transform arenaEntrance;
        [SerializeField] private FaresBoss fares;
        [SerializeField] private EnemyHealth bossHealth;
        [SerializeField] private GameObject deliverySlip;
        [SerializeField] private AudioClip fightMusic;
        [SerializeField] private AudioClip loadingMusic;
        [SerializeField] private AudioClip addressSound;
        [SerializeField] private NoodleSwing[] noodles;
        [SerializeField] private Sprite hangingPose;

        private enum Stage { LoadingDock, Warehouse, Fight, DeliverySlip, Complete }

        private Stage stage;
        private PlayerHealth player;
        private EinabHud hud;
        private bool showingPrompt;
        private NoodleSwing hangingFrom;
        private Rigidbody2D body;
        private PlayerAbilities abilities;
        private PlayerController movement;
        private Animator animator;
        private SpriteRenderer playerSprite;
        private Sprite standingSprite;
        private float gravity;
        private float canGrabAt;

        private void Start()
        {
            hud = FindObjectOfType<EinabHud>();
            bossHealth.Damaged += RefreshBossHealth;
            bossHealth.Died += RevealDeliverySlip;
        }

        private void OnDestroy()
        {
            if (!bossHealth) return;
            bossHealth.Damaged -= RefreshBossHealth;
            bossHealth.Died -= RevealDeliverySlip;
        }

        private void OnDisable()
        {
            if (hangingFrom && player) ReleaseNoodle(false);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (stage != Stage.LoadingDock || !loadingGate.IsOpen ||
                !other.TryGetComponent(out PlayerHealth target) || target.IsKnockedOut) return;

            stage = Stage.Warehouse;
            player = target;
            abilities = player.GetComponent<PlayerAbilities>();
            movement = player.GetComponent<PlayerController>();
            animator = player.GetComponent<Animator>();
            playerSprite = player.GetComponent<SpriteRenderer>();
            body = player.GetComponent<Rigidbody2D>();
            abilities.CancelPendingActions();
            body.position = arrival.position;
            body.velocity = Vector2.zero;
            player.transform.position = arrival.position;
            player.SetCheckpoint(arrival.position);
            FitWarehouseCamera();
            cameraFollow.SnapToTarget();
            if (hud) hud.SetObjective("Jump and press E to grab a noodle");
        }

        private void FitWarehouseCamera()
        {
            if (!warehouseBackground || !cameraFollow.TryGetComponent(out Camera camera)) return;

            Bounds room = warehouseBackground.bounds;
            camera.orthographicSize = Mathf.Min(camera.orthographicSize, room.extents.y);
            float halfWidth = camera.orthographicSize * camera.aspect;
            float left = Mathf.Min(room.min.x + halfWidth, room.center.x);
            float right = Mathf.Max(room.max.x - halfWidth, room.center.x);
            cameraFollow.SetBounds(new Vector2(left, room.center.y), new Vector2(right, room.center.y));
        }

        private void Update()
        {
            if (!player) return;
            if (player.IsKnockedOut || player.IsRecoveringFromHit)
            {
                if (hangingFrom) ReleaseNoodle(false);
                if (hud) hud.HideInteraction();
                showingPrompt = false;
                return;
            }
            if (stage == Stage.Warehouse && player.transform.position.x >= arenaEntrance.position.x)
            {
                stage = Stage.Fight;
                fares.Begin(player);
                if (hud)
                {
                    hud.SetObjective("Defeat Fares");
                    hud.SetBossHealth(bossHealth.CurrentHealth);
                }
                if (AudioManager.Instance) AudioManager.Instance.PlayMusic(fightMusic);
            }

            if (stage == Stage.Warehouse || stage == Stage.Fight)
            {
                UpdateNoodles();
                return;
            }

            if (stage != Stage.DeliverySlip) return;
            bool nearSlip = Vector2.Distance(player.transform.position, deliverySlip.transform.position) <= 1.4f;
            if (nearSlip != showingPrompt)
            {
                showingPrompt = nearSlip;
                if (hud)
                {
                    if (nearSlip) hud.ShowInteraction("Read delivery slip");
                    else hud.HideInteraction();
                }
            }
            if (!nearSlip || !Input.GetKeyDown(KeyCode.E)) return;

            stage = Stage.Complete;
            deliverySlip.SetActive(false);
            if (hud)
            {
                hud.HideInteraction();
                hud.SetObjective("Next stop: Tamer's rooftop tower");
            }
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(addressSound);
            Invoke(nameof(LoadRooftops), 1.25f);
        }

        private void UpdateNoodles()
        {
            if (hangingFrom)
            {
                bool jump = Input.GetKeyDown(KeyCode.Space);
                if (jump || Input.GetKeyDown(KeyCode.E)) ReleaseNoodle(jump);
                return;
            }

            NoodleSwing nearest = null;
            float bestDistance = 0.85f * 0.85f;
            Vector2 reach = body.position + Vector2.up * 1.6f;
            foreach (NoodleSwing noodle in noodles)
            {
                float distance = (reach - noodle.Grip).sqrMagnitude;
                if (distance > bestDistance) continue;
                nearest = noodle;
                bestDistance = distance;
            }

            bool canGrab = nearest && !movement.IsGrounded && Time.time >= canGrabAt;
            if (hud && canGrab != showingPrompt)
            {
                if (canGrab) hud.ShowInteraction("Grab noodle");
                else hud.HideInteraction();
            }
            showingPrompt = canGrab;
            if (canGrab && Input.GetKeyDown(KeyCode.E)) GrabNoodle(nearest);
        }

        private void GrabNoodle(NoodleSwing noodle)
        {
            abilities.CancelPendingActions();
            abilities.enabled = false;
            movement.enabled = false;
            animator.enabled = false;
            standingSprite = playerSprite.sprite;
            playerSprite.sprite = hangingPose;
            gravity = body.gravityScale;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            hangingFrom = noodle;
            PlaceOnNoodle();
            if (hud) hud.ShowInteraction("Drop (Space to jump)");
        }

        private void FixedUpdate()
        {
            if (hangingFrom) PlaceOnNoodle();
        }

        private void PlaceOnNoodle()
        {
            body.rotation = hangingFrom.Tilt * 0.32f;
            Vector2 hand = new Vector2(playerSprite.flipX ? -0.13f : 0.13f, 1.77f);
            Vector2 offset = Quaternion.Euler(0f, 0f, body.rotation) * hand;
            body.position = hangingFrom.Grip - offset;
            body.velocity = Vector2.zero;
        }

        private void ReleaseNoodle(bool jump)
        {
            hangingFrom = null;
            body.rotation = 0f;
            body.gravityScale = gravity;
            body.velocity = Vector2.up * (jump ? 2.6f : 0f);
            movement.enabled = true;
            abilities.enabled = true;
            playerSprite.sprite = standingSprite;
            animator.enabled = true;
            canGrabAt = Time.time + 0.25f;
            showingPrompt = false;
            if (hud) hud.HideInteraction();
        }

        private void RefreshBossHealth(EnemyHealth enemy)
        {
            if (hud && !enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        private void RevealDeliverySlip(EnemyHealth enemy)
        {
            if (hangingFrom) ReleaseNoodle(false);
            stage = Stage.DeliverySlip;
            deliverySlip.SetActive(true);
            if (hud)
            {
                hud.HideBoss();
                hud.SetObjective("Read the delivery slip");
            }
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(loadingMusic);
        }

        private void LoadRooftops()
        {
            SceneManager.LoadScene("Level07");
        }
    }
}
