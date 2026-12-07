using System.Collections;
using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    // Runs Level 4 (the scorpion warehouse): intro, guards and power cells, cargo puzzle, boss fight, then the address and the exit.
    public sealed class WarehouseLevel : MonoBehaviour
    {
        // References and sounds (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private WarehouseGuardPower guardPower;
        [SerializeField] private EnemyHealth boss;
        [SerializeField] private WarehouseBoss bossAttack;
        [SerializeField] private WarehouseCrane crane;
        [SerializeField] private WarehouseCargoPuzzle cargoPuzzle;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform document;
        [SerializeField] private Transform exit;
        [SerializeField] private Gate bossGate;
        [SerializeField] private Gate exitGate;
        [SerializeField] private TextMesh bossGateLabel;
        [SerializeField] private TextMesh exitGateLabel;
        [SerializeField] private WarehouseIntro intro;

        [SerializeField] private Sprite checkpointLitSprite;
        [SerializeField] private AudioClip checkpointSound;
        [SerializeField] private AudioClip recordSound;

        [SerializeField] private AudioClip warehouseMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip gateSound;
        [SerializeField] private AudioClip bossClearSound;
        [SerializeField] private AudioClip addressDropSound;
        [SerializeField] private AudioClip completionSound;
        private bool bossDoorStarted;
        // The steps of the level, in order, and what the level keeps track of.
        private enum Stage { Intro, Guards, Puzzle, Arena, BossIntro, Boss, Document, Exit, Complete }
        private Stage stage;
        private int lastBossHealth = -1;
        private bool documentReady;

        // At start: set the HUD and music, then play the intro.
        private void Start()
        {
            stage = Stage.Intro;
            document.gameObject.SetActive(false);
            hud.SetLevel(EinabHud.Stage.ScorpionsTrap);
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(warehouseMusic);
            intro.Begin();
        }

        // Every frame: move the level forward (E presses are passed along).
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            Advance(Input.GetKeyDown(KeyCode.E));
        }

        // Checks the current step and moves to the next one when its goal is met.
        private void Advance(bool interact)
        {
            if (!player || player.IsKnockedOut) return;
            switch (stage)
            {
                // Intro finished: start the guard section.
                case Stage.Intro:
                    if (intro.IsComplete)
                    {
                        stage = Stage.Guards;
                        hud.HideInteraction();
                    }
                    break;
                // Guards and power cells. When the relay is powered, the cargo puzzle unlocks.
                case Stage.Guards:
                    guardPower.Tick(interact);
                    if (guardPower.IsPowered)
                    {
                        cargoPuzzle.Unlock();
                        stage = Stage.Puzzle;
                        hud.SetObjective("Activate both machinery controls");
                    }
                    break;
                // Cargo puzzle. When solved (and the key is held), the boss door opens.
                case Stage.Puzzle:
                    cargoPuzzle.Tick(interact);
                    if (cargoPuzzle.IsSolved && guardPower.HasAccessKey)
                    {
                        if (!bossDoorStarted)
                        {
                            bossDoorStarted = true;
                            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(gateSound);
                        }
                        bossGate.Open();
                        if (!bossGate.IsOpen)
                        {
                            bossGateLabel.text = "OPENING";
                            break;
                        }
                        bossGateLabel.text = "BOSS ACCESS OPEN";
                        stage = Stage.Arena;
                        hud.HideInteraction();
                        hud.SetObjective("Crane online - reach the checkpoint");
                    }
                    break;
                // Reaching the checkpoint starts the boss intro.
                case Stage.Arena:
                    if (Near(checkpoint))
                    {
                        player.SetCheckpoint(checkpoint.position);
                        var beacon = checkpoint.GetComponent<SpriteRenderer>();
                        if (beacon && checkpointLitSprite)
                        {
                            beacon.sprite = checkpointLitSprite;
                            StartCoroutine(WarehouseFeedback.Pulse(beacon));
                        }
                        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(checkpointSound);
                        stage = Stage.BossIntro;
                        StartCoroutine(PlayBossIntro());
                    }
                    break;
                // Boss fight: run the crane and update the boss bar. When he is beaten, drop the address.
                case Stage.Boss:
                    crane.Tick(interact);
                    if (boss.CurrentHealth != lastBossHealth)
                    {
                        lastBossHealth = boss.CurrentHealth;
                        hud.SetBossHealth(lastBossHealth);
                    }
                    if (boss.isDead)
                    {
                        hud.HideBoss();
                        hud.HideInteraction();
                        hud.SetObjective("Collect the dropped address");
                        stage = Stage.Document;
                        if (AudioManager.Instance)
                        {
                            AudioManager.Instance.PlayMusic(warehouseMusic);
                            AudioManager.Instance.PlaySFX(bossClearSound);
                        }
                        StartCoroutine(DropAddress());
                    }
                    break;
                // Picking up the address opens the exit gate.
                case Stage.Document:
                    if (documentReady && Near(document))
                    {
                        document.gameObject.SetActive(false);
                        documentReady = false;
                        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(recordSound);
                        hud.SetObjective("Market lead found - reach the exit");
                        hud.HideInteraction();
                        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(gateSound);
                        exitGate.Open();
                        exitGateLabel.text = "OPENING";
                        stage = Stage.Exit;
                    }
                    break;
                // Walking through the open exit finishes the level.
                case Stage.Exit:
                    if (!exitGate.IsOpen) break;
                    exitGateLabel.text = "EXIT OPEN";
                    // Crossing the doorway completes the level; no interaction key.
                    if (player.transform.position.x >= exit.position.x + .35f &&
                        Mathf.Abs(player.transform.position.y - exit.position.y) < 3.5f)
                    {
                        stage = Stage.Complete;
                        hud.HideInteraction();
                        StartCoroutine(CompleteLevel());
                    }
                    break;
            }
        }

        // Plays the boss intro video, then starts the boss fight.
        private IEnumerator PlayBossIntro()
        {
            if (AudioManager.Instance) AudioManager.Instance.StopMusic();
            var clip = Resources.Load<VideoClip>("Level04/BossIntro");
            yield return CutscenePlayer.Play(this, player, clip);
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(bossMusic);
            bossAttack.Activate();
            lastBossHealth = boss.CurrentHealth;
            hud.SetBossHealth(lastBossHealth);
            hud.SetObjective("Time the crane release to break the shield");
            stage = Stage.Boss;
        }

        // Level finished: play a sound and load Level 5.
        private IEnumerator CompleteLevel()
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(completionSound);
            hud.SetObjective("Level complete");
            yield return new WaitForSeconds(.85f);
            if (Application.CanStreamedLevelBeLoaded("Level05"))
                SceneManager.LoadScene("Level05");
            else
                hud.SetObjective("Level complete - Level05 is not in Build Settings");
        }

        // After the boss: the address paper flies out and lands on the floor.
        private IEnumerator DropAddress()
        {
            // Use the original document floor height; it is already on the arena floor.
            Vector3 floor = document.position;
            Vector3 from = boss.transform.position + Vector3.up * 1.15f;
            Vector3 to = new Vector3(boss.transform.position.x + .85f, floor.y, floor.z);
            document.position = from;
            document.gameObject.SetActive(true);
            for (float t = 0; t < .55f; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / .55f);
                document.position = Vector3.Lerp(from, to, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * .65f;
                yield return null;
            }
            document.position = to;
            documentReady = true;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(addressDropSound);
        }

        // True when the player is close to something.
        private bool Near(Transform target)
        {
            return target && Vector2.Distance(player.transform.position, target.position) <= 1.6f;
        }

        // Shows a "Press E" prompt only when the player is close.
        private void ShowPrompt(Transform target, string message)
        {
            if (Near(target)) hud.ShowInteraction(message);
            else hud.HideInteraction();
        }
    }
}
