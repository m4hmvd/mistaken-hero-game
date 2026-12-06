using System.Collections;
using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level7Manager : MonoBehaviour
    {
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

        private enum Stage { Preview, Relays, Guard, Shutter, Tamer, Research, SecuringResearch, Complete }

        private Stage stage;
        private PlayerHealth player;
        private bool casePrompt;
        private int rooftopProgress = -1;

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
            yield return new WaitForSecondsRealtime(1.25f);
            yield return FadeCurtain(curtain, 0f, 1f);

            cameraFollow.transform.position = startingView;
            cameraFollow.enabled = restoreCamera;
            if (restoreCamera) cameraFollow.SnapToTarget();
            yield return FadeCurtain(curtain, 1f, 0f);
            Destroy(curtain.gameObject);
            if (restoreMovement) movement.enabled = true;
            if (restoreAbilities) abilities.enabled = true;
        }

        private void OnDestroy()
        {
            if (guard) guard.Died -= OnGuardDefeated;
            if (boss)
            {
                boss.Damaged -= UpdateBossHealth;
                boss.Died -= OnBossDefeated;
            }
        }

        public void OnRelayProgress()
        {
            if (stage == Stage.Relays && rooftopProgress == 2 && relayPuzzle)
                hud.SetObjective($"Relays aligned {relayPuzzle.AlignedCount}/{relayPuzzle.RelayCount}");
        }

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

        private void OnGuardDefeated(EnemyHealth enemy)
        {
            if (enemy.TryGetComponent(out GuardLogic guardLogic)) guardLogic.FitKnockedOutCollider();
            if (stage == Stage.Guard) OpenShutter();
        }

        private void OpenShutter()
        {
            stage = Stage.Shutter;
            if (effects && shutterSound) effects.PlayOneShot(shutterSound);
            shutter.Open();
            StartCoroutine(RevealTowerEntrance());
            hud.SetObjective("Enter the tower gate");
        }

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

        private void LightLantern(SpriteRenderer lantern)
        {
            if (lantern && litLantern) lantern.sprite = litLantern;
        }

        private void Update()
        {
            if (stage == Stage.Complete)
            {
                if (Input.GetKeyDown(KeyCode.R))
                {
                    PlayerHealth.ResetLives();
                    SceneManager.LoadScene(0);
                }
                return;
            }
            if (!player || player.IsKnockedOut) return;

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

            if (stage == Stage.Shutter && shutter.IsOpen &&
                player.transform.position.x >= shutter.transform.position.x - 0.3f &&
                Mathf.Abs(player.transform.position.y - shutter.transform.position.y) <= 1.1f)
                StartCoroutine(EnterArena());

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

        private static IEnumerator FadeCurtain(Image curtain, float from, float to)
        {
            const float duration = 0.22f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                curtain.color = new Color(0.045f, 0.03f, 0.06f, Mathf.SmoothStep(from, to, elapsed / duration));
                yield return null;
            }
            curtain.color = new Color(0.045f, 0.03f, 0.06f, to);
        }

        private void UpdateBossHealth(EnemyHealth enemy)
        {
            if (!enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        private void OnBossDefeated(EnemyHealth enemy)
        {
            music.Stop();
            LightLantern(researchLantern);
            hud.HideBoss();
            StartCoroutine(RevealResearch());
        }

        private IEnumerator RevealResearch()
        {
            yield return PlayDialogue(tamerDefeat);
            stage = Stage.Research;
            hud.SetObjective("Secure the research case");
        }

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

        private IEnumerator ShowCompletion()
        {
            if (effects && caseLatch) effects.PlayOneShot(caseLatch);
            yield return new WaitForSecondsRealtime(0.25f);
            researchCase.gameObject.SetActive(false);
            if (effects && securedSound) effects.PlayOneShot(securedSound);
            yield return new WaitForSecondsRealtime(0.55f);

            var overlay = new GameObject("Level 7 Complete", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            overlay.GetComponent<Image>().color = new Color(0.06f, 0.04f, 0.08f);

            if (endingVideo) yield return PlayEndingVideo(overlay.transform);
            if (effects && victorySound) effects.PlayOneShot(victorySound);

            var title = new GameObject("Completion", typeof(RectTransform), typeof(Text));
            var titleRect = title.GetComponent<RectTransform>();
            titleRect.SetParent(overlay.transform, false);
            titleRect.anchorMin = new Vector2(0.05f, 0.38f);
            titleRect.anchorMax = new Vector2(0.95f, 0.62f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            Text label = title.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 42;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.9f, 0.68f);
            label.text = "THE END\nPress R to restart the game";
            Outline outline = title.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            stage = Stage.Complete;
        }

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
