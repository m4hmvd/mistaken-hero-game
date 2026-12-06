using EinabMan.Player;
using EinabMan.Core;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    public sealed class WarehouseLevel : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private Text levelLabel;
        [SerializeField] private Text bossName;
        [SerializeField] private WarehouseGuardPower guardPower;
        [SerializeField] private EnemyHealth boss;
        [SerializeField] private WarehouseBoss bossAttack;
        [SerializeField] private WarehouseCrane crane;
        [SerializeField] private WarehouseCargoPuzzle cargoPuzzle;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private Transform document;
        [SerializeField] private Transform exit;
        [SerializeField] private WarehouseIntro intro;

        [SerializeField] private AudioClip checkpointSound;
        [SerializeField] private AudioClip recordSound;

        private enum Stage { Intro, Guards, Puzzle, Arena, Boss, Document, Exit, Complete }
        private Stage stage;
        private int lastBossHealth = -1;

        private void Start()
        {
            stage = Stage.Intro;
            if (levelLabel) levelLabel.text = "LEVEL 04";
            if (bossName) bossName.text = "AL-AQRAB";
            hud.HideBoss();
            hud.SetObjective("The Scorpion's Trap");
            intro.Begin();
        }

        private void Update()
        {
            Advance(Input.GetKeyDown(KeyCode.E));
        }

        private void Advance(bool interact)
        {
            if (!player || player.IsKnockedOut) return;
            switch (stage)
            {
                case Stage.Intro:
                    if (intro.IsComplete)
                    {
                        stage = Stage.Guards;
                        hud.HideInteraction();
                    }
                    break;
                case Stage.Guards:
                    guardPower.Tick(interact);
                    if (guardPower.IsPowered)
                    {
                        cargoPuzzle.Unlock();
                        stage = Stage.Puzzle;
                        hud.SetObjective("Hit the three machinery controls");
                    }
                    break;
                case Stage.Puzzle:
                    cargoPuzzle.Tick(interact);
                    if (cargoPuzzle.IsSolved)
                    {
                        stage = Stage.Arena;
                        hud.HideInteraction();
                        hud.SetObjective("Crane online - reach the checkpoint");
                    }
                    break;
                case Stage.Arena:
                    if (Near(checkpoint))
                    {
                        player.SetCheckpoint(checkpoint.position);
                        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(checkpointSound);
                        bossAttack.Activate();
                        hud.SetObjective("Time the crane release to break the shield");
                        stage = Stage.Boss;
                    }
                    break;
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
                        hud.SetObjective("Inspect the delivery record");
                        stage = Stage.Document;
                    }
                    break;
                case Stage.Document:
                    ShowPrompt(document, "E - Read delivery record");
                    if (interact && Near(document))
                    {
                        if (AudioManager.Instance) AudioManager.Instance.PlaySFX(recordSound);
                        hud.SetObjective("Market lead found - reach the exit");
                        hud.HideInteraction();
                        stage = Stage.Exit;
                    }
                    break;
                case Stage.Exit:
                    ShowPrompt(exit, "E - Continue to Level 05");
                    if (interact && Near(exit))
                    {
                        stage = Stage.Complete;
                        hud.HideInteraction();
                        if (Application.CanStreamedLevelBeLoaded("Level05"))
                            SceneManager.LoadScene("Level05");
                        else
                            hud.SetObjective("Level complete - Level05 is not in Build Settings");
                    }
                    break;
            }
        }

        private bool Near(Transform target)
        {
            return target && Vector2.Distance(player.transform.position, target.position) <= 1.6f;
        }

        private void ShowPrompt(Transform target, string message)
        {
            if (Near(target)) hud.ShowInteraction(message);
            else hud.HideInteraction();
        }
    }
}
