using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    public class Level2Manager : MonoBehaviour
    {
        private enum Stage { Briefing, Crossing, Fight, Parcel, Route, Exit, Complete }

        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private EnemyHealth[] henchmen;
        [SerializeField] private SpriteRenderer parcel;
        [SerializeField] private Sprite routeMap;
        [SerializeField] private Transform photographer;
        [SerializeField] private GameObject flash;
        [SerializeField] private AudioClip shutterSound;
        [SerializeField] private SpriteRenderer[] routeSwitches;
        [SerializeField] private Sprite activeSwitch;
        [SerializeField] private Gate exitGate;
        [SerializeField] private Transform exitThreshold;
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip rooftopMusic;
        [SerializeField] private AudioClip routeSwitchSound;

        private static readonly string[] SwitchNames = { "Tank", "Dish", "Stairs" };
        private static readonly Color DialogueColor = new Color(1f, .88f, .67f);
        private Stage stage;
        private int routeStep;
        private string currentPrompt;

        private void Start()
        {
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(rooftopMusic);
            hud.SetLevel(EinabHud.Stage.RooftopTrail);
            hud.SetObjective("Find the missing parcel", 25);
            dialogue.onDialogueEnd.AddListener(BeginCrossing);
        }

        private void OnDestroy()
        {
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(BeginCrossing);
        }

        private void BeginCrossing()
        {
            stage = Stage.Crossing;
            hud.SetObjective("Jump, then Shift to dash", 25);
        }

        private void Update()
        {
            if (dialogue.IsPlaying) return;
            if (player.IsKnockedOut)
            {
                SetPrompt(null);
                return;
            }

            Vector2 position = player.transform.position;
            if (stage == Stage.Crossing && position.x >= checkpoint.position.x)
            {
                stage = Stage.Fight;
                hud.SetObjective("Clear both rooftop guards", 24);
            }

            if (stage == Stage.Fight && HenchmenDefeated())
            {
                stage = Stage.Parcel;
                hud.SetObjective("Inspect the marked parcel", 25);
            }

            Transform target = NearbyTarget(out string prompt);
            SetPrompt(prompt);
            if (target && Input.GetKeyDown(KeyCode.E) && !Input.GetKey(KeyCode.I))
                Interact(target);

            if (stage == Stage.Exit && exitGate.IsOpen && position.x >= exitThreshold.position.x &&
                Mathf.Abs(position.y - exitThreshold.position.y) < .85f)
            {
                stage = Stage.Complete;
                SceneManager.LoadScene("Level03");
            }
        }

        private bool HenchmenDefeated()
        {
            foreach (EnemyHealth enemy in henchmen)
                if (enemy && !enemy.isDead) return false;
            return true;
        }

        private Transform NearbyTarget(out string prompt)
        {
            prompt = null;
            if (stage == Stage.Parcel && Nearby(parcel.transform))
            {
                prompt = "Open marked parcel";
                return parcel.transform;
            }

            if (stage == Stage.Route)
            {
                for (int i = 0; i < routeSwitches.Length; i++)
                {
                    if (i < routeStep || !Nearby(routeSwitches[i].transform)) continue;
                    prompt = "Use " + SwitchNames[i] + " switch";
                    return routeSwitches[i].transform;
                }
            }
            return null;
        }

        private bool Nearby(Transform target)
        {
            Vector2 offset = player.transform.position - target.position;
            return Mathf.Abs(offset.x) <= 1.35f && Mathf.Abs(offset.y) <= 1.4f;
        }

        private void Interact(Transform target)
        {
            if (stage == Stage.Parcel && target == parcel.transform)
            {
                OpenParcel();
                return;
            }

            if (stage != Stage.Route) return;
            if (target != routeSwitches[routeStep].transform)
            {
                hud.SetObjective("Check the map [I]", 25);
                dialogue.ShowBark(target, "Wrong switch. Follow the map.", DialogueColor, 1.8f);
                return;
            }

            routeSwitches[routeStep].sprite = activeSwitch;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(routeSwitchSound);
            routeStep++;
            if (routeStep < routeSwitches.Length)
            {
                hud.SetObjective($"Follow the map [I]  {routeStep}/3", 24);
                return;
            }

            stage = Stage.Exit;
            hud.SetObjective("Enter the market gate", 25);
            exitGate.Open();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(openSound);
        }

        private void OpenParcel()
        {
            PlayerInventory.CollectStoryItem("Marked Parcel", parcel.sprite,
                description: "The recovered parcel bears Al-Aqrab's scorpion stamp.");
            PlayerInventory.CollectStoryItem("Scorpion Route Map", routeMap, routeMap,
                "The delivery slip shows which switches open the stair gate. Read the symbols from left to right.");
            parcel.gameObject.SetActive(false);
            flash.SetActive(true);
            StartCoroutine(HideFlash());
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shutterSound);
            dialogue.ShowBark(photographer, "Caught him with the parcel!", DialogueColor, 2.6f);
            stage = Stage.Route;
            hud.SetObjective("Follow the map [I]  0/3", 24);
        }

        private IEnumerator HideFlash()
        {
            yield return new WaitForSeconds(.12f);
            flash.SetActive(false);
        }

        private void SetPrompt(string message)
        {
            if (message == currentPrompt) return;
            currentPrompt = message;
            if (message == null) hud.HideInteraction();
            else hud.ShowInteraction(message);
        }

        public void PlayerFell()
        {
            if (!player || player.IsKnockedOut) return;
            player.TakeDamage(1);
            if (!player.IsKnockedOut) player.RespawnAtCheckpoint();
        }
    }
}
