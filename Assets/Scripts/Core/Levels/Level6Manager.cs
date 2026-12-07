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
    // Runs Level 6 (the food depot): beat the loading-dock guard, drop into the sewer, open the 3 valves, ride the flood up to the warehouse, beat Fares, read the slip and leave.
    public sealed class Level6Manager : MonoBehaviour
    {
        // Things in the scene this manager needs (set in the Inspector).
        [SerializeField] private Gate loadingGate;
        [SerializeField] private EnemyHealth loadingGuard;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private SpriteRenderer drainBackground;
        [SerializeField] private Transform drainCheckpoint;
        [SerializeField] private Transform drainExit;
        [SerializeField] private Transform drainDismount;
        [SerializeField] private Transform[] sewerValves;
        [SerializeField] private Transform floodWater;
        [SerializeField] private Transform shaftWater;
        [SerializeField] private Transform waterSurface;
        [SerializeField] private float drainCeiling = 6.18f;
        [SerializeField] private AudioClip hatchSound;
        [SerializeField] private AudioClip landingSound;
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

        // The steps of the level, in order.
        private enum Stage { LoadingDock, Drain, Climbing, Warehouse, Fight, DeliverySlip, ShutterOpening, Exit, Complete }

        // Fixed numbers for the valves and the water (heights are in world units).
        private const float ValveTurnTime = 0.8f;
        private const float SurfaceThickness = 0.16f;
        private const float WaterBottom = -2.4f;
        private const float WaterBase = -1.4f;
        private const float WaterStep = 0.45f;
        private const float WaterSpeed = 1.6f;
        private const float FloatLevel = 2.6f; // above every walkway, low enough to walk under the ceiling
        private const float ShaftHalfWidth = 1f;

        // What the level remembers while it runs (the player's parts are looked up once, when they enter the sewer).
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
        private int valvesOpened;
        private float[] valveTurn, valveTarget;
        private Quaternion[] valveRotation;
        private float waterLevel = WaterBase, waterTarget = WaterBase;

        // True once all 3 valves are open.
        private bool FloodReady => valvesOpened >= sewerValves.Length;
        // The objective text shown while the player is in the sewer.
        private string DrainObjective => FloodReady ? "Float to the outlet shaft" : $"Open the sewer valves ({valvesOpened}/{sewerValves.Length})";

        // At start: find the HUD, remember how each valve is turned, hide the water and listen for guard/boss events.
        private void Start()
        {
            hud = FindObjectOfType<EinabHud>();
            valveTurn = new float[sewerValves.Length];
            valveTarget = new float[sewerValves.Length];
            valveRotation = new Quaternion[sewerValves.Length];
            for (int i = 0; i < sewerValves.Length; i++) valveRotation[i] = sewerValves[i].localRotation;
            SetWaterSurface(waterLevel);
            if (cameraFollow.TryGetComponent(out levelCamera)) cameraSize = levelCamera.orthographicSize;
            if (loadingGuard) loadingGuard.Died += OnLoadingGuardDefeated;
            bossHealth.Damaged += RefreshBossHealth;
            bossHealth.Died += RevealDeliverySlip;
        }

        // Clean up event listeners when the level closes.
        private void OnDestroy()
        {
            if (loadingGuard) loadingGuard.Died -= OnLoadingGuardDefeated;
            if (!bossHealth) return;
            bossHealth.Damaged -= RefreshBossHealth;
            bossHealth.Died -= RevealDeliverySlip;
        }

        // The loading-dock guard is beaten: the camera opens up toward the hatch.
        private void OnLoadingGuardDefeated(EnemyHealth enemy)
        {
            cameraFollow.SetMaxX(-6.2f);
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
            if (hud) hud.SetObjective("Drop into the hatch");
        }

        // If this script is switched off mid-climb, give the player their controls back.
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

        // The player stepped into the hatch area: remember their parts and start the sewer step.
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

        // The player reached the warehouse floor: set the checkpoint, the camera and the right objective.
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

        // Zooms and limits the camera so it fits inside the warehouse picture.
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

        // Every frame: animate the valves, handle falling between areas, then run the current step.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (!player) return;
            AnimateValves();
            // Fell back down from the warehouse into the sewer: go back to the sewer step (the warehouse progress is remembered).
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

            // In the sewer the camera follows the drain area.
            if (stage == Stage.Drain || stage == Stage.Climbing) FollowDrain();
            // While knocked out or hurt, drop any noodle and hide prompts.
            if (player.IsKnockedOut || player.IsRecoveringFromHit)
            {
                if (hangingFrom) ReleaseNoodle(false);
                if (hud) hud.HideInteraction();
                showingPrompt = false;
                return;
            }
            // Sewer step.
            if (stage == Stage.Drain)
            {
                UpdateDrain();
                return;
            }
            // Walked into the arena: Fares starts fighting and the boss music plays.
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

            // During the warehouse and the fight the player can grab the swinging noodles.
            if (stage == Stage.Warehouse || stage == Stage.Fight)
            {
                UpdateNoodles();
                return;
            }

            // After the fight: reading the slip plays the cutscene, then the shutter opens.
            if (stage == Stage.DeliverySlip && InteractNear(deliverySlip.transform, "Read delivery slip"))
            {
                stage = Stage.ShutterOpening;
                PlayerInventory.CollectStoryItem(PlayerInventory.RooftopSlip, deliverySlip.GetComponent<SpriteRenderer>()?.sprite);
                deliverySlip.SetActive(false);
                showingPrompt = false;
                if (hud) hud.HideInteraction();
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(addressSound);
                StartCoroutine(ReadDeliverySlip());
            }
            // The shutter finished opening: light the exit lamp.
            else if (stage == Stage.ShutterOpening && freightShutter.IsOpen)
            {
                stage = Stage.Exit;
                if (freightExitLamp && freightExitLampOn) freightExitLamp.sprite = freightExitLampOn;
                if (hud) hud.SetObjective("Use the freight exit");
            }
            // Pressing E at the open shutter loads Level 7.
            else if (stage == Stage.Exit && InteractNear(freightShutter.transform, "Leave warehouse"))
            {
                stage = Stage.Complete;
                if (hud) hud.HideInteraction();
                SceneManager.LoadScene("Level07");
            }
        }

        // Plays the cutscene for the slip, then opens the freight shutter.
        private IEnumerator ReadDeliverySlip()
        {
            yield return CutscenePlayer.Play(this, player, exitVideo);
            freightShutter.Open();
            if (hud) hud.SetObjective("Shutter opening...");
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
        }

        // Shows a "Press E" prompt when the player is close, and returns true when E is pressed.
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

        // Sewer logic: landing sound, turning the valves, and riding the flood once all are open.
        private void UpdateDrain()
        {
            if (!landedInDrain && movement.IsGrounded)
            {
                landedInDrain = true;
                if (AudioManager.Instance) AudioManager.Instance.PlaySFX(landingSound);
            }

            if (FloodReady)
            {
                // The ceiling keeps the player in the sewer; only the outlet shaft lifts them out.
                if (movement.IsGrounded && waterLevel >= FloatLevel - 0.05f &&
                    body.position.y >= FloatLevel - 0.1f &&
                    Mathf.Abs(body.position.x - drainExit.position.x) <= ShaftHalfWidth)
                    StartCoroutine(RideFloodUp());
                return;
            }

            Transform nearest = null;
            float best = 1.4f;
            // Find the closest valve that is still closed, and offer "Turn valve".
            foreach (Transform valve in sewerValves)
            {
                float distance = Vector2.Distance(player.transform.position, valve.position);
                if (distance > best || IsOpen(valve)) continue;
                nearest = valve;
                best = distance;
            }
            bool nearby = nearest;
            if (nearby != showingPrompt && hud)
            {
                if (nearby) hud.ShowInteraction("Turn valve");
                else hud.HideInteraction();
            }
            showingPrompt = nearby;
            if (nearby && Input.GetKeyDown(KeyCode.E)) TurnValve(System.Array.IndexOf(sewerValves, nearest));
        }

        // True if this valve has already been turned.
        private bool IsOpen(Transform valve) => valveTarget[System.Array.IndexOf(sewerValves, valve)] >= 1f;

        // Turns one valve: the water rises a step. The third valve floods the sewer.
        private void TurnValve(int index)
        {
            valveTarget[index] = 1f;
            showingPrompt = false;
            if (hud) hud.HideInteraction();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
            valvesOpened++;
            waterTarget = WaterBase + WaterStep * valvesOpened;
            if (FloodReady) Flood();
            if (hud) hud.SetObjective(DrainObjective);
        }

        // Flood: raise the water so the player can walk on it, and move the respawn point above the water.
        private void Flood()
        {
            waterTarget = FloatLevel;
            player.SetCheckpoint(new Vector2(drainCheckpoint.position.x, FloatLevel + 0.1f));
            if (!waterSurface) return;

            // The scum becomes a floor the player can walk on and jump up through.
            GameObject scum = waterSurface.gameObject;
            int groundLayer = 0;
            while (groundLayer < 31 && (movement.whatIsGround.value & (1 << groundLayer)) == 0) groundLayer++;
            scum.layer = groundLayer;
            scum.AddComponent<BoxCollider2D>().usedByEffector = true;
            scum.AddComponent<PlatformEffector2D>();
        }

        // Every frame: spin the valve wheels toward their target and move the water toward its target height.
        private void AnimateValves()
        {
            for (int i = 0; i < sewerValves.Length; i++)
            {
                valveTurn[i] = Mathf.MoveTowards(valveTurn[i], valveTarget[i], Time.deltaTime / ValveTurnTime);
                sewerValves[i].localRotation = valveRotation[i] * Quaternion.Euler(0f, 0f, -450f * Mathf.SmoothStep(0f, 1f, valveTurn[i]));
            }
            if (stage != Stage.Climbing && !Mathf.Approximately(waterLevel, waterTarget))
            {
                waterLevel = Mathf.MoveTowards(waterLevel, waterTarget, WaterSpeed * Time.deltaTime);
                SetWaterSurface(waterLevel);
            }
        }

        // Sets the water height: the room water stops at the ceiling, the shaft water keeps going, and the scum sits on top.
        private void SetWaterSurface(float surface)
        {
            waterLevel = surface;
            FillWater(floodWater, WaterBottom, Mathf.Min(surface, drainCeiling));
            FillWater(shaftWater, drainCeiling, surface);
            if (!waterSurface) return;

            // Algae scum rides on whichever water body is on top.
            Transform top = surface > drainCeiling ? shaftWater : floodWater;
            bool visible = top && surface > WaterBottom + SurfaceThickness;
            waterSurface.gameObject.SetActive(visible);
            if (!visible) return;
            waterSurface.position = new Vector3(top.position.x, surface - SurfaceThickness * 0.5f, waterSurface.position.z);
            waterSurface.localScale = new Vector3(top.localScale.x, SurfaceThickness, 1f);
        }

        // Stretches one water rectangle from its bottom up to the surface.
        private static void FillWater(Transform water, float bottom, float surface)
        {
            if (!water) return;
            float height = Mathf.Max(0f, surface - bottom);
            water.position = new Vector3(water.position.x, bottom + height * 0.5f, water.position.z);
            water.localScale = new Vector3(water.localScale.x, height, 1f);
        }

        // Keeps the camera inside the sewer; while rising it pans up toward the warehouse.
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

        // The flood carries the player straight up the shaft, then they hop onto the warehouse floor.
        private IEnumerator RideFloodUp()
        {
            stage = Stage.Climbing;
            showingPrompt = false;
            if (hud) hud.HideInteraction();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(hatchSound);
            SetClimbingPose(false);
            playerSprite.flipX = false;

            Vector2 dismount = new Vector2(body.position.x, drainDismount.position.y);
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

        // Moves the locked player toward a point, with the water surface following their feet.
        private IEnumerator ClimbTo(Vector2 target)
        {
            const float rideSpeed = 2.6f;
            float timeout = Vector2.Distance(body.position, target) / rideSpeed + 0.2f;
            var step = new WaitForFixedUpdate();
            for (float elapsed = 0f; elapsed < timeout && (body.position - target).sqrMagnitude > 0.0004f;
                 elapsed += Time.fixedDeltaTime)
            {
                body.MovePosition(Vector2.MoveTowards(body.position, target, rideSpeed * Time.fixedDeltaTime));
                yield return step;
                SetWaterSurface(body.position.y);
            }
        }

        // Warehouse noodles: grab one in mid-air with E, let go with E, or jump off with Space.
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

        // Hangs the player on a noodle.
        private void GrabNoodle(NoodleSwing noodle)
        {
            SetClimbingPose(true);
            hangingFrom = noodle;
            PlaceOnNoodle();
            if (hud) hud.ShowInteraction("Drop (Space to jump)");
        }

        // Locks the player's controls (and shows the hanging pose when on a noodle).
        private void SetClimbingPose(bool hanging)
        {
            abilities.CancelPendingActions();
            abilities.enabled = false;
            movement.enabled = false;
            standingSprite = playerSprite.sprite;
            if (hanging)
            {
                animator.enabled = false;
                playerSprite.sprite = hangingPose;
            }
            gravity = body.gravityScale;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
        }

        // Physics step: keep the player attached to the swinging noodle.
        private void FixedUpdate()
        {
            if (hangingFrom) PlaceOnNoodle();
        }

        // Places the player's hand on the noodle's grip, tilting with the swing.
        private void PlaceOnNoodle()
        {
            body.rotation = hangingFrom.Tilt * 0.32f;
            Vector2 hand = new Vector2(playerSprite.flipX ? -0.13f : 0.13f, 1.77f);
            Vector2 offset = Quaternion.Euler(0f, 0f, body.rotation) * hand;
            body.position = hangingFrom.Grip - offset;
            body.velocity = Vector2.zero;
        }

        // Lets go of the noodle (with a small hop if Space was pressed).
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

        // Gives the player their normal controls and animations back.
        private void RestoreClimbingControls()
        {
            body.gravityScale = gravity;
            movement.enabled = true;
            abilities.enabled = true;
            playerSprite.sprite = standingSprite;
            animator.enabled = true;
        }

        // Updates the boss health bar when Fares is hit.
        private void RefreshBossHealth(EnemyHealth enemy)
        {
            if (hud && !enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        // Fares is beaten: show the delivery slip and switch back to the calm music.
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
