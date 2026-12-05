using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class Level1Market : MonoBehaviour
    {
        private enum Stage
        {
            Waiting,
            Stalls,
            Boss,
            Chase,
            Done
        }

        [Header("References")]
        public Level1Manager manager;
        public PlayerHealth health;
        public EinabHud hud;
        public DialogueManager dialogue;

        [Header("Market stalls")]
        public MarketStall[] stalls = new MarketStall[0];
        public float activationRange = 8f;

        [Header("Boss and chase")]
        public EnemyHealth miniBoss;
        public Gate arenaGate;
        public RunnerThug runner;
        public Transform shopkeeper;
        public DialogueLine[] shopkeeperLines = new DialogueLine[0];

        [Header("Audio")]
        public AudioClip stallClip;
        public AudioClip bossClip;
        public AudioClip chaseClip;

        private Stage stage = Stage.Waiting;
        private bool started;
        private bool bossDefeated;
        private int rescued;

        public bool Started => started;
        public int Rescued => rescued;
        public int TotalStalls => stalls != null ? stalls.Length : 0;

        private void Awake()
        {
            if (!manager) manager = FindObjectOfType<Level1Manager>();
            if (!health) health = FindObjectOfType<PlayerHealth>();
            hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
        }

        private void Start()
        {
            foreach (MarketStall stall in stalls)
            {
                if (!stall) continue;
                stall.Rescued += HandleStallRescued;
                if (stall.guard)
                {
                    GuardLogic guard = stall.guard.GetComponent<GuardLogic>();
                    if (guard) guard.isActive = false;
                    stall.guard.IsInvulnerable = true;
                    CrateThrower thrower = stall.guard.GetComponent<CrateThrower>();
                    if (thrower) thrower.active = false;
                }
            }

            if (miniBoss)
            {
                miniBoss.IsInvulnerable = true;
                miniBoss.Died += HandleBossDied;
                GuardLogic bossGuard = miniBoss.GetComponent<GuardLogic>();
                if (bossGuard) bossGuard.isActive = false;
            }

            if (runner)
            {
                runner.gameObject.SetActive(false);
                EnemyHealth runnerHealth = runner.GetComponent<EnemyHealth>();
                if (runnerHealth) runnerHealth.Died += HandleRunnerDied;
            }
        }

        private void OnDestroy()
        {
            foreach (MarketStall stall in stalls)
                if (stall) stall.Rescued -= HandleStallRescued;

            if (miniBoss) miniBoss.Died -= HandleBossDied;

            if (runner)
            {
                EnemyHealth runnerHealth = runner.GetComponent<EnemyHealth>();
                if (runnerHealth) runnerHealth.Died -= HandleRunnerDied;
            }
        }

        public void Begin()
        {
            if (started) return;
            started = true;
            stage = Stage.Stalls;

            if (manager)
            {
                manager.marketMode = true;
                manager.marketVendorsRescued = 0;
                manager.marketVendorTotal = TotalStalls;
            }

            SetObjective($"Save the market 0/{TotalStalls}");
            if (TotalStalls > 0 && stalls[0] && stalls[0].vendor)
                Say(stalls[0].vendor, "Help! The thugs are robbing the stall!", new Color(1f, 0.9f, 0.72f));
        }

        private void Update()
        {
            if (!started || stage == Stage.Done) return;

            if (stage == Stage.Stalls)
            {
                if (rescued < TotalStalls)
                {
                    MarketStall stall = stalls[rescued];
                    if (stall && !stall.IsRescued &&
                        Vector2.Distance(stall.transform.position, PlayerPosition()) <= activationRange)
                        ActivateStall(stall);
                }

                if (rescued >= TotalStalls)
                    BeginBoss();
            }
        }

        private Vector2 PlayerPosition()
        {
            if (health) return health.transform.position;
            if (manager && manager.player) return manager.player.position;
            return Vector2.zero;
        }

        private void ActivateStall(MarketStall stall)
        {
            if (!stall.guard) return;

            GuardLogic guard = stall.guard.GetComponent<GuardLogic>();
            if (guard && !guard.isActive)
            {
                guard.isActive = true;
                guard.StartFight();
            }

            stall.guard.IsInvulnerable = false;

            CrateThrower thrower = stall.guard.GetComponent<CrateThrower>();
            if (thrower && !thrower.active) thrower.Activate();

            if (stall.guard.transform.position.y > 0.5f)
                Say(stall.vendor, "He's up on the balcony! Jump up and stop him!", new Color(1f, 0.9f, 0.72f));
        }

        private void HandleStallRescued(MarketStall stall)
        {
            rescued++;
            PlaySfx(stallClip);

            if (health) health.TryHeal(1);
            SetObjective($"Save the market {rescued}/{TotalStalls}");

            if (manager)
                manager.marketVendorsRescued = rescued;

            if (stall && stall.vendor)
                Say(stall.vendor, stall.rescueBark, new Color(0.82f, 1f, 0.78f));

            if (rescued >= TotalStalls)
                BeginBoss();
        }

        private void BeginBoss()
        {
            if (stage != Stage.Stalls) return;
            stage = Stage.Boss;
            SetObjective("Stop the brute");

            if (miniBoss)
            {
                miniBoss.IsInvulnerable = false;
                GuardLogic guard = miniBoss.GetComponent<GuardLogic>();
                if (guard)
                {
                    guard.isActive = true;
                    guard.StartFight();
                }

                Say(miniBoss.transform, "You are not getting past me!", new Color(1f, 0.55f, 0.45f));
            }

            PlaySfx(bossClip);
        }

        private void HandleBossDied(EnemyHealth enemy)
        {
            if (bossDefeated || stage != Stage.Boss) return;
            bossDefeated = true;
            stage = Stage.Chase;

            if (arenaGate) arenaGate.Open();
            SetObjective("Catch the thief");
            PlaySfx(chaseClip);

            if (shopkeeper)
                Say(shopkeeper, "My savings! Stop that thief!", new Color(1f, 0.9f, 0.6f));

            if (runner)
            {
                runner.gameObject.SetActive(true);
                runner.Activate();
            }
        }

        private void HandleRunnerDied(EnemyHealth enemy)
        {
            if (stage != Stage.Chase) return;
            stage = Stage.Done;

            if (manager)
                manager.marketVendorsRescued = rescued;

            if (manager)
                manager.OpenExitAfterMarket(shopkeeperLines);
        }

        private void Say(Transform speaker, string text, Color color)
        {
            if (!dialogue || !speaker) return;

            MarketNpc npc = speaker.GetComponent<MarketNpc>();
            if (npc) npc.Say(text);
            else dialogue.ShowBark(speaker, text, color);
        }

        private void SetObjective(string text)
        {
            if (hud) hud.SetObjective(text);
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip && AudioManager.Instance) AudioManager.Instance.PlaySFX(clip);
        }
    }
}
