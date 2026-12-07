using System.Collections;
using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level6Manager : MonoBehaviour
    {
        [SerializeField] private Gate loadingGate;
        [SerializeField] private EnemyHealth loadingGuard;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer drainBackground;
        [SerializeField] private Transform drainCheckpoint;
        [SerializeField] private Transform drainExit;
        [SerializeField] private Transform drainDismount;
        [SerializeField] private Transform sewerPulleyWheel;
        [SerializeField] private Transform sewerValve;
        [SerializeField] private Transform sewerRope;
        [SerializeField] private Transform sewerGrip;
        [SerializeField] private AudioClip hatchSound;
        [SerializeField] private AudioClip landingSound;
        [SerializeField] private AudioClip noodleCatchSound;
        [SerializeField] private SpriteRenderer warehouseBackground;
        [SerializeField] private Transform warehouseLanding;
        [SerializeField] private Transform arenaEntrance;
        [SerializeField] private FaresBoss fares;
        [SerializeField] private EnemyHealth bossHealth;
        [SerializeField] private GameObject deliverySlip;
        [SerializeField] private Gate freightShutter;
        [SerializeField] private SpriteRenderer freightExitLamp;
        [SerializeField] private Sprite freightExitLampOn;
        [SerializeField] private AudioClip fightMusic;
        [SerializeField] private AudioClip loadingMusic;
        [SerializeField] private AudioClip addressSound;
        [SerializeField] private NoodleSwing[] noodles;
        [SerializeField] private Sprite hangingPose;
        [SerializeField] private VideoClip exitVideo;

        private enum Stage { LoadingDock, Drain, Climbing, Warehouse, Fight, DeliverySlip, ShutterOpening, Exit, Complete }

        private const float RopeTravel = 2.8f;
        private const float RopeDeployTime = 1.15f;

        private Stage stage;
        private Stage warehouseStage = Stage.Warehouse;
        private PlayerHealth player;
        private EinabHud hud;
        private bool showingPrompt;
        private NoodleSwing hangingFrom;
        private Rigidbody2D body;
        private Collider2D playerCollider;
        private PlayerAbilities abilities;
        private PlayerController movement;
        private Animator animator;
        private SpriteRenderer playerSprite;
        private Sprite standingSprite;
        private float gravity;
        private float canGrabAt;
        private Camera levelCamera;
        private float cameraSize;
        private bool landedInDrain;
        private bool valveTurned;
        private float ropeDeployment = 1f;
        private Vector3 loweredRopePosition, loweredRopeScale, loweredGripPosition;
        private Quaternion valveRotation, pulleyRotation;

        private string DrainObjective => ropeDeployment >= 1f ? "Climb to the warehouse" : "Turn the sewer valve";

        private void Start()
        {
            hud = FindObjectOfType<EinabHud>();
            if (sewerValve && sewerRope && sewerGrip)
            {
                loweredRopePosition = sewerRope.localPosition;
                loweredRopeScale = sewerRope.localScale;
                loweredGripPosition = sewerGrip.localPosition;
                valveRotation = sewerValve.localRotation;
                if (sewerPulleyWheel) pulleyRotation = sewerPulleyWheel.localRotation;
                ropeDeployment = 0f;
                UpdateRopePose();
            }
            if (cameraFollow.TryGetComponent(out levelCamera)) cameraSize = levelCamera.orthographicSize;
            if (loadingGuard) loadingGuard.Died += OnLoadingGuardDefeated;
            bossHealth.Damaged += RefreshBossHealth;
            bossHealth.Died += RevealDeliverySlip;
        }

        private void OnDestroy()
        {
            if (loadingGuard) loadingGuard.Died -= OnLoadingGuardDefeated;
            if (!bossHealth) return;
            bossHealth.Damaged -= RefreshBossHealth;
            bossHealth.Died -= RevealDeliverySlip;
        }

        private void OnLoadingGuardDefeated(EnemyHealth enemy)
        {
            cameraFollow.SetMaxX(-6.2f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
            if (hud) hud.SetObjective("Drop into the hatch");
        }

        private void OnDisable()
        {
            if (hangingFrom && player) ReleaseNoodle(false);
            if (stage == Stage.Climbing && player)
            {
                StopAllCoroutines();
                RestoreClimbingControls();
                stage = Stage.Drain;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (stage != Stage.LoadingDock || !loadingGate.IsOpen ||
                !other.TryGetComponent(out PlayerHealth target) || target.IsKnockedOut) return;

            player = target;
            abilities = player.GetComponent<PlayerAbilities>();
            movement = player.GetComponent<PlayerController>();
            animator = player.GetComponent<Animator>();
            playerSprite = player.GetComponent<SpriteRenderer>();
            body = player.GetComponent<Rigidbody2D>();
            playerCollider = player.GetComponent<Collider2D>();

            stage = Stage.Drain;
            player.SetCheckpoint(drainCheckpoint.position);
            if (hud) hud.SetObjective(DrainObjective);
        }

        private void EnterWarehouse()
        {
            stage = warehouseStage;
            player.SetCheckpoint(warehouseLanding.position);
            FitWarehouseCamera();
            if (hud) hud.SetObjective(stage switch
            {
                Stage.Fight => "Defeat Fares",
                Stage.DeliverySlip => "Read the delivery slip",
                Stage.ShutterOpening => "Shutter opening...",
                Stage.Exit => "Use the freight exit",
                _ => "Find Fares"
            }, stage == Stage.Warehouse ? 42 : (int?)null);
        }

        private void FitWarehouseCamera()
        {
            if (!warehouseBackground || !levelCamera) return;

            Bounds room = warehouseBackground.bounds;
            levelCamera.orthographicSize = Mathf.Min(cameraSize, room.extents.y, room.extents.x / levelCamera.aspect);
            float halfWidth = levelCamera.orthographicSize * levelCamera.aspect;
            float left = Mathf.Min(room.min.x + halfWidth, room.center.x);
            float right = Mathf.Max(room.max.x - halfWidth, room.center.x);
            cameraFollow.SetBounds(new Vector2(left, room.center.y), new Vector2(right, room.center.y));
        }

        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (!player) return;
            if (valveTurned && ropeDeployment < 1f)
            {
                ropeDeployment = Mathf.MoveTowards(ropeDeployment, 1f, Time.deltaTime / RopeDeployTime);
                UpdateRopePose();
                if (ropeDeployment >= 1f && stage == Stage.Drain && hud) hud.SetObjective(DrainObjective);
            }
            if (stage >= Stage.Warehouse && stage != Stage.Complete &&
                body.position.x < warehouseLanding.position.x - 1f &&
                body.position.y < warehouseLanding.position.y - 1.4f)
            {
                if (hangingFrom) ReleaseNoodle(false);
                warehouseStage = stage;
                stage = Stage.Drain;
                showingPrompt = false;
                if (hud)
                {
                    hud.HideInteraction();
                    hud.SetObjective(DrainObjective);
                }
            }
            // A sewer fall can send the player back to a warehouse checkpoint.
            if (stage == Stage.Drain && body.position.x >= warehouseLanding.position.x - 0.5f &&
                body.position.y >= warehouseLanding.position.y - 0.25f)
                EnterWarehouse();

            if (stage == Stage.Drain || stage == Stage.Climbing) FollowDrain();
            if (player.IsKnockedOut || player.IsRecoveringFromHit)
            {
                if (hangingFrom) ReleaseNoodle(false);
                if (hud) hud.HideInteraction();
                showingPrompt = false;
                return;
            }
            if (stage == Stage.Drain)
            {
                UpdateDrain();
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

            if (stage == Stage.DeliverySlip && InteractNear(deliverySlip.transform, "Read delivery slip"))
            {
                stage = Stage.ShutterOpening;
                PlayerInventory.CollectStoryItem(PlayerInventory.RooftopSlip, deliverySlip.GetComponent<SpriteRenderer>()?.sprite);
                deliverySlip.SetActive(false);
                freightShutter.Open();
                showingPrompt = false;
                if (hud)
                {
                    hud.HideInteraction();
                    hud.SetObjective("Shutter opening...");
                }
                if (AudioManager.Instance)
                {
                    AudioManager.Instance.PlaySFX(addressSound);
                    AudioManager.Instance.PlaySFX(hatchSound);
                }
            }
            else if (stage == Stage.ShutterOpening && freightShutter.IsOpen)
            {
                stage = Stage.Exit;
                if (freightExitLamp && freightExitLampOn) freightExitLamp.sprite = freightExitLampOn;
                if (hud) hud.SetObjective("Use the freight exit");
            }
            else if (stage == Stage.Exit && InteractNear(freightShutter.transform, "Leave warehouse"))
            {
                stage = Stage.Complete;
                if (hud) hud.HideInteraction();
                StartCoroutine(LeaveWarehouse());
            }
        }

        private IEnumerator LeaveWarehouse()
        {
            yield return CutscenePlayer.Play(this, player, exitVideo);
            SceneManager.LoadScene("Level07");
        }

        private bool InteractNear(Transform target, string action)
        {
            bool nearby = Vector2.Distance(player.transform.position, target.position) <= 1.4f;
            if (nearby != showingPrompt && hud)
            {
                if (nearby) hud.ShowInteraction(action);
                else hud.HideInteraction();
            }
            showingPrompt = nearby;
            return nearby && Input.GetKeyDown(KeyCode.E);
        }

        private void UpdateDrain()
        {
            if (!landedInDrain && movement.IsGrounded)
            {
                landedInDrain = true;
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(landingSound);
            }

            if (ropeDeployment < 1f)
            {
                if (!valveTurned && InteractNear(sewerValve, "Turn sewer valve"))
                    TurnSewerValve();
                return;
            }

            bool atExit = movement.IsGrounded &&
                Vector2.Distance(player.transform.position, drainExit.position) <= 1.15f;
            if (atExit != showingPrompt)
            {
                showingPrompt = atExit;
                if (hud)
                {
                    if (atExit) hud.ShowInteraction("Climb the noodle");
                    else hud.HideInteraction();
                }
            }

            if (!atExit || !Input.GetKeyDown(KeyCode.E)) return;
            StartCoroutine(ClimbOut());
        }

        private void TurnSewerValve()
        {
            if (valveTurned || ropeDeployment >= 1f) return;
            valveTurned = true;
            showingPrompt = false;
            if (hud)
            {
                hud.HideInteraction();
                hud.SetObjective("Lowering the noodle");
            }
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
        }

        private void UpdateRopePose()
        {
            float progress = Mathf.SmoothStep(0f, 1f, ropeDeployment);
            float woundLength = RopeTravel * (1f - progress);
            sewerRope.localPosition = loweredRopePosition + Vector3.up * (woundLength * 0.5f);
            sewerRope.localScale = loweredRopeScale - Vector3.right * woundLength;
            sewerGrip.localPosition = loweredGripPosition + Vector3.up * woundLength;
            sewerValve.localRotation = valveRotation * Quaternion.Euler(0f, 0f, -450f * progress);
            if (sewerPulleyWheel)
                sewerPulleyWheel.localRotation = pulleyRotation * Quaternion.Euler(0f, 0f, -360f * progress);
        }

        private void FollowDrain()
        {
            if (!drainBackground || !levelCamera) return;

            Bounds room = drainBackground.bounds;
            float halfWidth = levelCamera.orthographicSize * levelCamera.aspect;
            float left = Mathf.Min(room.min.x + halfWidth, levelCamera.transform.position.x);
            float right = Mathf.Max(room.max.x - halfWidth, room.center.x);
            float centerY = room.center.y + 1.15f;
            float upperY = Mathf.Max(centerY, levelCamera.transform.position.y);
            if (stage == Stage.Climbing && warehouseBackground)
            {
                float warehouseY = warehouseBackground.bounds.center.y;
                float ascent = Mathf.InverseLerp(drainExit.position.y, drainDismount.position.y, body.position.y);
                centerY = Mathf.Lerp(centerY, warehouseY, ascent);
                upperY = Mathf.Max(upperY, warehouseY);
            }
            cameraFollow.SetBounds(new Vector2(left, centerY), new Vector2(right, upperY));
        }

        private IEnumerator ClimbOut()
        {
            stage = Stage.Climbing;
            showingPrompt = false;
            if (hud) hud.HideInteraction();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(noodleCatchSound);
            SetClimbingPose();
            playerSprite.flipX = false;

            Vector2 handOffset = Vector2.right * 0.13f;
            yield return ClimbTo((Vector2)drainExit.position - handOffset);
            Vector2 dismount = (Vector2)drainDismount.position - handOffset;
            yield return ClimbTo(dismount);
            if ((body.position - dismount).sqrMagnitude > 0.04f)
            {
                RestoreClimbingControls();
                stage = Stage.Drain;
                yield break;
            }

            body.gravityScale = gravity;
            body.velocity = new Vector2(3f, 4.5f);
            playerSprite.sprite = standingSprite;
            animator.enabled = true;
            animator.SetBool("GroundAnimation", false);

            float landingHeight = warehouseLanding.position.y - 0.4f;
            do
            {
                animator.SetFloat("JumpVerticalSpeed", body.velocity.y);
                yield return new WaitForFixedUpdate();
            }
            while (body.position.y >= landingHeight &&
                (body.velocity.y > 0f || !playerCollider.IsTouchingLayers(movement.whatIsGround)));

            RestoreClimbingControls();
            if (body.position.y >= landingHeight) EnterWarehouse();
            else stage = Stage.Drain;
        }

        private IEnumerator ClimbTo(Vector2 target)
        {
            const float climbSpeed = 3.8f;
            const float pulleyRadius = 0.45f;
            float timeout = Vector2.Distance(body.position, target) / climbSpeed + 0.2f;
            var step = new WaitForFixedUpdate();
            for (float elapsed = 0f; elapsed < timeout && (body.position - target).sqrMagnitude > 0.0004f;
                 elapsed += Time.fixedDeltaTime)
            {
                float previousY = body.position.y;
                body.MovePosition(Vector2.MoveTowards(body.position, target, climbSpeed * Time.fixedDeltaTime));
                yield return step;
                if (sewerPulleyWheel)
                {
                    float travel = body.position.y - previousY;
                    sewerPulleyWheel.Rotate(0f, 0f, travel / pulleyRadius * Mathf.Rad2Deg);
                }
            }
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
            SetClimbingPose();
            hangingFrom = noodle;
            PlaceOnNoodle();
            if (hud) hud.ShowInteraction("Drop (Space to jump)");
        }

        private void SetClimbingPose()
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
            RestoreClimbingControls();
            body.velocity = Vector2.up * (jump ? 2.6f : 0f);
            canGrabAt = Time.time + 0.25f;
            showingPrompt = false;
            if (hud) hud.HideInteraction();
        }

        private void RestoreClimbingControls()
        {
            body.gravityScale = gravity;
            movement.enabled = true;
            abilities.enabled = true;
            playerSprite.sprite = standingSprite;
            animator.enabled = true;
        }

        private void RefreshBossHealth(EnemyHealth enemy)
        {
            if (hud && !enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        private void RevealDeliverySlip(EnemyHealth enemy)
        {
            if (hangingFrom) ReleaseNoodle(false);
            bool inDrain = stage == Stage.Drain || stage == Stage.Climbing;
            warehouseStage = Stage.DeliverySlip;
            if (!inDrain) stage = Stage.DeliverySlip;
            deliverySlip.SetActive(true);
            if (hud)
            {
                hud.HideBoss();
                if (!inDrain) hud.SetObjective("Read the delivery slip");
            }
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(loadingMusic);
        }

    }
}
