using System.Collections;
using EinabMan.Enemies;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level7Finale : MonoBehaviour
    {
        [SerializeField] private EinabHud hud;
        [SerializeField] private EnemyHealth guard;
        [SerializeField] private EnemyHealth boss;
        [SerializeField] private TamerBoss tamer;
        [SerializeField] private Gate shutter;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Transform arenaEntrance;
        [SerializeField] private Transform researchCase;
        [SerializeField] private Sprite[] endingPanels;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip securedSound;
        [SerializeField] private AudioClip victorySound;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioSource music;

        private enum Stage { Relays, Guard, Shutter, Tamer, Research, Ending, Complete }

        private Stage stage;
        private PlayerHealth player;
        private bool casePrompt;

        private void Start()
        {
            player = FindObjectOfType<PlayerHealth>();
            guard.Died += OnGuardDefeated;
            boss.Damaged += UpdateBossHealth;
            boss.Died += OnBossDefeated;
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

        public void OnRelaysSolved()
        {
            if (guard.isDead)
            {
                OpenShutter();
                return;
            }
            stage = Stage.Guard;
            guard.GetComponent<GuardLogic>().StartFight();
            hud.SetObjective("Defeat the Brute Guard at the shutter");
        }

        private void OnGuardDefeated(EnemyHealth enemy)
        {
            if (stage == Stage.Guard) OpenShutter();
        }

        private void OpenShutter()
        {
            stage = Stage.Shutter;
            shutter.Open();
            hud.SetObjective("Go through the tower shutter");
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

            if (stage == Stage.Shutter && shutter.IsOpen && player.transform.position.x >= shutter.transform.position.x)
                EnterArena();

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

        private void EnterArena()
        {
            stage = Stage.Tamer;
            if (player.TryGetComponent(out PlayerAbilities abilities)) abilities.CancelPendingActions();
            player.transform.position = arenaEntrance.position;
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = arenaEntrance.position;
                body.velocity = Vector2.zero;
            }
            player.SetCheckpoint(arenaEntrance.position);
            cameraFollow.SnapToTarget();

            tamer.Begin(player, effects);
            hud.SetBossHealth(boss.CurrentHealth);
            hud.SetObjective("Defeat Tamer");
            music.clip = bossMusic;
            music.Play();
        }

        private void UpdateBossHealth(EnemyHealth enemy)
        {
            if (!enemy.isDead) hud.SetBossHealth(enemy.CurrentHealth);
        }

        private void OnBossDefeated(EnemyHealth enemy)
        {
            stage = Stage.Research;
            music.Stop();
            hud.HideBoss();
            hud.SetObjective("Secure the research case");
        }

        private void SecureResearch()
        {
            stage = Stage.Ending;
            if (player.TryGetComponent(out PlayerAbilities abilities))
            {
                abilities.CancelPendingActions();
                abilities.enabled = false;
            }
            if (player.TryGetComponent(out PlayerController movement)) movement.enabled = false;
            if (player.TryGetComponent(out Rigidbody2D body)) body.velocity = Vector2.zero;
            researchCase.gameObject.SetActive(false);
            hud.HideInteraction();
            hud.SetObjective("Research secured");
            effects.PlayOneShot(securedSound);
            StartCoroutine(PlayEnding());
        }

        private IEnumerator PlayEnding()
        {
            yield return new WaitForSecondsRealtime(0.65f);

            var overlay = new GameObject("The Real Hero", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            overlay.GetComponent<Image>().color = new Color(0.06f, 0.04f, 0.08f);

            var frame = new GameObject("Ending Artwork", typeof(RectTransform), typeof(Image));
            var rect = frame.GetComponent<RectTransform>();
            rect.SetParent(overlay.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image art = frame.GetComponent<Image>();
            art.preserveAspect = true;
            effects.PlayOneShot(victorySound);

            foreach (Sprite panel in endingPanels)
            {
                art.sprite = panel;
                yield return new WaitForSecondsRealtime(3.3f);
            }

            var title = new GameObject("Completion", typeof(RectTransform), typeof(Text));
            var titleRect = title.GetComponent<RectTransform>();
            titleRect.SetParent(overlay.transform, false);
            titleRect.anchorMin = new Vector2(0.05f, 0);
            titleRect.anchorMax = new Vector2(0.95f, 0.18f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            Text label = title.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 42;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.9f, 0.68f);
            label.text = "LEVEL 7 COMPLETE\nPress R to restart the game";
            Outline outline = title.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3f, -3f);
            stage = Stage.Complete;
        }
    }
}
