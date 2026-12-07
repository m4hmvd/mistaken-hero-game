using System.Collections;
using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    // Runs Level 7 (the rooftops, final level): solve the relays, beat the Brute Guard, fight Tamer, secure the research, then show the ending video and credits.
    public sealed class Level7Manager : MonoBehaviour
    {
        // Things in the scene this manager needs (set in the Inspector).
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth guard;
        [SerializeField] private EnemyHealth boss;
        [SerializeField] private TamerBoss tamer;
        [SerializeField] private Gate shutter;
        [SerializeField] private RooftopRelayPuzzle relayPuzzle;
        [SerializeField] private SpriteRenderer towerEntrance;
        [SerializeField] private Sprite litLantern;
        [SerializeField] private SpriteRenderer relayLantern, shutterLantern, arenaLantern, researchLantern;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform arenaEntrance;
        [SerializeField] private Vector2 arenaCameraX = new Vector2(121.3f, 132.1f);
        [SerializeField] private Transform researchCase;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private DialogueLine[] rooftopIntro;
        [SerializeField] private DialogueLine[] tamerConfrontation;
        [SerializeField] private DialogueLine[] tamerDefeat;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip securedSound;
        [SerializeField] private AudioClip caseLatch;
        [SerializeField] private AudioClip shutterSound;
        [SerializeField] private AudioClip victorySound;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioSource music;
        [SerializeField] private VideoClip endingVideo;

        // The steps of the level, in order.
        private enum Stage { Preview, Relays, Guard, Shutter, Tamer, Research, SecuringResearch, Complete }

        // What the level remembers while it runs.
        private Stage stage;
        private PlayerHealth player;
        private bool casePrompt;
        private int rooftopProgress = -1;

        // At start: find the player, listen for guard/boss events, show a quick look at the tower gate, then play the intro dialogue.
        private IEnumerator Start()
        {
            player = FindObjectOfType<PlayerHealth>();
            guard.IsInvulnerable = true;
            guard.Died += OnGuardDefeated;
            boss.Damaged += UpdateBossHealth;
            boss.Died += OnBossDefeated;

            yield return PreviewTowerGate();
            stage = Stage.Relays;
            yield return PlayDialogue(rooftopIntro);
        }

        // Briefly moves the camera to show the locked tower gate (the goal), then returns to the player.
        private IEnumerator PreviewTowerGate()
        {
            if (!player || !cameraFollow || !shutter) yield break;

            player.TryGetComponent(out PlayerController movement);
            player.TryGetComponent(out PlayerAbilities abilities);
            bool restoreMovement = movement && movement.enabled;
            bool restoreAbilities = abilities && abilities.enabled;
            bool restoreCamera = cameraFollow.enabled;
            if (restoreMovement) movement.enabled = false;
            if (restoreAbilities)
            {
                abilities.CancelPendingActions();
                abilities.enabled = false;
            }

            cameraFollow.enabled = false;
            Vector3 startingView = cameraFollow.transform.position;
            cameraFollow.transform.position = new Vector3(shutter.transform.position.x - 2.4f,
                startingView.y, startingView.z);

            hud.SetObjective("Reach the tower gate");
            Image curtain = MakeCurtain("Tower Gate Preview");
            yield return FadeCurtain(curtain, 1f, 0f);
            yield return new WaitForSeconds(1.25f);
            yield return FadeCurtain(curtain, 0f, 1f);

            cameraFollow.transform.position = startingView;
            cameraFollow.enabled = restoreCamera;
            if (restoreCamera) cameraFollow.SnapToTarget();
            yield return FadeCurtain(curtain, 1f, 0f);
            Destroy(curtain.gameObject);
            if (restoreMovement) movement.enabled = true;
            if (restoreAbilities) abilities.enabled = true;
        }

        // Clean up event listeners when the level closes.
        private void OnDestroy()
        {
            if (guard) guard.Died -= OnGuardDefeated;
            if (boss)
            {
                boss.Damaged -= UpdateBossHealth;
                boss.Died -= OnBossDefeated;
            }
        }

        // Called by the relay puzzle when a relay is aligned: updates the counter on screen.
        public void OnRelayProgress()
        {
            if (stage == Stage.Relays && rooftopProgress == 2 && relayPuzzle)
                hud.SetObjective($"Relays aligned {relayPuzzle.AlignedCount}/{relayPuzzle.RelayCount}");
        }

        // Called by the relay puzzle when all relays are aligned: lights lanterns and starts the guard fight (or opens the shutter if he is already beaten).
        public void OnRelaysSolved()
        {
            LightLantern(relayLantern);
            LightLantern(shutterLantern);
            if (effects && shutterSound && Mathf.Abs(player.transform.position.x - shutter.transform.position.x) < 14f)
                effects.PlayOneShot(shutterSound, 0.28f);
            if (guard.isDead)
            {
                OpenShutter();
                return;
            }
            stage = Stage.Guard;
            guard.IsInvulnerable = false;
            guard.GetComponent<GuardLogic>().StartFight();
            hud.SetObjective("Defeat the Brute Guard");
        }

        // The Brute Guard is beaten: shrink his hitbox and open the shutter.
        private void OnGuardDefeated(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent(out GuardLogic guardLogic)) guardLogic.FitKnockedOutCollider();
            if (stage == Stage.Guard) OpenShutter();
        }

        // Opens the tower shutter.
        private void OpenShutter()
        {
            stage = Stage.Shutter;
            if (effects && shutterSound) effects.PlayOneShot(shutterSound);
            shutter.Open();
            StartCoroutine(RevealTowerEntrance());
            hud.SetObjective("Enter the tower gate");
        }

        // Shakes the camera, then adds a warm light beam in the open doorway.
        private IEnumerator RevealTowerEntrance()
        {
            cameraFollow.Shake(0.11f, 0.35f);
            yield return new WaitUntil(() => shutter.IsOpen);
            if (!towerEntrance) yield break;

            var light = new GameObject("Open tower stair light").AddComponent<LineRenderer>();
            light.transform.SetParent(towerEntrance.transform, false);
            light.useWorldSpace = false;
            light.sharedMaterial = towerEntrance.sharedMaterial;
            light.sortingLayerID = towerEntrance.sortingLayerID;
            light.sortingOrder = towerEntrance.sortingOrder + 1;
            light.positionCount = 2;
            light.SetPosition(0, new Vector3(0f, 2.52f));
            light.SetPosition(1, new Vector3(0f, 0.08f));
            light.startWidth = 0.8f;
            light.endWidth = 1.9f;
            light.startColor = new Color(1f, 0.69f, 0.31f, 0.30f);
            light.endColor = new Color(1f, 0.57f, 0.24f, 0.08f);
        }

        // Swaps a lantern picture to its lit version.
        private void LightLantern(SpriteRenderer lantern)
        {
            if (lantern && litLantern) lantern.sprite = litLantern;
        }

        // Every frame: update tutorial hints, enter the arena at the shutter, and offer "Secure research" at the end.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (stage == Stage.Complete)
            {
                if (Input.GetKeyDown(KeyCode.R)) GameMenus.StartNewGame();
                return;
            }
            if (!player || player.IsKnockedOut) return;

            // Hints change as the player moves along the rooftop.
            if (stage == Stage.Relays)
            {
                float x = player.transform.position.x;
                int next = x >= 35f || (relayPuzzle && relayPuzzle.AlignedCount > 0) ? 2 : x >= 7f ? 1 : 0;
                if (next > rooftopProgress)
                {
                    rooftopProgress = next;
                    if (next == 2) OnRelayProgress();
                    else hud.SetObjective(next == 0 ? "Jump through the pad" : "Air Dash across the gap");
                }
            }

            // Walking into the open shutter starts the boss arena.
            if (stage == Stage.Shutter && shutter.IsOpen &&
                player.transform.position.x >= shutter.transform.position.x - 0.3f &&
                Mathf.Abs(player.transform.position.y - shutter.transform.position.y) <= 1.1f)
                StartCoroutine(EnterArena());

            // After Tamer: show the prompt near the research case.
            if (stage != Stage.Research) return;
            bool canSecureCase = Vector2.Distance(player.transform.position, researchCase.position) <= 1.45f;
            if (canSecureCase != casePrompt)
            {
                casePrompt = canSecureCase;
                if (casePrompt) hud.ShowInteraction("Secure research");
                else hud.HideInteraction();
            }

            if (canSecureCase && Input.GetKeyDown(KeyCode.E)) SecureResearch();
        }

        // Fades to black, moves the player into the arena, plays the confrontation dialogue and starts the Tamer fight.
        private IEnumerator EnterArena()
        {
            stage = Stage.Tamer;
            player.TryGetComponent(out PlayerAbilities abilities);
            if (abilities) abilities.CancelPendingActions();
            player.TryGetComponent(out PlayerController movement);
            if (movement) movement.enabled = false;
            player.TryGetComponent(out Rigidbody2D body);
            if (body) body.velocity = Vector2.zero;

            Image curtain = MakeCurtain("Tower Shutter Transition");
            yield return FadeCurtain(curtain, 0f, 1f);

            player.transform.position = arenaEntrance.position;
            if (body)
            {
                body.position = arenaEntrance.position;
                body.velocity = Vector2.zero;
            }
            player.SetCheckpoint(arenaEntrance.position);
            LightLantern(arenaLantern);
            cameraFollow.SetBounds(new Vector2(arenaCameraX.x, 0.01f), new Vector2(arenaCameraX.y, 0.01f));
            cameraFollow.SnapToTarget();
            yield return FadeCurtain(curtain, 1f, 0f);
            Destroy(curtain.gameObject);
            if (movement) movement.enabled = true;

            yield return PlayDialogue(tamerConfrontation);

            tamer.Begin(player, effects);
            hud.SetBossHealth(boss.CurrentHealth);
            hud.SetObjective("Defeat Tamer");
            music.clip = bossMusic;
            music.Play();
        }

        // Creates a full-screen black cover used for fades.
        private static Image MakeCurtain(string name)
        {
            var cover = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(Image));
            Canvas canvas = cover.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            Image curtain = cover.GetComponent<Image>();
            curtain.raycastTarget = false;
            return curtain;
        }

        // Fades the black cover from one see-through amount to another.
        private static IEnumerator FadeCurtain(Image curtain, float from, float to)
        {
            const float duration = 0.22f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                curtain.color = new Color(0.045f, 0.03f, 0.06f, Mathf.SmoothStep(from, to, elapsed / duration));
                yield return null;
            }
            curtain.color = new Color(0.045f, 0.03f, 0.06f, to);
        }

        // Updates the boss health bar when Tamer is hit.
        private void UpdateBossHealth(EnemyHealth enemy)
        {
            if (!enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        // Tamer is beaten: stop the music, hide the boss bar and reveal the research.
        private void OnBossDefeated(EnemyHealth enemy)
        {
            music.Stop();
            LightLantern(researchLantern);
            hud.HideBoss();
            StartCoroutine(RevealResearch());
        }

        // Plays Tamer's defeat lines, then lets the player secure the case.
        private IEnumerator RevealResearch()
        {
            yield return PlayDialogue(tamerDefeat);
            stage = Stage.Research;
            hud.SetObjective("Secure the research case");
        }

        // Plays a dialogue and blocks attacks until it is finished.
        private IEnumerator PlayDialogue(DialogueLine[] lines)
        {
            if (!dialogue || lines == null || lines.Length == 0 || !player) yield break;

            player.TryGetComponent(out PlayerAbilities abilities);
            bool restoreAbilities = abilities && abilities.enabled;
            if (restoreAbilities)
            {
                abilities.CancelPendingActions();
                abilities.enabled = false;
            }

            dialogue.lines = lines;
            dialogue.StartDialogue();
            yield return new WaitWhile(() => dialogue && dialogue.IsPlaying);

            if (restoreAbilities && abilities) abilities.enabled = true;
        }

        // Takes the research case, freezes the player and starts the ending.
        private void SecureResearch()
        {
            stage = Stage.SecuringResearch;
            PlayerInventory.CollectStoryItem(PlayerInventory.ResearchCase, researchCase.GetComponent<SpriteRenderer>()?.sprite);
            if (player.TryGetComponent(out PlayerAbilities abilities))
            {
                abilities.CancelPendingActions();
                abilities.enabled = false;
            }
            if (player.TryGetComponent(out PlayerController movement)) movement.enabled = false;
            if (player.TryGetComponent(out Rigidbody2D body)) body.velocity = Vector2.zero;
            hud.HideInteraction();
            hud.SetObjective("Research secured");
            StartCoroutine(ShowCompletion());
        }

        // Ending: sounds, the ending video, then the credits with the Quit button.
        private IEnumerator ShowCompletion()
        {
            if (effects && caseLatch) effects.PlayOneShot(caseLatch);
            yield return new WaitForSeconds(0.25f);
            researchCase.gameObject.SetActive(false);
            if (effects && securedSound) effects.PlayOneShot(securedSound);
            yield return new WaitForSeconds(0.55f);

            // A dark full-screen panel that holds the video and the credits.
            var overlay = new GameObject("Level 7 Complete", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            overlay.GetComponent<Image>().color = new Color(0.06f, 0.04f, 0.08f);

            // Play the ending video first (if one is set).
            if (endingVideo) yield return PlayEndingVideo(overlay.transform);
            if (effects && victorySound) effects.PlayOneShot(victorySound);
            // The game is finished: add the characters and Quit button, then scroll the credits.
            stage = Stage.Complete;
            overlay.AddComponent<GraphicRaycaster>();
            AddCreditCast(overlay.transform);
            AddQuitButton(overlay.transform);
            yield return RollCredits(overlay.transform);
        }

        // The team names shown in the credits.
        private static readonly string[] CreditNames =
        {
            "Youssef Hassan", "Mahmoud Mostafa", "Youssef Adel", "Youssef Moheiy",
            "Ali El Hoseiny", "Ali Abdeldaim", "Ziad Ayman"
        };

        // Builds the credits text and scrolls it up until all of it is in the middle of the screen.
        private IEnumerator RollCredits(Transform overlay)
        {
            var area = new GameObject("Credits", typeof(RectTransform), typeof(RectMask2D));
            var areaRect = (RectTransform)area.transform;
            areaRect.SetParent(overlay, false);
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = areaRect.offsetMax = Vector2.zero;

            var roll = new GameObject("Credits Roll", typeof(RectTransform), typeof(Text));
            var rollRect = (RectTransform)roll.transform;
            rollRect.SetParent(areaRect, false);
            rollRect.anchorMin = rollRect.anchorMax = new Vector2(0.5f, 0f);
            rollRect.pivot = new Vector2(0.5f, 1f);
            rollRect.sizeDelta = new Vector2(1400f, 0f);
            Text text = roll.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 40;
            text.lineSpacing = 1.15f;
            text.alignment = TextAnchor.UpperCenter;
            text.color = new Color(1f, 0.9f, 0.68f);
            text.raycastTarget = false;
            text.text = "<size=52><b>CREDITS</b></size>\n\n" +
                string.Join("\n", CreditNames) + "\n\n\n<size=48><b>Thank you for playing!</b></size>";
            roll.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);
            rollRect.sizeDelta = new Vector2(1400f, text.preferredHeight);

            // Scroll up from below the screen until the whole roll is centred and fully visible.
            const float speed = 90f;
            float stopAt = (areaRect.rect.height + rollRect.sizeDelta.y) * 0.5f;
            for (float y = 0f; y < stopAt; y += speed * Time.unscaledDeltaTime)
            {
                rollRect.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            rollRect.anchoredPosition = new Vector2(0f, stopAt);
        }

        // Places the idle characters on both sides of the credits (their list lives in Resources/CreditCast).
        private void AddCreditCast(Transform overlay)
        {
            CreditCast cast = Resources.Load<CreditCast>("CreditCast");
            if (!cast || cast.Characters == null)
            {
                Debug.LogWarning("Resources/CreditCast is missing, so the credits have no characters.", this);
                return;
            }
            for (int i = 0; i < cast.Characters.Length; i++)
            {
                CreditCast.Character character = cast.Characters[i];
                if (character.frames == null || character.frames.Length == 0) continue;

                var actor = new GameObject("Credit Character", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)actor.transform;
                rect.SetParent(overlay, false);
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = character.feet;
                rect.sizeDelta = new Vector2(character.height, character.height);
                rect.localScale = new Vector3(character.faceLeft ? -1f : 1f, 1f, 1f);
                Image image = actor.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.sprite = character.frames[0];
                // The back row sits in shadow so the front row reads first.
                if (character.behind) image.color = new Color(0.62f, 0.58f, 0.68f);
                StartCoroutine(AnimateIdle(image, character.frames, i * 2));
            }
        }

        // Loops a character's idle frames (keeps running even if the game is paused).
        private static IEnumerator AnimateIdle(Image image, Sprite[] frames, int offset)
        {
            const float framesPerSecond = 7f;
            while (image)
            {
                int frame = (int)(Time.unscaledTime * framesPerSecond) + offset;
                image.sprite = frames[frame % frames.Length];
                yield return null;
            }
        }

        // Adds the Quit button in the bottom-right corner; it returns to the main menu.
        private static void AddQuitButton(Transform overlay)
        {
            if (!EventSystem.current)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var quit = new GameObject("Quit Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)quit.transform;
            rect.SetParent(overlay, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-48f, 48f);
            rect.sizeDelta = new Vector2(260f, 74f);
            quit.GetComponent<Image>().color = new Color32(255, 211, 138, 255);
            quit.GetComponent<Button>().onClick.AddListener(GameMenus.LoadMainMenu);

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            Text text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 34;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(58, 28, 52, 255);
            text.text = "Quit";
            text.raycastTarget = false;
        }

        // Plays the ending video full-screen and waits until it finishes (or fails).
        private IEnumerator PlayEndingVideo(Transform overlay)
        {
            var screen = new GameObject("Ending Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            screen.transform.SetParent(overlay, false);
            var image = screen.GetComponent<RawImage>();
            image.enabled = false;
            image.raycastTarget = false;
            var aspect = screen.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = (float)endingVideo.width / Mathf.Max(1f, endingVideo.height);

            var video = screen.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;
            video.source = VideoSource.VideoClip;
            video.clip = endingVideo;
            video.renderMode = VideoRenderMode.APIOnly;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            video.timeReference = VideoTimeReference.Freerun;
            video.waitForFirstFrame = true;

            bool finished = false;
            video.loopPointReached += _ => finished = true;
            video.errorReceived += (_, message) =>
            {
                Debug.LogWarning($"Level 7 ending video could not play: {message}", this);
                finished = true;
            };

            video.Prepare();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (!video.isPrepared && !finished && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (video.isPrepared && !finished)
            {
                video.Play();
                deadline = Time.realtimeSinceStartup + (float)endingVideo.length + 10f;
                while (!finished && Time.realtimeSinceStartup < deadline)
                {
                    if (!image.enabled && video.texture)
                    {
                        image.texture = video.texture;
                        image.enabled = true;
                    }
                    yield return null;
                }
            }

            video.Stop();
            screen.SetActive(false);
            Destroy(screen);
        }
    }
}
